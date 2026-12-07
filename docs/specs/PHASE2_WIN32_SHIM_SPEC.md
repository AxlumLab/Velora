# Phase 2 技术规格：`Velora.Compat.Win32` + `velora-win32-shim` 拦截兜底层

## 1. 设计原理与架构边界

当原版 WPF 第三方 NuGet 库（如 `ModernWpf`、`ModernWpfUI`、`HandyControl`、`MahApps`）在 Linux/macOS 上执行 `[DllImport("user32.dll")]` 等 Win32 调用时，CoreCLR 会按以下链路解析：
1. 找不到 `user32.dll` → 触发 `AssemblyLoadContext.Default.ResolvingUnmanagedDll(Assembly, string unmanagedDllName)`。
2. `Velora.Compat.Win32` 拦截命中白名单的 Win32 DLL 名，返回 `libvelora_win32_shim.so`（或 `.dylib`）句柄。
3. CoreCLR 在该句柄上执行 `dlsym(handle, "<EntryPoint>")`：
   - **Tier 1（高频核心 API）**：命中真实跨平台语义实现。
   - **Tier 2（未实现 API）**：命中 `auto_stubs.rs` 导出的兜底符号，打印去重 `tracing::warn!` 并返回安全默认值，**彻底消灭 `DllNotFoundException` 与 `EntryPointNotFoundException`**。

> 红线提醒：此机制**严禁**用于替代 17 个核心 WPF 托管程序集的跨平台重构；核心程序集依然由 `ZeroWin32AuditTests` 强制保持 0 Win32 P/Invoke。

---

## 2. Task 2.1：Rust 垫片库 `backend/velora-win32-shim` 详细规格

### 目录结构
```
backend/velora-win32-shim/
├── Cargo.toml           # crate-type = ["cdylib", "rlib"], deps: tracing, once_cell(or std::sync::OnceLock)
└── src/
    ├── lib.rs           # 日志初始化、去重 warn 宏、模块导出
    ├── types.rs         # #[repr(C)] Win32 结构体（RECT, POINT, MARGINS, OSVERSIONINFOW, MONITORINFO 等）
    ├── ntdll.rs
    ├── dwmapi.rs
    ├── uxtheme.rs
    ├── user32.rs
    ├── shcore.rs
    ├── gdi32.rs
    ├── kernel32.rs
    └── auto_stubs.rs    # Tier 2 自动生成兜底符号表
```

### 必备 `#[repr(C)]` 结构体（`src/types.rs`）
- `RECT { left: i32, top: i32, right: i32, bottom: i32 }`
- `POINT { x: i32, y: i32 }`
- `MARGINS { cx_left_width: i32, cx_right_width: i32, cy_top_height: i32, cy_bottom_height: i32 }`
- `OSVERSIONINFOW { dw_os_version_info_size: u32, dw_major_version: u32, dw_minor_version: u32, dw_build_number: u32, dw_platform_id: u32, sz_csd_version: [u16; 128] }`
- `MONITORINFO { cb_size: u32, rc_monitor: RECT, rc_work: RECT, dw_flags: u32 }`

### Tier 1 必须导出的精确函数清单与行为

