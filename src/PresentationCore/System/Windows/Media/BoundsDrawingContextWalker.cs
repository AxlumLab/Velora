// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of BoundsDrawingContextWalker.
//              This DrawingContextWalker is used to perform bounds calculations
//              on renderdata.
//
//

using System.Windows.Media.Effects;
using MS.Internal;
using MS.Internal.Media;

namespace System.Windows.Media;

internal class BoundsDrawingContextWalker : DrawingContextWalker
{
    // The accumulated bounds, in world space
    private Rect _bounds;

    // The current clip in world space, if _haveClip is true.  Otherwise, this
    // variable may hold random rects (stuff left over from previously pop'ed clipped)
    private Rect _clip;

    // This stack contains the clip rects encountered during our walk.
    // The current clip is stored in _clip and not in the Stack.
    private Stack<Rect> _clipStack;

    // States whether or not we have a clip (because Rect isn't nullable).
    private bool _haveClip;

    // The Type stack for our Push/Pop calls.  This tells whether a given Pop corresponds
    // to a Transform, Clip, etc.
    private Stack<PushType> _pushTypeStack;

    // The current local->world Transform as a matrix.
    private Matrix _transform;

    // This stack contains the Matricies encountered during our walk.
    // The current transform is stored in _transform and not in the Stack.
    private Stack<Matrix> _transformStack;

    public BoundsDrawingContextWalker()
    {
        _bounds = Rect.Empty;
        _transform = Matrix.Identity;
    }

    public Rect Bounds => _bounds;


    public override void DrawLine(
        Pen pen,
        Point point0,
        Point point1)
    {
        if (Pen.ContributesToBounds(pen))
        {
            // _bounds is always in "world" space
            // So, we need to transform the geometry to world to bound it
            var geometryBounds = LineGeometry.GetBoundsHelper(
                pen,
                _transform, // world transform
                point0,
                point1,
                Matrix.Identity, // geometry transform
                Geometry.StandardFlatteningTolerance,
                ToleranceType.Absolute
            );

            AddTransformedBounds(ref geometryBounds);
        }
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle)
    {
        if (brush != null || Pen.ContributesToBounds(pen))
        {
            // _bounds is always in "world" space
            // So, we need to transform the geometry to world to bound it
            var geometryBounds = RectangleGeometry.GetBoundsHelper(
                pen,
                _transform, // world transform
                rectangle,
                0.0,
                0.0,
                Matrix.Identity, // geometry transform
                Geometry.StandardFlatteningTolerance,
                ToleranceType.Absolute
            );

            AddTransformedBounds(ref geometryBounds);
        }
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        double radiusX,
        double radiusY)
    {
        if (brush != null || Pen.ContributesToBounds(pen))
        {
            // _bounds is always in "world" space
            // So, we need to transform the geometry to world to bound it
            var geometryBounds = RectangleGeometry.GetBoundsHelper(
                pen,
                _transform, // world transform
                rectangle,
                radiusX,
                radiusY,
                Matrix.Identity, // geometry transform
                Geometry.StandardFlatteningTolerance,
                ToleranceType.Absolute
            );

            AddTransformedBounds(ref geometryBounds);
        }
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        double radiusX,
        double radiusY)
    {
        if (brush != null || Pen.ContributesToBounds(pen))
        {
            // _bounds is always in "world" space
            // So, we need to transform the geometry to world to bound it
            var geometryBounds = EllipseGeometry.GetBoundsHelper(
                pen,
                _transform, // world transform
                center,
                radiusX,
                radiusY,
                Matrix.Identity, // geometry transform
                Geometry.StandardFlatteningTolerance,
                ToleranceType.Absolute
            );

            AddTransformedBounds(ref geometryBounds);
        }
    }

