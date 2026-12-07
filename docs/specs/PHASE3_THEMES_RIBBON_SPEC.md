# Phase 3 技术规格：迁入 `Presentation`、全套 7 主题与 `Ribbon`

## 1. 迁入模块清单与基线数据

以下模块全部位于本机 `reference/`（或已有 `src/Themes/`）中，经源码体检确认可行：

| 模块 | 源路径 | 目标路径 | 源码规模 | 原生 `DllImport` |
| :--- | :--- | :--- | :--- | :---: |
| `System.Windows.Presentation` | `reference/System.Windows.Presentation` | `src/System.Windows.Presentation` | 4 `.cs` | 0 |
| `PresentationFramework.Aero` | `reference/Themes/PresentationFramework.Aero` | `src/Themes/PresentationFramework.Aero` | 8 `.cs`, 1 `.xaml` | 0 |
| `PresentationFramework.AeroLite` | `reference/Themes/PresentationFramework.AeroLite` | `src/Themes/PresentationFramework.AeroLite` | 4 `.cs`, 1 `.xaml` | 0 |
| `PresentationFramework.Classic` | `reference/Themes/PresentationFramework.Classic` | `src/Themes/PresentationFramework.Classic` | 3 `.cs`, 1 `.xaml` | 0 |
| `PresentationFramework.Luna` | `reference/Themes/PresentationFramework.Luna` | `src/Themes/PresentationFramework.Luna` | 5 `.cs`, 3 `.xaml` | 0 |
| `PresentationFramework.Royale` | `reference/Themes/PresentationFramework.Royale` | `src/Themes/PresentationFramework.Royale` | 5 `.cs`, 1 `.xaml` | 0 |
| `PresentationFramework.Aero2` | 已在 `src/Themes/PresentationFramework.Aero2` | 接入 `Velora.slnx` | 已有 | 0 |
| `PresentationFramework.Fluent` | 已在 `src/Themes/PresentationFramework.Fluent` | 接入 `Velora.slnx` | 已有 | 0 |
| `System.Windows.Controls.Ribbon` | `reference/System.Windows.Controls.Ribbon` | `src/System.Windows.Controls.Ribbon` | 132 `.cs`, 39 `.xaml` | **8** |

---

## 2. Task 3.1：迁入 `System.Windows.Presentation`
1. 复制目录至 `src/System.Windows.Presentation`，加入 `Velora.slnx` 的 `/src/` 文件夹。
2. 清理 `.csproj` 中的微软内部 Arcade 属性，改为继承根目录 `Directory.Build.props`（`net10.0`、`WPF_XPLAT=true`），引用 `WindowsBase.csproj`。
3. 将 `System.Windows.Presentation.dll` 加入 `ZeroWin32AuditTests.AuditedManagedAssemblies`。
4. 在 `tests/Wpf.Managed.Tests/` 新增单测验证 `DispatcherExtensions.Invoke` / `BeginInvoke`。

---

## 3. Task 3.2：迁入全部 7 套主题并打通 Theme XAML 资源加载

### 工程接入要求
1. 将 `Aero`、`AeroLite`、`Classic`、`Luna`、`Royale` 迁至 `src/Themes/`，与 `Aero2`、`Fluent` 一起加入 `Velora.slnx` 的 `/src/Themes/` 目录。
2. 清理 7 个主题 `.csproj`，引用 `WindowsBase`、`PresentationCore`、`PresentationFramework`、`System.Xaml`，确保 `.xaml` 主题资源正确作为嵌入式资源打包进对应主题 DLL。
3. 将全部 7 个主题 DLL 加入 `ZeroWin32AuditTests.AuditedManagedAssemblies`（必须全部 0 P/Invoke）。

### 主题加载管道要求（替代 `DefaultStyles.cs` 硬编码）
1. 在 `PresentationFramework` 的 `SystemResources` / 主题解析路径中，支持在 `WPF_XPLAT` 下加载嵌入式主题 XAML（`pack://application:,,,/PresentationFramework.<ThemeName>;component/themes/<ThemeName>.NormalColor.xaml` 或 `generic.xaml`）。
2. 支持通过环境变量 `VELORA_DEFAULT_THEME=Aero2|Fluent|Aero|Classic|Luna|Royale|AeroLite` 切换默认系统主题（默认 `Aero2`）。
3. **回退边界**：`PresentationFramework/Xplat/DefaultStyles.cs` **仅**在真实主题字典未提供对应 `TargetType` 样式或加载失败时作为兜底，严禁覆盖已加载成功的真实主题样式。
4. 新增单元测试 `ThemeLoadingTests.cs`：
   - 验证全部 7 个主题程序集均可加载且无异常。
   - 验证 `PresentationFramework.Aero` 中的 `ButtonChrome`、`ListBoxChrome`、`ScrollChrome`、`DataGridHeaderBorder` 均可实例化并完成 `Measure`/`Arrange`/`XplatVisualRenderer.RenderToDisplayList`。

---

## 4. Task 3.3：迁入 `System.Windows.Controls.Ribbon` 并清零 8 处 `DllImport`

已审计确认：`System.Windows.Controls.Ribbon` 的全部 **8 处 `DllImport`** 均集中在单一文件 `Microsoft/Windows/Controls/Ribbon/NativeMethods.cs`（第 317–365 行）。必须在 `#if WPF_XPLAT` 下逐一替换为纯托管/PAL 实现：

| 原函数（`NativeMethods.cs`） | 原 DLL | `#if WPF_XPLAT` 替换规格 |
| :--- | :--- | :--- |
| `MonitorFromRect(ref RECT, int)` | `user32.dll` | 返回固定非零伪句柄 `new IntPtr(1)` |
| `GetMonitorInfo(HandleRef, MONITORINFOEX)` | `user32.dll` | 从 `WpfPlatform` 主窗口指标或默认 `1920x1080` 填充 `rcMonitor`/`rcWork`，返回 `true` |
| `GetDoubleClickTime()` | `user32.dll` | 返回标准默认值 `500`（毫秒） |
| `MessageBeep(int)` | `user32.dll` | No-op，返回 `1` |
| `GetCapture()` | `user32.dll` | 若 `Mouse.Captured != null` 返回非零伪句柄，否则返回 `IntPtr.Zero` |
| `GetDeviceCaps(HandleRef, int)` | `gdi32.dll` | `LOGPIXELSX(88)` / `LOGPIXELSY(90)` 返回 `96`（或当前窗口 DPI），其余返回 `0` |
| `GetDC(HandleRef)` | `user32.dll` | 返回固定非零伪句柄 `new IntPtr(1)` |
| `ReleaseDC(HandleRef, HandleRef)` | `user32.dll` | No-op，返回 `1` |

### 验收要求
1. 将 `System.Windows.Controls.Ribbon.dll` 加入 `ZeroWin32AuditTests.AuditedManagedAssemblies`，审计结果必须为 **0 P/Invoke**。
2. 新增单元测试 `RibbonTests.cs`：构造 `Ribbon` -> `RibbonTab` -> `RibbonGroup` -> `RibbonButton`，验证 `Measure`/`Arrange` 与 `RenderToDisplayList` 成功且产出非空绘制指令。

---

## 5. Task 3.4：Phase 3 验收命令与证据要求

```bash
dotnet build Velora.slnx
dotnet test Velora.slnx --no-build --verbosity normal
```
在 `docs/TEST_REPORT.md` 中完整列出全部 **17 个被审计核心程序集** 的 `ZeroWin32AuditTests` 表格（全部 0 P/Invoke）及主题/Ribbon 新增测试结果。
