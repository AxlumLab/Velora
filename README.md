# Velora

> **Status: Early Experimental / Proof-of-Concept (PoC) Stage**  
> Velora is currently in an early experimental validation phase. APIs, architecture, rendering pipelines, and platform backends are evolving rapidly and are **not** production-ready.

**Velora** is an experimental cross-platform WPF runtime built on **.NET 10**, **Rust**, and **Impeller** (`wpf_impeller_backend`).  
It preserves standard WPF managed namespaces (`System.Windows.*`, `System.Xaml`) and core assembly structure (`WindowsBase`, `PresentationCore`, `PresentationFramework`) while replacing Windows-only native layers (`DUCE`/`wpfgfx`, `DirectWriteForwarder`, `PenImc`, WIC, `user32`/`gdi32`/`imm32`) with a pure-managed Platform Abstraction Layer (`Wpf.Platform`) and a Rust native backend (`backend/wpf-impeller-backend`).

## Current Capabilities (Experimental)

- **Zero Win32 Native Imports in Core Managed Assemblies**:  
  `Wpf.Platform`, `System.Windows.Primitives`, `System.Xaml`, `UIAutomationTypes`, `UIAutomationProvider`, `WindowsBase`, `PresentationCore`, and `PresentationFramework` contain zero Win32 P/Invoke imports; `Wpf.Backend.Impeller` imports exclusively `wpf_impeller_backend` (enforced by `ZeroWin32AuditTests`).
- **Pure-Managed Cross-Platform Input, Focus & Cursor PAL**:  
  Pointer lifecycle, capture, hover/focus tracking, keyboard modifiers, and `CursorKind` mapping via `IWindowBackend` / `XplatPresentationSource`.
- **Cross-Platform Text Layout, CJK Fallback & `TextBox`**:  
  Multi-line wrapping, alignment, hit-testing, caret positioning, editable `TextBox`, and CJK/Unicode font fallback powered by `fontdb` + `swash` in Rust (`XplatTextLayout`).
- **Batched `DisplayList` FFI**:  
  Managed frame recording via `ImpellerDisplayListBuilder` submitted to Rust in a single batched FFI call (`wpf_dl_build_batch`).
- **Compile-Time XAML Source Generator (`Velora.Xaml.Generator`) & NativeAOT PoC (`HelloVeloraAot`)**:  
  Experimental Roslyn incremental source generator for reflection-free `InitializeComponent` and compiled `{Binding}` / `{StaticResource}` wiring.

## Repository Layout

- `Velora.slnx` — .NET 10 solution (`Any CPU`) with `WPF_XPLAT` enabled in `Directory.Build.props` / `Directory.Build.targets`
- `src/Wpf.Platform/` — Pure C# PAL contracts (`IPlatformHost`, `IDispatcherBackend`, `IWindowBackend`, `IRenderBackend`, `IDisplayListBuilder`, `ITextBackend`, `IImageBackend`, `IClipboardBackend`)
- `src/Wpf.Backend.Impeller/` — Managed `[LibraryImport("wpf_impeller_backend")]` bridge
- `backend/wpf-impeller-backend/` — Rust native backend (`winit`, `softbuffer`, `fontdb`, `swash`, `image`, `arboard`)
- `src/Velora.Xaml.Generator/` — Experimental XAML Roslyn Source Generator
- `src/` — Managed WPF assemblies (`System.Windows.Primitives`, `System.Xaml`, `WindowsBase`, `PresentationCore`, `PresentationFramework`, `UIAutomationTypes`, `UIAutomationProvider`)
- `samples/` — Experimental samples (`HelloImpeller`, `HelloWpfXplat`, `HelloMvvmXaml`, `HelloVeloraXaml`, `HelloVeloraAot`)
- `tests/` — `Wpf.Backend.Tests` and `Wpf.Managed.Tests`

## Build & Test

### 1. Build & test the Rust native backend

```bash
cd backend/wpf-impeller-backend
cargo test && cargo build
cd ../..
```

#### Impeller GPU Backend (`IMPELLER_LIB_DIR` & `VELORA_RENDER_BACKEND`)

Velora dynamically loads Flutter's standalone `libimpeller` C API (`libimpeller.so` / `libimpeller.dylib` / `impeller.dll`) at runtime via `libloading`. When `libimpeller` is unavailable on headless/CI hosts, Velora automatically falls back to the built-in CPU `SoftwareSurface`.

Library discovery priority:
1. `IMPELLER_LIB_DIR` environment variable (directory containing `libimpeller.so` / `libimpeller.dylib` / `impeller.dll`, or SDK root containing `lib/`).
2. Repository-relative `backend/wpf-impeller-backend/third_party/impeller/<target-os>-<target-arch>/`.
3. System default library search paths (`/usr/lib`, `/usr/local/lib`, `LD_LIBRARY_PATH` / `PATH`).

Render backend selection via `VELORA_RENDER_BACKEND`:
- `auto` (or unset, default): prefers Impeller GPU when `libimpeller` and a window GLES context are available, falling back to `SoftwareSurface` with a warning.
- `impeller`: forces Impeller GPU initialization and returns `BackendError` if unavailable.
- `software`: forces `SoftwareSurface`.

### 2. Build the .NET 10 solution

```bash
dotnet build Velora.slnx
```

### 3. Run all tests

```bash
dotnet test Velora.slnx --no-build --verbosity normal
```

### 4. Run headless smoke checks (no display server required)

```bash
dotnet run --project samples/HelloImpeller/HelloImpeller.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloWpfXplat/HelloWpfXplat.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloMvvmXaml/HelloMvvmXaml.csproj --no-build -- --headless-smoke
```

### 5. Launch interactive demos (requires desktop session)

```bash
dotnet run --project samples/HelloWpfXplat/HelloWpfXplat.csproj --no-build
dotnet run --project samples/HelloVeloraXaml/HelloVeloraXaml.csproj --no-build
```

## Disclaimer

This repository is an early-stage experimental prototype intended for architecture validation and cross-platform WPF research. Expect breaking changes, incomplete WPF API coverage, and unimplemented legacy Windows-only features.
