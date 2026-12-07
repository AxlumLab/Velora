// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Windows.Input;
using System.Windows.Threading;
using Wpf.Platform.Dispatching;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform;
using Wpf.Platform.Input;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;

namespace System.Windows.Interop;

internal sealed class VeloraCompositionTarget : CompositionTarget
{
    private double _dpiScaleX = 1.0;
    private double _dpiScaleY = 1.0;
    private Matrix _transformFromDevice = Matrix.Identity;
    private Matrix _transformToDevice = Matrix.Identity;

    public override Matrix TransformToDevice => _transformToDevice;
    public override Matrix TransformFromDevice => _transformFromDevice;

    internal void UpdateMetrics(double dpiScaleX, double dpiScaleY)
    {
        _dpiScaleX = dpiScaleX > 0 ? dpiScaleX : 1.0;
        _dpiScaleY = dpiScaleY > 0 ? dpiScaleY : 1.0;
        _transformToDevice = new Matrix(_dpiScaleX, 0, 0, _dpiScaleY, 0, 0);
        _transformFromDevice = new Matrix(1.0 / _dpiScaleX, 0, 0, 1.0 / _dpiScaleY, 0, 0);
    }
}

public sealed class VeloraPresentationSource : PresentationSource, IWindowEventSink, IDisposable
{
    private static readonly bool s_perfLog = Environment.GetEnvironmentVariable("VELORA_PERF_LOG") == "1";
    private readonly VeloraCompositionTarget _compositionTarget;
    private readonly VeloraKeyboardInputProvider _keyboardProvider;
    private readonly VeloraMouseInputProvider _mouseProvider;
    private readonly IRenderBackend _renderBackend;
    private readonly IWindowBackend _windowBackend;
    private readonly MediaContext _mediaContext;
    private IDispatcherBackend? _animationDispatcher;
    private bool _isVisible = true;
    private bool _surfaceAvailable = true;
    private long _animationTimerGeneration;
    private bool CanRender => !_isDisposed && _isVisible && _surfaceAvailable;
    private float _dpiScaleX = 1.0f;
    private float _dpiScaleY = 1.0f;
    private bool _isDisposed;
    private bool _isMouseOverWindow;
    private CursorKind? _lastCursorKind;
    private WeakReference<IInputElement>? _lastMouseOverElement;

    private bool _layoutDirty = true;
    private Size _logicalSize;
    private int _pendingPhysicalHeight;
    private int _pendingPhysicalWidth;
    private bool _pendingSurfaceResize;
    private int _perfFrameCount;
    private bool _redrawRequested;
    private ulong _animationTimerId;

    private Visual? _rootVisual;

    public VeloraPresentationSource(WindowCreateOptions options)
        : this(options, WpfPlatform.Current.Windows, WpfPlatform.Current.Rendering)
    {
    }

    public VeloraPresentationSource(
        WindowCreateOptions options,
        IWindowBackend windowBackend,
        IRenderBackend renderBackend)
        : this(options, windowBackend, renderBackend, null)
    {
    }

    public VeloraPresentationSource(
        WindowCreateOptions options,
        IWindowBackend windowBackend,
        IRenderBackend renderBackend,
        IDispatcherBackend? dispatcherBackend)
    {
        _windowBackend = windowBackend ?? throw new ArgumentNullException(nameof(windowBackend));
        _renderBackend = renderBackend ?? throw new ArgumentNullException(nameof(renderBackend));
        _compositionTarget = new VeloraCompositionTarget();
        _mediaContext = MediaContext.From(Dispatcher);
        _animationDispatcher = dispatcherBackend;

        WindowId = _windowBackend.CreateWindow(options, this);
        SurfaceId = _renderBackend.CreateSurfaceForWindow(WindowId);

        var metrics = _windowBackend.GetMetrics(WindowId);
        UpdateMetricsInternal(metrics);
        if (_logicalSize.Width <= 0 || _logicalSize.Height <= 0)
            _logicalSize = new Size(Math.Max(1, options.Width), Math.Max(1, options.Height));

        _mouseProvider = new VeloraMouseInputProvider(this);
        _keyboardProvider = new VeloraKeyboardInputProvider(this);

        _mediaContext.VeloraAnimationInvalidated += OnAnimationInvalidated;
        AddSource();
    }

    public WindowId WindowId { get; }

