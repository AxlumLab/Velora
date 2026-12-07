using System.Runtime.InteropServices;

namespace Wpf.Backend.Impeller.Interop;

public enum WpfResult
{
    Ok = 0,
    NotImplemented = 1,
    InvalidArgument = 2,
    InvalidHandle = 3,
    BackendError = 4,
    BufferTooSmall = 5
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeColorF
{
    public float R;
    public float G;
    public float B;
    public float A;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativePointF
{
    public float X;
    public float Y;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeRectF
{
    public float X;
    public float Y;
    public float Width;
    public float Height;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeRoundedRectF
{
    public NativeRectF Rect;
    public float TopLeftX;
    public float TopLeftY;
    public float TopRightX;
    public float TopRightY;
    public float BottomRightX;
    public float BottomRightY;
    public float BottomLeftX;
    public float BottomLeftY;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeMatrix3x2F
{
    public float M11;
    public float M12;
    public float M21;
    public float M22;
    public float M31;
    public float M32;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativePaintDesc
{
    public NativeColorF Color;
    public uint Style;
    public float StrokeWidth;
    public uint BlendMode;
    public byte AntiAlias;
    private byte _pad0;
    private byte _pad1;
    private byte _pad2;
    public uint StrokeCap;
    public uint StrokeJoin;
    public float MiterLimit;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeWindowMetrics
{
    public int PhysicalWidth;
    public int PhysicalHeight;
    public float DpiScaleX;
    public float DpiScaleY;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeFontMetrics
{
    public float Ascent;
    public float Descent;
    public float LineGap;
    public float CapHeight;
    public float XHeight;
    public ushort UnitsPerEm;
    private ushort _pad0;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativePositionedGlyph
{
    public uint GlyphId;
    public float AdvanceX;
    public float OffsetX;
    public float OffsetY;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeShapedGlyph
{
    public ulong FontFaceId;
    public uint GlyphId;
    private uint _pad0;
    public float AdvanceX;
    public float OffsetX;
    public float OffsetY;
    private uint _pad1;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeImageInfo
{
    public int PixelWidth;
    public int PixelHeight;
    public uint StrideBytes;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativePointerInputEvent
{
    public uint Kind;
    public uint Button;
    public float X;
    public float Y;
    public float WheelDeltaX;
    public float WheelDeltaY;
    public uint Modifiers;
    private uint _pad0;
    public ulong TimestampMs;
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeKeyInputEvent
{
    public uint Kind;
    public uint VirtualKeyCode;
    public uint ScanCode;
    public byte IsRepeat;
    private byte _pad0;
    private byte _pad1;
    private byte _pad2;
    public uint Modifiers;
    private uint _pad3;
    public ulong TimestampMs;
}

[StructLayout(LayoutKind.Sequential)]
public unsafe struct NativeWindowCallbacks
{
    public nint UserData;
    public delegate* unmanaged[Cdecl]<nint, ulong, NativeWindowMetrics, void> OnResized;
    public delegate* unmanaged[Cdecl]<nint, ulong, void> OnCloseRequested;
    public delegate* unmanaged[Cdecl]<nint, ulong, byte, void> OnFocusChanged;
    public delegate* unmanaged[Cdecl]<nint, ulong, NativePointerInputEvent, void> OnPointerEvent;
    public delegate* unmanaged[Cdecl]<nint, ulong, NativeKeyInputEvent, void> OnKeyEvent;
    public delegate* unmanaged[Cdecl]<nint, ulong, byte*, nuint, void> OnTextInput;
    public delegate* unmanaged[Cdecl]<nint, ulong, void> OnRedrawRequested;
}