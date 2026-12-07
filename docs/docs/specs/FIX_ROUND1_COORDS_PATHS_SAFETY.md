# Round 1 技术规格：修复 P0 坐标错位、滚轮暴走、矢量路径与内存安全

> 本轮不涉及新控件，专门清除当前导致“画成方块、点不中控件、滚轮飞天、Vulkan 潜在 UAF”的 4 个 P0 缺陷。

---

## R1.1 修复 HiDPI 双重缩放与坐标不一致

### 现状 Bug 位置
1. `backend/wpf-impeller-backend/src/window/mod.rs:697-718`：`winit::event::WindowEvent::CursorMoved { position }` 的 `position` 已经是 **PhysicalPosition（物理像素）**，却原样发给了 C#。
2. `src/PresentationCore/Velora/VeloraPresentationSource.cs:191-192`：
   ```csharp
   var px = (int)Math.Round(e.X * _dpiScaleX);
   var py = (int)Math.Round(e.Y * _dpiScaleY);
   ```
   导致高分屏下鼠标坐标被乘了两次 DPI（变成 `DPI²`）。
3. `src/PresentationCore/Velora/VeloraVisualRenderer.cs:32-45`：从未将 `_dpiScaleX`/`_dpiScaleY` 传给 `IDisplayListBuilder.Scale(...)`，导致物理 Surface 上画的是 `1x` 逻辑坐标，和鼠标命中完全错位。

### 修复规格
1. **统一坐标系契约**：
   - Rust `window/mod.rs` 传给 C# `PointerInputEvent.X/Y` 明确统一为 **逻辑坐标**（`position.x as f32 / scale_factor`, `position.y as f32 / scale_factor`），并在 `PointerInputEvent` 注释中写死单位为 logical DIPs。
   - `VeloraPresentationSource.OnPointerEvent` 将逻辑坐标转为设备像素传给 `RawMouseInputReport`（仅乘一次 `_dpiScaleX/_dpiScaleY`），确保经 `CompositionTarget.TransformFromDevice` 还原回 WPF 逻辑坐标后与 `e.X/e.Y` 完全一致。
2. **渲染侧注入 DPI 缩放**：
   - `VeloraVisualRenderer.RenderRoot` / `RenderToDisplayList` 新增 `float dpiScaleX = 1f, float dpiScaleY = 1f` 参数。
   - 清屏后、遍历 `rootVisual` 前调用 `if (dpiScaleX != 1f || dpiScaleY != 1f) builder.Scale(dpiScaleX, dpiScaleY);`（并妥善配对 `Save`/`Restore`）。
   - `VeloraPresentationSource.RenderFrame` 传入真实的 `_dpiScaleX, _dpiScaleY`。

---

## R1.2 修复鼠标滚轮双重乘 120 Bug

### 现状 Bug 位置
- `backend/wpf-impeller-backend/src/window/mod.rs:784`：`MouseScrollDelta::LineDelta(lx, ly) => (lx * 120.0, ly * 120.0)`
- `src/PresentationCore/Velora/VeloraPresentationSource.cs:223`：`wheel = (int)Math.Round(e.WheelDeltaY * 120.0);`
- 结果：滚一下变成 `120 × 120 = 14400`。

### 修复规格
1. 明确约定 `PointerInputEvent.WheelDeltaX/Y` 单位为 **滚动行数（lines）**：
   - `window/mod.rs`: `MouseScrollDelta::LineDelta(lx, ly) => (lx, ly)`；`MouseScrollDelta::PixelDelta(p) => (p.x as f32 / (40.0 * scale), p.y as f32 / (40.0 * scale))`。
   - `VeloraPresentationSource.cs:223` 保留单次 `wheel = (int)Math.Round(e.WheelDeltaY * 120.0)`，确保 1 格滚轮严格等于标准 WPF `MouseWheelEventArgs.Delta == ±120`。

---

## R1.3 接通真实 `DrawPath`、`FillRule`、`StrokeCap/Join` 与 `ClipPath`

### 现状 Bug 位置
- `src/PresentationCore/Velora/VeloraDrawingContext.cs:186-230`：`DrawFlattenedPath` 对填充路径画了 `_builder.DrawRect(ToRectF(bounds), fillPaint)`，对描边路径拆成一堆断开的 `DrawLine`！
- `src/PresentationCore/Velora/VeloraDrawingContext.cs:350-366`：`PushClip` 对非 `RectangleGeometry` 全部退化为 `ClipRect(bounds)`！

