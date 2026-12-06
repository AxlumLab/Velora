// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Media;

namespace MS.Internal.AppModel;

internal static class NavigationHelper
{
    internal static Visual FindRootViewer(ContentControl navigator, string contentPresenterName)
    {
        var content = navigator.Content;
        if (content is null or Visual)
            return content as Visual;

        ContentPresenter cp = null;
        if (navigator.Template != null)
            cp = (ContentPresenter)navigator.Template.FindName(contentPresenterName, navigator);

        // If null, either <contentPresenterName> is not defined in the current template or the template 
        // has not been applied yet. 
        if (cp == null || cp.InternalVisualChildrenCount == 0 /*Layout not done yet*/)
            return null;
        var v = cp.InternalGetVisualChild(0);
        return v;
    }
}