| 所属 DLL | 导出符号（`#[unsafe(no_mangle)] pub extern "C"`） | 行为规格 |
| :--- | :--- | :--- |
| `ntdll` | `RtlGetVersion(info: *mut OSVERSIONINFOW) -> i32` | 写入 `major=10, minor=0, build=22621, platform_id=2`，返回 `0`（`STATUS_SUCCESS`） |
| `dwmapi` | `DwmIsCompositionEnabled(enabled: *mut i32) -> i32` | 写入 `*enabled = 1`，返回 `0`（`S_OK`） |
| `dwmapi` | `DwmSetWindowAttribute(hwnd: usize, attr: u32, pv: *const u8, cb: u32) -> i32` | `debug` 日志记录 `attr`（如 `DWMWA_USE_IMMERSIVE_DARK_MODE=20`、`DWMWA_WINDOW_CORNER_PREFERENCE=33`），返回 `0`（`S_OK`） |
| `dwmapi` | `DwmExtendFrameIntoClientArea(hwnd: usize, margins: *const MARGINS) -> i32` | `debug` 日志记录 margins，返回 `0`（`S_OK`） |
| `dwmapi` | `DwmGetWindowAttribute(hwnd: usize, attr: u32, pv: *mut u8, cb: u32) -> i32` | 安全清零缓冲区并返回 `0` |
| `uxtheme` | `ShouldAppsUseDarkMode() -> u8`、`AllowDarkModeForWindow(usize, u8) -> u8`、`SetWindowTheme(usize, *const u16, *const u16) -> i32`、`RefreshImmersiveColorPolicyState()` | 返回安全值（如 `0` / `S_OK`）+ `debug` 日志 |
| `shcore` | `GetDpiForMonitor(hmon: usize, dpi_type: u32, dpi_x: *mut u32, dpi_y: *mut u32) -> i32` | 写入 `dpi_x = 96, dpi_y = 96`，返回 `0`（`S_OK`） |
| `user32` | `GetDpiForWindow(hwnd: usize) -> u32` | 返回 `96`（或后续同步真实窗口 DPI） |
| `user32` | `GetSystemMetrics(index: i32) -> i32`、`GetSystemMetricsForDpi(index: i32, dpi: u32) -> i32` | 映射常用项：`SM_CXSCREEN(0)=1920`, `SM_CYSCREEN(1)=1080`, `SM_CXVSCROLL(2)=16`, `SM_CYHSCROLL(3)=16`, `SM_CYCAPTION(4)=32`, `SM_CXFRAME(32)=4`, `SM_CYFRAME(33)=4`, `SM_CXFULLSCREEN(16)=1920`, `SM_CYFULLSCREEN(17)=1040`, 其余返回 `0` + `debug` 日志 |
| `user32` | `GetWindowLongW`、`SetWindowLongW`、`GetWindowLongPtrW`、`SetWindowLongPtrW` | 用 `Mutex<HashMap<(usize, i32), isize>>` 真实持久化窗口样式，返回旧值 |
| `user32` | `MonitorFromWindow(hwnd: usize, flags: u32) -> usize`、`MonitorFromRect(*const RECT, u32) -> usize` | 返回固定非零伪句柄 `0x1001` |
| `user32` | `GetMonitorInfoW(hmon: usize, info: *mut MONITORINFO) -> i32` | 填充 `rc_monitor = (0,0,1920,1080)`, `rc_work = (0,0,1920,1040)`, `dw_flags = 1`，返回 `1` |
| `user32` | `SystemParametersInfoW`、`SetWindowPos`、`SendMessageW`、`PostMessageW`、`RegisterWindowMessageW`、`GetCursorPos`、`GetForegroundWindow`、`IsWindow`、`GetClientRect`、`GetWindowRect` | 返回合理默认值（`GetClientRect`/`GetWindowRect` 填充 `0,0,1280,720`，`IsWindow` 对非零返回 `1`） |
| `gdi32` | `GetDeviceCaps(hdc: usize, index: i32) -> i32`、`DeleteObject(usize) -> i32`、`CreateRectRgn(i32,i32,i32,i32) -> usize` | `LOGPIXELSX(88)=96`, `LOGPIXELSY(90)=96`, `BITSPIXEL(12)=32` |
| `kernel32` | `GetCurrentThreadId() -> u32`、`GetModuleHandleW(*const u16) -> usize`、`GetProcAddress(usize, *const i8) -> usize`、`AllocConsole() -> i32`、`FreeConsole() -> i32` | `GetModuleHandleW` 对已知 Win32 DLL 返回伪句柄 `0x2000`；`GetProcAddress` 查自身已导出符号表，查不到返回 `0`（NULL）让调用方安全降级 |

