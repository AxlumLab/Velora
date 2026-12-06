// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the IScrollInfo interface.
//              Spec:  Virtualization in Layout.doc
//

using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

public interface IScrollInfo
{
    bool CanVerticallyScroll { get; set; }

    bool CanHorizontallyScroll { get; set; }

    double ExtentWidth { get; }

    double ExtentHeight { get; }

    double ViewportWidth { get; }

    double ViewportHeight { get; }

    double HorizontalOffset { get; }

    double VerticalOffset { get; }

    ScrollViewer ScrollOwner { get; set; }


    void LineUp();

    void LineDown();

    void LineLeft();

    void LineRight();


    void PageUp();

    void PageDown();

    void PageLeft();

    void PageRight();


    void MouseWheelUp();

    void MouseWheelDown();

    void MouseWheelLeft();

    void MouseWheelRight();

    void SetHorizontalOffset(double offset);

    void SetVerticalOffset(double offset);

    Rect MakeVisible(Visual visual, Rect rectangle);
}