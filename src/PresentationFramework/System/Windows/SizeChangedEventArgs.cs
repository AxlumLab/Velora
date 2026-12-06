// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public class SizeChangedEventArgs : RoutedEventArgs
{
    private static readonly byte _widthChangedBit = 0x1;
    private static readonly byte _heightChangedBit = 0x2;
    private readonly byte _bits;
    private readonly UIElement _element;

    internal SizeChangedEventArgs(UIElement element, SizeChangedInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(element);
        _element = element;
        PreviousSize = info.PreviousSize;
        if (info.WidthChanged) _bits |= _widthChangedBit;
        if (info.HeightChanged) _bits |= _heightChangedBit;
    }

    public Size PreviousSize { get; }

    public Size NewSize => _element.RenderSize;

    public bool WidthChanged => (_bits & _widthChangedBit) != 0;

    public bool HeightChanged => (_bits & _heightChangedBit) != 0;

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (SizeChangedEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}