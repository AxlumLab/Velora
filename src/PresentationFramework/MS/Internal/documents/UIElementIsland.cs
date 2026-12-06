// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: UIElement layout island.
//

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
// ReadOnlyCollection<T>
// UIElement

// Visual

namespace MS.Internal.Documents;

internal class UIElementIsland : ContainerVisual, IContentHost, IDisposable
{
    private bool _layoutInProgress; // Whether layout is in progress.


    internal UIElementIsland(UIElement child)
    {
        SetFlags(true, VisualFlags.IsLayoutIslandRoot);
        Root = child;

        if (Root != null)
        {
            // Disconnect visual from its old parent, if necessary.
            if (VisualTreeHelper.GetParent(Root) is Visual currentParent)
            {
                Invariant.Assert(currentParent is UIElementIsland, "Parent should always be a UIElementIsland.");
                ((UIElementIsland)currentParent).Dispose();
            }

            // Notify the Visual layer that a new child appeared.
            Children.Add(Root);
        }
    }


    internal UIElement Root { get; private set; }


    IInputElement IContentHost.InputHitTest(Point point)
    {
        // UIElementIsland only hosts UIElements, which can be found by the
        // normal hit-testing logic, so we don't need to provide our own
        // hit-testing implementation.
        return null;
    }

    ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child)
    {
        return [];
    }

    IEnumerator<IInputElement> IContentHost.HostedElements
    {
        get
        {
            List<IInputElement> hostedElements = new();
            if (Root != null) hostedElements.Add(Root);
            return hostedElements.GetEnumerator();
        }
    }

    void IContentHost.OnChildDesiredSizeChanged(UIElement child)
    {
        Invariant.Assert(child == Root);
        if (!_layoutInProgress && DesiredSizeChanged != null)
            DesiredSizeChanged(this, new DesiredSizeChangedEventArgs(child));
    }


    public void Dispose()
    {
        if (Root != null)
        {
            Children.Clear();
            Root = null;
        }

        GC.SuppressFinalize(this);
    }


    internal Size DoLayout(Size availableSize, bool horizontalAutoSize, bool verticalAutoSize)
    {
        Size islandSize = new();
        if (Root != null)
        {
            // Get FlowDirection from logical parent and set it on UIElemntIsland
            // to get layout mirroring provided by the layout system.
            if (Root is FrameworkElement && ((FrameworkElement)Root).Parent != null)
                SetValue(FrameworkElement.FlowDirectionProperty,
                    ((FrameworkElement)Root).Parent.GetValue(FrameworkElement.FlowDirectionProperty));

            try
            {
                _layoutInProgress = true;

                // Measure UIElement
                Root.Measure(availableSize);

                // Arrange UIElement
                islandSize.Width = horizontalAutoSize ? Root.DesiredSize.Width : availableSize.Width;
                islandSize.Height = verticalAutoSize ? Root.DesiredSize.Height : availableSize.Height;
                Root.Arrange(new Rect(islandSize));
            }
            finally
            {
                _layoutInProgress = false;
            }
        }

        return islandSize;
    }


    internal event DesiredSizeChangedEventHandler DesiredSizeChanged;
}

internal delegate void DesiredSizeChangedEventHandler(object sender, DesiredSizeChangedEventArgs e);

internal class DesiredSizeChangedEventArgs : EventArgs
{
    internal DesiredSizeChangedEventArgs(UIElement child)
    {
        Child = child;
    }

    internal UIElement Child { get; }
}