    public override void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry)
    {
        if (geometry != null && (brush != null || Pen.ContributesToBounds(pen)))
        {
            // _bounds is always in "world" space
            // So, we need to transform the geometry to world to bound it
            var geometryBounds = geometry.GetBoundsInternal(pen, _transform);

            AddTransformedBounds(ref geometryBounds);
        }
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle)
    {
        if (imageSource != null) AddBounds(ref rectangle);
    }

    public override void DrawVideo(
        MediaPlayer video,
        Rect rectangle)
    {
        if (video != null) AddBounds(ref rectangle);
    }

    public override void DrawGlyphRun(Brush foregroundBrush, GlyphRun glyphRun)
    {
        if (foregroundBrush != null && glyphRun != null)
        {
            // The InkBoundingBox + the Origin produce the true InkBoundingBox.
            var rectangle = glyphRun.ComputeInkBoundingBox();

            if (!rectangle.IsEmpty)
            {
                rectangle.Offset((Vector)glyphRun.BaselineOrigin);
                AddBounds(ref rectangle);
            }
        }
    }

    public override void PushOpacityMask(
        Brush brush)
    {
        // Push the opacity type
        PushTypeStack(PushType.OpacityMask);
    }

    public override void PushClip(
        Geometry clipGeometry)
    {
        // If we have an old clip, push the old clip onto the stack.
        if (_haveClip)
        {
            // Ensure the clip stack
            _clipStack ??= new Stack<Rect>(2);

            _clipStack.Push(_clip);
        }

        // Push the clip type
        PushTypeStack(PushType.Clip);

        if (clipGeometry != null)
        {
            // Since _clip is a value type, we need to know whether we have a clip or not.
            // If not, we can assert that the initial value is present (Rect.Empty).
            // We should also now set the _haveClip flag.
            if (!_haveClip)
            {
                _haveClip = true;
                _clip = clipGeometry.GetBoundsInternal(null, _transform);
            }
            else
            {
                // update current clip
                _clip.Intersect(clipGeometry.GetBoundsInternal(null, _transform));
            }
        }
    }

    public override void PushOpacity(
        double opacity)
    {
        // Push the opacity type
        PushTypeStack(PushType.Opacity);
    }

    public override void PushTransform(
        Transform transform)
    {
        // Ensure the transform stack
        _transformStack ??= new Stack<Matrix>(2);

        // Push the old transform.
        _transformStack.Push(_transform);

        // Push the transform type
        PushTypeStack(PushType.Transform);

        var newValue = Matrix.Identity;

        // Retrieve the new transform as a matrix if it exists
        if (transform != null && !transform.IsIdentity)
            // If the transform is degeneraate, we can skip all instructions until the
            // corresponding Pop.
            newValue = transform.Value;

        // Update the current transform
        _transform = newValue * _transform;
    }

    public override void PushGuidelineSet(
        GuidelineSet guidelines)
    {
        // Push the guidelines type
        PushTypeStack(PushType.Guidelines);

        // Nothing else to do. Guidelines are not used,
        // so we only need to register Push() type in order to treat
        // Pop() properly.
    }

    internal override void PushGuidelineY1(
        double coordinate)
    {
        // Push the guidelines type
        PushTypeStack(PushType.Guidelines);

        // Nothing else to do. Guidelines are not used,
        // so we only need to register Push() type in order to treat
        // Pop() properly.
    }

    internal override void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate)
    {
        // Push the guidelines type
        PushTypeStack(PushType.Guidelines);

        // Nothing else to do. Guidelines are not used,
        // so we only need to register Push() type in order to treat
        // Pop() properly.
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(
        BitmapEffect effect,
        BitmapEffectInput effectInput)
    {
        // Ensure the type stack
        PushTypeStack(PushType.BitmapEffect);

        // This API has been deprecated, so any BitmapEffect is ignored.
    }


    public override void Pop()
    {
        // We must have a type stack and it must not be empty.
        Debug.Assert(_pushTypeStack != null);
        Debug.Assert(_pushTypeStack.Count > 0);

        // Retrieve the PushType to figure out what what this Pop is.
        var pushType = _pushTypeStack.Pop();

        switch (pushType)
        {
            case PushType.Transform:
                // We must have a Transform stack and it must not be empty.
                Debug.Assert(_transformStack != null);
                Debug.Assert(_transformStack.Count > 0);

                // Restore the transform
                _transform = _transformStack.Pop();

                break;

            case PushType.Clip:

                // Restore the clip, if there's one to restore
                if (_clipStack != null &&
                    _clipStack.Count > 0)
                    _clip = _clipStack.Pop();
                else
                    // If the _clipStack was empty or null, then we no longer have a clip.
                    _haveClip = false;

                break;
            case PushType.BitmapEffect:
                // This API has been disabled, so any BitmapEffect is ignored.

                break;
        }
    }


    private void AddBounds(ref Rect bounds)
    {
        // _bounds is always in "world" space
        // So, we need to transform the Rect to world to bound it
        if (!_transform.IsIdentity) MatrixUtil.TransformRect(ref bounds, ref _transform);

        AddTransformedBounds(ref bounds);
    }

    private void AddTransformedBounds(ref Rect bounds)
    {
        if (DoubleUtil.RectHasNaN(bounds))
        {
            // We set the bounds to infinity if it has NaN
            bounds.X = double.NegativeInfinity;
            bounds.Y = double.NegativeInfinity;
            bounds.Width = double.PositiveInfinity;
            bounds.Height = double.PositiveInfinity;
        }

        if (_haveClip) bounds.Intersect(_clip);

        _bounds.Union(bounds);
    }

    private void PushTypeStack(PushType pushType)
    {
        _pushTypeStack ??= new Stack<PushType>(2);

        _pushTypeStack.Push(pushType);
    }

    internal void ClearState()
    {
        _clip = Rect.Empty;
        _bounds = Rect.Empty;
        _haveClip = false;
        _transform = new Matrix();
        _pushTypeStack = null;
        _transformStack = null;
        _clipStack = null;
    }

    private enum PushType
    {
        Transform,
        Clip,
        Opacity,
        OpacityMask,
        Guidelines,
        BitmapEffect
    }
}