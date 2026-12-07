# Velora 测试实测验收报告（`docs/TEST_REPORT.md`）

> **强制规则**：Hydrogen 每完成一个 Phase，必须将真实执行的命令、退出码、原始摘要输出与审计数据填入对应章节。严禁省略原始输出或填写未经实测的“通过”结论。

---

## Phase 1：Impeller GPU 后端替换 `wgpu`

- **完成时间**：`2026-12-07 11:38`
- **Git Commit SHA**：`700ff2f`
- **环境信息**：OS `Linux cube-pc 7.3.8-1-cachyos #1 SMP PREEMPT_DYNAMIC Sun, 06 Dec 2026 16:10:49 +0000 x86_64 GNU/Linux` | Desktop `Wayland (WAYLAND_DISPLAY=wayland-1, DISPLAY=:0)` | `.NET` `10.0.114` | `rustc` `1.100.0 (0ef1bc386 2026-11-09)`

### 1.1 `wgpu` 清理验证
- 命令：`grep -rn "wgpu" backend/wpf-impeller-backend/Cargo.toml backend/wpf-impeller-backend/src/ || echo "CLEAN: zero wgpu refs"`
- 退出码：`0`
- 原始输出：
```text
CLEAN: zero wgpu refs
```

### 1.2 构建与自动化测试
- Rust (`cd backend/wpf-impeller-backend && IMPELLER_LIB_DIR=<...>/impeller_sdk/lib cargo test && cargo build` 及无 `IMPELLER_LIB_DIR` `cargo test`)：exit `0` | `passed: 31, failed: 0, ignored: 0`
- .NET (`dotnet build Velora.slnx`)：exit `0` | `254 Warning(s), 0 Error(s)`
- .NET (`dotnet test Velora.slnx --no-build --verbosity normal`)：exit `0` | `Total: 50, Passed: 50, Failed: 0, Skipped: 0`（`Wpf.Backend.Tests`: `11/11`，`Wpf.Managed.Tests`: `39/39`）

```text
running 31 tests
...
test render::impeller_ffi::tests::loads_real_libimpeller_when_present_in_env ... ok
test render::impeller::tests::encodes_all_15_display_list_commands_with_real_libimpeller_when_available ... ok
...
test result: ok. 31 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.48s

测试运行成功。
测试总数: 11 (Wpf.Backend.Tests)
     通过数: 11
总时间: 0.6649 秒

测试运行成功。
测试总数: 39 (Wpf.Managed.Tests)
     通过数: 39
总时间: 1.6021 秒
```

### 1.3 冒烟与实机渲染证据
- `HelloImpeller --headless-smoke` (`VELORA_RENDER_BACKEND=software`)：exit `0`
- `HelloWpfXplat --headless-smoke` (`VELORA_RENDER_BACKEND=software`)：exit `0`
- `HelloImpeller` (Impeller GPU，GLES via `glutin` + `IMPELLER_LIB_DIR=<...>/impeller_sdk/lib`，`timeout -k 1s 2s`)：exit `124`（窗口稳定运行至超时）
```text
=== SMOKE 1 ===
exit_smoke1=0
=== SMOKE 2 ===
HelloWpfXplat headless-smoke OK (lines=6, text="Velora!")
exit_smoke2=0
=== GPU DESKTOP ===
[velora:perf] render backend: Impeller (GLES)
exit_gpu=124

# 额外验证 HelloWpfXplat (Impeller GPU, timeout -k 1s 2s):
[velora:perf] render backend: Impeller (GLES)
[velora:perf] frame layout=0.19ms render=73.36ms size=640x400
HelloWpfXplat_exit=124
```

### 1.4 已知缺口
- 当前 GPU Surface 走 OpenGL ES 3.0（`Impeller (GLES)` + `glutin`）；`ImpellerContextCreateVulkanNew` 仅在 FFI 层预留绑定，尚未实现 Vulkan WSI swapchain Surface。
- 仓库未内置 `libimpeller.so` 二进制，运行时需设置 `IMPELLER_LIB_DIR`、放入 `backend/wpf-impeller-backend/third_party/impeller/<os>-<arch>/` 或系统路径（缺省时自动回退 `SoftwareSurface`）。
- GPU 实机渲染通过真机 Wayland/EGL 窗口帧绘制与无头 `ImpellerDisplayList` 15 指令真实编码单测验证，尚未做 GPU FBO 0 回读像素逐像素对比。

---

## Phase 2：`Velora.Compat.Win32` + `velora-win32-shim`

- **完成时间**：`2026-12-07 12:04`
- **Git Commit SHA**：`746a6b5`

