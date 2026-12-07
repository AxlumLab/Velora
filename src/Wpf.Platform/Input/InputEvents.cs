namespace Wpf.Platform.Input;

public enum PointerEventKind : uint
{
    Moved = 0,
    ButtonDown = 1,
    ButtonUp = 2,
    Wheel = 3,
    Entered = 4,
    Exited = 5
}

public enum PointerButton : uint
{
    None = 0,
    Left = 1,
    Right = 2,
    Middle = 3,
    XButton1 = 4,
    XButton2 = 5
}

[Flags]
public enum KeyModifiers : uint
{
    None = 0,
    Shift = 1 << 0,
    Control = 1 << 1,
    Alt = 1 << 2,
    Super = 1 << 3
}

/// <summary>
/// Platform-neutral pointer input event.
/// <para><see cref="X"/> and <see cref="Y"/> are in logical DIPs (device-independent pixels).</para>
/// <para><see cref="WheelDeltaX"/> and <see cref="WheelDeltaY"/> are in scroll lines.</para>
/// </summary>
public readonly record struct PointerInputEvent(
    PointerEventKind Kind,
    PointerButton Button,
    float X,
    float Y,
    float WheelDeltaX,
    float WheelDeltaY,
    KeyModifiers Modifiers,
    ulong TimestampMs);

public enum KeyEventKind : uint
{
    Down = 0,
    Up = 1
}

public readonly record struct KeyInputEvent(
    KeyEventKind Kind,
    uint VirtualKeyCode,
    uint ScanCode,
    bool IsRepeat,
    KeyModifiers Modifiers,
    ulong TimestampMs);