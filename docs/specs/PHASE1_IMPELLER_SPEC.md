# Phase 1 技术规格：移除 `wgpu`，落地真实 Impeller GPU 后端

## 1. 目标与边界
- **必须删除**：`backend/wpf-impeller-backend/src/render/wgpu_backend.rs`，以及 `Cargo.toml` 中的 `gpu-wgpu` feature 和 `wgpu`、`pollster`、`bytemuck` 依赖。
- **必须保留**：`backend/wpf-impeller-backend/src/render/software.rs`（用于无头测试、CI、无 GPU 环境自动回退）。
- **核心目标**：让 `backend/wpf-impeller-backend/src/render/impeller.rs` 真正链接并调用 Flutter 官方 **Impeller C API（`libimpeller`）**，完整翻译 `DisplayListCommand` 的全部 15 条渲染指令。

---

## 2. Task 1.1：清理 `wgpu` 与后端选择路由

### 改动文件
- 删除：`backend/wpf-impeller-backend/src/render/wgpu_backend.rs`
- 修改：`backend/wpf-impeller-backend/Cargo.toml`
- 修改：`backend/wpf-impeller-backend/src/render/mod.rs`

### 路由规则（环境变量 `VELORA_RENDER_BACKEND`）
1. `VELORA_RENDER_BACKEND=software`（或 headless 模式无真实窗口句柄）：直接实例化 `SoftwareSurface`。
2. `VELORA_RENDER_BACKEND=impeller`（显式强制）：尝试初始化 `ImpellerSurface`，若失败直接返回 `Err(WpfResult::BackendError)` 并输出明确错误日志（不静默吞错）。
3. 未设置或 `VELORA_RENDER_BACKEND=auto`（默认）：优先尝试 `ImpellerSurface::try_new(...)`，失败时打印 `tracing::warn!("Impeller init failed ({:?}), falling back to SoftwareSurface", err)` 后回退到 `SoftwareSurface`。
4. 确保 `RenderSurfaceBackend::backend_name(&self) -> String` 准确返回 `"Impeller (GLES)"` / `"Impeller (Vulkan)"` 或 `"Software"`，并在首次创建 Surface 时输出 `tracing::info!` 便于测试报告核验。

---

## 3. Task 1.2：`libimpeller` 链接配置与 C API 绑定

### 改动文件
- 新增：`backend/wpf-impeller-backend/build.rs`
- 新增：`backend/wpf-impeller-backend/src/render/impeller_ffi.rs`（或引入 `impellers` crate 并做薄封装）
- 修改：`backend/wpf-impeller-backend/Cargo.toml`
- 修改：`README.md`（补充 `IMPELLER_LIB_DIR` 配置方法）

### `build.rs` 库查找优先级（严禁硬编码个人绝对路径）
1. 环境变量 `IMPELLER_LIB_DIR`（若存在且包含 `libimpeller.so` / `libimpeller.dylib` / `impeller.dll`）。
2. 仓库相对目录 `backend/wpf-impeller-backend/third_party/impeller/<target-os>-<target-arch>/`。
3. 系统默认动态库搜索路径（`/usr/lib`、`/usr/local/lib`）。
4. 若编译期采用 `libloading` 运行时动态加载 `libimpeller`，则即使 CI 机器未预装 `libimpeller.so`，`cargo build` 和 `cargo test`（走 `software.rs`）也能 **100% 顺利编译并通过**——**强烈推荐采用运行时动态加载（`libloading`）或 feature-gated 链接**，并在加载失败时走 Task 1.1 的明确日志 + 回退逻辑。

### 必须覆盖的 `impeller.h` C API 集合
- **Context / Surface**：`ImpellerContextCreateOpenGLESNew`（或 `ImpellerContextCreateVulkanNew`）、`ImpellerContextRelease`、`ImpellerSurfaceCreateWrappedFBONew`（或 Swapchain）、`ImpellerSurfaceDrawDisplayList`、`ImpellerSurfacePresent`、`ImpellerSurfaceRelease`
- **DisplayListBuilder**：`ImpellerDisplayListBuilderNew`、`ImpellerDisplayListBuilderCreateDisplayListNew`、`ImpellerDisplayListBuilderRelease`、`ImpellerDisplayListRelease`、`Save`、`SaveLayer`、`Restore`、`Translate`、`Scale`、`Transform`、`ClipRect`、`ClipRoundedRect`、`DrawPaint`、`DrawRect`、`DrawRoundedRect`、`DrawLine`、`DrawPath`、`DrawTextureRect`
- **Paint / Path / Texture**：`ImpellerPaintNew`、`ImpellerPaintRelease`、`ImpellerPaintSetColor`、`ImpellerPaintSetDrawStyle`、`ImpellerPaintSetStrokeWidth`、`ImpellerPaintSetBlendMode`、`ImpellerPathBuilderNew`、`ImpellerPathBuilderMoveTo`、`LineTo`、`QuadraticCurveTo`、`CubicCurveTo`、`Close`、`ImpellerPathBuilderCopyPathNew`、`ImpellerPathRelease`、`ImpellerTextureCreateWithContentsNew`、`ImpellerTextureRelease`

---

## 4. Task 1.3：`DisplayListCommand` 15 条指令完整映射规格

