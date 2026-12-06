// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public class SizeChangedInfo
{
    internal SizeChangedInfo Next;

    public SizeChangedInfo(UIElement element, Size previousSize, bool widthChanged, bool heightChanged)
    {
        Element = element;
        PreviousSize = previousSize;
        WidthChanged = widthChanged;
        HeightChanged = heightChanged;
    }

    public Size PreviousSize { get; }

    public Size NewSize => Element.RenderSize;

    public bool WidthChanged { get; private set; }

    public bool HeightChanged { get; private set; }

    internal UIElement Element { get; }

    //this method is used by UIElement to "accumulate" several cosequitive layout updates
    //into the single args object cahced on UIElement. Since the SizeChanged is deferred event,
    //there could be several size changes before it will actually fire.
    internal void Update(bool widthChanged, bool heightChanged)
    {
        WidthChanged |= widthChanged;
        HeightChanged |= heightChanged;
    }
}