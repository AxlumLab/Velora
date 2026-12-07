# Round 3 技术规格：性能攻坚（将单帧渲染从 180ms 压至 < 8ms）

> 基线数据（来自现有 `docs/TEST_REPORT.md`）：
> - `HelloThemes` (980×680, Vulkan)：`layout=0.25ms`, **`render=180.14ms`**（5.5 FPS）
> - `HelloWpfXplat` (640×400, Vulkan/GLES)：`layout=0.19ms`, **`render=160.47ms / 73.36ms`**
>
> 目标：**稳态帧渲染 `< 8ms`（验收硬门槛 `< 16ms`），长列表滚动保持流畅 60 FPS**。

---

## R3.1 共享 Glyph Atlas 大图集（消灭每字建独立 GPU 纹理）

### 现状瓶颈
- `backend/wpf-impeller-backend/src/render/impeller.rs:928-980`：每个字形独立调用 `upload_rgba_sync` 创建一张独立 `ImpellerTexture`，每画一个字就切一次纹理；缓存满后 `clear_glyphs` 全清重传，Vulkan 下单帧建几十上百个 staging buffer 直接拖到 180ms。

### 修复规格
1. 新增 `backend/wpf-impeller-backend/src/render/glyph_atlas.rs`：
   - 维护一张 **Shelf-Packed（按行装箱）RGBA8 CPU 像素缓冲**（初始 `1024×1024`，满时可扩展到 `2048×2048` 或按帧 LRU 淘汰；留 1px padding 防止相邻字形渗色）。
   - 字形键：`(font_face_id, phys_size_q, glyph_id)` → `AtlasSlot { x, y, width, height, left, top }`。
   - **每帧最多上传一次纹理**：先在整帧遍历前或遇到新字形时写入 CPU 缓冲并置 `dirty = true`；每帧仅在 `dirty == true` 时重新上传一次整张 Atlas 纹理（稳态帧无新字形时 **0 次 GPU 纹理上传**！）。
   - 所有 `DrawGlyphRun` 共享同一张 `atlas_texture`，仅改变 `src` UV 矩形，大幅减少状态切换与 Vulkan 命令提交。

---

## R3.2 消灭 `16384×16384` 巨型离屏 `SaveLayer`

### 现状瓶颈
- `src/PresentationCore/Velora/VeloraDrawingContext.cs:379` & `src/PresentationCore/Velora/VeloraVisualRenderer.cs:81`：只要元素有 `Opacity < 1.0` 或调用 `PushOpacity`，就向 Impeller 申请 `16384×16384` 离屏层！

### 修复规格
1. `VeloraVisualRenderer.cs`：
   - 传入当前窗口视口尺寸 `viewportRect`，计算 `SaveLayer` 边界时必须取 `Intersect(elementBounds, viewportRect)`；若边界为空直接跳过绘制。
   - **严禁**出现 `16384` 这类硬编码超大尺寸。
2. `VeloraDrawingContext.cs`：
   - `PushOpacity(double opacity)` 优先通过 `_currentOpacity *= opacity` 向下传递乘到子节点画刷 Alpha（**0 离屏层开销**），仅当明确需要组合成语义（如 `DrawingGroup` 含多个重叠子图元且 `Opacity < 1.0`）时，才使用精确 `bounds` 调用 `SaveLayer`。

---

## R3.3 保活 GL 上下文 + 帧内复用 `ImpellerPaint`

### 现状瓶颈
1. `impeller.rs:328-350`：`with_current_context` 每帧反复 `make_current` + `make_not_current`，在 EGL/Wayland 下造成严重隐式 flush。
2. `impeller.rs:602-625, 910-922, 1003-1025`：每条绘制命令都 `ImpellerPaintNew` + `ImpellerPaintRelease`。

### 修复规格
1. `ImpellerSurface` 在单线程 UI 模型下默认保持 `PossiblyCurrentContext`（仅在 `Drop` 或多窗口切换检测到非当前上下文时再调用 `make_current`）。
2. 在 `ImpellerResourceCache` 中持有一个复用的 `ImpellerPaint`（或按需重置 `color`/`style`/`stroke_width`/`blend_mode`/`color_source`/`color_filter`），把每帧数百次 C++ `new`/`delete` 降为 0。

---

## R3.4 `VeloraVisualRenderer` 视口/裁剪 AABB 粗剔除

### 修复规格
1. 在 `VeloraVisualRenderer.RenderVisual` 中维护当前累计变换下的可见裁剪盒 `clipBounds`（初始为逻辑窗口矩形 `(0, 0, logicalWidth, logicalHeight)`）。
2. 遍历每个子 `UIElement` 时，若其 `RenderSize` 非空且在当前偏移/变换后的外接框与 `clipBounds` **完全不相交**（且自身 `ClipToBounds` 或父容器已裁剪），**直接跳过该子树**（不递归、不生成 `VDLB` 指令）。
3. 对含 200+ 项的 `ListBox` / `ScrollViewer`，可见区外的项将不再进入绘制流。

---

## R3.5 `VeloraPresentationSource` 单帧重绘合并（Frame Coalescing）

### 现状瓶颈
- `VeloraPresentationSource.cs:230-240`：每次 `OnPointerEvent`（包括高频 1000Hz 鼠标移动）都同步执行 `UpdateRootLayoutIfNeeded()` + `RequestRedraw()`。

### 修复规格
1. 新增 `_redrawPending` 标志：多次 `RequestRedraw()` 在真正进入 `OnRedrawRequested` / `RenderFrame` 前合并为**一次**请求，不在每次 `CursorMoved` 时同步做全树重排。
2. 在 `OnRedrawRequested` 内统一执行一次 `UpdateRootLayoutIfNeeded()` → `RenderRoot()`，完成后清除 `_redrawPending`。
3. 保留 `[velora:perf]` 日志输出，拆分为 `layout_ms`、`build_dl_ms`、`impeller_present_ms` 三段耗时，方便精准定位瓶颈。

---

## Round 3 验收门槛
- 在 `HelloThemes`（980×680，含按钮、CheckBox、RadioButton、Slider、ListBox）上连续运行 10 帧以上：
  - 首帧允许包含 Atlas 冷启动；
  - **稳态帧（第 3 帧起）`render` 耗时必须 `< 16ms`（目标 `< 8ms`）**；
  - 将前 10 帧真实 `[velora:perf]` 日志原样贴入 `docs/QUALITY_TEST_REPORT.md`，与整改前的 `180.14ms` 做对比。
