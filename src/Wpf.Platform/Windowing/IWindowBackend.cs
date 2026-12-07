using Wpf.Platform.Input;

namespace Wpf.Platform.Windowing;

public readonly record struct WindowId(ulong Value);

public enum CursorKind : uint
{
    Default = 0,
    Arrow = 1,
    Hand = 2,
    IBeam = 3,
    Wait = 4,
    Cross = 5,
    SizeNS = 6,
    SizeWE = 7,
    SizeNWSE = 8,
    SizeNESW = 9,
    SizeAll = 10,
    No = 11,
    None = 12
}

public readonly record struct WindowCreateOptions(
    string Title,
    int Width,
    int Height,
    bool Resizable = true,
    bool Transparent = false,
    bool Decorated = true);

public readonly record struct WindowMetrics(
    int PhysicalWidth,
    int PhysicalHeight,
    float DpiScaleX,
    float DpiScaleY);

public interface IWindowEventSink
{
    void OnResized(WindowId window, WindowMetrics metrics);
    void OnCloseRequested(WindowId window);
    void OnFocusChanged(WindowId window, bool focused);
    void OnPointerEvent(WindowId window, in PointerInputEvent e);
    void OnKeyEvent(WindowId window, in KeyInputEvent e);
    void OnTextInput(WindowId window, string text);
    void OnRedrawRequested(WindowId window);
    // Minimized/occluded surfaces retain their last valid dimensions.
    void OnRenderabilityChanged(WindowId window, bool canRender) { }
}

public interface IWindowBackend
{
    WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink);
    void DestroyWindow(WindowId window);
    void SetTitle(WindowId window, string title);
    void SetSize(WindowId window, int logicalWidth, int logicalHeight);
    void Show(WindowId window);
    void Hide(WindowId window);
    void RequestRedraw(WindowId window);
    void SetCursor(WindowId window, CursorKind cursor);
    WindowMetrics GetMetrics(WindowId window);
}