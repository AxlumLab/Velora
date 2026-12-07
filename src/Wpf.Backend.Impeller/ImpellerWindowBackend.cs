using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Input;
using Wpf.Platform.Windowing;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerWindowBackend : IWindowBackend, IDisposable
{
    private readonly NativeWindowCallbacks _callbacks;
    private readonly ImpellerPlatformHost _host;
    private readonly ConcurrentDictionary<ulong, IWindowEventSink> _sinks = new();
    private bool _disposed;
    private GCHandle _selfHandle;

    public unsafe ImpellerWindowBackend(ImpellerPlatformHost host)
    {
        _host = host;
        _selfHandle = GCHandle.Alloc(this);
        _callbacks = new NativeWindowCallbacks
        {
            UserData = GCHandle.ToIntPtr(_selfHandle),
            OnResized = &OnResizedCallback,
            OnCloseRequested = &OnCloseRequestedCallback,
            OnFocusChanged = &OnFocusChangedCallback,
            OnPointerEvent = &OnPointerEventCallback,
            OnKeyEvent = &OnKeyEventCallback,
            OnTextInput = &OnTextInputCallback,
            OnRedrawRequested = &OnRedrawRequestedCallback
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_host.HasHostHandle)
        {
            var emptyCallbacks = default(NativeWindowCallbacks);
            foreach (var windowId in _sinks.Keys)
                _ = NativeMethods.WindowSetCallbacks(_host.HostHandle, windowId, in emptyCallbacks);
        }

        _sinks.Clear();
        if (_selfHandle.IsAllocated) _selfHandle.Free();
    }

    public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var hostHandle = _host.HostHandle;
        NativeMethods.WindowCreate(
            hostHandle,
            options.Title,
            options.Width,
            options.Height,
            options.Resizable,
            out var windowId).ThrowIfFailed(nameof(CreateWindow));

        _sinks[windowId] = sink;
        var cbResult = NativeMethods.WindowSetCallbacks(hostHandle, windowId, in _callbacks);
        if (cbResult != WpfResult.Ok)
        {
            _sinks.TryRemove(windowId, out _);
            _ = NativeMethods.WindowDestroy(hostHandle, windowId);
            cbResult.ThrowIfFailed(nameof(CreateWindow));
        }

        return new WindowId(windowId);
    }

    public void DestroyWindow(WindowId window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _sinks.TryRemove(window.Value, out _);
        NativeMethods.WindowDestroy(_host.HostHandle, window.Value).ThrowIfFailed(nameof(DestroyWindow));
    }

    public void SetTitle(WindowId window, string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        ObjectDisposedException.ThrowIf(_disposed, this);

        NativeMethods.WindowSetTitle(_host.HostHandle, window.Value, title).ThrowIfFailed(nameof(SetTitle));
    }

    public void SetSize(WindowId window, int logicalWidth, int logicalHeight)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        NativeMethods.WindowSetSize(_host.HostHandle, window.Value, logicalWidth, logicalHeight)
            .ThrowIfFailed(nameof(SetSize));
    }

    public void Show(WindowId window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.WindowShow(_host.HostHandle, window.Value).ThrowIfFailed(nameof(Show));
    }

    public void Hide(WindowId window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.WindowHide(_host.HostHandle, window.Value).ThrowIfFailed(nameof(Hide));
    }

    public void RequestRedraw(WindowId window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.WindowRequestRedraw(_host.HostHandle, window.Value).ThrowIfFailed(nameof(RequestRedraw));
    }

    public void SetCursor(WindowId window, CursorKind cursor)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.WindowSetCursor(_host.HostHandle, window.Value, (uint)cursor).ThrowIfFailed(nameof(SetCursor));
    }

    public WindowMetrics GetMetrics(WindowId window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        NativeMethods.WindowGetMetrics(_host.HostHandle, window.Value, out var nativeMetrics)
            .ThrowIfFailed(nameof(GetMetrics));

        return new WindowMetrics(
            nativeMetrics.PhysicalWidth,
            nativeMetrics.PhysicalHeight,
            nativeMetrics.DpiScaleX,
            nativeMetrics.DpiScaleY);
    }

    private bool TryGetSink(nint userData, ulong windowId, out IWindowEventSink sink)
    {
        sink = null!;
        if (_disposed || userData == nint.Zero) return false;
        return _sinks.TryGetValue(windowId, out sink!);
    }

    private static ImpellerWindowBackend? FromUserData(nint userData)
    {
        if (userData == nint.Zero) return null;
        var handle = GCHandle.FromIntPtr(userData);
        return handle.Target as ImpellerWindowBackend;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnResizedCallback(nint userData, ulong windowId, NativeWindowMetrics metrics)
    {
        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        var window = new WindowId(windowId);
        if (metrics.PhysicalWidth <= 0 || metrics.PhysicalHeight <= 0)
        {
            sink.OnRenderabilityChanged(window, false);
            return;
        }
        sink.OnResized(window,
            new WindowMetrics(metrics.PhysicalWidth, metrics.PhysicalHeight, metrics.DpiScaleX, metrics.DpiScaleY));
        sink.OnRenderabilityChanged(window, true);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnCloseRequestedCallback(nint userData, ulong windowId)
    {
        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        sink.OnCloseRequested(new WindowId(windowId));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnFocusChangedCallback(nint userData, ulong windowId, byte focused)
    {
        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        sink.OnFocusChanged(new WindowId(windowId), focused != 0);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerEventCallback(nint userData, ulong windowId, NativePointerInputEvent ev)
    {
        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        var managed = new PointerInputEvent(
            (PointerEventKind)ev.Kind,
            (PointerButton)ev.Button,
            ev.X,
            ev.Y,
            ev.WheelDeltaX,
            ev.WheelDeltaY,
            (KeyModifiers)ev.Modifiers,
            ev.TimestampMs);
        sink.OnPointerEvent(new WindowId(windowId), in managed);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyEventCallback(nint userData, ulong windowId, NativeKeyInputEvent ev)
    {
        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        var managed = new KeyInputEvent(
            (KeyEventKind)ev.Kind,
            ev.VirtualKeyCode,
            ev.ScanCode,
            ev.IsRepeat != 0,
            (KeyModifiers)ev.Modifiers,
            ev.TimestampMs);
        sink.OnKeyEvent(new WindowId(windowId), in managed);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static unsafe void OnTextInputCallback(nint userData, ulong windowId, byte* utf8Ptr, nuint utf8Len)
    {
        if (utf8Ptr == null || utf8Len == 0) return;

        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        var text = Encoding.UTF8.GetString(new ReadOnlySpan<byte>(utf8Ptr, checked((int)utf8Len)));
        sink.OnTextInput(new WindowId(windowId), text);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnRedrawRequestedCallback(nint userData, ulong windowId)
    {
        var backend = FromUserData(userData);
        if (backend is null || !backend.TryGetSink(userData, windowId, out var sink)) return;

        sink.OnRedrawRequested(new WindowId(windowId));
    }
}