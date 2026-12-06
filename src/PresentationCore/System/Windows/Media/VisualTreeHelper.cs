// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Internal.Media;

namespace System.Windows.Media;

public static class VisualTreeHelper
{
    private static void CheckVisualReferenceArgument(DependencyObject reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
    }

    internal static bool IsVisualType(DependencyObject reference)
    {
        return reference is Visual or Visual3D;
    }

    public static int GetChildrenCount(DependencyObject reference)
    {
        VisualTreeUtils.AsNonNullVisual(reference, out var visual, out var visual3D);

        // x86 branch prediction skips the branch on first encounter.  We favor 2D.
        if (visual3D != null) return visual3D.InternalVisual2DOr3DChildrenCount;

        //
        // Even though visual is a 2D visual, it still may have
        // 3D children.
        //
        return visual.InternalVisual2DOr3DChildrenCount;
    }

    public static DependencyObject GetChild(DependencyObject reference, int childIndex)
    {
        VisualTreeUtils.AsNonNullVisual(reference, out var visual, out var visual3D);

        // x86 branch prediction skips the branch on first encounter.  We favor 2D.
        if (visual3D != null) return visual3D.InternalGet2DOr3DVisualChild(childIndex);

        //
        // Even though visual is a 2D visual, it still may have
        // 3D children.
        //
        return visual.InternalGet2DOr3DVisualChild(childIndex);
    }

    public static DpiScale GetDpi(Visual visual)
    {
        return visual.GetDpi();
    }


    public static void SetRootDpi(Visual visual, DpiScale dpiInfo)
    {
        if ((object)dpiInfo == null) throw new NullReferenceException("dpiInfo cannot be null");
        if (visual.InternalVisualParent != null)
            throw new InvalidOperationException("UpdateDPI should only be called on the root of a Visual tree");
        var dpiFlags = DpiUtil.UpdateDpiScalesAndGetIndex(dpiInfo.PixelsPerInchX, dpiInfo.PixelsPerInchY);
        visual.RecursiveSetDpiScaleVisualFlags(new DpiRecursiveChangeArgs(dpiFlags, visual.GetDpi(), dpiInfo));
    }

    public static DependencyObject GetParent(DependencyObject reference)
    {
        VisualTreeUtils.AsNonNullVisual(reference, out var visual, out var visual3D);

        // x86 branch prediction skips the branch on first encounter.  We favor 2D.
        if (visual3D != null) return visual3D.InternalVisualParent;

        return visual.InternalVisualParent;
    }

    internal static DependencyObject GetParentInternal(DependencyObject reference)
    {
        VisualTreeUtils.AsVisualInternal(reference, out var visual, out var visual3D);

        if (visual != null) return visual.InternalVisualParent;

        if (visual3D != null) return visual3D.InternalVisualParent;

        Debug.Assert(reference == null);

        return null;
    }

    internal static Visual GetContainingVisual2D(DependencyObject reference)
    {
        Visual visual = null;

        while (reference != null)
        {
            visual = reference as Visual;

            if (visual != null) break;

            reference = GetParent(reference);
        }

        return visual;
    }

    internal static Visual3D GetContainingVisual3D(DependencyObject reference)
    {
        Visual3D visual3D = null;

        while (reference != null)
        {
            visual3D = reference as Visual3D;

            if (visual3D != null) break;

            reference = GetParent(reference);
        }

        return visual3D;
    }

    internal static bool IsAncestorOf(DependencyObject reference, DependencyObject descendant)
    {
        VisualTreeUtils.AsNonNullVisual(reference, out var visual, out var visual3D);

        // x86 branch prediction skips the branch on first encounter.  We favor 2D.
        if (visual3D != null) return visual3D.IsAncestorOf(descendant);

        return visual.IsAncestorOf(descendant);
    }

    // a version of IsAncestorOf that stops looking when it finds an ancestor
    // of the given type
    internal static bool IsAncestorOf(DependencyObject ancestor, DependencyObject descendant, Type stopType)
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        ArgumentNullException.ThrowIfNull(descendant);

