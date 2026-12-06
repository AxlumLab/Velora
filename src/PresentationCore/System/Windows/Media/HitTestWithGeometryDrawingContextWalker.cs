// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: The implementation of HitTestWithGeometryDrawingContextWalker,
//              used to perform hit tests geometry on renderdata.
//
//

using System.Collections;

namespace System.Windows.Media;

internal class HitTestWithGeometryDrawingContextWalker : HitTestDrawingContextWalker
{
    // The geometry with which we are hit-testing
    private readonly PathGeometry _geometry;

    // The current clip
    private Geometry _currentClip;

    // The current transform
    private Transform _currentTransform;

    // This keeps track of the details of a geometry hit test.
    private IntersectionDetail _intersectionDetail;

    // The stack of previous values of transfrom/clip
    private Stack _modifierStack;

    internal HitTestWithGeometryDrawingContextWalker(PathGeometry geometry)
    {
        // The caller should pre-cull if the geometry is null.
        Debug.Assert(geometry != null);

        _geometry = geometry;
        _currentTransform = null;
        _currentClip = null;
        _intersectionDetail = IntersectionDetail.NotCalculated;
    }


    internal override bool IsHit =>
        _intersectionDetail is not IntersectionDetail.Empty and
            not IntersectionDetail.NotCalculated;

    internal override IntersectionDetail IntersectionDetail
    {
        get
        {
            if (_intersectionDetail == IntersectionDetail.NotCalculated) return IntersectionDetail.Empty;

            return _intersectionDetail;
        }
    }


