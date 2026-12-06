// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using MS.Internal;
using MS.Internal.Media;

namespace System.Windows.Media;

internal class DrawingDrawingContext : DrawingContext
{
    // Determines whether this DrawingContext should connect inheritance contexts
    // to DependencyObjects which are passed to its methods.

    // Current DrawingGroup that new children are added to
    protected DrawingGroup _currentDrawingGroup;

    // Has Dispose() or Close() been called?
    private bool _disposed;

    // Previous values of _currentDrawingGroup
    private Stack<DrawingGroup> _previousDrawingGroupStack;


    // Root drawing created by this DrawingContext.
    //
    // If there is only a single child of the root DrawingGroup, _rootDrawing
    // will reference the single child, and the root _currentDrawingGroup
    // value will be null.  Otherwise, _rootDrawing will reference the
    // root DrawingGroup, and be the same value as the root _currentDrawingGroup.
    //
    // Either way, _rootDrawing always references the root drawing.
    protected Drawing _rootDrawing;


    internal bool CanBeInheritanceContext { get; set; } = true;

    public override void DrawLine(
        Pen pen,
        Point point0,
        Point point1)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawLine(const)");
#endif

        // Forward call to the animate version with null animations
        DrawLine(pen, point0, null, point1, null);
    }

    public override void DrawLine(
        Pen pen,
        Point point0,
        AnimationClock point0Animations,
        Point point1,
        AnimationClock point1Animations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawLine(animate)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (pen == null) return;

        //
        // Create a geometry & add animations if they exist
        //

        // Instantiate the geometry
        LineGeometry geometry = new(point0, point1)
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext
        };

        // Setup the geometries freezable-related state
        SetupNewFreezable(
            geometry,
            point0Animations == null && // Freeze if animations are null
            point1Animations == null
        );

        // Add animations to the geometry
        if (point0Animations != null) geometry.ApplyAnimationClock(LineGeometry.StartPointProperty, point0Animations);

        if (point1Animations != null) geometry.ApplyAnimationClock(LineGeometry.EndPointProperty, point1Animations);

        //
        // Add Drawing to the Drawing graph
        //

        AddNewGeometryDrawing(null, pen, geometry);
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRectangle(const)");
#endif

        // Forward call to the animate version with null animations
        DrawRectangle(brush, pen, rectangle, null);
    }

    public override void DrawRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRectangle(animate)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;

        //
        // Create a geometry & add animations if they exist
        //

        // Instantiate the geometry
        RectangleGeometry geometry = new(rectangle)
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext
        };

        // Setup the geometries freezable-related state
        SetupNewFreezable(
            geometry,
            rectangleAnimations == null // Freeze if there are no animations
        );

        // Add animations to the geometry
        if (rectangleAnimations != null)
            geometry.ApplyAnimationClock(RectangleGeometry.RectProperty, rectangleAnimations);

        //
        // Add Drawing to the Drawing graph
        //

        AddNewGeometryDrawing(brush, pen, geometry);
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        double radiusX,
        double radiusY)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRoundedRectangle(const)");
#endif

        // Forward call to the animate version with null animations
        DrawRoundedRectangle(brush, pen, rectangle, null, radiusX, null, radiusY, null);
    }

    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawRoundedRectangle(animate)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;

        //
        // Create a geometry & add animations if they exist
        //

        // Instantiate the geometry
        RectangleGeometry geometry = new(rectangle, radiusX, radiusY)
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext
        };

        // Setup the geometries freezable-related state
        SetupNewFreezable(
            geometry,
            rectangleAnimations == null && // Freeze if animations are null
            radiusXAnimations == null &&
            radiusYAnimations == null
        );

        // Add animations to the geometry
        if (rectangleAnimations != null)
            geometry.ApplyAnimationClock(RectangleGeometry.RectProperty, rectangleAnimations);

        if (radiusXAnimations != null)
            geometry.ApplyAnimationClock(RectangleGeometry.RadiusXProperty, radiusXAnimations);

        if (radiusYAnimations != null)
            geometry.ApplyAnimationClock(RectangleGeometry.RadiusYProperty, radiusYAnimations);

        //
        // Add Drawing to the Drawing graph
        //

        AddNewGeometryDrawing(brush, pen, geometry);
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        double radiusX,
        double radiusY)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawEllipse(const)");
