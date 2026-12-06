// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Navigation;

//
// Description:
//      Implements the help class of FixedHyperLink. 
//

namespace System.Windows.Documents;

internal interface IFixedNavigate
{
    UIElement FindElementByID(string elementID, out FixedPage rootFixedPage);

    void NavigateAsync(string elementID);
}

internal static class FixedHyperLink
{
    public static void OnNavigationServiceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FixedDocument fixedContent)
        {
            var oldService = (NavigationService)e.OldValue;
            var newService = (NavigationService)e.NewValue;

            oldService?.FragmentNavigation -= FragmentHandler;
            newService?.FragmentNavigation += FragmentHandler;
        }
    }

    internal static void FragmentHandler(object sender, FragmentNavigationEventArgs e)
    {
        if (sender is NavigationService ns)
        {
            var fragment = e.Fragment;

            if (ns.Content is IFixedNavigate fixedNavigate)
            {
                fixedNavigate.NavigateAsync(e.Fragment);
                e.Handled = true;
            }
        }
    }

    internal static void NavigateToElement(object ElementHost, string elementID)
    {
        FrameworkElement targetElement = null;

        targetElement =
            ((IFixedNavigate)ElementHost).FindElementByID(elementID, out var rootFixedPage) as FrameworkElement;

        if (targetElement != null)
        {
            if (targetElement is FixedPage)
                //
                // For fixedpage, we only need to scroll to page position.
                //
                targetElement.BringIntoView();
            else
                //Just passing in raw rect of targetElement.  Let DocumentViewer/Grid handle transforms
                targetElement.BringIntoView(targetElement.VisualContentBounds);
        }
    }
}