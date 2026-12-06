// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public delegate void ScrollChangedEventHandler(object sender, ScrollChangedEventArgs e);

public class ScrollChangedEventArgs : RoutedEventArgs
{
    private Size _extent;
    private Vector _extentChange;


    // Current scroll data
    private Vector _offset;
    private Vector _offsetChange;
    private Size _viewport;
    private Vector _viewportChange;


    internal ScrollChangedEventArgs(Vector offset, Vector offsetChange, Size extent, Vector extentChange, Size viewport,
        Vector viewportChange)
    {
        _offset = offset;
        _offsetChange = offsetChange;
        _extent = extent;
        _extentChange = extentChange;
        _viewport = viewport;
        _viewportChange = viewportChange;
    }


    public double HorizontalOffset => _offset.X;

    public double VerticalOffset => _offset.Y;

    public double HorizontalChange => _offsetChange.X;

    public double VerticalChange => _offsetChange.Y;

    public double ViewportWidth => _viewport.Width;

    public double ViewportHeight => _viewport.Height;

    public double ViewportWidthChange => _viewportChange.X;

    public double ViewportHeightChange => _viewportChange.Y;

    public double ExtentWidth => _extent.Width;

    public double ExtentHeight => _extent.Height;

    public double ExtentWidthChange => _extentChange.X;

    public double ExtentHeightChange => _extentChange.Y;


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (ScrollChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}