#endif

        // Forward call to the animate version with null animations
        DrawEllipse(brush, pen, center, null, radiusX, null, radiusY, null);
    }

    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        AnimationClock centerAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawEllipse(animate)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (brush == null && pen == null) return;

        //
        // Create a geometry & add animations if they exist
        //

        // Instantiate the geometry
        EllipseGeometry geometry = new(center, radiusX, radiusY)
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext
        };

        // Setup the geometries freezable-related state
        SetupNewFreezable(
            geometry,
            centerAnimations == null && // Freeze if there are no animations
            radiusXAnimations == null &&
            radiusYAnimations == null
        );

        // Add animations to the geometry
        if (centerAnimations != null) geometry.ApplyAnimationClock(EllipseGeometry.CenterProperty, centerAnimations);

        if (radiusXAnimations != null) geometry.ApplyAnimationClock(EllipseGeometry.RadiusXProperty, radiusXAnimations);

        if (radiusYAnimations != null) geometry.ApplyAnimationClock(EllipseGeometry.RadiusYProperty, radiusYAnimations);

        //
        // Add Drawing to the Drawing graph
        //

        AddNewGeometryDrawing(brush, pen, geometry);
    }

    public override void DrawGeometry(
        Brush brush,
        Pen pen,
        Geometry geometry)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawGeometry(const)");
#endif

        //
        // Create a drawing & add animations if they exist
        //

        VerifyApiNonstructuralChange();

        if ((brush == null && pen == null) || geometry == null) return;

        AddNewGeometryDrawing(brush, pen, geometry);
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawImage(const)");
#endif

        // Forward call to the animate version with null animations
        DrawImage(imageSource, rectangle, null);
    }

    public override void DrawImage(
        ImageSource imageSource,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawImage(animate)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (imageSource == null) return;

        //
        // Create a drawing & add animations if they exist
        //

        ImageDrawing imageDrawing = new()
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext,

            ImageSource = imageSource,
            Rect = rectangle
        };

        SetupNewFreezable(
            imageDrawing,
            null == rectangleAnimations && // Freeze if there are no animations
            imageSource.IsFrozen // and the bitmap source is frozen
        );

        if (rectangleAnimations != null)
            imageDrawing.ApplyAnimationClock(ImageDrawing.RectProperty, rectangleAnimations);

        AddDrawing(imageDrawing);
    }

    public override void DrawDrawing(
        Drawing drawing)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawDrawing(const)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (drawing == null) return;

        //
        // Add the Drawing to the children collection
        //

        AddDrawing(drawing);
    }

    public override void DrawVideo(
        MediaPlayer player,
        Rect rectangle)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawVideo(const)");
#endif

        // Forward to non-animate version with null animations
        DrawVideo(player, rectangle, null);
    }

    public override void DrawVideo(
        MediaPlayer player,
        Rect rectangle,
        AnimationClock rectangleAnimations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawVideo(animate)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (player == null) return;

        //
        // Create a drawing & add animations if they exist
        //

        VideoDrawing videoDrawing = new()
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext,

            Player = player,
            Rect = rectangle
        };

        SetupNewFreezable(
            videoDrawing,
            false // Don't ever freeze a VideoDrawing because it would
            // lose it's MediaPlayer
        );

        if (rectangleAnimations != null)
            videoDrawing.ApplyAnimationClock(VideoDrawing.RectProperty, rectangleAnimations);

        AddDrawing(videoDrawing);
    }

    public override void PushClip(
        Geometry clipGeometry)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushClip(const)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Set the clip on the new DrawingGroup
        //

        _currentDrawingGroup.ClipGeometry = clipGeometry;
    }

    public override void PushOpacityMask(Brush brush)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushOpacityMask(const)");
#endif

        //
        // Verify this object's state
        //
        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //
        PushNewDrawingGroup();

        //
        // Set the opacity mask
        //
        _currentDrawingGroup.OpacityMask = brush;
    }

    public override void PushOpacity(
        double opacity
    )
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushOpacity(const)");
#endif

        // Forward to the animate version with null animations
        PushOpacity(opacity, null);
    }

    public override void PushOpacity(
        double opacity,
        AnimationClock opacityAnimations)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushOpacity(animate)");