### 修复规格
1. **扩展 PAL 与 VDLB 路径协议**：
   - 在 `Wpf.Platform.Rendering` 中新增 `FillRuleKind : uint { NonZero = 0, EvenOdd = 1 }`、`StrokeCapKind : uint { Butt = 0, Round = 1, Square = 2 }`、`StrokeJoinKind : uint { Miter = 0, Round = 1, Bevel = 2 }`。
   - 在 `PaintDesc` / `NativePaintDesc` 补齐 `StrokeCap`、`StrokeJoin`、`MiterLimit`（默认 `10.0f`）。
   - 支持直接向 `IDisplayListBuilder` 录制路径绘制 `DrawPath(ReadOnlySpan<PathVerb> / PathBuilder, FillRuleKind fillRule, in PaintDesc paint)`（或复用 `CreatePath` + 路径指令集：`MoveTo`、`LineTo`、`QuadTo`、`CubicTo`、`Close`）以及 `ClipPath(..., FillRuleKind fillRule, ClipOp op)`。
2. **重写 `VeloraDrawingContext.DrawGeometry`**：
   - **彻底删除** `DrawRect(path.Bounds)` 假填充和拆散 `DrawLine` 的旧代码。
   - 对 `PathGeometry` / `StreamGeometry`（先转为 `PathGeometry` 或通过 `PathGeometry.CreateFromGeometry(geometry)` 保留原生贝塞尔段，不要过早 flatten 成折线！）：
     - 遍历 `PathFigure` 与 `LineSegment`、`PolyLineSegment`、`BezierSegment`、`PolyBezierSegment`、`QuadraticBezierSegment`、`PolyQuadraticBezierSegment`、`ArcSegment`（`ArcSegment` 可转标准三次贝塞尔段）。
     - 正确传递 `path.FillRule`（`FillRule.EvenOdd` → `EvenOdd`，`FillRule.Nonzero` → `NonZero`）。
     - 若 `brush != null` 先发 `DrawPath(fillPaint)`；若 `pen != null` 再发 `DrawPath(strokePaint)`（携带 `Pen.StartLineCap`、`Pen.LineJoin`、`Pen.MiterLimit`）。
3. **升级 `VeloraDrawingContext.PushClip`**：
   - `RectangleGeometry` 无圆角 → `ClipRect`；有圆角 → `ClipRoundedRect`。
   - 其他 `Geometry`（如 `EllipseGeometry`、`PathGeometry`、`StreamGeometry`）→ 调用 `ClipPath`（Rust `impeller.rs` 绑定并调用 `ImpellerDisplayListBuilderClipPath`）。
4. **Rust `impeller.rs` & `software.rs` 同步支持**：
   - `build_impeller_path` 使用 `ImpellerPathBuilderCopyPathNew(path_builder, fill_type)` 传入真实的 `ImpellerFillType::NonZero` / `Odd`。
   - `create_impeller_paint` 调用 `ImpellerPaintSetStrokeCap`、`ImpellerPaintSetStrokeJoin`、`ImpellerPaintSetStrokeMiter`。

---

## R1.4 修复 `upload_rgba_sync` 的 `on_release` 生命周期隐患

### 现状 Bug 位置
- `backend/wpf-impeller-backend/src/render/impeller.rs:755-788`：`ImpellerMapping { data: premultiplied_rgba.as_ptr(), on_release: None }`，当 `Vec` 在调用返回后立即 drop，若 Vulkan 后端延迟读取指针会触发 UAF。

### 修复规格
1. 改为接收所有权 `Vec<u8>`（或 `Arc<[u8]>`），通过 `Box::into_raw(Box::new(buf))` 传入 `user_data`，并设置 `on_release: Some(release_boxed_vec)` C 回调，由 Impeller 完成 GPU 上传后安全释放内存。

---

## Round 1 验收命令
```bash
cd backend && cargo test --workspace
cd .. && dotnet build Velora.slnx && dotnet test Velora.slnx --no-build --verbosity normal
```
必须确认：`VeloraDrawingContext.cs` 中不再存在对 `PathGeometry` 的 `DrawRect(ToRectF(bounds))` 假填充；新增单元测试验证 1 格滚轮 = `120`、2x DPI 输入与绘制坐标一致、`CheckBox` 勾号生成 `DrawPath` 且无 `DrawRect` 替代。
