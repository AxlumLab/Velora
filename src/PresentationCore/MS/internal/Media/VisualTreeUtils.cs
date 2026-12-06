// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MS.Internal.Media;

internal static class VisualTreeUtils
{
    public const string BitmapEffectObsoleteMessage =
        "BitmapEffects are deprecated and no longer function.  Consider using Effects where appropriate instead.";


    internal static void PropagateFlags(
        DependencyObject element,
        VisualFlags flags,
        VisualProxyFlags proxyFlags)
    {
        AsVisualInternal(element, out var visual, out var visual3D);

        if (visual != null)
            Visual.PropagateFlags(visual, flags, proxyFlags);
        else
            Visual3D.PropagateFlags(visual3D, flags, proxyFlags);
    }

    internal static void SetFlagsToRoot(DependencyObject element, bool value, VisualFlags flags)
    {
        AsVisualInternal(element, out var visual, out var visual3D);

        if (visual != null)
            visual.SetFlagsToRoot(value, flags);
        else
            visual3D?.SetFlagsToRoot(value, flags);
    }

    internal static DependencyObject FindFirstAncestorWithFlagsAnd(DependencyObject element, VisualFlags flags)
    {
        AsVisualInternal(element, out var visual, out var visual3D);

        if (visual != null) return visual.FindFirstAncestorWithFlagsAnd(flags);

        if (visual3D != null) return visual3D.FindFirstAncestorWithFlagsAnd(flags);

        Debug.Assert(element == null);

        return null;
    }

    internal static PointHitTestResult AsNearestPointHitTestResult(HitTestResult result)
    {
        if (result == null) return null;


        if (result is PointHitTestResult resultAsPointHitTestResult) return resultAsPointHitTestResult;


        if (result is RayHitTestResult resultAsRayHitTestResult)
        {
            var current = resultAsRayHitTestResult.VisualHit;
            var worldTransform = Matrix3D.Identity;

            while (true)
            {
                if (current.Transform != null) worldTransform.Append(current.Transform.Value);


                if (current.InternalVisualParent is not Visual3D parent3D) break;

                current = parent3D;
            }


            if (current.InternalVisualParent is Viewport3DVisual viewport)
            {
                var worldPoint = (Point4D)resultAsRayHitTestResult.PointHit * worldTransform;
                var viewportPoint = viewport.WorldToViewport(worldPoint);

                return new PointHitTestResult(viewport, viewportPoint);
            }

            Debug.Fail("How did a ray hit a Visual3D not parented to a Viewport3DVisual?");

            return null;
        }

        Debug.Fail(string.Format("Unhandled HitTestResult type '{0}'", result.GetType().Name));

        return null;
    }

    internal static void EnsureNonNullVisual(DependencyObject element)
    {
        EnsureVisual(element, false);
    }

    internal static void EnsureVisual(DependencyObject element)
    {
        EnsureVisual(element, true);
    }

    private static void EnsureVisual(DependencyObject element, bool allowNull)
    {
        if (element == null)
        {
            if (!allowNull) throw new ArgumentNullException(nameof(element));

            return;
        }

        // Would DTypes be faster?
        if (element is not (Visual or Visual3D)) throw new ArgumentException(SR.Visual_NotAVisual);

        element.VerifyAccess();
    }

    internal static void AsNonNullVisual(DependencyObject element, out Visual visual, out Visual3D visual3D)
    {
        ArgumentNullException.ThrowIfNull(element);

        AsVisual(element, out visual, out visual3D);

        Debug.Assert(visual == null != (visual3D == null),
            "Either visual or visual3D exclusively should be non-null.");
    }

    internal static void AsVisual(DependencyObject element, out Visual visual, out Visual3D visual3D)
    {
        var castSucceeded = AsVisualHelper(element, out visual, out visual3D);

        if (element != null)
        {
            if (!castSucceeded) throw new InvalidOperationException(SR.Format(SR.Visual_NotAVisual, element.GetType()));

            Debug.Assert(castSucceeded && visual == null != (visual3D == null),
                "Either visual or visual3D exclusively should be non-null.");

            element.VerifyAccess();
        }
        else
        {
            Debug.Assert(!castSucceeded && visual == null && visual3D == null,
                "How did the cast succeed if the element was null going in?");
        }
    }

    internal static bool AsVisualInternal(DependencyObject element, out Visual visual, out Visual3D visual3D)
    {
        var castSucceeded = AsVisualHelper(element, out visual, out visual3D);

        if (!(castSucceeded || element == null))
            Debug.Fail(string.Format(
                "'{0}' is not a Visual or Visual3D. Caller is responsible for guaranteeing that element is a Visual type.",
                element?.GetType()));

        return castSucceeded;
    }


    // Common code for AsVisual and AsVisualInternal -- Don't call this.
    private static bool AsVisualHelper(DependencyObject element, out Visual visual, out Visual3D visual3D)
    {
        if (element is Visual elementAsVisual)
        {
            visual = elementAsVisual;
            visual3D = null;
            return true;
        }


        if (element is Visual3D elementAsVisual3D)
        {
            visual = null;
            visual3D = elementAsVisual3D;
            return true;
        }

        visual = null;
        visual3D = null;
        return false;
    }
}