#endif

        //
        // Verify this object's state
        //

        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Set the opacity & opacity animations on the new DrawingGroup
        //

        _currentDrawingGroup.Opacity = opacity;

        if (null != opacityAnimations)
            _currentDrawingGroup.ApplyAnimationClock(DrawingGroup.OpacityProperty, opacityAnimations);
    }

    public override void PushTransform(
        Transform transform)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushTransform(const)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Set the transform on the new DrawingGroup
        //

        _currentDrawingGroup.Transform = transform;
    }

    public override void PushGuidelineSet(
        GuidelineSet guidelines)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushGuidelineSet");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Set the guideline collection on the new DrawingGroup
        //

        _currentDrawingGroup.GuidelineSet = guidelines;
    }

    internal override void PushGuidelineY1(
        double coordinate)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushGuidelineY1");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Convert compact record to generic GuidelineSet.
        //

        GuidelineSet guidelineCollection = new(
            null, // x guidelines
            [coordinate, 0], // y guidelines
            true // dynamic flag
        );
        guidelineCollection.Freeze();

        //
        // Set the guideline collection on the new DrawingGroup
        //

        _currentDrawingGroup.GuidelineSet = guidelineCollection;
    }

    internal override void PushGuidelineY2(
        double leadingCoordinate,
        double offsetToDrivenCoordinate)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushGuidelineY2");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Convert compact record to generic GuidelineSet.
        //

        GuidelineSet guidelineCollection = new(
            null, // x guidelines
            [
                leadingCoordinate,
                offsetToDrivenCoordinate
            ], // y guidelines
            true // dynamic flag
        );
        guidelineCollection.Freeze();

        //
        // Set the guideline collection on the new DrawingGroup
        //

        _currentDrawingGroup.GuidelineSet = guidelineCollection;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public override void PushEffect(
        BitmapEffect effect,
        BitmapEffectInput effectInput)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("PushEffect(const)");
