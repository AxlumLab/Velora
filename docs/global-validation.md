# Global validation — 2026-12-07

Final results on the current Linux workspace:

| Check | Result |
| --- | --- |
| Rust workspace build, locked dependencies | Passed |
| .NET solution build | Passed: 0 errors, 546 warnings |
| Rust workspace tests | 35 passed, 0 failed |
| Wpf.Backend.Tests | 13 passed, 0 failed, 0 skipped |
| Wpf.Managed.Tests | 88 passed, 0 failed, 0 skipped |
| ZeroWin32AuditTests, included above | All 22 assemblies passed |
| Sample headless smoke checks | 8 exited with code 0 |

Commands:

```sh
cargo build --manifest-path backend/Cargo.toml --workspace --locked
dotnet build Velora.slnx -m:4
LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe \
  cargo test --manifest-path backend/Cargo.toml --workspace --locked
LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe \
  dotnet test Velora.slnx --no-build
```

Each sample was launched from its own directory with
`dotnet run --no-build -- --headless-smoke`, using the same Mesa software-rendering
environment for offscreen EGL. The production backend preference was not changed.

| Sample | Additional result |
| --- | --- |
| HelloImpeller | Exit 0 |
| HelloWpfXplat | Exit 0 |
| HelloMvvmXaml | Exit 0 |
| HelloThemes | 11/11 themes |
| HelloVeloraXaml | Exit 0 |
| HelloVeloraAot | Exit 0; this is the normal managed build, not an AOT publish |
| VeloraGallery | 9/9 pages |
| SampleMusic | Exit 0; 167 visual nodes, 25 draw commands |

Failures found during verification were corrected before the final runs:

- Removing a finished transition clock could invoke its completion handler again,
  producing duplicate state animations/events. Generated and explicit VSM handlers
  now handle completion once.
- Dispatcher backend lookup in a presentation source now waits until a timer is
  needed. Existing HiDPI test hosts provide a recording dispatcher service.
- The hide/restore regression explicitly removes its controllable infinite clock
  before asserting idle. The color probe targets the displayed Background.Color
  through its owning Border rather than a Freezable reference copied with a timeline.

The final full .NET run and all eight smokes were repeated after these changes.
The Rust sources did not change after their successful build/test run. Logs and
TRX results are under `/tmp/velora-global-*` on this machine.

This validates the automated suite and offscreen sample paths. It does not verify
physical GPU Vulkan/Metal presentation, real desktop window images, a native AOT
publish, or a measured performance improvement for the new streaming encoder.
