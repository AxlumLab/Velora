// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Win32;

#if PRESENTATION_CORE
#else
#error There is an attempt to use this class from an unexpected assembly.
#endif

namespace MS.Internal;

internal static class PointUtil
{
    public static Point ClientToRoot(Point point, PresentationSource presentationSource)
    {
        return TryClientToRoot(point, presentationSource, true, out var success);
    }

    public static Point TryClientToRoot(Point point, PresentationSource presentationSource, bool throwOnError,
        out bool success)
    {
        // Only do if we allow throwing on error or have a valid PresentationSource and CompositionTarget.
        if (throwOnError || (presentationSource != null && presentationSource.CompositionTarget != null &&
                             !presentationSource.CompositionTarget.IsDisposed))
        {
            // Convert from pixels into measure units.
            point = presentationSource.CompositionTarget.TransformFromDevice.Transform(point);

            // REVIEW:
            // We need to include the root element's transform until the MIL
            // team fixes their APIs to do this.
            point = TryApplyVisualTransform(point, presentationSource.RootVisual, true, throwOnError, out success);
        }
        else
        {
            success = false;
            return new Point(0, 0);
        }

        return point;
    }

    public static Point RootToClient(Point point, PresentationSource presentationSource)
    {
        // REVIEW:
        // We need to include the root element's transform until the MIL
        // team fixes their APIs to do this.
        point = ApplyVisualTransform(point, presentationSource.RootVisual, false);

        // Convert from measure units into pixels.
        point = presentationSource.CompositionTarget.TransformToDevice.Transform(point);

        return point;
    }

    public static Point ApplyVisualTransform(Point point, Visual v, bool inverse)
    {
        return TryApplyVisualTransform(point, v, inverse, true, out var success);
    }

    public static Point TryApplyVisualTransform(Point point, Visual v, bool inverse, bool throwOnError,
        out bool success)
    {
        success = true;

        // Notes:
        // 1) First of all the MIL should provide a way of transforming
        //    a point from the window to the root element.
        // 2) A visual can currently have two properties that affect
        //    its coordinate space:
        //    A) Transform - any matrix
        //    B) Offset - a simpification for just a 2D offset.
        // 3) In the future a Visual may have other properties that
        //    affect its coordinate space, which is why the MIL should
        //    provide this API in the first place.
        //
        // The following code was copied from the MIL's TransformToAncestor
        // method on 12/16/2005.
        //
        if (v != null)
        {
            var m = GetVisualTransform(v);

            if (inverse)
            {
                if (throwOnError || m.HasInverse)
                {
                    m.Invert();
                }
                else
                {
                    success = false;
                    return new Point(0, 0);
                }
            }

            point = m.Transform(point);
        }

        return point;
    }

    internal static Matrix GetVisualTransform(Visual v)
    {
        if (v != null)
        {
            var m = Matrix.Identity;

            var transform = VisualTreeHelper.GetTransform(v);
            if (transform != null)
            {
                var cm = transform.Value;
                m = Matrix.Multiply(m, cm);
            }

            var offset = VisualTreeHelper.GetOffset(v);
            m.Translate(offset.X, offset.Y);

            return m;
        }

        return Matrix.Identity;
    }

    public static Point ClientToScreen(Point pointClient, PresentationSource presentationSource)
    {
#if WPF_XPLAT
        if (presentationSource is VeloraPresentationSource xplatSource)
            return new Point(
                pointClient.X + xplatSource.ScreenOrigin.X,
                pointClient.Y + xplatSource.ScreenOrigin.Y);
#endif
        // For now we only know how to use HwndSource.
        if (presentationSource is not HwndSource inputSource) return pointClient;
        HandleRef handleRef = new(inputSource, inputSource.Handle);

        var ptClient = FromPoint(pointClient);
        var ptClientRTLAdjusted = AdjustForRightToLeft(ptClient, handleRef);

        UnsafeNativeMethods.ClientToScreen(handleRef, ref ptClientRTLAdjusted);

        return ToPoint(ptClientRTLAdjusted);
    }

