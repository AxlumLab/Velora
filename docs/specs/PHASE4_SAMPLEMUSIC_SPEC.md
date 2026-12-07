# Phase 4 技术规格：`SampleMusic`（ModernWPFUI）靶机全链路打通

## 1. 目标与边界
- 以 `samples/SampleMusic/netmusiconline.csproj`（依赖 `ModernWPF 1.4.6` + `ModernWpfUI 0.9.6`）作为首个真实世界第三方 WPF 应用靶机。
- **核心原则**：尽量不改 `SampleMusic` 业务 XAML，更禁止修改/重新打包 `ModernWpfUI` NuGet 包；用它真实暴露并修复 Velora 在 XAML 解析、资源字典、样式模板、Win32 Shim 和 Impeller 渲染上的缺口。

---

## 2. Task 4.1：工程接入与编译打通
1. 检查 `samples/SampleMusic/netmusiconline.csproj`：
   - 新增 `<ProjectReference Include="..\..\src\Velora.Compat.Win32\Velora.Compat.Win32.csproj" />` 与 `<ProjectReference Include="..\..\src\Themes\PresentationFramework.Aero\PresentationFramework.Aero.csproj" />`（以及 `Aero2`/`Fluent` 视需要）。
   - 若 `Microsoft.AspNetCore.SystemWebAdapters` 等非 UI 遗留包在 Linux `net10.0` 下引起编译冲突，记录确切报错原因后做最小化隔离，并在报告中说明。
   - 在 `App.xaml.cs` 入口确保 `Win32DllImportInterceptor.Install()` 在任何 `ModernWpf` 类型初始化之前运行。
2. 将 `samples/SampleMusic/netmusiconline.csproj` 纳入 `Velora.slnx` 的 `/samples/` 目录。
3. 验证 `dotnet build samples/SampleMusic/netmusiconline.csproj` 零错误通过。

---

## 3. Task 4.2：`ModernWpfUI` 资源加载与 `--headless-smoke` 契约
1. 打通 `App.xaml` 中的 `xmlns:ui="http://schemas.modernwpf.com/2019"`、`ThemeResources`、`XamlControlsResources` 合并加载，确保不抛 `XamlParseException` 或 `IOException`（找不到 `pack://` 资源）。
2. 为 `SampleMusic` 添加 `--headless-smoke` 启动参数（不破坏正常交互启动）：
   - 初始化 `Application` 与 `App.xaml` 资源。
   - 实例化主窗口（`new.xaml`），以 `1280x720` 执行 `Measure` + `Arrange`。
   - 调用 `XplatVisualRenderer.RenderToDisplayList` 完成首帧录制，向 stdout 打印结构化统计：
     ```text
     [SampleMusic][headless-smoke] visual_nodes=<N> dl_commands=<M> draw_rect=<A> draw_glyph_run=<B> draw_image=<C>
     ```
   - 校验 `dl_commands > 0` 后干净退出（exit code `0`）。
3. 收集完整运行日志中 `velora-win32-shim` 输出的所有 `warn` 符号清单：
   - 对造成界面布局错乱、样式丢失或崩溃的关键符号，将其从 Tier 2 提升至 Tier 1 真实实现。
   - 对纯 Windows 装饰性 API，保留在 Tier 2 并记录在报告中。

---

## 4. Task 4.3：Phase 4 验收命令与证据要求

```bash
# 1. 全量编译与回归测试
dotnet build Velora.slnx
dotnet test Velora.slnx --no-build --verbosity normal

# 2. SampleMusic 无头冒烟测试（Software 后端）
VELORA_RENDER_BACKEND=software VELORA_WIN32_SHIM_LOG=warn \
  dotnet run --project samples/SampleMusic/netmusiconline.csproj --no-build -- --headless-smoke

# 3. 本机桌面实机启动验证（Impeller GPU 后端）
VELORA_RENDER_BACKEND=impeller VELORA_WIN32_SHIM_LOG=warn \
  dotnet run --project samples/SampleMusic/netmusiconline.csproj --no-build
```

必须将以上命令的真实输出、首帧 `DisplayList` 统计数字、`velora-win32-shim` 触发的完整符号列表，以及任何剩余视觉/交互缺口完整记录到 `docs/TEST_REPORT.md`。
