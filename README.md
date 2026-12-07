# Velora

> **Status: Early Experimental / Proof-of-Concept (PoC) Stage**  
> Velora is currently in an early experimental validation phase. APIs, architecture, rendering pipelines, and platform backends are evolving rapidly and are **not** production-ready.

**Velora** is an experimental cross-platform WPF runtime built on **.NET 10**, **Rust**, and **Impeller** (`libvelora`).  
It preserves standard WPF managed namespaces (`System.Windows.*`, `System.Xaml`) and core assembly structure (`WindowsBase`, `PresentationCore`, `PresentationFramework`, `System.Windows.Presentation`, `System.Windows.Controls.Ribbon`, and 7 classic theme assemblies) while replacing Windows-only native layers (`DUCE`/`wpfgfx`, `DirectWriteForwarder`, `PenImc`, WIC, `user32`/`gdi32`/`imm32`) with a pure-managed Platform Abstraction Layer (`Wpf.Platform`) and a unified Rust native library (`backend/` → `libvelora`, comprising the `wpf-impeller-backend` and `velora-win32-shim` crates).

## Current Capabilities (Experimental)

- **Zero Win32 Native Imports in 17 Core Managed Assemblies**:  
  All 17 core managed assemblies (`Wpf.Platform`, `System.Windows.Primitives`, `System.Xaml`, `UIAutomationTypes`, `UIAutomationProvider`, `WindowsBase`, `PresentationCore`, `PresentationFramework`, `System.Windows.Presentation`, `System.Windows.Controls.Ribbon`, and all 7 classic theme assemblies `Aero`/`Aero2`/`AeroLite`/`Classic`/`Fluent`/`Luna`/`Royale`) contain zero Win32 P/Invoke imports; `Wpf.Backend.Impeller` imports exclusively `velora` (enforced by `ZeroWin32AuditTests`). Third-party compatibility interception in `src/Velora.Compat.Win32` also resolves into the unified `velora` native library (`velora-win32-shim` crate).
- **Impeller GPU Rendering (Metal, Vulkan WSI and GLES)**
  Uses native Metal on macOS and Vulkan WSI on Wayland, X11, XCB, and Win32. Impeller GLES provides fallback presentation and EGL offscreen rendering.
- **Pure-Managed Cross-Platform Input, Focus & Cursor PAL**:  
  Pointer lifecycle, capture, hover/focus tracking, keyboard modifiers, and `CursorKind` mapping via `IWindowBackend` / `VeloraPresentationSource`.
- **Cross-Platform Text Layout, CJK Fallback & `TextBox`**:  
  Multi-line wrapping, alignment, hit-testing, caret positioning, editable `TextBox`, and CJK/Unicode font fallback powered by `fontdb` + `swash` in Rust (`VeloraTextLayout`).
- **Batched `DisplayList` FFI**:  
  Managed frame recording via `ImpellerDisplayListBuilder` submitted to Rust in a single batched FFI call (`wpf_dl_build_batch`).
- **Compile-Time XAML Source Generator (`Velora.Xaml.Generator`) & NativeAOT PoC (`HelloVeloraAot`)**:  
  Experimental Roslyn incremental source generator for reflection-free `InitializeComponent` and compiled `{Binding}` / `{StaticResource}` wiring.

## Repository Layout

- `Velora.slnx` — .NET 10 solution (`Any CPU`) with `WPF_XPLAT` enabled in `Directory.Build.props` / `Directory.Build.targets`
- `src/Wpf.Platform/` — Pure C# PAL contracts (`IPlatformHost`, `IDispatcherBackend`, `IWindowBackend`, `IRenderBackend`, `IDisplayListBuilder`, `ITextBackend`, `IImageBackend`, `IClipboardBackend`)
- `src/Wpf.Backend.Impeller/` — Managed `[LibraryImport("velora")]` bridge
- `backend/` — Cargo workspace producing `libvelora.so` / `libvelora.dylib` / `velora.dll`.
  - `backend/crates/velora/` — Unified shared-library entry point and native exports.
  - `backend/crates/wpf-impeller-backend/` — Renderer, windowing, text, image & clipboard (`winit`, `glutin`, Impeller Metal / Vulkan WSI / GLES, `fontdb`, `swash`, `image`, `arboard`)
  - `backend/crates/velora-win32-shim/` — Cross-platform Win32 compatibility shim (`ResolvingUnmanagedDll` target for third-party WPF libraries)
- `src/Velora.Compat.Win32/` — Managed `NativeLibrary.SetDllImportResolver` interceptor targeting `velora`
- `src/Velora.Xaml.Generator/` — Experimental XAML Roslyn Source Generator
- `src/` — Core managed WPF assemblies (`System.Windows.Primitives`, `System.Xaml`, `WindowsBase`, `PresentationCore`, `PresentationFramework`, `System.Windows.Presentation`, `System.Windows.Controls.Ribbon`, `Themes/*`, `UIAutomation/*`)
- `samples/` — Interactive gallery and experimental samples (`VeloraGallery`, `HelloImpeller`, `HelloWpfXplat`, `HelloMvvmXaml`, `HelloThemes`, `HelloVeloraXaml`, `HelloVeloraAot`)
- `tests/` — `Wpf.Backend.Tests` and `Wpf.Managed.Tests`

