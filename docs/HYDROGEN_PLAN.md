# Velora 跨平台开发总控计划（Hydrogen 执行规范）

> 本文档包用于指导本地执行 Agent（Hydrogen）按阶段、零偏移地完成 **Velora**（`.NET 10` + `Rust` + `Impeller` 跨平台 WPF 运行时）的 4 个核心里程碑。
> 配套详细技术规格位于 `docs/specs/`，实测验收报告必须按规范写入 `docs/TEST_REPORT.md`。

## 0. 文档包索引

| 文件 | 用途 | 必读时机 |
| :--- | :--- | :--- |
| `HYDROGEN_PLAN.md`（本文件） | 全局红线、执行协议、Phase Gate 与总进度表 | 启动前必读 |
| `docs/specs/PHASE1_IMPELLER_SPEC.md` | 删 `wgpu`、接入真实 `libimpeller`、15 条 `DisplayListCommand` 映射与上下文生命周期 | 执行 Phase 1 前必读 |
| `docs/specs/PHASE2_WIN32_SHIM_SPEC.md` | `velora-win32-shim` Tier 1/2 完整规格、`Velora.Compat.Win32` 拦截器与 `PEReader` 审计 | 执行 Phase 2 前必读 |
| `docs/specs/PHASE3_THEMES_RIBBON_SPEC.md` | 迁入 `Presentation`、7 套经典主题 XAML 加载与 `Ribbon` 8 处 `DllImport` 替换表 | 执行 Phase 3 前必读 |
| `docs/specs/PHASE4_SAMPLEMUSIC_SPEC.md` | `SampleMusic`（ModernWPFUI）靶机接入、`--headless-smoke` 契约与缺口收敛流程 | 执行 Phase 4 前必读 |
| `docs/TEST_REPORT.md` | 强制测试实测证据归档模板（含 Phase 1–4 占位表格） | 每个 Phase 结束必填 |

---

## 1. 全局红线与工程边界（Hard Guardrails）

违反以下任一条均视为该 Phase **直接验收失败**，必须返工：

1. **永久裁剪红线（严禁恢复）**：
   - 原生层：`WpfGfx`、`DirectWriteForwarder`、`PenImc`、`System.Printing`、`OSVersionHelper`、`redist/*`（含闭源 `PresentationNative`）
   - 托管外围：`ReachFramework`、`WindowsFormsIntegration`、`PresentationUI`、`UIAutomationClient`、`UIAutomationClientSideProviders`
2. **核心托管程序集 0 Win32 P/Invoke 红线**：
   - 以下程序集必须通过 `ZeroWin32AuditTests`（PE Metadata `MethodImport` 表计数严格为 **0**）：
     - 原有 8 个：`Wpf.Platform`、`System.Windows.Primitives`、`System.Xaml`、`UIAutomationTypes`、`UIAutomationProvider`、`WindowsBase`、`PresentationCore`、`PresentationFramework`
     - Phase 3 新增 9 个：`System.Windows.Presentation`、`System.Windows.Controls.Ribbon`、`PresentationFramework.Aero`、`PresentationFramework.Aero2`、`PresentationFramework.Fluent`、`PresentationFramework.AeroLite`、`PresentationFramework.Classic`、`PresentationFramework.Luna`、`PresentationFramework.Royale`
   - 第三方库 Win32 拦截逻辑**严格隔离**在 `src/Velora.Compat.Win32` 与 `backend/velora-win32-shim`，禁止向上述 17 个核心程序集引入任何 Win32 `DllImport`/`LibraryImport`。
3. **禁止造假、禁止静默跳过**：
   - 严禁让 `ImpellerSurface::present()` 返回 `Ok(())` 却不调用真实 Impeller C API 绘制。
   - 严禁删除 `backend/wpf-impeller-backend/src/render/software.rs`（必须作为 headless / CI / 无 GPU 回退后端长期保留）。
   - 严禁通过 `[Fact(Skip = ...)]`、注释断言、删减用例或伪造通过日志来规避失败测试。
4. **测试结果强制落盘红线**：
   - 每个 Phase 结束后，必须把**真实执行命令、退出码、Passed/Failed/Skipped 精确计数、审计表与关键 stdout/stderr 摘录**写入 `docs/TEST_REPORT.md`。
   - 严禁只写“全部通过”“已验证”等主观总结而缺少原始输出。
5. **Git Commit 纪律**：
   - 每个原子 Task（如 Task 1.1、1.2、1.3）完成后独立提交 1 个 commit，格式：`feat(phase1): ...` / `fix(phase2): ...` / `docs(test-report): record Phase X results`。
   - 禁止把整个 Phase 甚至多个 Phase 混成一个 commit。

---

## 2. 执行协议与 Phase Gate（防漂移工作流）

Hydrogen 推进每个 Phase 时必须严格执行以下 5 步循环：

1. **Read Spec**：完整阅读对应 `docs/specs/PHASE{N}_*_SPEC.md`，确认文件清单、类型签名与验收命令。
2. **Audit Before Edit**：修改前先检查相关文件的当前真实状态（避免覆盖已有实现或破坏既有测试）。
3. **Atomic Implementation**：按 Task 编号逐个实现，每完成一个 Task 立刻跑局部构建与单测并提交 commit。
4. **Full Regression Gate**：Phase 最后一个 Task 必须运行**全量回归**（Rust `cargo test` + `.NET` `dotnet build Velora.slnx` + `dotnet test Velora.slnx --no-build` + 对应 `--headless-smoke`）。
5. **Write Test Report**：将步骤 4 的真实原始结果写入 `docs/TEST_REPORT.md` 并 commit，**全部通过后才允许进入下一个 Phase**。

---

## 3. 总里程碑一览表

| Phase | 核心交付物 | 关键退出门槛（Exit Gate） |
| :--- | :--- | :--- |
| **Phase 1** | 移除 `wgpu_backend.rs`；落地真实 `impeller.rs` + `build.rs`；保留 `software.rs` | `wgpu` 彻底清零；`ImpellerSurface` 覆盖全部 15 条 `DisplayListCommand`；`cargo test` + `dotnet test` + `HelloImpeller/HelloWpfXplat --headless-smoke` 全绿并写入报告 |
| **Phase 2** | `backend/velora-win32-shim`（Tier 1 真映射 + Tier 2 warn stub）；`src/Velora.Compat.Win32`；`PEReader` 符号审计 | `SampleMusic` + `ModernWpfUI` 全部 Win32 导入符号 100% 可解析（未覆盖=0）；Linux 下直接调用 Win32 P/Invoke 零崩溃并通过单测 |
| **Phase 3** | 迁入 `System.Windows.Presentation`、7 套主题（含主题 XAML 加载）与 `Ribbon`（替换 8 处 `DllImport`） | 17 个核心程序集全部通过 `ZeroWin32AuditTests`（0 Win32 P/Invoke）；7 套主题与 `Ribbon` 布局渲染单测全绿 |
| **Phase 4** | 接入 `SampleMusic`（ModernWPFUI）并实现 `--headless-smoke` 与 Impeller 首帧跑通 | `SampleMusic` 零报错编译；`--headless-smoke` exit 0 并产出首帧 DisplayList 统计与 `velora-win32-shim` 触发清单；报告归档完毕 |