### 2.1 构建与测试
- `backend/velora-win32-shim` (`cargo test && cargo build`)：exit `0` | `passed: 2, failed: 0, ignored: 0`
- `backend/wpf-impeller-backend` (`cargo test && cargo build`)：exit `0` | `passed: 31, failed: 0, ignored: 0`
- `dotnet build Velora.slnx`：exit `0` | `254 Warning(s), 0 Error(s)`
- `dotnet test Velora.slnx --no-build --filter "ZeroWin32AuditTests|Win32Shim" --verbosity normal`：exit `0` | `Total: 11, Passed: 11, Failed: 0, Skipped: 0`
- `dotnet test Velora.slnx --no-build`：exit `0` | `Total: 52, Passed: 52, Failed: 0, Skipped: 0`（`Wpf.Backend.Tests`: `11/11`，`Wpf.Managed.Tests`: `41/41`）

### 2.2 `PEReader` 第三方库符号覆盖统计
- `velora-win32-shim` Tier 1（真实语义映射）导出符号数：`39`（其中命中 `SampleMusic`/`ModernWpf` 审计：`6`）
- `velora-win32-shim` Tier 2（`auto_stubs.rs` 告警兜底）导出符号数：`15`（其中命中 `SampleMusic`/`ModernWpf` 审计：`11`）
- 未覆盖符号数：**`0`**

```text
[velora-win32-shim] stub called: user32!GetActiveWindow (returning 0)
[velora-win32-shim] stub called: kernel32!GetCurrentPackageFullName (returning 15700)
  已通过 Wpf.Managed.Tests.Win32ShimBehaviorTests.Win32PInvokes_ResolveThroughShimOnNonWindows_AndReturnExpectedValues [17 ms]
  已通过 Wpf.Managed.Tests.Win32ShimAuditTests.SampleMusic_And_ModernWpf_Win32Imports_MustAllResolveInShim [17 ms]
  标准输出消息:
 Scanned assemblies (3): ModernWPF.dll, ModernWpf.dll, ModernWpf.Controls.dll
 Total distinct Win32 imports: 17
 Tier 1 covered: 6 (ntdll!RtlGetVersion, user32!GetMonitorInfo, user32!GetSystemMetrics, user32!GetWindowRect, user32!MonitorFromRect, user32!SetWindowPos)
 Tier 2 covered: 11 (kernel32!GetCurrentPackageFullName, kernel32!GetModuleFileName, kernel32!SetProcessWorkingSetSize, shell32!ExtractIconEx, shell32!SHAppBarMessage, user32!ClientToScreen, user32!DestroyIcon, user32!FindWindow, user32!GetActiveWindow, user32!GetWindowPlacement, user32!ScreenToClient)
 Missing symbols: 0
```

---

## Phase 3：`System.Windows.Presentation`、7 套主题与 `Ribbon`

- **完成时间**：`2026-12-07 12:24`
- **Git Commit SHA**：`b4dec09`（前置提交：`828cbb5`, `0c38b37`）

### 3.1 构建与全量测试
- `dotnet build Velora.slnx -nologo`：exit `0` | `254 Warning(s), 0 Error(s)`
- `dotnet test Velora.slnx --no-build --verbosity normal`：exit `0` | `Total: 72, Passed: 72, Failed: 0, Skipped: 0`（`Wpf.Backend.Tests`: `11/11`，`Wpf.Managed.Tests`: `61/61`）

### 3.2 `ZeroWin32AuditTests` 17 程序集审计表

| 程序集 | P/Invoke 导入数 | 结论 |
| :--- | :---: | :---: |
| `Wpf.Platform.dll` | 0 | PASS |
| `System.Windows.Primitives.dll` | 0 | PASS |
| `System.Xaml.dll` | 0 | PASS |
| `UIAutomationTypes.dll` | 0 | PASS |
| `UIAutomationProvider.dll` | 0 | PASS |
| `WindowsBase.dll` | 0 | PASS |
| `PresentationCore.dll` | 0 | PASS |
| `PresentationFramework.dll` | 0 | PASS |
| `System.Windows.Presentation.dll` | 0 | PASS |
| `System.Windows.Controls.Ribbon.dll` | 0 | PASS |
| `PresentationFramework.Aero.dll` | 0 | PASS |
| `PresentationFramework.Aero2.dll` | 0 | PASS |
| `PresentationFramework.Fluent.dll` | 0 | PASS |
| `PresentationFramework.AeroLite.dll` | 0 | PASS |
| `PresentationFramework.Classic.dll` | 0 | PASS |
| `PresentationFramework.Luna.dll` | 0 | PASS |
| `PresentationFramework.Royale.dll` | 0 | PASS |

### 3.3 主题与 `Ribbon` 关键测试日志摘录