## Build & Test

### 1. Build & test the unified Rust workspace (`libvelora`)

```bash
cd backend
cargo test --workspace && cargo build
cd ..
```

*(Pass `--release` when publishing NativeAOT builds with `-c Release`.)*

#### Impeller GPU Backend (`IMPELLER_LIB_DIR` & `VELORA_RENDER_BACKEND`)

Velora links Flutter's standalone Impeller C API into `libvelora` when a target-compatible archive is available. Set `IMPELLER_STATIC_LIB_DIR` to the SDK root or archive directory, or place the archive under `backend/crates/wpf-impeller-backend/third_party/impeller/<target-os>-<target-arch>/`. Use `libimpeller.a` on Linux and macOS or a static `impeller.lib` on Windows. The SDK archive must include the Impeller C API for the backends you plan to use.

```bash
IMPELLER_STATIC_LIB_DIR=/path/to/impeller_sdk cargo build --manifest-path backend/Cargo.toml --release --locked
```

Release builds use size optimization, thin LTO, and symbol stripping. Graphics drivers and platform loaders such as EGL and Vulkan are provided by the system. macOS GLES uses ANGLE.

When no archive is configured or installed in the local SDK directory, development builds discover the shared Impeller library through `IMPELLER_LIB_DIR`, the local SDK directory, or the system loader. An explicit `IMPELLER_STATIC_LIB_DIR` requires an archive and fails the build if it is missing.

Render backend selection via `VELORA_RENDER_BACKEND`:
- `auto` (default) or `impeller` tries Metal → GLES on macOS and Vulkan → GLES on Linux and Windows.
- `metal` / `impeller-metal` selects native Metal on macOS. Use an Impeller SDK that provides `ImpellerContextCreateMetalNew` and `ImpellerSurfaceCreateWrappedMetalDrawableNew`.
- `vulkan` / `impeller-vulkan` selects Vulkan WSI on Linux and Windows. Set `VELORA_VULKAN_VALIDATION=1` to enable validation layers.
- `gles` / `impeller-gles` selects OpenGL ES 3.0. On macOS this requires ANGLE's `libEGL.dylib` and `libGLESv2.dylib` on the loader path.

Offscreen pixel checks use Impeller GLES with an EGL pbuffer. They require Impeller and an EGL implementation with GLES 3.0 pbuffer support. On Linux, Velora first tries EGL's surfaceless platform. If that selects NVIDIA EGL, offscreen readback uses the Mesa headless device when available to avoid a driver crash during context destruction. Window rendering continues through the selected Impeller backend. Display-list recording alone can run without a graphics surface.

### 2. Build the .NET 10 solution

```bash
dotnet build Velora.slnx
```

### 3. Run all tests

```bash
dotnet test Velora.slnx --no-build --verbosity normal
```

### 4. Run headless smoke checks

Pixel-rendering smoke checks require the offscreen EGL setup above.

On Ubuntu without a GPU, install `libegl1 libegl-mesa0 libgl1-mesa-dri` and set
`LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe` in the test environment.
Mesa then provides the CPU OpenGL ES driver for Impeller. Use a statically
linked build or set `IMPELLER_LIB_DIR` to the standalone SDK's `lib` directory.
The [Linux workflow](.github/workflows/linux.yml) pins and verifies a compatible
upstream SDK and runs the existing tests and smoke checks on Mesa.

```bash
dotnet run --project samples/HelloImpeller/HelloImpeller.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloWpfXplat/HelloWpfXplat.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloMvvmXaml/HelloMvvmXaml.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloThemes/HelloThemes.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloVeloraXaml/HelloVeloraXaml.csproj --no-build -- --headless-smoke
dotnet run --project samples/HelloVeloraAot/HelloVeloraAot.csproj --no-build -- --headless-smoke
```

### 5. Publish NativeAOT standalone binary (`HelloVeloraAot`)

```bash
cd backend && cargo build --release && cd ..
dotnet publish samples/HelloVeloraAot/HelloVeloraAot.csproj -c Release -r linux-x64
```

### 6. Launch interactive demos (requires desktop session)

`VeloraGallery` brings the stock WPF controls, layouts, text editing, XAML
binding and templates, 2D rendering, animation, and Ribbon examples into one
window with live switching across the 11 built-in theme variants. Its searchable
control catalog lists public API types and tracks compatibility gaps.
[Microsoft's WPF-Samples](https://github.com/microsoft/WPF-Samples) provides
additional examples for desktop WPF.

```bash
dotnet run --project samples/VeloraGallery
VELORA_RENDER_BACKEND=vulkan dotnet run --project samples/HelloThemes/HelloThemes.csproj --no-build
VELORA_RENDER_BACKEND=vulkan dotnet run --project samples/HelloWpfXplat/HelloWpfXplat.csproj --no-build
dotnet run --project samples/HelloVeloraXaml/HelloVeloraXaml.csproj --no-build
```

## Disclaimer

This repository is an early-stage experimental prototype intended for architecture validation and cross-platform WPF research. Expect breaking changes, incomplete WPF API coverage, and unimplemented legacy Windows-only features.
