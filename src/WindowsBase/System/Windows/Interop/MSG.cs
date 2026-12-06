// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace System.Windows.Interop;

[SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly")]
[SuppressMessage("Microsoft.Naming", "CA1705:LongAcronymsShouldBePascalCased")]
[SuppressMessage("Microsoft.Performance", "CA1815:OverrideEqualsAndOperatorEqualsOnValueTypes")]
[StructLayout(LayoutKind.Sequential)]
[Serializable]
public struct MSG
{
    internal MSG(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, int time, int pt_x, int pt_y)
    {
        _hwnd = hwnd;
        _message = message;
        _wParam = wParam;
        _lParam = lParam;
        _time = time;
        _pt_x = pt_x;
        _pt_y = pt_y;
    }

    //
    // Public Properties:
    //

    [SuppressMessage("Microsoft.Design", "CA1051:DoNotDeclareVisibleInstanceFields")]
    [SuppressMessage("Microsoft.Reliability", "CA2006:UseSafeHandleToEncapsulateNativeResources")]
    public IntPtr hwnd
    {
        get => _hwnd;
        set => _hwnd = value;
    }

    public int message
    {
        get => _message;
        set => _message = value;
    }

    [SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly")]
    [SuppressMessage("Microsoft.Reliability", "CA2006:UseSafeHandleToEncapsulateNativeResources")]
    public IntPtr wParam
    {
        get => _wParam;
        set => _wParam = value;
    }

    [SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly")]
    [SuppressMessage("Microsoft.Reliability", "CA2006:UseSafeHandleToEncapsulateNativeResources")]
    public IntPtr lParam
    {
        get => _lParam;
        set => _lParam = value;
    }

    public int time
    {
        get => _time;
        set => _time = value;
    }

    // In the original Win32, pt was a by-Value POINT structure
    [SuppressMessage("Microsoft.Naming", "CA1706:ShortAcronymsShouldBeUpperCased")]
    [SuppressMessage("Microsoft.Naming", "CA1707:IdentifiersShouldNotContainUnderscores")]
    public int pt_x
    {
        get => _pt_x;
        set => _pt_x = value;
    }

    [SuppressMessage("Microsoft.Naming", "CA1706:ShortAcronymsShouldBeUpperCased")]
    [SuppressMessage("Microsoft.Naming", "CA1707:IdentifiersShouldNotContainUnderscores")]
    public int pt_y
    {
        get => _pt_y;
        set => _pt_y = value;
    }

    //
    // Internal data:
    // - do not alter the number, order or size of ANY of this members!
    // - they must agree EXACTLY with the native Win32 MSG structure

    private IntPtr _hwnd;

    private int _message;

    private IntPtr _wParam;

    private IntPtr _lParam;

    private int _time;

    private int _pt_x;

    private int _pt_y;
}