```text
  已通过 Wpf.Managed.Tests.ZeroWin32AuditTests.ManagedWpfAssemblies_MustContainZeroNativeImports(assemblyFileName: "System.Windows.Presentation.dll") [< 1 ms]
  已通过 Wpf.Managed.Tests.ZeroWin32AuditTests.ManagedWpfAssemblies_MustContainZeroNativeImports(assemblyFileName: "System.Windows.Controls.Ribbon.dll") [1 ms]
  已通过 Wpf.Managed.Tests.ZeroWin32AuditTests.WpfBackendImpeller_MustOnlyImportWpfImpellerBackend [1 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "Luna", packUri: "pack://application:,,,/PresentationFramework.Luna;"···) [222 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "Royale", packUri: "pack://application:,,,/PresentationFramework.Royal"···) [172 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "Aero2", packUri: "pack://application:,,,/PresentationFramework.Aero2"···) [175 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "AeroLite", packUri: "pack://application:,,,/PresentationFramework.AeroL"···) [168 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "Fluent", packUri: "pack://application:,,,/PresentationFramework.Fluen"···) [205 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "Classic", packUri: "pack://application:,,,/PresentationFramework.Class"···) [169 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AllSevenThemes_LoadFromPackUri_AndContainButtonStyle(themeName: "Aero", packUri: "pack://application:,,,/PresentationFramework.Aero;"···) [163 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.DefaultTheme_Aero2_ResolvesFromSystemResources_WithFallbackIntact [165 ms]
  已通过 Wpf.Managed.Tests.ThemeLoadingTests.AeroChromeControls_LayoutAndRenderToDisplayList [182 ms]
  已通过 Wpf.Managed.Tests.RibbonTests.Ribbon_Tab_Group_Button_LayoutAndRenderToDisplayList [465 ms]
```

---

## 补充实测：Impeller Vulkan WSI、GPU 像素回读与 NativeAOT / 全示例验证

- **完成时间**：`2026-12-07 12:50`
- **关联 Commit SHA**：`b0cece6`（Vulkan WSI 与 GPU FBO 回读）、`d65320a`（Release 编译修复与媒体 Field 清理）、`0ad3728`（通用跨平台 `RtlGetVersion`/`MediaPlayerState`/`XamlReader` 修复）

### 1. Rust 原生后端（含 Impeller Vulkan WSI + 离屏 EGL/GLES 像素回读）
- `backend/velora-win32-shim` (`cargo test`)：exit `0` | `2 passed; 0 failed; 0 ignored`
- `backend/wpf-impeller-backend`（无 `IMPELLER_LIB_DIR` `cargo test`）：exit `0` | `34 passed; 0 failed; 0 ignored`
- `backend/wpf-impeller-backend`（真机 `IMPELLER_LIB_DIR=<...>/impeller_sdk/lib cargo test`）：exit `0` | `34 passed; 0 failed; 0 ignored`
```text
test render::impeller::tests::gpu_gles_offscreen_fbo_renders_and_reads_back_expected_pixels ... ok
test render::vulkan_wsi::tests::vulkan_context_creates_and_reports_info_when_loader_and_impeller_exist ... ok
test result: ok. 34 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out; finished in 0.49s
```

### 2. 全量构建、单测与全部 `Hello*` 无头冒烟测试
- `dotnet build Velora.slnx -c Release --no-restore -nologo`：exit `0` | `330 Warning(s), 0 Error(s)`
- `dotnet test Velora.slnx --no-build`（Debug）：exit `0` | `Wpf.Backend.Tests: 11/11` + `Wpf.Managed.Tests: 61/61`（总计 `72 passed; 0 failed; 0 skipped`）
- 5 个 `Hello*` 示例 `--headless-smoke`：
```text
=== HELLO SMOKE ===
--- HelloImpeller ---
--- HelloWpfXplat ---
HelloWpfXplat headless-smoke OK (lines=6, text="Velora!")
--- HelloMvvmXaml ---
HelloMvvmXaml headless-smoke OK (title="Welcome, Bob!", status="Submitted #1 for Bob", items=3)
--- HelloVeloraXaml ---
HelloVeloraXaml headless-smoke OK (title="Velora 编译期 XAML + 零反射绑定：Alice", status="已提交 #1: Alice")
--- HelloVeloraAot ---
HelloVeloraAot headless-smoke OK (title="Velora NativeAOT 独立原生应用：Bob", status="AOT 已提交 #1: Bob")
```

### 3. `Impeller (Vulkan)` Wayland 实机桌面渲染
```text
=== Vulkan HelloImpeller ===
[velora:perf] render backend: Impeller (Vulkan)
HelloImpeller_vk_exit=124
=== Vulkan HelloWpfXplat ===
[velora:perf] render backend: Impeller (Vulkan)
[velora:perf] frame layout=0.20ms render=160.47ms size=640x400
HelloWpfXplat_vk_exit=124
=== HelloMvvmXaml Vulkan ===
[velora:perf] render backend: Impeller (Vulkan)
[velora:perf] frame layout=0.19ms render=135.94ms size=800x560
mvvm_vk_exit=137
=== HelloVeloraXaml Vulkan ===
[velora:perf] render backend: Impeller (Vulkan)
[velora:perf] frame layout=0.19ms render=125.96ms size=520x320
veloraxaml_vk_exit=124
```

