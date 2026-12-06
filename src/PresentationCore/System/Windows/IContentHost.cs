// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;

namespace System.Windows;

public interface IContentHost
{
    IEnumerator<IInputElement> HostedElements { get; }

    IInputElement InputHitTest(Point point);

    ReadOnlyCollection<Rect> GetRectangles(ContentElement child);

    void OnChildDesiredSizeChanged(UIElement child);
}