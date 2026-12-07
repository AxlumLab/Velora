# Round 2 技术规格：视觉保真度拉齐（真渐变、4x MSAA、字体锐度与圆角细节）

> 本轮专门解决“内置主题（Aero/Aero2/Fluent/Luna/Royale/Classic）和 Windows 差得巨大、锯齿极其严重、字体发虚发淡、圆角毛刺”四大视觉问题。

---

## R2.1 接通 Impeller 真线性/径向渐变（消灭主题单色死板）

### 现状 Bug 位置
- `src/PresentationCore/Velora/VeloraDrawingContext.cs:63-67`：所有 `GradientBrush` 被截断成 `GradientStops[0].Color` 一个纯色。
- `BulletChrome.cs`、`ButtonChrome.cs`、`ScrollChrome.cs`、`DataGridHeaderBorder.cs` 均重度依赖 `LinearGradientBrush` 与 `RadialGradientBrush`。

### 修复规格
1. **扩展 `Wpf.Platform.Rendering` 画刷描述**：
   - 新增 `GradientSpreadKind : uint { Pad = 0, Reflect = 1, Repeat = 2 }`、`GradientStopDesc(float Offset, ColorF Color)`。
   - 新增 `BrushKind : uint { Solid = 0, LinearGradient = 1, RadialGradient = 2 }`。
   - 在 `PaintDesc`（或配套 `GradientDesc`）中携带：
     - `LinearGradient`: `StartPoint (PointF)`, `EndPoint (PointF)`, `Spread`, `ReadOnlyMemory<GradientStopDesc> Stops`
     - `RadialGradient`: `Center (PointF)`, `Radius (float)`, `Spread`, `ReadOnlyMemory<GradientStopDesc> Stops`
   - **坐标系换算（关键！极易写错）**：WPF `GradientBrush.MappingMode` 默认是 **`BrushMappingMode.RelativeToBoundingBox`**（`0..1` 比例坐标）。在 `VeloraDrawingContext` 发出绘制命令前，必须用目标图元的 `bounds` 将 `(StartPoint, EndPoint)` / `(Center, RadiusX/RadiusY)` 换算成绝对绘制坐标（`x = bounds.X + p.X * bounds.Width`, `y = bounds.Y + p.Y * bounds.Height`），并把 `gb.Opacity * _currentOpacity` 乘入每个 Stop 的 Alpha！
2. **Rust `impeller_ffi.rs` + `impeller.rs` 绑定与实现**：
   - 绑定并加载 `ImpellerColorSourceCreateLinearGradientNew`、`ImpellerColorSourceCreateRadialGradientNew`、`ImpellerColorSourceRelease`、`ImpellerPaintSetColorSource`。
   - 对每个带渐变的 `Paint`，构造 `ImpellerColorSource` 绑定到 `ImpellerPaint`，绘制后立即 release（无内存泄漏）。
   - `software.rs` 同步实现基础线性/径向渐变采样，保证无头像素回读测试在 Software 与 Impeller 两端均能验证渐变色阶。

---

## R2.2 开启 4x MSAA 彻底消除矢量锯齿

### 现状 Bug 位置
- `backend/wpf-impeller-backend/src/render/impeller.rs:489-503`：`pick_gl_config` 仅设置了 `alpha_size(8)` 与 `stencil_size(8)`，**未开启多重采样**。

### 修复规格
1. 修改 `pick_gl_config` 优先选择 **4x MSAA** 配置：
   - 模板优先级：`GLES3 + stencil(8) + multisampling(4)` → `GLES3 + stencil(8) + multisampling(2)` → `GLES3 + stencil(8)` → `GLES2`。
   - `max_by_key` 排序键改为 `|c| (c.num_samples().min(4), c.stencil_size(), c.alpha_size())`。
   - 打印 `tracing::info!("Impeller GLES config selected: samples={}, stencil={}, alpha={}", ...)` 便于实测核验。
2. 在 `vulkan_wsi.rs` 中核查 Impeller Vulkan Swapchain 抗锯齿配置，并确保窗口 Surface 以真实物理像素分辨率创建（与 Round 1 的 `builder.Scale(dpi, dpi)` 配合，彻底消除低分拉伸锯齿）。

---

## R2.3 字体清晰度修复（物理像素光栅化 + 整数对齐 + Gamma 校正）

### 现状 Bug 位置
- `backend/wpf-impeller-backend/src/render/impeller.rs:924-985`：
  1. 未按当前渲染 DPI 缩放光栅化字形，高分屏下拿 1x 小图放大发糊。
  2. `gx = pen_x + glyph.offset_x + entry.left as f32` 未对齐物理像素网格，且采样模式写死 `ImpellerTextureSampling::Linear`，12–14px UI 字体模糊发灰。
  3. 直接把 `swash` 线性覆盖率 `cov` 当作 sRGB alpha 写入，导致白底黑字偏细发淡。

### 修复规格
1. 在 `encode_display_list` 中跟踪当前有效 DPI 缩放系数 `effective_scale`（由顶层 `Scale(dpi_x, dpi_y)` 传入）：
   - 按 `phys_font_size = font_size * effective_scale` 调用 `text.rasterize_glyph`，并在 `dst` 绘制时缩放回 `entry.width as f32 / effective_scale`（使逻辑尺寸不变、物理像素 1:1 清晰）。
2. 将字形原点对齐到物理像素网格：`gx = (gx * effective_scale).round() / effective_scale`、`gy = (gy * effective_scale).round() / effective_scale`，并将文字绘制采样模式改为 `ImpellerTextureSampling::NearestNeighbor`。
3. 对 `swash` 输出的覆盖率 `cov` 增加轻度 sRGB Gamma/对比度校正（例如 LUT 查表：`cov_out = (cov / 255.0).powf(0.75) * 255.0`，使 12px–14px 常规黑字视觉字重接近 Windows DirectWrite）。

---

## R2.4 透明度传递、圆角钳制与 1px 细线锐化

1. **`VeloraDrawingContext.TryCreateFillPaint`**：所有画刷（`SolidColorBrush`、`GradientBrush`）统一乘上 `_currentOpacity`（注意避免与 `SaveLayer` 双重乘算：`PushOpacity` 仅在无法通过颜色 alpha 合并时才走 `SaveLayer`，详见 Round 3）。
2. **`to_impeller_radii` 半径安全钳制**：在 `impeller.rs:1040` 中对四角半径执行 `rx.min(rect.width * 0.5).max(0.0)`、`ry.min(rect.height * 0.5).max(0.0)`，防止 CheckBox 等小控件出现圆角撕裂。
3. **`ImageBrush` 基础支持**：在 `VeloraDrawingContext.DrawRectangle` / `DrawRoundedRectangle` 中若遇到 `ImageBrush` 且 `ImageSource` 为 `BitmapSource`，按 `Stretch` 模式转为 `DrawImage`（带圆角 `ClipRoundedRect`）。

---

## Round 2 验收要求
- 新增像素回读测试 `GradientAndPathVisualTests`：
  1. 渲染一个左红右蓝 `LinearGradientBrush` 矩形，回读左/中/右三点像素，断言中间点为紫色混合色（严禁全图同色）。
  2. 渲染一个 CheckBox 勾号 `PathGeometry`，回读中心与空白角像素，断言空白角为背景色（证明不是实心外接矩形）。
- 记录 `HelloThemes` 11 个主题变体的 MSAA 采样数日志与目视/回读验证结果至 `docs/QUALITY_TEST_REPORT.md`。