### 4. `HelloVeloraAot` NativeAOT 单文件原生发布与冷启动实测
- 发布命令：`dotnet publish samples/HelloVeloraAot/HelloVeloraAot.csproj -c Release -r linux-x64 -o <...>/aot_publish` -> exit `0`
- 产物体积：`HelloVeloraAot` **`28M`** + `libwpf_impeller_backend.so` **`8.9M`**（含调试符号 `HelloVeloraAot.dbg` `54M`）
- 无头冷启动耗时：
```text
HelloVeloraAot headless-smoke OK (title="Velora NativeAOT 独立原生应用：Bob", status="AOT 已提交 #1: Bob")

real	0m0.009s
user	0m0.003s
sys	0m0.006s
```
- NativeAOT 原生可执行文件实机 GPU 渲染：
```text
=== NativeAOT + Impeller (GLES) ===
[velora:perf] render backend: Impeller (GLES)
[velora:perf] frame layout=0.01ms render=66.86ms size=520x320
aot_gles_exit=124
=== NativeAOT + Impeller (Vulkan) ===
[velora:perf] render backend: Impeller (Vulkan)
[velora:perf] frame layout=0.00ms render=134.62ms size=520x320
aot_vulkan_exit=124
```

---

## Phase 4：`SampleMusic`（ModernWPFUI）靶机验证（已从 `Velora.slnx` 移出暂缓）

- **状态**：Task 4.1 曾合入 `fbd1940`；后按用户指示从 `Velora.slnx` 移除 `SampleMusic` 接入（前置通用修复 `0ad3728` 保留在仓库中）。

---

## 架构整合与内置主题示例验证：`libvelora` 双 Crate 合并 + `HelloThemes`

- **完成时间**：`2026-12-07 12:59`
- **Rust Workspace（`cd backend && cargo test --workspace` 与带 `IMPELLER_LIB_DIR`）**：exit `0`
  - `velora`（统一产物 `libvelora.so`）：`1 passed; 0 failed`（`unified_velora_exports_renderer_and_win32_shim`，且 `nm -D target/debug/libvelora.so` 导出 60 个 `wpf_*` 符号及全部 Win32 Shim 符号）
  - `velora_win32_shim`：`2 passed; 0 failed`
  - `wpf_impeller_backend`：`34 passed; 0 failed`
- **`.NET` 整库构建与全量回归测试**：
  - `dotnet build Velora.slnx -c Release --no-restore -nologo`：exit `0` | `0 Error(s)`
  - `dotnet build Velora.slnx --no-restore -nologo`：exit `0` | `0 Warning(s), 0 Error(s)`
  - `dotnet test Velora.slnx --no-build`：exit `0` | `Wpf.Backend.Tests: 11/11` + `Wpf.Managed.Tests: 61/61`（总计 `72 passed; 0 failed; 0 skipped`，含 `ZeroWin32AuditTests` 校验 `Wpf.Backend.Impeller` 仅导入 `velora!` 以及 `Win32ShimAuditTests` 加载 `libvelora.so`）
- **`HelloThemes` 全 7 套主题（11 个变体）无头切换渲染验证**（exit `0`）：
```text
[HelloThemes] theme=Aero2 dict_count=376 dl_commands=102
[HelloThemes] theme=Aero dict_count=293 dl_commands=127
[HelloThemes] theme=AeroLite dict_count=287 dl_commands=102
[HelloThemes] theme=Classic dict_count=204 dl_commands=151
[HelloThemes] theme=Luna dict_count=283 dl_commands=104
[HelloThemes] theme=Luna.Homestead dict_count=285 dl_commands=103
[HelloThemes] theme=Luna.Metallic dict_count=283 dl_commands=103
[HelloThemes] theme=Royale dict_count=274 dl_commands=104
[HelloThemes] theme=Fluent dict_count=1027 dl_commands=98
[HelloThemes] theme=Fluent.Dark dict_count=1027 dl_commands=98
[HelloThemes] theme=Fluent.HC dict_count=1027 dl_commands=105
[HelloThemes][headless-smoke] OK themes=11/11 total_dl_commands=1197
```
- **Wayland 桌面 `Impeller (Vulkan)` 实机启动（`HelloThemes.dll`）**：
```text
[velora:perf] render backend: Impeller (Vulkan)
[velora:perf] frame layout=0.25ms render=180.14ms size=980x680
themes_dll_exit=124
```