### 去重告警日志规范
- 环境变量 `VELORA_WIN32_SHIM_LOG`：`warn`（默认）、`debug`（含 Tier 1 调用追踪）、`off`（静音）。
- 维护全局 `Mutex<HashSet<&'static str>>`，每个 Tier 2 Stub 符号在首次被调用时打印 `tracing::warn!("[velora-win32-shim] stub called: {}!{} (returning {})", dll, sym, default_val)`，避免动画循环中每帧刷屏；并在 `debug` 模式下打印每次调用。

---

## 3. Task 2.2：托管拦截程序集 `src/Velora.Compat.Win32`

### 文件范围
- 新增：`src/Velora.Compat.Win32/Velora.Compat.Win32.csproj`
- 新增：`src/Velora.Compat.Win32/Win32DllImportInterceptor.cs`
- 修改：`Velora.slnx`（加入 `src/Velora.Compat.Win32`）
- 修改：`Directory.Build.targets`（自动复制 `libvelora_win32_shim.so`/`.dylib` 到输出目录）

### 实现细节
1. `[ModuleInitializer] internal static void AutoInstall() => Install();`
2. `public static void Install()` 使用 `Interlocked.CompareExchange` 保证幂等，仅在 `!OperatingSystem.IsWindows()` 时向 `AssemblyLoadContext.Default.ResolvingUnmanagedDll` 注册回调。
3. 规范化传入的 `libraryName`（取文件名、转小写、去掉 `.dll` 后缀），命中白名单集合：
   `user32`, `dwmapi`, `uxtheme`, `gdi32`, `kernel32`, `ntdll`, `shcore`, `shell32`, `ole32`, `advapi32`, `imm32`, `comctl32`, `winmm`, `propsys`, `version`, `oleaut32`
   时，调用 `NativeLibrary.TryLoad("velora_win32_shim", typeof(Win32DllImportInterceptor).Assembly, null, out var handle)` 返回句柄。

---

## 4. Task 2.3：`PEReader` 符号审计与 Tier 2 自动补全

### 实现要求
1. 新增测试/审计类 `tests/Wpf.Managed.Tests/Win32ShimAuditTests.cs`：
   - 扫描 `samples/SampleMusic` 输出目录（或 NuGet 缓存中的 `ModernWpf.dll`、`ModernWpf.Controls.dll` 及 `SampleMusic` 自身）的全部 `MethodImport`。
   - 列出所有 `dll!symbol` 对，逐个调用 `NativeLibrary.TryGetExport(shimHandle, symbol, out _)` 校验是否存在。
   - 若有任何缺失符号，测试直接 **FAIL** 并打印完整的缺失符号清单（含可直接复制进 `auto_stubs.rs` 的 Rust 宏行 `win32_stub!(dll, symbol, 0);`）。
2. 将所有 `ModernWpf` / `ModernWpfUI` / `SampleMusic` 所需但不在 Tier 1 列表中的符号补进 `backend/velora-win32-shim/src/auto_stubs.rs`，直至 **缺失符号数 = 0**。
3. 编写行为单测 `Win32ShimBehaviorTests`：在非 Windows 下通过 `[DllImport("ntdll.dll")]`、`[DllImport("user32.dll")]`、`[DllImport("dwmapi.dll")]` 直接验证返回值正确、不抛异常。

---

## 5. Task 2.4：Phase 2 验收命令与证据要求

```bash
cd backend/velora-win32-shim && cargo test && cargo build
cd ../..
dotnet build Velora.slnx
dotnet test Velora.slnx --no-build --filter "ZeroWin32AuditTests|Win32Shim" --verbosity normal
```
必须将 **Tier 1 符号数、Tier 2 符号数、未覆盖符号数（必须=0）** 及测试原始输出写入 `docs/TEST_REPORT.md`。
