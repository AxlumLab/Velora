// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Media;
using MS.Internal.PresentationCore;
using MS.Win32;

namespace MS.Internal.Automation;

// static class providing utility information for working with WCP elements
internal class ElementUtil
{
    // static class, so use private ctor
    private ElementUtil()
    {
    }


    internal static Visual GetParent(Visual el)
    {
        return VisualTreeHelper.GetParent(el) as Visual;
    }

    internal static Visual GetFirstChild(Visual el)
    {
        if (el == null) return null;

        return FindVisibleSibling(el, 0, true);
    }

    internal static Visual GetLastChild(Visual el)
    {
        if (el == null) return null;

        return FindVisibleSibling(el, el.InternalVisualChildrenCount - 1, false);
    }

    // Warning: Method is O(N). See FindVisibleSibling function for more information.
    internal static Visual GetNextSibling(Visual el)
    {
        // To get next/previous sibling, have to find out where we
        // are in our parent's children collection (ie. our siblings)
        // If parent is null, we're at root, so have no siblings
        if (VisualTreeHelper.GetParent(el) is not Visual parent) return null;
        return FindVisibleSibling(parent, el, true);
    }

    // Warning: Method is O(N). See FindVisibleSibling function for more information.
    internal static Visual GetPreviousSibling(Visual el)
    {
        // To get next/previous sibling, have to find out where we
        // are in our parent's children collection (ie. our siblings)
        // If parent is null, we're at root, so have no siblings
        if (VisualTreeHelper.GetParent(el) is not Visual parent) return null;

        return FindVisibleSibling(parent, el, false);
    }

    internal static Visual GetRoot(Visual el)
    {
        // Keep moving up parent chain till we reach the top...
        var scan = el;
        for (;;)
        {
            if (VisualTreeHelper.GetParent(scan) is not Visual test)
                break;
            scan = test;
        }

        return scan;
    }

    // Get bounding rectangle, in coords relative to root (not screen)
    internal static Rect GetLocalRect(UIElement element)
    {
        // Get top-most visual.
        var parent = GetRoot(element);

        // Get the points for the rectangle and transform them.
        var height = element.RenderSize.Height;
        var width = element.RenderSize.Width;
        Rect rect = new(0, 0, width, height);

        var g = element.TransformToAncestor(parent);
        return g.TransformBounds(rect);
    }

    // Get bounding rectangle, relative to screen
    internal static Rect GetScreenRect(IntPtr hwnd, UIElement el)
    {
        var rc = GetLocalRect(el);

        // Map from local to screen coords...
        NativeMethods.RECT rcWin32 = new((int)rc.Left, (int)rc.Top, (int)rc.Right, (int)rc.Bottom);
        try
        {
            SafeSecurityHelper.TransformLocalRectToScreen(new HandleRef(null, hwnd), ref rcWin32);
        }
        catch (Win32Exception)
        {
            return Rect.Empty;
        }

        rc = new Rect(rcWin32.left, rcWin32.top, rcWin32.right - rcWin32.left, rcWin32.bottom - rcWin32.top);

        return rc;
    }

    // Get element at given point (screen coords)
    internal static Visual GetElementFromPoint(IntPtr hwnd, Visual root, Point pointScreen)
    {
        var hwndSource = HwndSource.CriticalFromHwnd(hwnd);

        if (hwndSource == null)
            return null;

        var pointClient = PointUtil.ScreenToClient(pointScreen, hwndSource);
        var pointRoot = PointUtil.ClientToRoot(pointClient, hwndSource);
        var result = VisualTreeUtils.AsNearestPointHitTestResult(VisualTreeHelper.HitTest(root, pointRoot));
        var visual = result?.VisualHit;


        return visual;
    }

    // Ensures that an element is enabled; throws exception otherwise
    internal static void CheckEnabled(Visual visual)
    {
        if (visual is UIElement el && !el.IsEnabled) throw new ElementNotEnabledException();
    }

    internal static object Invoke(AutomationPeer peer, DispatcherOperationCallback work, object arg)
    {
        var dispatcher = peer.Dispatcher;

        // Null dispatcher likely means the visual is in bad shape!
        if (dispatcher == null) throw new ElementNotAvailableException();

        Exception remoteException = null;
        var completed = false;

        var retVal = dispatcher.Invoke(
            DispatcherPriority.Send,
            TimeSpan.FromMinutes(3),
            (DispatcherOperationCallback)delegate
            {
                try
                {
                    return work(arg);
                }
                catch (Exception e)
                {
                    remoteException = e;
                    return null;
                }
                catch //for non-CLS Compliant exceptions
                {
                    remoteException = null;
                    return null;
                }
                finally
                {
                    completed = true;
                }
            },
            null);

        if (completed)
        {
            if (remoteException != null) throw remoteException;
        }
        else
        {
            var dispatcherInShutdown = dispatcher.HasShutdownStarted;

            if (dispatcherInShutdown) throw new InvalidOperationException(SR.AutomationDispatcherShutdown);

            throw new TimeoutException(SR.AutomationTimeout);
        }

        return retVal;
    }


    // Potential enhancement: Consider Visual3Ds in this walk?
    //      Does this walk need to continue through the Visual3D tree once
    //      we have UIElement3D?
    private static Visual FindVisibleSibling(Visual parent, int start, bool searchForwards)
    {
        var index = start;
        var childrenCount = parent.InternalVisualChildrenCount;

        while (index >= 0 && index < childrenCount)
        {
            var sibling = parent.InternalGetVisualChild(index);

            // if its visible or something other than a UIElement keep it
            if (sibling is not UIElement || ((UIElement)sibling).Visibility == Visibility.Visible)
                return sibling;

            index += searchForwards ? 1 : -1;
        }

        return null;
    }

    // Potential enhancement - Consider Visual3Ds in this walk?
    //      Does this walk need to continue through the Visual3D tree once
    //      we have UIElement3D?
    //
    // WARNING: This method is O(N) and can therefore lead to O(N^2) algorithms.
    private static Visual FindVisibleSibling(Visual parent, Visual child, bool searchForwards)
    {
        //
        // First we figure out the index of the specified child Visual. This is why the runtime
        // of this method is O(n).

        var childrenCount = parent.InternalVisualChildrenCount;
        int childIndex;

        for (childIndex = 0; childIndex < childrenCount; childIndex++)
        {
            var current = parent.InternalGetVisualChild(childIndex);
            if (current == child)
                // Found the child.
                break;
        }

        //
        // Now that we have the child index, we can go and lookup the sibling.
        if (searchForwards)
            return FindVisibleSibling(parent, childIndex + 1,
                searchForwards); // (FindVisibleSibling can deal with out of range indices).
        return FindVisibleSibling(parent, childIndex - 1,
            searchForwards); // (FindVisibleSibling can deal with out of range indices).
    }


    // static class, so no private fields
}