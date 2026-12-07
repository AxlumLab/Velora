# Round 4 技术规格：修复列表/滑块交互并建立防回归质量门禁

> 本轮专门修复 `ListBox` / `ScrollViewer` / `ScrollBar.Thumb` 拖动不了、CheckBox 状态交互异常等问题，并用自动化测试把前 3 轮的视觉、坐标、交互与性能成果永久锁死。

---

## R4.1 修复 `PointUtil.ClientToScreen` 与 `ScrollBar.Thumb` 拖拽

### 现状问题
1. `src/Shared/MS/Internal/PointUtil.cs:130-158`：`ClientToScreen` / `ScreenToClient` 在 `presentationSource` 为 `VeloraPresentationSource` 时直接 `return point`，导致依赖屏幕坐标差值的 `Thumb` 拖拽、`Slider` 滑块、`Popup` 定位在窗口移动或 DPI 缩放后偏移或无响应。
2. `VeloraPresentationSource.cs:212`：鼠标拖拽滑块时若指针短暂移出窗口边缘，`PointerEventKind.Exited` 直接调用了 `_mouseProvider.ClearCaptureFlag()`，**强行打断了 `Thumb` 的鼠标捕获**！

### 修复规格
1. **修复捕获中断 Bug（关键）**：
   - 在 `VeloraPresentationSource.OnPointerEvent` 的 `PointerEventKind.Exited` 分支中，若 `Mouse.Captured != null`（正在拖拽 `Thumb` 或 `Slider`），**严禁**清除捕获标志或发送 `Deactivate`！只有收到 `ButtonUp` 或窗口失焦时才释放捕获。
2. **修复 `PointUtil` 在 `WPF_XPLAT` 下的坐标转换**：
   - 为 `VeloraPresentationSource` 提供窗口屏幕原点（或逻辑/物理转换），在 `PointUtil.ClientToScreen` / `ScreenToClient` 中识别 `VeloraPresentationSource` 并正确加减窗口位置与 DPI 缩放，保证 `Thumb.OnMouseLeftButtonDown` / `OnMouseMove` 计算出的 `DragDelta` 精确无误。
3. **验证 `ListBox` 内部 `ScrollViewer` + `ScrollBar` 交互**：
   - 核查 `Aero2`/`Aero`/`Fluent` 主题中 `ListBox` 与 `ScrollViewer` 的 `ControlTemplate`，确认 `PART_VerticalScrollBar`、`PART_Track`、`PART_ScrollContentPresenter` 均正常绑定且 `ScrollBar.Thumb` 可点击拖拽、滚轮可平滑滚动。

---

## R4.2 补齐 5 组防回归自动化质量门禁测试

在 `tests/Wpf.Managed.Tests/` 和 `tests/Wpf.Backend.Tests/` 中新增以下必过测试（严禁 Skip）：

1. **`PathAndCheckBoxRenderingTests.cs`**：
   - 构造 `CheckBox`（`IsChecked = true`）与非对称圆角 `Border`（`CornerRadius="8,2,12,0"`），遍历 `RenderToDisplayList`，断言：
     - 产生了真实 `DrawPath` 指令（数量 > 0）；
     - 勾号不是用 `DrawRect` 填充外接矩形。
2. **`GradientAndAntiAliasPixelTests.cs`**（Software + 可选 GPU 回读）：
   - 渲染 `LinearGradientBrush`（红→蓝）矩形，回读像素断言左/中/右 RGB 呈平滑渐变而非单色。
   - 渲染带圆角与斜线的 `Path`，断言边缘存在抗锯齿过渡像素而非纯二值锯齿。
3. **`HiDpiAndWheelInputTests.cs`**：
   - 在 `DpiScale = 2.0` 的 `VeloraPresentationSource` 下，验证逻辑坐标 `(100, 50)` 的控件，在收到物理坐标 `(200, 100)`（经 Rust 转为逻辑 `(100, 50)`）点击时能准确命中并触发 `CheckBox.IsChecked` 切换。
   - 验证 1 格 `LineDelta = -1.0` 滚轮事件传到 WPF 后 `MouseWheelEventArgs.Delta == -120`（严禁 `-14400`）。
4. **`ListBoxScrollAndThumbDragTests.cs`**：
   - 构造含 50 个条目的 `ListBox`（固定高度 `120`），模拟：
     - 3 次鼠标滚轮向下，断言 `ScrollViewer.VerticalOffset > 0` 且未一步直接跳到底部；
     - 鼠标在 `ScrollBar.Thumb` 上按下 → 拖动（含短暂移出控件边界）→ 松开，断言 `VerticalOffset` 随拖动距离持续变化且未丢失捕获。
5. **`FramePerformanceBenchmarkTests.cs`**：
   - 对 100 项 `ListBox`（可见区仅 6 项）做连续 20 帧布局+渲染，验证视口剔除生效（实际发出的 `DrawGlyphRun` 数远小于 100 项全量数），并打印平均单帧耗时。

---

## R4.3 Round 4 最终全量验收命令

```bash
# 确认 SampleMusic 未被改动且未加入 slnx
git status --short samples/SampleMusic Velora.slnx

# Rust 全量测试与编译
cd backend && cargo test --workspace && cargo build --workspace
cd ..

# .NET 全量编译与测试（含 17 程序集 ZeroWin32AuditTests + 5 组新质量门禁）
dotnet build Velora.slnx -nologo
dotnet test Velora.slnx --no-build --verbosity normal

# 无头冒烟与桌面实机性能验证（记录第 1–10 帧 [velora:perf]）
VELORA_RENDER_BACKEND=software dotnet run --project samples/HelloThemes/HelloThemes.csproj --no-build -- --headless-smoke
VELORA_RENDER_BACKEND=impeller dotnet run --project samples/HelloThemes/HelloThemes.csproj --no-build
```

将所有原始输出、前后帧耗时对比表与实机观察结论写入 `docs/QUALITY_TEST_REPORT.md` 并 commit。
