using Wpf.Backend.Impeller.Interop;
using Wpf.Platform;
using Wpf.Platform.Clipboard;
using Wpf.Platform.Dispatching;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;

namespace Wpf.Backend.Impeller;

public sealed class ImpellerPlatformHost : IPlatformHost
{
    private readonly ImpellerClipboardBackend _clipboard;
    private readonly ImpellerDispatcherBackend _dispatcher;
    private readonly ImpellerImageBackend _imaging;
    private readonly ImpellerRenderBackend _rendering;
    private readonly ImpellerTextBackend _text;
    private readonly ImpellerWindowBackend _windows;
    private nint _hostHandle;

    public ImpellerPlatformHost()
    {
        _dispatcher = new ImpellerDispatcherBackend(this);
        _windows = new ImpellerWindowBackend(this);
        _rendering = new ImpellerRenderBackend(this);
        _text = new ImpellerTextBackend(this);
        _imaging = new ImpellerImageBackend(this);
        _clipboard = new ImpellerClipboardBackend(this);
    }

    internal bool HasHostHandle => _hostHandle != nint.Zero;

    internal nint HostHandle =>
        _hostHandle != nint.Zero
            ? _hostHandle
            : throw new InvalidOperationException("ImpellerPlatformHost has not been initialized.");

    public uint AbiVersion => NativeMethods.AbiVersion();

    public IDispatcherBackend Dispatcher => _dispatcher;
    public IWindowBackend Windows => _windows;
    public IRenderBackend Rendering => _rendering;
    public ITextBackend Text => _text;
    public IImageBackend Imaging => _imaging;
    public IClipboardBackend Clipboard => _clipboard;

    public void Initialize()
    {
        if (_hostHandle != nint.Zero) return;

        NativeMethods.Init(out _hostHandle).ThrowIfFailed(nameof(Initialize));
    }

    public (byte R, byte G, byte B, byte A) ReadSurfacePixel(SurfaceId surface, int x, int y)
    {
        return _rendering.ReadSurfacePixel(surface, x, y);
    }

    public void Shutdown()
    {
        _windows.Dispose();
        _dispatcher.Dispose();

        if (_hostHandle != nint.Zero)
        {
            var handle = _hostHandle;
            _hostHandle = nint.Zero;
            NativeMethods.Shutdown(handle).ThrowIfFailed(nameof(Shutdown));
        }
    }

    public void Dispose()
    {
        Shutdown();
    }
}