        VisualTreeUtils.EnsureVisual(ancestor);
        VisualTreeUtils.EnsureVisual(descendant);

        // Walk up the parent chain of the descendant until we run out of parents,
        // or we find the ancestor, or we reach a node of the given type.
        var current = descendant;

        while (current != null && current != ancestor && !stopType.IsInstanceOfType(current))
            if (current is Visual visual)
                current = visual.InternalVisualParent;
            else if (current is Visual3D visual3D)
                current = visual3D.InternalVisualParent;
            else
                current = null;

        return current == ancestor;
    }

    internal static DependencyObject FindCommonAncestor(DependencyObject reference, DependencyObject otherVisual)
    {
        VisualTreeUtils.AsNonNullVisual(reference, out var visual, out var visual3D);

        // x86 branch prediction skips the branch on first encounter.  We favor 2D.
        if (visual3D != null) return visual3D.FindCommonVisualAncestor(otherVisual);

        return visual.FindCommonVisualAncestor(otherVisual);
    }

    public static Geometry GetClip(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualClip;
    }

    public static double GetOpacity(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualOpacity;
    }

    public static Brush GetOpacityMask(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualOpacityMask;
    }

    public static Vector GetOffset(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualOffset;
    }

    public static Transform GetTransform(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualTransform;
    }

    public static DoubleCollection GetXSnappingGuidelines(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualXSnappingGuidelines;
    }

    public static DoubleCollection GetYSnappingGuidelines(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualYSnappingGuidelines;
    }

    public static DrawingGroup GetDrawing(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.GetDrawing();
    }

    public static Rect GetContentBounds(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualContentBounds;
    }

    public static Rect3D GetContentBounds(Visual3D reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualContentBounds;
    }

    public static Rect GetDescendantBounds(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualDescendantBounds;
    }

    public static Rect3D GetDescendantBounds(Visual3D reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualDescendantBounds;
    }

    public static BitmapEffect GetBitmapEffect(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
#pragma warning disable 0618
        return reference.VisualBitmapEffect;
#pragma warning restore 0618
    }

    public static BitmapEffectInput GetBitmapEffectInput(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
#pragma warning disable 0618
        return reference.VisualBitmapEffectInput;
#pragma warning restore 0618
    }

    public static Effect GetEffect(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualEffect;
    }

    public static CacheMode GetCacheMode(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualCacheMode;
    }

    public static EdgeMode GetEdgeMode(Visual reference)
    {
        CheckVisualReferenceArgument(reference);
        return reference.VisualEdgeMode;
    }

    public static HitTestResult HitTest(Visual reference, Point point)
    {
        return HitTest(reference, point, true);
    }

    internal static HitTestResult HitTest(Visual reference, Point point, bool include2DOn3D)
    {
        CheckVisualReferenceArgument(reference);

        return reference.HitTest(point, include2DOn3D);
    }

    public static void HitTest(
        Visual reference,
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        HitTestParameters hitTestParameters)
    {
        CheckVisualReferenceArgument(reference);
        reference.HitTest(filterCallback, resultCallback, hitTestParameters);
    }

    public static void HitTest(
        Visual3D reference,
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        HitTestParameters3D hitTestParameters)
    {
        CheckVisualReferenceArgument(reference);
        reference.HitTest(filterCallback, resultCallback, hitTestParameters);
    }

#if WCP_MF_ENABLED
    static internal void SaveAsXml(Visual visual, System.Xml.XmlWriter writer)
    {
        VisualTreeFlattener.SaveAsXml(visual, writer, new FixedXamlDesigner());
    }

    static public void Walk(Visual visual, DrawingContext dc)
    {
        VisualTreeFlattener flattener = new VisualTreeFlattener(dc);

        flattener.Walk(visual, null);
    }
#endif // WCP_MF_ENABLED
}