# Velora 渲染外观与性能止血专项计划（Hydrogen 执行规范）

> 本专项计划暂停一切新功能扩张，集中 4 轮彻底解决当前 `main` 分支中 **画面严重失真、锯齿严重、5.5 FPS 卡顿（180ms/帧）、CheckBox/圆角画毁、列表拖不动** 五大核心问题。
> 配套详细技术规格位于 `docs/specs/FIX_ROUND1_*.md` ~ `FIX_ROUND4_*.md`，实测对比结果必须按规范写入 `docs/QUALITY_TEST_REPORT.md`。

## 0. 文档包索引

| 文件 | 聚焦目标 |
| :--- | :--- |
| `QUALITY_FIX_PLAN.md`（本文件） | 红线约束、4 轮执行顺序与总验收门槛 |
| `docs/specs/FIX_ROUND1_COORDS_PATHS_SAFETY.md` | P0：DPI 双重错位、滚轮双重 `*120`、`DrawPath`/`FillRule`/`ClipPath` 接线、`upload_rgba_sync` 内存安全 |
| `docs/specs/FIX_ROUND2_VISUAL_FIDELITY.md` | 外观：Impeller 真线性/径向渐变、4x MSAA、HiDPI 渲染与字体锐度、透明度/圆角钳制/1px 边框对齐 |
| `docs/specs/FIX_ROUND3_PERFORMANCE.md` | 性能：Glyph Atlas 大图集、消灭 `16384×16384` `SaveLayer`、保活 GL 上下文、复用 Paint、视口剔除与帧合并 |
| `docs/specs/FIX_ROUND4_INTERACTION_GATES.md` | 交互与门禁：修复 `ListBox`/`ScrollBar.Thumb` 拖拽，落地像素回读、输入与 `< 16ms` 帧耗时自动化门禁 |
| `docs/QUALITY_TEST_REPORT.md` | 整改前后对比实测报告模板（每轮结束必填） |

---

## 1. 硬性红线（Hard Guardrails）

1. **严禁触碰 `samples/SampleMusic/`**：
   - **禁止**修改 `samples/SampleMusic/` 下的任何文件。
   - **禁止**将 `SampleMusic` 加入 `Velora.slnx`、编译或运行它。
   - 本轮视觉与性能验证统一以 `samples/HelloThemes`、`samples/HelloWpfXplat`、`samples/HelloImpeller` 和 `tests/` 为准。
2. **禁止破坏既有红线**：
   - 17 个核心 WPF 托管程序集必须继续通过 `ZeroWin32AuditTests`（严格 0 Win32 P/Invoke）。
   - 必须保留 `backend/wpf-impeller-backend/src/render/software.rs` 作为无头/CI 回退后端。
   - 禁止恢复 `ReachFramework`、`WindowsFormsIntegration`、`PresentationUI`、`UIAutomationClient*` 或任何原生 C++ 旧层。
   - 禁止跳过、注释或放宽任何失败测试。
3. **禁止“只测不崩溃”的假验收**：
   - 必须包含真实的 **像素回读验证**（验证勾号不是方块、渐变不是纯色）、**HiDPI/滚轮数值断言** 和 **帧耗时前后对比实测数据**，全部原样写入 `docs/QUALITY_TEST_REPORT.md`。
4. **Commit 粒度**：
   - 每完成一个子任务（如 R1.1、R1.2）独立提交 1 个 commit，禁止把多轮改动混成一个 commit。

---

## 2. 四轮收敛路线与退出门槛

| 轮次 | 核心问题解决清单 | 量化退出门槛（Exit Gate） |
| :--- | :--- | :--- |
| **Round 1** | DPI 双重缩放、滚轮 `14400`、`DrawPath` 接通（删假 `DrawRect`）、`FillRule.EvenOdd`、`ClipPath`、`upload_rgba_sync` `on_release` | CheckBox 勾号与非对称圆角 `Border` 走真实 `DrawPath`；1 格滚轮 = `120`；2x DPI 下命中点与绘制点零偏差；无 UAF |
| **Round 2** | `LinearGradientBrush`/`RadialGradientBrush` 真渐变、4x MSAA、HiDPI 物理像素字形光栅化 + 整数对齐 + Gamma 校正、圆角钳制 | `HelloThemes` 7 套主题呈现出真实渐变高光与平滑抗锯齿圆角；像素回读验证渐变色阶与平滑边缘 |
| **Round 3** | 共享 Glyph Atlas、消灭 `16384×16384` `SaveLayer`、GL 上下文保活、复用 `ImpellerPaint`、Visual 树视口剔除、单帧重绘合并 | `HelloThemes` (980×680) 稳态 GPU 渲染耗时从 `180.14ms` 压至 **`< 16ms`**（目标 `< 8ms`）；滚动长列表无明显掉帧 |
| **Round 4** | 修复 `PointUtil.ClientToScreen` 与 `ScrollBar.Thumb` 拖拽；补齐 5 组防回归自动化门禁测试 | `ListBox` 滚轮与 `Thumb` 拖拽单测全绿；全量 `cargo test --workspace` + `dotnet test Velora.slnx` 0 失败；`docs/QUALITY_TEST_REPORT.md` 归档完成 |
