// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class CleanUpVirtualizedItemEventArgs : RoutedEventArgs
{
    public CleanUpVirtualizedItemEventArgs(object value, UIElement element)
        : base(VirtualizingStackPanel.CleanUpVirtualizedItemEvent)
    {
        Value = value;
        UIElement = element;
    }

    public object Value { get; }

    public UIElement UIElement { get; }

    public bool Cancel { get; set; }
}

public delegate void CleanUpVirtualizedItemEventHandler(object sender, CleanUpVirtualizedItemEventArgs e);