    public override void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry)
    {
        if (geometry == null || geometry.IsEmpty()) return;

        Geometry testedGeometry;

        // Transform if so prescribed
        if (_currentTransform != null && !_currentTransform.IsIdentity)
            testedGeometry = geometry.GetTransformedCopy(_currentTransform);
        else
            testedGeometry = geometry;

        // Clip, if so prescribed
        if (_currentClip != null)
            testedGeometry = Geometry.Combine(
                testedGeometry,
                _currentClip,
                GeometryCombineMode.Intersect,
                null); // transform

        if (brush != null) AccumulateIntersectionDetail(testedGeometry.FillContainsWithDetail(_geometry));

        // If we have a pen and we haven't yet hit, try the widened geometry.
        if (pen != null && !_contains)
            AccumulateIntersectionDetail(testedGeometry.StrokeContainsWithDetail(pen, _geometry));

        // If we've hit, stop walking.
        if (_contains) StopWalking();
    }


    public override void DrawGlyphRun(Brush foregroundBrush, GlyphRun glyphRun)
    {
        if (glyphRun != null)
        {
            // The InkBoundingBox + the Origin produce the true InkBoundingBox.
            var rectangle = glyphRun.ComputeInkBoundingBox();

            if (!rectangle.IsEmpty)
            {
                rectangle.Offset((Vector)glyphRun.BaselineOrigin);
                DrawGeometry(Brushes.Black, null, new RectangleGeometry(rectangle));
            }
        }
    }

    public override void PushClip(
        Geometry clipGeometry)
    {
        // Intersect the new clip with the current one

        // 1st case:- No change, keep the old clip
        // 2nd case:- No matter what, the intersection will also be empty
        if (clipGeometry == null
            ||
            (_currentClip != null && _currentClip.IsEmpty()))
        {
            clipGeometry = _currentClip;
        }
        else
        {
            // Transform the clip new if so prescribed
            if (_currentTransform != null && !_currentTransform.IsIdentity)
                clipGeometry = clipGeometry.GetTransformedCopy(_currentTransform);

            // Intersect it with the current clip
            if (_currentClip != null)
                clipGeometry = Geometry.Combine(
                    _currentClip,
                    clipGeometry,
                    GeometryCombineMode.Intersect,
                    null); // Transform
        }

        // Push the previous clip on the stack
        PushModifierStack(new ClipModifierNode(_currentClip));

        _currentClip = clipGeometry;
    }

    public override void PushOpacityMask(Brush brush)
    {
        // Opacity mask does not affect hit testing, but requires a place-holder on the stack
        PushModifierStack(null);
    }

    public override void PushOpacity(
        double opacity)
    {
        // Opacity does not affect hit testing, but requires a place-holder on the stack
        PushModifierStack(null);
    }

    public override void PushTransform(
        Transform transform)
    {
        // Combine the new transform with the current one
        if (transform == null || transform.IsIdentity)
        {
            // The new transform does not change the existing one
            transform = _currentTransform;
        }
        else if (_currentTransform != null && !_currentTransform.IsIdentity)
        {
            // Both the current transform and the new one are nontrivial, combine them
            var combined = transform.Value * _currentTransform.Value;
            transform = new MatrixTransform(combined);
        }

        // Push the previous transform on the stack
        PushModifierStack(new TransformModifierNode(_currentTransform));

        _currentTransform = transform;
    }


    public override void PushGuidelineSet(
        GuidelineSet guidelines)
    {
        // GuidelineSet does not affect hit testing, but requires a place-holder on the stack
        PushModifierStack(null);
    }


    internal override void PushGuidelineY1(
        double coordinate)
    {
        // GuidelineSet does not affect hit testing, but requires a place-holder on the stack
        PushModifierStack(null);
    }


    internal override void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate)
    {
        // GuidelineSet does not affect hit testing, but requires a place-holder on the stack
        PushModifierStack(null);
    }


    public override void Pop()
    {
        // We must have a modifier stack and it must not be empty.
        Debug.Assert(_modifierStack != null);
        Debug.Assert(_modifierStack.Count > 0);

        var currentModifier = _modifierStack.Pop();

        if (currentModifier is TransformModifierNode)
        {
            _currentTransform = ((TransformModifierNode)currentModifier)._transform;

            // Since the drawing context starts out with no transform and no clip,
            // the first element pushed on the stack will always be null.
            Debug.Assert(_modifierStack.Count > 0 || _currentTransform == null);
        }
        else if (currentModifier is ClipModifierNode)
        {
            _currentClip = ((ClipModifierNode)currentModifier)._clip;

            // Since the drawing context starts out with no transform and no clip,
            // the first element pushed on the stack will always be null.
            Debug.Assert(_modifierStack.Count > 0 || _currentClip == null);
        }
        else
        {
            Debug.Assert(currentModifier == null);
        }
    }


    private void AccumulateIntersectionDetail(IntersectionDetail intersectionDetail)
    {
        // Note that: 
        // * "FullyContains" means that the target node contains the hit test-geometry,
        // * "FullyInside" means that the target node is fully inside the hit-test geometry

        // The old result cannot be FullyContain, because that would have
        // triggered a StopWalk and we wouldn't be here

        Debug.Assert(_intersectionDetail != IntersectionDetail.FullyContains);

        // The new result cannot be NotCalculated, because we just
        // calculated!

        Debug.Assert(intersectionDetail != IntersectionDetail.NotCalculated);

        // The current _intersectionDetail is computed from its old value and the
        // new result according the the following table:

        //     \ old   +
        //  New \      + NotCalc     | Empty       | Intersects  | FullyInside      There
        // ++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++      is
        // Empty       + Empty       | Empty       | Intersects  | Intersects        no
        // ------------+-------------------------------------------------------    Contains
        // Intersects  + Intersects  | Intersects  | Intersects  | Intersects      column
        // ------------+-------------------------------------------------------     (see   
        // Contains    + Contains    | Contains    | Contains    | Contains        assertion
        // ------------+-------------------------------------------------------     above)
        // FullyInside + FullInside  | Intersects  | Intersects  | FullyInside

        if (_intersectionDetail == IntersectionDetail.NotCalculated)
            // This is the first node
            _intersectionDetail = intersectionDetail;
        // Takes care of the first column.
        else if (intersectionDetail == IntersectionDetail.FullyInside
                 // This node is fully inside the hit geometry --
                 &&
                 _intersectionDetail != IntersectionDetail.FullyInside)
            //  -- but we have already encountered a previous node that was not fully inside
            _intersectionDetail = IntersectionDetail.Intersects;
        // Taking care of the second-to-left bottom cell
        else if (intersectionDetail == IntersectionDetail.Empty
                 // This node does not touch the hit geometry --
                 &&
                 _intersectionDetail != IntersectionDetail.Empty)
            //  -- but we have already encountered a previous node that was touched
            _intersectionDetail = IntersectionDetail.Intersects;
        // Taking care of the third and fourth cells in the first row
        else
            // Accept the new result as is
            _intersectionDetail = intersectionDetail;
        // Taking care of the second and third row and the diagonal
        if (_intersectionDetail == IntersectionDetail.FullyContains)
            // The hit geometry is fully contained in the visual, so signal a StopWalk
            _contains = true;
    }

    private void PushModifierStack(ModifierNode modifier)
    {
        // Push the old modifier on the stack
        _modifierStack ??= new Stack();

        _modifierStack.Push(modifier);
    }


    private class ModifierNode
    {
    }

    private class TransformModifierNode : ModifierNode
    {
        public readonly Transform _transform;

        public TransformModifierNode(Transform transform)
        {
            _transform = transform;
        }
    }

    private class ClipModifierNode : ModifierNode
    {
        public readonly Geometry _clip;

        public ClipModifierNode(Geometry clip)
        {
            _clip = clip;
        }
    }
}