#endif

        //
        // Verify that parameters & state are valid
        //


        VerifyApiNonstructuralChange();

        //
        // Instantiate a new drawing group and set it as the _currentDrawingGroup
        //

        PushNewDrawingGroup();

        //
        // Set the transform on the new DrawingGroup
        //

        // NOTE:Disabling this API for now

        _currentDrawingGroup.BitmapEffect = effect;
        _currentDrawingGroup.BitmapEffectInput = effectInput ?? new BitmapEffectInput();
    }

    public override void Pop()
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("Pop");
#endif

        VerifyApiNonstructuralChange();

        // Verify that Pop hasn't been called too many times
        if (_previousDrawingGroupStack == null ||
            _previousDrawingGroupStack.Count == 0)
            throw new InvalidOperationException(SR.DrawingContext_TooManyPops);

        // Restore the previous value of the current drawing group
        _currentDrawingGroup = _previousDrawingGroupStack.Pop();
    }

    public override void DrawGlyphRun(Brush foregroundBrush, GlyphRun glyphRun)
    {
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawGlyphRun(constant)");
#endif

        //
        // Verify that parameters & state are valid
        //

        VerifyApiNonstructuralChange();

        if (foregroundBrush == null || glyphRun == null) return;

        // Add a GlyphRunDrawing to the Drawing graph

        GlyphRunDrawing glyphRunDrawing = new()
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext,

            ForegroundBrush = foregroundBrush,
            GlyphRun = glyphRun
        };

        SetupNewFreezable(
            glyphRunDrawing,
            foregroundBrush.IsFrozen
        );

        AddDrawing(glyphRunDrawing);
    }

    public override void Close()
    {
        // Throw an exception if this object has already been closed/disposed.
        ObjectDisposedException.ThrowIf(_disposed, typeof(DrawingDrawingContext));

        // Close this object
        ((IDisposable)this).Dispose();
    }

    protected override void DisposeCore()
    {
        // Dispose may be called multiple times without throwing
        // an exception.
        if (!_disposed)
        {
            //
            // Match any outstanding Push calls with a Pop
            //

            if (_previousDrawingGroupStack != null)
            {
                var stackCount = _previousDrawingGroupStack.Count;
                for (var i = 0; i < stackCount; i++) Pop();
            }

            //
            // Call CloseCore with the root DrawingGroup's children
            //

            DrawingCollection rootChildren;

            if (_currentDrawingGroup != null)
            {
                // If we created a root DrawingGroup because multiple elements
                // exist at the root level, provide it's Children collection
                // directly.
                rootChildren = _currentDrawingGroup.Children;
            }
            else
            {
                // Create a new DrawingCollection if we didn't create a
                // root DrawingGroup because the root level only contained
                // a single child.
                //
                // This collection is needed by DrawingGroup.Open because
                // Open always replaces it's Children collection.  It isn't
                // strictly needed for Append, but always using a collection
                // simplifies the TransactionalAppend implementation (i.e.,
                // a seperate implemention isn't needed for a single element)
                rootChildren = new DrawingCollection
                {
                    //
                    // We may need to opt-out of inheritance through the new Freezable.
                    // This is controlled by this.CanBeInheritanceContext.
                    //

                    CanBeInheritanceContext = CanBeInheritanceContext
                };

                if (_rootDrawing != null) rootChildren.Add(_rootDrawing);
            }

            // Inform our derived classes that Close was called
            CloseCore(rootChildren);

            _disposed = true;
        }
    }


    protected virtual void CloseCore(DrawingCollection rootDrawingGroupChildren)
    {
        // Default implementation is a no-op
    }

    protected override void VerifyApiNonstructuralChange()
    {
        base.VerifyApiNonstructuralChange();

        ObjectDisposedException.ThrowIf(_disposed, typeof(DrawingDrawingContext));
    }


    private Freezable SetupNewFreezable(Freezable newFreezable, bool fFreeze)
    {
        if (fFreeze) newFreezable.Freeze();

        return newFreezable;
    }

    private void AddNewGeometryDrawing(Brush brush, Pen pen, Geometry geometry)
    {
        Debug.Assert(geometry != null);

        // Instantiate the GeometryDrawing
        GeometryDrawing geometryDrawing = new()
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext,

            Brush = brush,
            Pen = pen,
            Geometry = geometry
        };

        // Setup it's Freezeable-related state
        SetupNewFreezable(
            geometryDrawing,
            (brush == null || brush.IsFrozen) && // Freeze if the brush is frozen
            (pen == null || pen.IsFrozen) && // and the pen is frozen
            geometry.IsFrozen // and the geometry is frozen
        );

        // Add it to the drawing graph
        AddDrawing(geometryDrawing);
    }

    private void PushNewDrawingGroup()
    {
        // Instantiate a new drawing group
        DrawingGroup drawingGroup = new()
        {
            //
            // We may need to opt-out of inheritance through the new Freezable.
            // This is controlled by this.CanBeInheritanceContext.
            //

            CanBeInheritanceContext = CanBeInheritanceContext
        };

        // Setup it's freezable state
        SetupNewFreezable(
            drawingGroup,
            false // Don't freeze, DrawingGroup's may contain unfrozen children/properties
        );

        // Add it to the drawing graph, like any other Drawing
        AddDrawing(drawingGroup);

        // Lazily allocate the stack when it is needed because many uses
        // of DrawingDrawingContext will have a depth of one.
        if (null == _previousDrawingGroupStack) _previousDrawingGroupStack = new Stack<DrawingGroup>(2);

        // Save the previous _currentDrawingGroup value.
        //
        // If this is the first call, the value of _currentDrawingGroup
        // will be null because AddDrawing doesn't create a _currentDrawingGroup
        // for the first drawing.  Having null on the stack is valid, and simply
        // denotes that this new DrawingGroup is the first child in the root
        // DrawingGroup.  It is also possible for the first value on the stack
        // to be non-null, which means that the root DrawingGroup has other
        // children.
        _previousDrawingGroupStack.Push(_currentDrawingGroup);

        // Set this drawing group as the current one so that subsequent drawing's
        // are added as it's children until Pop is called.
        _currentDrawingGroup = drawingGroup;
    }

    private void AddDrawing(Drawing newDrawing)
    {
        Debug.Assert(newDrawing != null);

        if (_rootDrawing == null)
        {
            // When a DrawingGroup is set, it should be made the root if
            // a root drawing didnt exist.
            Debug.Assert(_currentDrawingGroup == null);

            // If this is the first Drawing being added, avoid creating a DrawingGroup
            // and set this drawing as the root drawing.  This optimizes the common
            // case where only a single child exists in the root DrawingGroup.
            _rootDrawing = newDrawing;
        }
        else if (_currentDrawingGroup == null)
        {
            // When the second drawing is added at the root level, set a
            // DrawingGroup as the root and add both drawings to it.

            // Instantiate the DrawingGroup
            _currentDrawingGroup = new DrawingGroup
            {
                //
                // We may need to opt-out of inheritance through the new Freezable.
                // This is controlled by this.CanBeInheritanceContext.
                //

                CanBeInheritanceContext = CanBeInheritanceContext
            };

            SetupNewFreezable(
                _currentDrawingGroup,
                false // Don't freeze DrawingGroups, subsequent Draw calls may modify them
            );

            // Add both Children
            _currentDrawingGroup.Children.Add(_rootDrawing);
            _currentDrawingGroup.Children.Add(newDrawing);

            // Set the new DrawingGroup as the current
            _rootDrawing = _currentDrawingGroup;
        }
        else
        {
            // If there already is a current drawing group, then simply add
            // the new drawing too it.
            _currentDrawingGroup.Children.Add(newDrawing);
        }
    }
}