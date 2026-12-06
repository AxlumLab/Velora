// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Spec: LayoutInformation class.doc

using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls.Primitives;

public static class LayoutInformation
{
    private static void CheckArgument(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
    }

    public static Rect GetLayoutSlot(FrameworkElement element)
    {
        CheckArgument(element);
        return element.PreviousArrangeRect;
    }

    public static Geometry GetLayoutClip(FrameworkElement element)
    {
        CheckArgument(element);
        return element.GetLayoutClipInternal();
    }

    public static UIElement GetLayoutExceptionElement(Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        UIElement e = null;
        var lm = ContextLayoutManager.From(dispatcher);

        if (lm != null)
            e = lm.GetLastExceptionElement();

        return e;
    }
}