    internal static Point ScreenToClient(Point pointScreen, PresentationSource presentationSource)
    {
#if WPF_XPLAT
        if (presentationSource is VeloraPresentationSource xplatSource)
            return new Point(
                pointScreen.X - xplatSource.ScreenOrigin.X,
                pointScreen.Y - xplatSource.ScreenOrigin.Y);
#endif
        // For now we only know how to use HwndSource.
        if (presentationSource is not HwndSource inputSource) return pointScreen;

        HandleRef handleRef = new(inputSource, inputSource.Handle);

        var ptClient = FromPoint(pointScreen);

        SafeNativeMethods.ScreenToClient(handleRef, ref ptClient);

        ptClient = AdjustForRightToLeft(ptClient, handleRef);

        return ToPoint(ptClient);
    }

    internal static Rect ElementToRoot(Rect rectElement, Visual element, PresentationSource presentationSource)
    {
        var transformElementToRoot = element.TransformToAncestor(presentationSource.RootVisual);
        var rectRoot = transformElementToRoot.TransformBounds(rectElement);

        return rectRoot;
    }

    internal static Rect RootToClient(Rect rectRoot, PresentationSource presentationSource)
    {
        var target = presentationSource.CompositionTarget;
        var matrixRootTransform = GetVisualTransform(target.RootVisual);
        var rectRootUntransformed = Rect.Transform(rectRoot, matrixRootTransform);
        var matrixDPI = target.TransformToDevice;
        var rectClient = Rect.Transform(rectRootUntransformed, matrixDPI);

        return rectClient;
    }

    internal static Rect ClientToScreen(Rect rectClient, HwndSource hwndSource)
    {
        var corner1 = ClientToScreen(rectClient.TopLeft, hwndSource);
        var corner2 = ClientToScreen(rectClient.BottomRight, hwndSource);
        return new Rect(corner1, corner2);
    }

    internal static NativeMethods.POINT AdjustForRightToLeft(NativeMethods.POINT pt, HandleRef handleRef)
    {
        var windowStyle = SafeNativeMethods.GetWindowStyle(handleRef, true);

        if ((windowStyle & NativeMethods.WS_EX_LAYOUTRTL) == NativeMethods.WS_EX_LAYOUTRTL)
        {
            NativeMethods.RECT rcClient = new();
            SafeNativeMethods.GetClientRect(handleRef, ref rcClient);
            pt.x = rcClient.right - pt.x;
        }

        return pt;
    }

    internal static NativeMethods.RECT AdjustForRightToLeft(NativeMethods.RECT rc, HandleRef handleRef)
    {
        var windowStyle = SafeNativeMethods.GetWindowStyle(handleRef, true);

        if ((windowStyle & NativeMethods.WS_EX_LAYOUTRTL) == NativeMethods.WS_EX_LAYOUTRTL)
        {
            NativeMethods.RECT rcClient = new();
            SafeNativeMethods.GetClientRect(handleRef, ref rcClient);

            var width = rc.right - rc.left; // preserve width
            rc.right = rcClient.right -
                       rc.left; // set right of rect to be as far from right of window as left of rect was from left of window
            rc.left = rc.right - width; // restore width by adjusting left and preserving right
        }

        return rc;
    }

    internal static NativeMethods.POINT FromPoint(Point point)
    {
        return new NativeMethods.POINT(DoubleUtil.DoubleToInt(point.X), DoubleUtil.DoubleToInt(point.Y));
    }

    internal static Point ToPoint(NativeMethods.POINT pt)
    {
        return new Point(pt.x, pt.y);
    }

    internal static NativeMethods.RECT FromRect(Rect rect)
    {
        NativeMethods.RECT rc = new()
        {
            top = DoubleUtil.DoubleToInt(rect.Y),
            left = DoubleUtil.DoubleToInt(rect.X),
            bottom = DoubleUtil.DoubleToInt(rect.Bottom),
            right = DoubleUtil.DoubleToInt(rect.Right)
        };

        return rc;
    }

    internal static Rect ToRect(NativeMethods.RECT rc)
    {
        Rect rect = new()
        {
            X = rc.left,
            Y = rc.top,
            Width = rc.right - rc.left,
            Height = rc.bottom - rc.top
        };

        return rect;
    }
}