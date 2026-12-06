// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Windows.Input;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Interop;

public struct HwndSourceParameters
{
    public HwndSourceParameters(string name) : this()
    {
        // Initialize some fields to useful default values
        _styleBits = NativeMethods.WS_VISIBLE;
        _styleBits |= NativeMethods.WS_CAPTION;
        _styleBits |= NativeMethods.WS_SYSMENU;
        _styleBits |= NativeMethods.WS_THICKFRAME;
        _styleBits |= NativeMethods.WS_MINIMIZEBOX;
        _styleBits |= NativeMethods.WS_MAXIMIZEBOX;
        _styleBits |= NativeMethods.WS_CLIPCHILDREN;

        // The Visual Manager has a hard time creating
        // a surface with zero pixels.
        _width = 1;
        _height = 1;

        PositionX = NativeMethods.CW_USEDEFAULT;
        PositionY = NativeMethods.CW_USEDEFAULT;

        WindowName = name;
    }

    public HwndSourceParameters(string name, int width, int height) : this(name)
    {
        Width = width;
        Height = height;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public int WindowClassStyle { get; set; }

    public int WindowStyle
    {
        get => _styleBits;

        set => _styleBits = value | NativeMethods.WS_CLIPCHILDREN;
    }

    public int ExtendedWindowStyle { get; set; }

    public void SetPosition(int x, int y)
    {
        PositionX = x;
        PositionY = y;
    }

    public int PositionX { get; set; }

    public int PositionY { get; set; }

    public void SetSize(int width, int height)
    {
        _width = width;
        _height = height;
        HasAssignedSize = true;
    }

    public int Width
    {
        get => _width;
        set
        {
            _width = value;
            HasAssignedSize = true;
        }
    }

    public int Height
    {
        get => _height;
        set
        {
            _height = value;
            HasAssignedSize = true;
        }
    }

    public bool HasAssignedSize { get; private set; }

    public string WindowName { get; set; }

    public IntPtr ParentWindow { get; set; }

    public HwndSourceHook HwndSourceHook { get; set; }

    public bool AdjustSizingForNonClientArea { get; set; }

    public bool TreatAncestorsAsNonClientArea { get; set; }

    public bool UsesPerPixelOpacity { get; set; }

    public bool UsesPerPixelTransparency { get; set; }

    public RestoreFocusMode RestoreFocusMode
    {
        get => _restoreFocusMode ?? Keyboard.DefaultRestoreFocusMode;
        set => _restoreFocusMode = value;
    }

    public bool AcquireHwndFocusInMenuMode
    {
        get => _acquireHwndFocusInMenuMode ?? HwndSource.DefaultAcquireHwndFocusInMenuMode;
        set => _acquireHwndFocusInMenuMode = value;
    }

    public bool TreatAsInputRoot
    {
        get => _treatAsInputRoot ?? ((uint)_styleBits & NativeMethods.WS_CHILD) == 0;
        set => _treatAsInputRoot = value;
    }

    internal bool EffectivePerPixelOpacity
    {
        get
        {
            if (UsesPerPixelTransparency)
            {
                // Applications aware of the new property should not set the old one too
                if (UsesPerPixelOpacity) throw new InvalidOperationException(SR.UsesPerPixelOpacityIsObsolete);

                // If not running on Windows 8, we must clear the parameter for child windows
                return PlatformSupportsTransparentChildWindows || (WindowStyle & NativeMethods.WS_CHILD) == 0;
            }

            // Application does not want transparency or else uses old API
            // In the second case, we do not support WS_CHILD
            return UsesPerPixelOpacity && (WindowStyle & NativeMethods.WS_CHILD) == 0;
        }
    }

    public static bool operator ==(HwndSourceParameters a, HwndSourceParameters b)
    {
        return a.Equals(b);
    }

    public static bool operator !=(HwndSourceParameters a, HwndSourceParameters b)
    {
        return !a.Equals(b);
    }

    public override bool Equals(object obj)
    {
        if (obj == null) return false;

        return Equals((HwndSourceParameters)obj);
    }

    public bool Equals(HwndSourceParameters obj)
    {
        return WindowClassStyle == obj.WindowClassStyle
               && _styleBits == obj._styleBits
               && ExtendedWindowStyle == obj.ExtendedWindowStyle
               && PositionX == obj.PositionX
               && PositionY == obj.PositionY
               && _width == obj._width
               && _height == obj._height
               && WindowName == obj.WindowName
               && ParentWindow == obj.ParentWindow
               && HwndSourceHook == obj.HwndSourceHook
               && AdjustSizingForNonClientArea == obj.AdjustSizingForNonClientArea
               && HasAssignedSize == obj.HasAssignedSize
               // && (this._colorKey == obj._colorKey)
               // && (this._opacity == obj._opacity)
               // && (this._opacitySpecified == obj._opacitySpecified)
               && UsesPerPixelOpacity == obj.UsesPerPixelOpacity
               && UsesPerPixelTransparency == obj.UsesPerPixelTransparency;
    }

    private int _styleBits;
    private int _width;
    private int _height;

    // private Nullable<Color> _colorKey;
    // private double _opacity;
    // private bool _opacitySpecified; // default value for opacity needs to be 1.0
    private bool? _treatAsInputRoot;
    private RestoreFocusMode? _restoreFocusMode;
    private bool? _acquireHwndFocusInMenuMode;

    internal static bool PlatformSupportsTransparentChildWindows { get; private set; } = Utilities.IsOSWindows8OrNewer;

    internal static void SetPlatformSupportsTransparentChildWindowsForTestingOnly(bool value)
    {
        if (ReflectionUtils.GetAssemblyPartialName(Assembly.GetEntryAssembly())
            .Equals("drthwndsource", StringComparison.CurrentCultureIgnoreCase))
            PlatformSupportsTransparentChildWindows = value;
    }
}