`backend/wpf-impeller-backend/src/render/display_list.rs` 当前包含以下 15 个变体，**每一条**都必须在 `impeller.rs` 中有真实翻译逻辑：

| `DisplayListCommand` 变体 | Impeller C API 映射 | 注意事项 |
| :--- | :--- | :--- |
| `Save` | `ImpellerDisplayListBuilderSave` | — |
| `SaveLayer { bounds, opacity }` | 构造 `Paint`（`alpha = opacity`）→ `ImpellerDisplayListBuilderSaveLayer(builder, &bounds, paint, null)` | 必须与后续 `Restore` 严格配对 |
| `Restore` | `ImpellerDisplayListBuilderRestore` | — |
| `Translate { dx, dy }` | `ImpellerDisplayListBuilderTranslate(builder, dx, dy)` | — |
| `Scale { sx, sy }` | `ImpellerDisplayListBuilderScale(builder, sx, sy)` | — |
| `Transform(NativeMatrix3x2F)` | 转为 4x4 列主序 `ImpellerMatrix` → `ImpellerDisplayListBuilderTransform` | 注意行/列主序！`m31/m32` 放第 4 列 `(12, 13)` |
| `ClipRect { rect, clip_op }` | `ImpellerDisplayListBuilderClipRect` | 映射 `Intersect(0)` / `Difference(1)` |
| `ClipRoundedRect { rrect, clip_op }` | 构造 `ImpellerRoundingRadii` → `ImpellerDisplayListBuilderClipRoundedRect` | 4 角半径独立映射 |
| `Clear(NativeColorF)` | 构造 `Paint`（`BlendMode::Source`, `color`）→ `ImpellerDisplayListBuilderDrawPaint` | 保证清屏覆盖全帧缓冲 |
| `DrawRect { rect, paint }` | 构造 `Paint` → `ImpellerDisplayListBuilderDrawRect` | 正确设置 Fill/Stroke 与 StrokeWidth |
| `DrawRoundedRect { rrect, paint }` | 构造 `Paint` + `ImpellerRoundingRadii` → `ImpellerDisplayListBuilderDrawRoundedRect` | — |
| `DrawLine { p0, p1, paint }` | 构造 `Paint`（强制 Stroke）→ `ImpellerDisplayListBuilderDrawLine` | — |
| `DrawPath { path_id, ops, paint }` | 遍历 `PathOp` 构建 `ImpellerPath`（可按 `path_id` 缓存）→ `ImpellerDisplayListBuilderDrawPath` | 必须支持 MoveTo/LineTo/QuadTo/CubicTo/Close |
| `DrawImage { image_id, src_rect, dst_rect, opacity }` | 按 `image_id` 缓存 `ImpellerTexture`（RGBA8）→ `ImpellerDisplayListBuilderDrawTextureRect` | `DestroyImage` 或 `Drop` 时必须释放 GPU Texture |
| `DrawGlyphRun { font_face_id, font_size, origin_x, origin_y, glyphs, paint }` | 通过 `TextSubsystem` 光栅化字形上传至字形图集 `ImpellerTexture`（带颜色调制）或 Impeller Typography 绘制 | 必须验证 ASCII + 中文 CJK 正常显示 |

### 窗口上下文与 Resize 规则
- 推荐首版用 `glutin` + `glutin-winit` 在 `winit::window::Window` 上创建 OpenGL ES 3.0 上下文，并传入 `ImpellerContextCreateOpenGLESNew`（proc address 回调走 `gl_display.get_proc_address`）。
- `ImpellerSurface::resize(width, height)` 必须：
  1. 校验 `width > 0 && height > 0`，否则返回 `Err(WpfResult::InvalidArgument)`。
  2. 更新 GL surface 尺寸并重新包装 `ImpellerSurfaceCreateWrappedFBONew(ctx, 0, PixelFormat::RGBA8888, &new_size)`，释放旧 Surface 句柄。
- 每次 `present` 结束后调用 `gl_surface.swap_buffers(&gl_context)`，并释放临时 `ImpellerDisplayList`、`ImpellerPaint` 防止原生内存泄漏。

---

## 5. Task 1.4：Phase 1 验收命令与证据要求

全部执行并将真实输出写入 `docs/TEST_REPORT.md`：
```bash
# 确认 wgpu 彻底清除
grep -rn "wgpu" backend/wpf-impeller-backend/Cargo.toml backend/wpf-impeller-backend/src/ || echo "CLEAN: zero wgpu refs"

# Rust 编译与单元测试
cd backend/wpf-impeller-backend && cargo test && cargo build
cd ../..

# .NET 编译与全量测试
dotnet build Velora.slnx
dotnet test Velora.slnx --no-build --verbosity normal

# Headless 冒烟测试（Software 回退路径）
VELORA_RENDER_BACKEND=software dotnet run --project samples/HelloImpeller/HelloImpeller.csproj --no-build -- --headless-smoke
VELORA_RENDER_BACKEND=software dotnet run --project samples/HelloWpfXplat/HelloWpfXplat.csproj --no-build -- --headless-smoke

# 桌面 GPU 实机验证（需配置 IMPELLER_LIB_DIR）
VELORA_RENDER_BACKEND=impeller dotnet run --project samples/HelloImpeller/HelloImpeller.csproj --no-build
```
