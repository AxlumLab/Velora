using Wpf.Backend.Impeller;
using Wpf.Platform.Input;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Backend.Tests;

public sealed class BackendLifecycleTests
{
    [Fact]
    public void AbiVersion_ReturnsExpectedVersion_And_InitializeShutdownAreSafe()
    {
        using var host = new ImpellerPlatformHost();
        Assert.Equal(1u, host.AbiVersion);

        // Initialize and Shutdown multiple times without crashing.
        host.Initialize();
        host.Initialize();
        host.Shutdown();
        host.Shutdown();
    }

    [Fact]
    public void PendingWindowAndHeadlessEventLoop_DegradeGracefully()
    {
        using var host = new ImpellerPlatformHost();
        host.Initialize();

        var sink = new RecordingWindowSink();
        var windowId = host.Windows.CreateWindow(
            new WindowCreateOptions("Headless Smoke", 640, 480, true),
            sink);

        Assert.True(windowId.Value > 0);
        host.Windows.SetTitle(windowId, "Updated Title");
        host.Windows.SetSize(windowId, 800, 600);
        var metrics = host.Windows.GetMetrics(windowId);
        Assert.Equal(640, metrics.PhysicalWidth);
        Assert.Equal(480, metrics.PhysicalHeight);

        var hasDisplay =
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) ||
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));

        if (!hasDisplay)
        {
            // Headless CI must return BackendError -> InvalidOperationException rather than panicking.
            Assert.Throws<InvalidOperationException>(() => host.Dispatcher.RunEventLoop(() => { }));
        }
        else
        {
            // In desktop environments, the timer exits the event loop; if the display socket
            // is inaccessible in a sandbox, BackendError -> InvalidOperationException is still safe.
            var timerId = host.Dispatcher.ScheduleTimer(30, () => host.Dispatcher.RequestExit());
            try
            {
                host.Dispatcher.RunEventLoop(() => { });
            }
            catch (InvalidOperationException)
            {
                host.Dispatcher.CancelTimer(timerId);
            }
        }

        host.Windows.DestroyWindow(windowId);
        Assert.Throws<ObjectDisposedException>(() => host.Windows.DestroyWindow(windowId));
    }

    private sealed class RecordingWindowSink : IWindowEventSink
    {
        public void OnResized(WindowId window, WindowMetrics metrics)
        {
        }

        public void OnCloseRequested(WindowId window)
        {
        }

        public void OnFocusChanged(WindowId window, bool focused)
        {
        }

        public void OnPointerEvent(WindowId window, in PointerInputEvent e)
        {
        }

        public void OnKeyEvent(WindowId window, in KeyInputEvent e)
        {
        }

        public void OnTextInput(WindowId window, string text)
        {
        }

        public void OnRedrawRequested(WindowId window)
        {
        }
    }
}