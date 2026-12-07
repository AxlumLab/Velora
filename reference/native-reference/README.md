# Original native module sources

These archives preserve each module before Velora's native entry points and
Windows document dialogs were replaced with exception stubs. Paths inside each
archive match the original module layout. SHA256SUMS verifies archive contents.

- ReachFramework.original.tar.gz preserves XPS COM, printer interop, and the original managed implementation.
- PresentationUI.original.tar.gz preserves WinForms dialogs, designers, native calls, XAML, and resources.
- UIAutomationClient.original.tar.gz preserves UIAutomationCore and MSAA interop.
- System.Printing.api.original.tar.gz preserves the upstream public API used to define printing stubs.

The original modules retain their .NET Foundation MIT license notices.
System.Printing's API source comes from dotnet/wpf main at
src/Microsoft.DotNet.Wpf/src/System.Printing/ref/System.Printing.cs.

Active ports live under src/. Unimplemented native operations throw
PlatformNotSupportedException. System.Windows.Input.Manipulations uses its
complete managed implementation. BuildContracts contains compile-time
assemblies for the upstream circular dependencies. Applications receive the
PresentationUI implementation from src/PresentationUI.
