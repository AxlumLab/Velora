using Wpf.Platform.Clipboard;
using Wpf.Platform.Dispatching;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;

namespace Wpf.Platform;

public interface IPlatformHost : IDisposable
{
    uint AbiVersion { get; }

    IDispatcherBackend Dispatcher { get; }
    IWindowBackend Windows { get; }
    IRenderBackend Rendering { get; }
    ITextBackend Text { get; }
    IImageBackend Imaging { get; }
    IClipboardBackend Clipboard { get; }

    void Initialize();
    void Shutdown();
}