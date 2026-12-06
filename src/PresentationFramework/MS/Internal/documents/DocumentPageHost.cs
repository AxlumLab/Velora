// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Provides a view port for a page of content for a DocumentPage.
//

using System.Windows;
using System.Windows.Media;
// UIElement

// Visual

namespace MS.Internal.Documents;

internal class DocumentPageHost : FrameworkElement
{
    internal Point CachedOffset;


    private Visual _pageVisual;


    internal Visual PageVisual
    {
        get => _pageVisual;
        set
        {
            ContainerVisual pageVisualHost;
            if (_pageVisual != null)
            {
                pageVisualHost = VisualTreeHelper.GetParent(_pageVisual) as ContainerVisual;
                Invariant.Assert(pageVisualHost != null);
                pageVisualHost.Children.Clear();
                RemoveVisualChild(pageVisualHost);
            }

            _pageVisual = value;
            if (_pageVisual != null)
            {
                pageVisualHost = new ContainerVisual();
                AddVisualChild(pageVisualHost);
                pageVisualHost.Children.Add(_pageVisual);
                pageVisualHost.SetValue(FlowDirectionProperty, FlowDirection.LeftToRight);
            }
        }
    }

    protected override int VisualChildrenCount => _pageVisual != null ? 1 : 0;

    internal static void DisconnectPageVisual(Visual pageVisual)
    {
        // There might be a case where a visual associated with a page was 
        // inserted to a visual tree before. It got removed later, but GC did not
        // destroy its parent yet. To workaround this case always check for the parent
        // of page visual and disconnect it, when necessary.
        if (VisualTreeHelper.GetParent(pageVisual) is Visual currentParent)
        {
            if (currentParent is not ContainerVisual pageVisualHost)
                throw new ArgumentException(SR.DocumentPageView_ParentNotDocumentPageHost, nameof(pageVisual));
            if (VisualTreeHelper.GetParent(pageVisualHost) is not DocumentPageHost docPageHost)
                throw new ArgumentException(SR.DocumentPageView_ParentNotDocumentPageHost, nameof(pageVisual));
            docPageHost.PageVisual = null;
        }
    }


    protected override Visual GetVisualChild(int index)
    {
        if (index != 0 || _pageVisual == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return VisualTreeHelper.GetParent(_pageVisual) as Visual;
    }
}