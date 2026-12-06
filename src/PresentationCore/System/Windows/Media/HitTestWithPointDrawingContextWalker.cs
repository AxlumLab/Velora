// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: The implementation of HitTestWithPointDrawingContextWalker,
//              used to perform hit tests with a point on renderdata.
//
//

using System.Windows.Media.Effects;
using MS.Internal.Media;

namespace System.Windows.Media;

internal class HitTestWithPointDrawingContextWalker : HitTestDrawingContextWalker
{
    // When true, all instructions should be perform no logic until the
    // layer is exited via a Pop()
    private bool _currentLayerIsNoOp;

    // Number of Pop() calls until _currentLayerIsNoOp should be reset.
    private int _noOpLayerDepth;


    // If _isPointHitTest is true, this _point is the hit test point.
    private Point _point;

    // The hit test point transformed to target geometry's original coordinates
    private Stack<Point> _pointStack;

    internal HitTestWithPointDrawingContextWalker(Point point)
    {
        _point = point;
    }

    internal override bool IsHit => _contains;

    internal override IntersectionDetail IntersectionDetail =>
        _contains ? IntersectionDetail.FullyInside : IntersectionDetail.Empty;

    private bool IsCurrentLayerNoOp
    {
        get => _currentLayerIsNoOp;

        set
        {
            if (value)
            {
                // Guard that we aren't already in a no-op layer
                //
                // Instructions that can cause the layer to be no-op'd should be
                // no-op'd themselves, and thus can't call this method,  if we 
                // are already in a no-op layer
                Debug.Assert(!_currentLayerIsNoOp);
                Debug.Assert(_noOpLayerDepth == 0);

                // Set the no-op status & initial depth
                _currentLayerIsNoOp = true;
                _noOpLayerDepth++;
            }
            else
            {
                // Guard that we are in a no-op layer, and that the correct corresponding 
                // Pop has been called.
                Debug.Assert(_currentLayerIsNoOp);
                Debug.Assert(_noOpLayerDepth == 0);

                // Reset the no-op status
                _currentLayerIsNoOp = false;
            }
        }
    }


    public override void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry)
    {
        if (IsCurrentLayerNoOp || geometry == null || geometry.IsEmpty()) return;

        if (brush != null) _contains |= geometry.FillContains(_point);

        // If we have a pen and we haven't yet hit, try the widened geometry.
        if (pen != null && !_contains) _contains |= geometry.StrokeContains(pen, _point);

        // If we've hit, stop walking.
        if (_contains) StopWalking();
    }

    public override void DrawGlyphRun(Brush foregroundBrush, GlyphRun glyphRun)
    {
        if (!IsCurrentLayerNoOp && glyphRun != null)
        {
            // The InkBoundingBox + the Origin produce the true InkBoundingBox.
            var rectangle = glyphRun.ComputeInkBoundingBox();

            if (!rectangle.IsEmpty)
            {
                rectangle.Offset((Vector)glyphRun.BaselineOrigin);

                _contains |= rectangle.Contains(_point);

                // If we've hit, stop walking.
                if (_contains) StopWalking();
            }
        }
    }

    public override void PushClip(
        Geometry clipGeometry)
    {
        if (!IsPushNoOp())
        {
            PushPointStack(_point);

            // If the clip being pushed doesn't contain the hit test point,
            // then we don't need to consider any of the subsequent Drawing
            // operations in this layer.
            if (clipGeometry != null && !clipGeometry.FillContains(_point)) IsCurrentLayerNoOp = true;
        }
    }

    public override void PushOpacityMask(Brush brush)
    {
        if (!IsPushNoOp())
            // This Push doesn't affect the hit test, so just push the current point
            PushPointStack(_point);
    }

    public override void PushOpacity(
        double opacity)
    {
        if (!IsPushNoOp())
            // This Push doesn't affect the hit test, so just push the current point
            PushPointStack(_point);
    }

    public override void PushTransform(
        Transform transform)
    {
        if (!IsPushNoOp())
        {
            if (transform == null || transform.IsIdentity)
            {
                PushPointStack(_point);
            }
            else
            {
                var matrix = transform.Value;

                if (matrix.HasInverse)
                {
                    // Invert the transform.  The inverse will be applied to the point
                    // so that hit testing is done in the original geometry's coordinates

                    matrix.Invert();

                    // Push the transformed point on the stack.  This also updates _point.
                    PushPointStack(_point * matrix);
                }
                else
                {
                    // If this transform doesn't have an inverse, then we don't need to consider any
                    // of the subsequent Drawing operations in this layer.
                    IsCurrentLayerNoOp = true;
                }
            }
        }
    }

    public override void PushGuidelineSet(
        GuidelineSet guidelines)
    {
        if (!IsPushNoOp())
            // This Push doesn't affect the hit test, so just push the current point
            PushPointStack(_point);
    }

    internal override void PushGuidelineY1(
        double coordinate)
    {
        if (!IsPushNoOp())
            // This Push doesn't affect the hit test, so just push the current point
            PushPointStack(_point);
    }


    internal override void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate)
    {
        if (!IsPushNoOp())
            // This Push doesn't affect the hit test, so just push the current point
            PushPointStack(_point);
    }


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(
        BitmapEffect effect,
        BitmapEffectInput effectInput)
    {
        if (!IsPushNoOp())
            // This API has been deprecated, so any BitmapEffect is ignored.
            PushPointStack(_point);
    }

    public override void Pop(
    )
    {
        if (!IsPopNoOp()) PopPointStack();
    }


    private void PushPointStack(Point point)
    {
        _pointStack ??= new Stack<Point>(2);

        // Push the old point.
        _pointStack.Push(_point);

        // update current point
        _point = point;
    }

    private void PopPointStack()
    {
        // We must have a point stack and it must not be empty.
        Debug.Assert(_pointStack != null);
        Debug.Assert(_pointStack.Count > 0);

        // Retrieve the previous point from the stack.
        _point = _pointStack.Pop();
    }

    private bool IsPushNoOp()
    {
        if (IsCurrentLayerNoOp)
        {
            // Increment the depth so that the no-op status isn't reset
            // when this layer's cooresponding Pop is called.
            _noOpLayerDepth++;
            return true;
        }

        return false;
    }

    private bool IsPopNoOp()
    {
        if (IsCurrentLayerNoOp)
        {
            Debug.Assert(_noOpLayerDepth >= 1);

            _noOpLayerDepth--;

            // If this Pop cooresponds to the Push that created
            // the no-op layer, then reset the no-op status.
            if (_noOpLayerDepth == 0) IsCurrentLayerNoOp = false;

            return true;
        }

        return false;
    }
}