    public SurfaceId SurfaceId { get; }

    public ColorF ClearColor { get; set; } = new(1f, 1f, 1f, 1f);
    public Size LogicalSize => _logicalSize;
    public Point ScreenOrigin { get; set; }
    public bool IsFocused { get; private set; }

    public override bool IsDisposed => _isDisposed;

    public override Visual? RootVisual
    {
        get
        {
            VerifyAccess();
            return _isDisposed ? null : _rootVisual;
        }
        set
        {
            VerifyAccess();
            if (_isDisposed || ReferenceEquals(_rootVisual, value)) return;

            var oldRoot = _rootVisual;
            _rootVisual = value;
            _compositionTarget.RootVisual = value;
            RootChanged(oldRoot, value);
            _layoutDirty = true;
            UpdateRootLayoutIfNeeded();
            RequestRedraw();
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;

        _isDisposed = true;
        _mediaContext.VeloraAnimationInvalidated -= OnAnimationInvalidated;
        CancelAnimationTimer();
        RootChanged(_rootVisual, null);
        _rootVisual = null;
        RemoveSource();
        ClearContentRenderedListeners();

        _mouseProvider.Dispose();
        _keyboardProvider.Dispose();
        _compositionTarget.Dispose();

        _renderBackend.DestroySurface(SurfaceId);
        _windowBackend.DestroyWindow(WindowId);
    }

    public void OnResized(WindowId window, WindowMetrics metrics)
    {
        if (_isDisposed || window != WindowId) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() => OnResized(window, metrics)));
            return;
        }
        _surfaceAvailable = metrics.PhysicalWidth > 0 && metrics.PhysicalHeight > 0;
        if (!_surfaceAvailable)
        {
            CancelAnimationTimer();
            _redrawRequested = false;
            return;
        }
        UpdateMetricsInternal(metrics);

        _pendingPhysicalWidth = metrics.PhysicalWidth;
        _pendingPhysicalHeight = metrics.PhysicalHeight;
        _pendingSurfaceResize = true;
        _layoutDirty = true;
        ResumeAnimationTimer();
        RequestRedraw();
    }

    public void OnRenderabilityChanged(WindowId window, bool canRender)
    {
        if (_isDisposed || window != WindowId) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() => OnRenderabilityChanged(window, canRender)));
            return;
        }
        if (_surfaceAvailable == canRender) return;
        _surfaceAvailable = canRender;
        _redrawRequested = false;
        if (!canRender) CancelAnimationTimer();
        else { ResumeAnimationTimer(); RequestRedraw(); }
    }

    public void OnRedrawRequested(WindowId window)
    {
        if (window != WindowId || !CanRender) return;
        if (Dispatcher.CheckAccess()) RenderFrame();
        else Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(RenderFrame));
    }

    public void OnCloseRequested(WindowId window)
    {
        if (_isDisposed) return;

        CloseRequested?.Invoke(this, EventArgs.Empty);
        Dispose();
    }

    public void OnFocusChanged(WindowId window, bool focused)
    {
        if (_isDisposed) return;

        IsFocused = focused;
        if (focused)
        {
            _keyboardProvider.Activate();
        }
        else
        {
            _isMouseOverWindow = false;
            _mouseProvider.Deactivate();
            _keyboardProvider.Deactivate();
            UpdateRootLayoutIfNeeded();
            RequestRedraw();
        }
    }

    public void OnPointerEvent(WindowId window, in PointerInputEvent e)
    {
        if (_isDisposed || _rootVisual == null) return;

        if (Keyboard.PrimaryDevice is Win32KeyboardDevice kbDevice) kbDevice.UpdateVeloraModifiers(e.Modifiers);

        var px = (int)Math.Round(e.X * _dpiScaleX);
        var py = (int)Math.Round(e.Y * _dpiScaleY);
        var timestamp = unchecked((int)e.TimestampMs);

        var actions = RawMouseActions.None;
        var wheel = 0;

        if (!_isMouseOverWindow && e.Kind != PointerEventKind.Exited)
        {
            _isMouseOverWindow = true;
            actions |= RawMouseActions.Activate;
        }

        switch (e.Kind)
        {
            case PointerEventKind.Moved:
            case PointerEventKind.Entered:
                actions |= RawMouseActions.AbsoluteMove;
                break;
            case PointerEventKind.Exited:
                _isMouseOverWindow = false;
                if (Mouse.Captured?.GetType().Name != "Thumb")
                {
                    _mouseProvider.ClearCaptureFlag();
                    actions |= RawMouseActions.Deactivate;
                }
                break;
            case PointerEventKind.ButtonDown:
                actions |= RawMouseActions.AbsoluteMove | MapButtonDownAction(e.Button);
                break;
            case PointerEventKind.ButtonUp:
                actions |= RawMouseActions.AbsoluteMove | MapButtonUpAction(e.Button);
                break;
            case PointerEventKind.Wheel:
                actions |= RawMouseActions.VerticalWheelRotate;
                wheel = (int)Math.Round(e.WheelDeltaY * 120.0);
                break;
        }

        if (actions != RawMouseActions.None)
        {
            _mouseProvider.Report(actions, px, py, wheel, timestamp);

            var moveOnly = e.Kind is PointerEventKind.Moved or PointerEventKind.Entered;
            if (!moveOnly || Mouse.Captured != null)
                UpdateRootLayoutIfNeeded();

            var over = Mouse.DirectlyOver;
            IInputElement? last = null;
            _lastMouseOverElement?.TryGetTarget(out last);
            var hoverChanged = !ReferenceEquals(over, last);
            if (hoverChanged) _lastMouseOverElement = over == null ? null : new WeakReference<IInputElement>(over);

            if (!moveOnly || hoverChanged || Mouse.Captured != null || IsLayoutInvalid()) RequestRedraw();
        }
    }

    public void OnKeyEvent(WindowId window, in KeyInputEvent e)
    {
        if (_isDisposed || _rootVisual == null) return;

        if (Keyboard.PrimaryDevice is Win32KeyboardDevice kbDevice)
        {
            kbDevice.UpdateVeloraModifiers(e.Modifiers);
            var wpfKey = KeyInterop.KeyFromVirtualKey((int)e.VirtualKeyCode);
            kbDevice.UpdateVeloraKey(wpfKey, e.Kind == KeyEventKind.Down);
        }

        var actions = e.Kind == KeyEventKind.Down
            ? RawKeyboardActions.KeyDown | RawKeyboardActions.Activate
            : RawKeyboardActions.KeyUp | RawKeyboardActions.Activate;

        _keyboardProvider.Report(
            actions,
            (int)e.ScanCode,
            false,
            (e.Modifiers & KeyModifiers.Alt) != 0,
            (int)e.VirtualKeyCode,
            unchecked((int)e.TimestampMs));
        UpdateRootLayoutIfNeeded();
        RequestRedraw();
    }

    public void OnTextInput(WindowId window, string text)
    {
        if (_isDisposed || _rootVisual == null || string.IsNullOrEmpty(text)) return;

        var timestamp = Environment.TickCount;
        foreach (var ch in text)
        {
            var report = new RawTextInputReport(
                this,
                InputMode.Foreground,
                timestamp,
                false,
                false,
                char.IsControl(ch),
                ch);
            _keyboardProvider.ReportText(report);
        }
    }

    public event EventHandler? CloseRequested;

    protected override CompositionTarget GetCompositionTargetCore()
    {
        return _compositionTarget;
    }

    internal override IInputProvider? GetInputProvider(Type inputDevice)
    {
        if (inputDevice == typeof(MouseDevice)) return _mouseProvider;
        if (inputDevice == typeof(KeyboardDevice)) return _keyboardProvider;
        return null;
    }

    public void Show()
    {
        CheckNotDisposed();
        VerifyAccess();
        _isVisible = true;
        _windowBackend.Show(WindowId);
        _layoutDirty = true;
        UpdateRootLayoutIfNeeded();
        _redrawRequested = false;
        ResumeAnimationTimer();
        RequestRedraw();
    }

    public void Hide()
    {
        CheckNotDisposed();
        VerifyAccess();
        _isVisible = false;
        CancelAnimationTimer();
        _redrawRequested = false;
        _windowBackend.Hide(WindowId);
    }

    public void SetTitle(string? title)
    {
        CheckNotDisposed();
        _windowBackend.SetTitle(WindowId, title ?? string.Empty);
    }

    public void SetSize(int logicalWidth, int logicalHeight)
    {
        CheckNotDisposed();
        _windowBackend.SetSize(WindowId, logicalWidth, logicalHeight);
    }

    public void RequestRedraw()
    {
        if (!Dispatcher.CheckAccess())
        {
            if (!_isDisposed) Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(RequestRedraw));
            return;
        }
        if (CanRender && !_redrawRequested)
        {
            _redrawRequested = true;
            _windowBackend.RequestRedraw(WindowId);
        }
    }

    private bool IsLayoutInvalid()
    {
        if (_rootVisual is not UIElement root) return false;
        if (!root.IsMeasureValid || !root.IsArrangeValid) return true;

        // A Track can invalidate its own arrange pass while the root stays valid.
        var layout = ContextLayoutManager.From(Dispatcher);
        return !layout.MeasureQueue.IsEmpty || !layout.ArrangeQueue.IsEmpty;
    }

    private void UpdateRootLayoutIfNeeded()
    {
        if (_isDisposed || _rootVisual is not UIElement rootElement) return;

        if (_layoutDirty)
        {
            UpdateRootLayout();
            _layoutDirty = false;
        }
        else if (IsLayoutInvalid())
        {
            rootElement.UpdateLayout();
        }
    }

    private void OnAnimationInvalidated()
    {
        if (CanRender) RequestRedraw();
    }

    private void ResumeAnimationTimer()
    {
        if (CanRender && _mediaContext.VeloraGetAnimationTickDelay() is { } delay)
            ScheduleAnimationTick(delay);
    }

    private void CancelAnimationTimer()
    {
        // A callback may already have left the native timer queue. Its generation
        // must also be invalidated before a hide/show or dispose can race with it.
        _animationTimerGeneration++;
        if (_animationTimerId != 0)
        {
            var id = _animationTimerId;
            _animationTimerId = 0;
            try
            {
                _animationDispatcher?.CancelTimer(id);
            }
            catch
            {
                // Ignore if backend already disposed.
            }
        }
    }

    private void ScheduleAnimationTick(int delayMs)
    {
        if (!CanRender || _animationTimerId != 0) return;
        // Resolve lazily: injected rendering/window backends can render static content
        // without providing a platform dispatcher. Keep the owner once a timer is used.
        _animationDispatcher ??= WpfPlatform.IsInitialized ? WpfPlatform.Current.Dispatcher : null;
        if (_animationDispatcher == null) return;
        var generation = ++_animationTimerGeneration;
        try
        {
            _animationTimerId = _animationDispatcher.ScheduleTimer((ulong)Math.Max(1, delayMs), () =>
            {
                void TickOnOwner()
                {
                    if (generation != _animationTimerGeneration || !CanRender) return;
                    _animationTimerId = 0;
                    RequestRedraw();
                }
                if (Dispatcher.CheckAccess()) TickOnOwner();
                else if (!Dispatcher.HasShutdownStarted)
                    Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(TickOnOwner));
            });
        }
        catch (ObjectDisposedException)
        {
            _animationTimerId = 0;
        }
    }

    public void UpdateRootLayout()
    {
        if (_isDisposed || _rootVisual is not UIElement rootElement) return;

        if (_logicalSize.Width > 0 && _logicalSize.Height > 0)
        {
            rootElement.Measure(_logicalSize);
            rootElement.Arrange(new Rect(_logicalSize));
            rootElement.UpdateLayout();
        }
    }

    public void RenderFrame()
    {
        VerifyAccess();
        if (!CanRender) return;

        CancelAnimationTimer();
        _redrawRequested = false;

        var t0 = s_perfLog ? Stopwatch.GetTimestamp() : 0;

        if (_pendingSurfaceResize && _pendingPhysicalWidth > 0 && _pendingPhysicalHeight > 0)
        {
            _pendingSurfaceResize = false;
            _renderBackend.ResizeSurface(SurfaceId, _pendingPhysicalWidth, _pendingPhysicalHeight);
        }

        _mediaContext.VeloraTickAnimations();
        UpdateRootLayoutIfNeeded();
        var t1 = s_perfLog ? Stopwatch.GetTimestamp() : 0;

        var viewport = _logicalSize.Width > 0 && _logicalSize.Height > 0 ? new Rect(_logicalSize) : (Rect?)null;
        if (s_perfLog)
        {
            var dl = VeloraVisualRenderer.RenderToDisplayList(
                _rootVisual, _renderBackend, ClearColor, _dpiScaleX, _dpiScaleY, viewport);
            var t2 = Stopwatch.GetTimestamp();
            try
            {
                _renderBackend.Present(SurfaceId, dl);
            }
            finally
            {
                _renderBackend.DestroyDisplayList(dl);
            }
            var t3 = Stopwatch.GetTimestamp();
            var freq = Stopwatch.Frequency / 1000.0;
            var layoutMs = (t1 - t0) / freq;
            var buildDlMs = (t2 - t1) / freq;
            var presentMs = (t3 - t2) / freq;
            var renderMs = buildDlMs + presentMs;
            if (++_perfFrameCount <= 15 || _perfFrameCount % 60 == 0 || layoutMs + renderMs > 16.0)
                Console.Error.WriteLine(
                    $"[velora:perf] frame=#{_perfFrameCount} layout_ms={layoutMs:F2} build_dl_ms={buildDlMs:F2} impeller_present_ms={presentMs:F2} render={renderMs:F2}ms size={_logicalSize.Width:F0}x{_logicalSize.Height:F0}");
        }
        else
        {
            VeloraVisualRenderer.RenderRoot(_rootVisual, _renderBackend, SurfaceId, ClearColor, _dpiScaleX, _dpiScaleY, viewport);
        }

        // Layout/render callbacks can start or finish clocks. Query after rendering
        // so a completed transition cannot leave an obsolete timer armed.
        ResumeAnimationTimer();
    }

    private static RawMouseActions MapButtonDownAction(PointerButton button)
    {
        return button switch
        {
            PointerButton.Left => RawMouseActions.Button1Press,
            PointerButton.Right => RawMouseActions.Button2Press,
            PointerButton.Middle => RawMouseActions.Button3Press,
            PointerButton.XButton1 => RawMouseActions.Button4Press,
            PointerButton.XButton2 => RawMouseActions.Button5Press,
            _ => RawMouseActions.None
        };
    }

    private static RawMouseActions MapButtonUpAction(PointerButton button)
    {
        return button switch
        {
            PointerButton.Left => RawMouseActions.Button1Release,
            PointerButton.Right => RawMouseActions.Button2Release,
            PointerButton.Middle => RawMouseActions.Button3Release,
            PointerButton.XButton1 => RawMouseActions.Button4Release,
            PointerButton.XButton2 => RawMouseActions.Button5Release,
            _ => RawMouseActions.None
        };
    }

    private void UpdateMetricsInternal(WindowMetrics metrics)
    {
        _dpiScaleX = metrics.DpiScaleX > 0 ? metrics.DpiScaleX : 1.0f;
        _dpiScaleY = metrics.DpiScaleY > 0 ? metrics.DpiScaleY : 1.0f;
        _compositionTarget.UpdateMetrics(_dpiScaleX, _dpiScaleY);

        if (metrics.PhysicalWidth > 0 && metrics.PhysicalHeight > 0)
            _logicalSize = new Size(
                metrics.PhysicalWidth / _dpiScaleX,
                metrics.PhysicalHeight / _dpiScaleY);
    }

    internal void SetPlatformCursor(CursorKind cursorKind)
    {
        if (_isDisposed || _lastCursorKind == cursorKind) return;

        _lastCursorKind = cursorKind;
        _windowBackend.SetCursor(WindowId, cursorKind);
    }

    private static CursorKind MapCursorType(Cursor? cursor)
    {
        if (cursor is null) return CursorKind.Default;

        return cursor.CursorType switch
        {
            CursorType.None => CursorKind.None,
            CursorType.No => CursorKind.No,
            CursorType.Arrow => CursorKind.Arrow,
            CursorType.AppStarting => CursorKind.Arrow,
            CursorType.Cross => CursorKind.Cross,
            CursorType.Help => CursorKind.Arrow,
            CursorType.IBeam => CursorKind.IBeam,
            CursorType.SizeAll => CursorKind.SizeAll,
            CursorType.SizeNESW => CursorKind.SizeNESW,
            CursorType.SizeNS => CursorKind.SizeNS,
            CursorType.SizeNWSE => CursorKind.SizeNWSE,
            CursorType.SizeWE => CursorKind.SizeWE,
            CursorType.UpArrow => CursorKind.Arrow,
            CursorType.Wait => CursorKind.Wait,
            CursorType.Hand => CursorKind.Hand,
            CursorType.ScrollNS => CursorKind.SizeNS,
            CursorType.ScrollWE => CursorKind.SizeWE,
            CursorType.ScrollAll => CursorKind.SizeAll,
            _ => CursorKind.Default
        };
    }

    private void CheckNotDisposed()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
    }

    private sealed class VeloraMouseInputProvider : IMouseInputProvider, IDisposable
    {
        private readonly VeloraPresentationSource _source;
        private bool _isCaptured;
        private InputProviderSite? _site;

        public VeloraMouseInputProvider(VeloraPresentationSource source)
        {
            _source = source;
            _site = InputManager.Current.RegisterInputProvider(this);
        }

        public void Dispose()
        {
            _isCaptured = false;
            _site?.Dispose();
            _site = null;
        }

        public bool ProvidesInputForRootVisual(Visual v)
        {
            return _source._rootVisual == v;
        }

        public void NotifyDeactivate()
        {
            _isCaptured = false;
        }

        public bool SetCursor(Cursor? cursor)
        {
            if (_source._isDisposed) return false;

            _source.SetPlatformCursor(MapCursorType(cursor));
            return true;
        }

        public bool CaptureMouse()
        {
            if (_source._isDisposed) return false;

            _isCaptured = true;
            return true;
        }

        public void ReleaseMouseCapture()
        {
            if (!_isCaptured) return;

            _isCaptured = false;
            _site?.ReportInput(new RawMouseInputReport(InputMode.Foreground, Environment.TickCount, _source,
                RawMouseActions.CancelCapture, 0, 0, 0, IntPtr.Zero));
        }

        public int GetIntermediatePoints(IInputElement relativeTo, Point[] points)
        {
            return -1;
        }

        public void ClearCaptureFlag()
        {
            _isCaptured = false;
        }

        public void Deactivate()
        {
            _isCaptured = false;
            _site?.ReportInput(new RawMouseInputReport(InputMode.Foreground, Environment.TickCount, _source,
                RawMouseActions.Deactivate, 0, 0, 0, IntPtr.Zero));
        }

        public void Report(RawMouseActions actions, int x, int y, int wheel, int timestamp)
        {
            var report = new RawMouseInputReport(InputMode.Foreground, timestamp, _source, actions, x, y, wheel,
                IntPtr.Zero);
            _site?.ReportInput(report);
        }
    }

    private sealed class VeloraKeyboardInputProvider : IKeyboardInputProvider, IDisposable
    {
        private readonly VeloraPresentationSource _source;
        private InputProviderSite? _site;

        public VeloraKeyboardInputProvider(VeloraPresentationSource source)
        {
            _source = source;
            _site = InputManager.Current.RegisterInputProvider(this);
        }

        public void Dispose()
        {
            _site?.Dispose();
            _site = null;
        }

        public bool ProvidesInputForRootVisual(Visual v)
        {
            return _source._rootVisual == v;
        }

        public void NotifyDeactivate()
        {
            if (Keyboard.PrimaryDevice is Win32KeyboardDevice kbDevice) kbDevice.ClearVeloraKeyState();
        }

        public bool AcquireFocus(bool checkOnly)
        {
            return !_source._isDisposed;
        }

        public void Activate()
        {
            _site?.ReportInput(new RawKeyboardInputReport(_source, InputMode.Foreground, Environment.TickCount,
                RawKeyboardActions.Activate, 0, false, false, 0, IntPtr.Zero));
        }

        public void Deactivate()
        {
            NotifyDeactivate();
            _site?.ReportInput(new RawKeyboardInputReport(_source, InputMode.Foreground, Environment.TickCount,
                RawKeyboardActions.Deactivate, 0, false, false, 0, IntPtr.Zero));
        }

        public void Report(RawKeyboardActions actions, int scanCode, bool isExtendedKey, bool isSystemKey,
            int virtualKey, int timestamp)
        {
            var report = new RawKeyboardInputReport(_source, InputMode.Foreground, timestamp, actions, scanCode,
                isExtendedKey, isSystemKey, virtualKey, IntPtr.Zero);
            _site?.ReportInput(report);
        }

        public void ReportText(RawTextInputReport report)
        {
            _site?.ReportInput(report);
        }
    }
}

#endif
