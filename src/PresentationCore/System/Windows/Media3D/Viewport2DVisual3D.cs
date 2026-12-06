// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Markup;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

[ContentProperty("Visual")]
public sealed class Viewport2DVisual3D : Visual3D
{
    public static readonly DependencyProperty VisualProperty =
        VisualBrush.VisualProperty.AddOwner(
            typeof(Viewport2DVisual3D),
            new PropertyMetadata(null, OnVisualChanged));

    public static readonly DependencyProperty GeometryProperty =
        DependencyProperty.Register(
            "Geometry",
            typeof(Geometry3D),
            typeof(Viewport2DVisual3D),
            new PropertyMetadata(null, OnGeometryChanged));


    public static readonly DependencyProperty MaterialProperty =
        DependencyProperty.Register("Material",
            typeof(Material),
            typeof(Viewport2DVisual3D),
            new PropertyMetadata(null,
                OnMaterialPropertyChanged));

    public static readonly DependencyProperty IsVisualHostMaterialProperty =
        DependencyProperty.RegisterAttached(
            "IsVisualHostMaterial",
            typeof(bool),
            typeof(Viewport2DVisual3D),
            new PropertyMetadata(BooleanBoxes.FalseBox));


    public static readonly DependencyProperty CacheModeProperty =
        DependencyProperty.Register(
            "CacheMode",
            typeof(CacheMode),
            typeof(Viewport2DVisual3D),
            new PropertyMetadata(null, OnCacheModeChanged));

    private static readonly DependencyProperty CachingHintProperty =
        RenderOptions.CachingHintProperty.AddOwner(
            typeof(Viewport2DVisual3D),
            new UIPropertyMetadata(
                OnCachingHintChanged));

    private static readonly DependencyProperty CacheInvalidationThresholdMinimumProperty =
        RenderOptions.CacheInvalidationThresholdMinimumProperty.AddOwner(
            typeof(Viewport2DVisual3D),
            new UIPropertyMetadata(
                OnCacheInvalidationThresholdMinimumChanged));

    private static readonly DependencyProperty CacheInvalidationThresholdMaximumProperty =
        RenderOptions.CacheInvalidationThresholdMaximumProperty.AddOwner(
            typeof(Viewport2DVisual3D),
            new UIPropertyMetadata(
                OnCacheInvalidationThresholdMaximumChanged));

    private Point3DCollection _positionsCache;
    private PointCollection _textureCoordinatesCache;
    private Int32Collection _triangleIndicesCache;


    // the actual visual that is created        

    public Viewport2DVisual3D()
    {
        InternalVisualBrush = CreateVisualBrush();
        InternalBitmapCacheBrush = CreateBitmapCacheBrush();


        // create holders for the content
        // We don't want this model to set itself as the IC for Geometry and Material 
        // so we set to to not be able to be an inheritance context.
        GeometryModel3D model = new()
        {
            CanBeInheritanceContext = false
        };

        Visual3DModel = model;
    }

    public Visual Visual
    {
        get => (Visual)GetValue(VisualProperty);
        set => SetValue(VisualProperty, value);
    }

    private VisualBrush InternalVisualBrush { get; set; }

    private BitmapCacheBrush InternalBitmapCacheBrush { get; set; }

    public Geometry3D Geometry
    {
        get => (Geometry3D)GetValue(GeometryProperty);
        set => SetValue(GeometryProperty, value);
    }

    // the cache of frozen positions for use with the various transforms
    internal Point3DCollection InternalPositionsCache
    {
        get
        {
            if (_positionsCache == null)
            {
                Debug.Assert(Geometry is null or MeshGeometry3D);

                if (Geometry is MeshGeometry3D geometry)
                {
                    _positionsCache = geometry.Positions;
                    if (_positionsCache != null)
                        _positionsCache = (Point3DCollection)_positionsCache.GetCurrentValueAsFrozen();
                }
            }

            return _positionsCache;
        }
        set => _positionsCache = value;
    }

    // the cache of frozen internal texture coordinates
    internal PointCollection InternalTextureCoordinatesCache
    {
        get
        {
            if (_textureCoordinatesCache == null)
            {
                Debug.Assert(Geometry is null or MeshGeometry3D);

                if (Geometry is MeshGeometry3D geometry)
                {
                    _textureCoordinatesCache = geometry.TextureCoordinates;
                    if (_textureCoordinatesCache != null)
                        _textureCoordinatesCache = (PointCollection)_textureCoordinatesCache.GetCurrentValueAsFrozen();
                }
            }

            return _textureCoordinatesCache;
        }
        set => _textureCoordinatesCache = value;
    }

    // the cache of frozen internal triangle indices
    internal Int32Collection InternalTriangleIndicesCache
    {
        get
        {
            if (_triangleIndicesCache == null)
            {
                Debug.Assert(Geometry is null or MeshGeometry3D);

                if (Geometry is MeshGeometry3D geometry)
                {
                    _triangleIndicesCache = geometry.TriangleIndices;
                    if (_triangleIndicesCache != null)
                        _triangleIndicesCache = (Int32Collection)_triangleIndicesCache.GetCurrentValueAsFrozen();
                }
            }

            return _triangleIndicesCache;
        }
        set => _triangleIndicesCache = value;
    }

    public Material Material
    {
        get => (Material)GetValue(MaterialProperty);
        set => SetValue(MaterialProperty, value);
    }


    public CacheMode CacheMode
    {
        get => (CacheMode)GetValue(CacheModeProperty);
        set => SetValue(CacheModeProperty, value);
    }

    protected override int Visual3DChildrenCount => 0;

    internal override int InternalVisual2DOr3DChildrenCount =>
        // Call the right virtual method.
        Visual != null ? 1 : 0;

    internal static bool Get3DPointFor2DCoordinate(Point point,
        out Point3D point3D,
        Point3DCollection positions,
        PointCollection textureCoords,
        Int32Collection triIndices)
    {
        point3D = new Point3D();

        // walk through the triangles - and look for the triangles we care about
        var p = new Point3D[3];
        var uv = new Point[3];

        if (positions != null && textureCoords != null)
        {
            if (triIndices == null || triIndices.Count == 0)
            {
                var texCoordCount = textureCoords.Count;

                // in this case we have a non-indexed mesh
                var count = positions.Count;
                count -= count % 3;

                for (var i = 0; i < count; i += 3)
                {
                    for (var j = 0; j < 3; j++)
                    {
                        p[j] = positions[i + j];

                        if (i + j < texCoordCount)
                            uv[j] = textureCoords[i + j];
                        else
                            // In the case you have less texture coordinates than positions, MIL will set
                            // missing ones to be 0,0.  We do the same to stay consistent. 
                            // See CMILMesh3D::CopyTextureCoordinatesFromDoubles
                            uv[j] = new Point(0, 0);
                    }

                    if (M3DUtil.IsPointInTriangle(point, uv, p, out point3D)) return true;
                }
            }
            else
            {
                // in this case we have an indexed mesh
                var posLimit = positions.Count;
                var texCoordLimit = textureCoords.Count;

                for (int i = 2, count = triIndices.Count; i < count; i += 3)
                {
                    var validTextureCoordinates = true;
                    for (var j = 0; j < 3; j++)
                    {
                        // subtract 2 to take in to account we start i
                        // at the high range of indices                        
                        var index = triIndices[i - 2 + j];

                        // if a point or texture coordinate is out of range, end early since this is an error
                        if (index < 0 || index >= posLimit)
                            // no need to look anymore - see MeshGeometry3D RayHitTestIndexedList for 
                            // reasoning why we stop
                            return false;
                        if (index < 0 || index >= texCoordLimit)
                        {
                            validTextureCoordinates = false;
                            break;
                        }

                        p[j] = positions[index];
                        uv[j] = textureCoords[index];
                    }

                    if (validTextureCoordinates)
                        if (M3DUtil.IsPointInTriangle(point, uv, p, out point3D))
                            return true;
                }
            }
        }

        return false;
    }

    internal static Point TextureCoordsToVisualCoords(Point uv, Visual visual)
    {
        return TextureCoordsToVisualCoords(uv, visual.CalculateSubgraphRenderBoundsOuterSpace());
    }

    // same as the above except we now take the rectangle giving the bounds of the visual
    // rather than the visual itself
    internal static Point TextureCoordsToVisualCoords(Point uv, Rect descBounds)
    {
        return new Point(uv.X * descBounds.Width + descBounds.Left,
            uv.Y * descBounds.Height + descBounds.Top);
    }

    internal static bool GetIntersectionInfo(RayHitTestResult rayHitResult, out Point outputPoint)
    {
        var success = false;
        outputPoint = new Point();

        // try to cast to a RaymeshGeometry3DHitTestResult
        if (rayHitResult is RayMeshGeometry3DHitTestResult rayMeshResult)
        {
            // we can now extract the mesh and visual for the object we hit
            var geom = rayMeshResult.MeshHit;

            // pull the barycentric coordinates of the intersection point
            var vertexWeight1 = rayMeshResult.VertexWeight1;
            var vertexWeight2 = rayMeshResult.VertexWeight2;
            var vertexWeight3 = rayMeshResult.VertexWeight3;

            // the indices in to where the actual intersection occurred
            var index1 = rayMeshResult.VertexIndex1;
            var index2 = rayMeshResult.VertexIndex2;
            var index3 = rayMeshResult.VertexIndex3;

            var textureCoordinates = geom.TextureCoordinates;

            // texture coordinates of the three vertices hit
            // in the case that no texture coordinates are supplied we will simply
            // treat it as if no intersection occurred
            if (textureCoordinates != null &&
                index1 < textureCoordinates.Count &&
                index2 < textureCoordinates.Count &&
                index3 < textureCoordinates.Count)
            {
                var texCoord1 = textureCoordinates[index1];
                var texCoord2 = textureCoordinates[index2];
                var texCoord3 = textureCoordinates[index3];

                // get the final uv values based on the barycentric coordinates
                outputPoint = new Point(texCoord1.X * vertexWeight1 +
                                        texCoord2.X * vertexWeight2 +
                                        texCoord3.X * vertexWeight3,
                    texCoord1.Y * vertexWeight1 +
                    texCoord2.Y * vertexWeight2 +
                    texCoord3.Y * vertexWeight3);
                success = true;
            }
        }

        return success;
    }

    internal static Point VisualCoordsToTextureCoords(Point pt, Visual visual)
    {
        return VisualCoordsToTextureCoords(pt, visual.CalculateSubgraphRenderBoundsOuterSpace());
    }

    // same as the above except we now take the rectangle giving the bounds of the visual
    // rather than the visual itself
    internal static Point VisualCoordsToTextureCoords(Point pt, Rect descBounds)
    {
        return new Point((pt.X - descBounds.Left) / (descBounds.Right - descBounds.Left),
            (pt.Y - descBounds.Top) / (descBounds.Bottom - descBounds.Top));
    }

    private void GenerateMaterial()
    {
        var material = Material;

        // We clone the material so that we can modify parts of it without affecting the
        // original material that it came from.
        if (material != null) material = material.CloneCurrentValue();

        ((GeometryModel3D)Visual3DModel).Material = material;

        if (material != null) SwapInCyclicBrush(material);
    }

    internal static void OnVisualChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var viewport2DVisual3D = (Viewport2DVisual3D)sender;

        // remove the old parent, add on a new one
        var oldValue = (Visual)e.OldValue;
        var newValue = (Visual)e.NewValue;

        if (oldValue != newValue)
        {
            //
            // The following code deals with properly setting up the new child to have its inheritance context
            // only point towards this Viewport2DVisual3D.
            //
            // When we add the new visual as a child, if that visual is an FE (which most will be) we expect it to
            // clear the inheritance context (IC) since it has a visual parent.  In the case of a non-FE they don't
            // deal with ICs anyway, so they should have a null IC.  The Assert that follows then guards against 
            // the child not having a null inheritance context.
            //
            // We then set the target Visual on the internal brush to be this new visual.  Since when we created
            // the brush we set it to not be an inheritance context, the InheritanceContext should still be null.
            //
            // We become the IC after returning from this function, since the function that calls this change handler
            // will set us as the IC.
            //

            if (viewport2DVisual3D.CacheMode as BitmapCache != null)
            {
                viewport2DVisual3D.InternalBitmapCacheBrush.Target = newValue;
                Debug.Assert(newValue == null || newValue.InheritanceContext == null,
                    "Expected BitmapCacheBrush to remove the InheritanceContext on newValue");
            }
            else
            {
                // Add ourselves as the parent of the object
                viewport2DVisual3D.RemoveVisualChild(oldValue);
                viewport2DVisual3D.AddVisualChild(newValue);

                Debug.Assert(newValue == null || newValue.InheritanceContext == null,
                    "Expected AddVisualChild to remove the InheritanceContext on newValue");

                // Change the brush's target
                viewport2DVisual3D.InternalVisualBrush.Visual = newValue;

                // setting the visual brush to use this new child should not invalidate our previous condition
                Debug.Assert(newValue == null || newValue.InheritanceContext == null,
                    "Expected the InternalVisualBrush not to set the InheritanceContext");
            }
        }
    }

    private void AddVisualChild(Visual child)
    {
        if (child == null) return;

        if (child._parent != null) throw new ArgumentException(SR.Visual_HasParent);

        // Set the parent pointer.

        child._parent = this;

        // NOTE: Since the 2D object is on a VisualBrush, it will allow it to handle
        // the dirtyness of the 2D object, realization information, as well as layout.  See
        // Visual(3D).AddVisualChild for the things they propagate on adding a new child

        // Fire notifications
        OnVisualChildrenChanged(child, null);
        child.FireOnVisualParentChanged(null);
    }

    private void RemoveVisualChild(Visual child)
    {
        if (child == null || child._parent == null) return;

        if (child._parent != this) throw new ArgumentException(SR.Visual_NotChild);

        // NOTE: We'll let the VisualBrush handle final cleanup from the channel
        //

        child._parent = null;

        // NOTE: We also let the VisualBrush handle any flag propagation issues (so Visual(3D).RemoveVisualChild for
        //       the things they propagate) as well as layout.

        // Fire notifications
        child.FireOnVisualParentChanged(this);
        OnVisualChildrenChanged(null, child);
    }

    private VisualBrush CreateVisualBrush()
    {
        VisualBrush vb = new()
        {
            // We don't want the VisualBrush being the InheritanceContext for the Visual it contains.  Rather we want
            // that to be the Viewport2DVisual3D itself.
            CanBeInheritanceContext = false,

            ViewportUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.None
        };

        // set any rendering options in the visual brush - we do this to still give access to these caching hints
        // without exposing the visual brush
        RenderOptions.SetCachingHint(vb, (CachingHint)GetValue(CachingHintProperty));
        RenderOptions.SetCacheInvalidationThresholdMinimum(vb,
            (double)GetValue(CacheInvalidationThresholdMinimumProperty));
        RenderOptions.SetCacheInvalidationThresholdMaximum(vb,
            (double)GetValue(CacheInvalidationThresholdMaximumProperty));

        return vb;
    }

    private BitmapCacheBrush CreateBitmapCacheBrush()
    {
        BitmapCacheBrush bcb = new()
        {
            // We don't want the cache brush being the InheritanceContext for the Visual it contains.  Rather we want
            // that to be the Viewport2DVisual3D itself.
            CanBeInheritanceContext = false,

            // Ensure that the brush supports rendering all properties on the Visual to match VisualBrush behavior.
            AutoWrapTarget = true,

            BitmapCache = CacheMode as BitmapCache
        };
        return bcb;
    }

    private void SwapInCyclicBrush(Material material)
    {
        var numMaterialsSwapped = 0;
        Stack<Material> materialStack = new();
        materialStack.Push(material);

        var internalBrush = CacheMode as BitmapCache != null ? InternalBitmapCacheBrush : (Brush)InternalVisualBrush;

        while (materialStack.Count > 0)
        {
            var currMaterial = materialStack.Pop();

            if (currMaterial is DiffuseMaterial diffMaterial)
            {
                if ((bool)diffMaterial.GetValue(IsVisualHostMaterialProperty))
                {
                    diffMaterial.Brush = internalBrush;
                    numMaterialsSwapped++;
                }
            }
            else if (currMaterial is EmissiveMaterial emmMaterial)
            {
                if ((bool)emmMaterial.GetValue(IsVisualHostMaterialProperty))
                {
                    emmMaterial.Brush = internalBrush;
                    numMaterialsSwapped++;
                }
            }
            else if (currMaterial is SpecularMaterial specMaterial)
            {
                if ((bool)specMaterial.GetValue(IsVisualHostMaterialProperty))
                {
                    specMaterial.Brush = internalBrush;
                    numMaterialsSwapped++;
                }
            }
            else if (currMaterial is MaterialGroup matGroup)
            {
                // the IsVisualHostMaterialProperty should not be set on a MaterialGroup - verify that
                if ((bool)matGroup.GetValue(IsVisualHostMaterialProperty))
                    throw new ArgumentException(SR.Viewport2DVisual3D_MaterialGroupIsInteractiveMaterial,
                        nameof(material));

                // iterate over the children and put them on the stack of materials to modify
                var children = matGroup.Children;

                if (children != null)
                    for (int i = 0, count = children.Count; i < count; i++)
                    {
                        var m = children[i];
                        materialStack.Push(m);
                    }
            }
            else
            {
                Invariant.Assert(true,
                    "Unexpected Material type encountered.  V2DV3D handles DiffuseMaterial, EmissiveMaterial, SpecularMaterial, and MaterialGroup.");
            }
        }

        // throw if there is more than 1 interactive material
        if (numMaterialsSwapped > 1)
            throw new ArgumentException(SR.Viewport2DVisual3D_MultipleInteractiveMaterials, nameof(material));
    }

    internal static void OnGeometryChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var viewport2DVisual3D = (Viewport2DVisual3D)sender;

        viewport2DVisual3D.InvalidateAllCachedValues();

        if (!e.IsASubPropertyChange)
            ((GeometryModel3D)viewport2DVisual3D.Visual3DModel).Geometry = viewport2DVisual3D.Geometry;
    }

    private void InvalidateAllCachedValues()
    {
        // invalidate all of them
        InternalPositionsCache = null;
        InternalTextureCoordinatesCache = null;
        InternalTriangleIndicesCache = null;
    }

    internal static void OnMaterialPropertyChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var viewport2DVisual3D = (Viewport2DVisual3D)sender;

        viewport2DVisual3D.GenerateMaterial();
    }

    public static void SetIsVisualHostMaterial(Material element, bool value)
    {
        // We should throw ArgumentNullException if element is null.
        element.SetValue(IsVisualHostMaterialProperty, BooleanBoxes.Box(value));
    }

    public static bool GetIsVisualHostMaterial(Material element)
    {
        // We should throw ArgumentNullException if element is null.
        return (bool)element.GetValue(IsVisualHostMaterialProperty);
    }

    internal static void OnCacheModeChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var viewport2DVisual3D = (Viewport2DVisual3D)sender;

        var oldValue = (CacheMode)e.OldValue as BitmapCache;
        var newValue = (CacheMode)e.NewValue as BitmapCache;

        if (oldValue != newValue)
        {
            viewport2DVisual3D.InternalBitmapCacheBrush.BitmapCache = newValue;

            //
            // The BitmapCacheBrush doesn't point directly at the Visual like the VisualBrush does,
            // since BitmapCacheBrush ignores most properties on a Visual by design.  In order for
            // those properties to be respected to match the internal VisualBrush's behavior, we insert
            // a dummy Visual node between the V2DV3D and its 2D Visual.  We then target the dummy
            // node with the brush instead.
            //

            if (oldValue == null)
            {
                //
                // If we are swapping from using the VisualBrush to using the BitmapCacheBrush...
                //

                // Remove the visual child from the V2DV3D and add the dummy child.
                viewport2DVisual3D.RemoveVisualChild(viewport2DVisual3D.Visual);
                viewport2DVisual3D.AddVisualChild(viewport2DVisual3D.InternalBitmapCacheBrush.InternalTarget);

                Debug.Assert(viewport2DVisual3D.InternalBitmapCacheBrush.InternalTarget == null
                             || viewport2DVisual3D.InternalBitmapCacheBrush.InternalTarget.InheritanceContext == null,
                    "Expected AddVisualChild to remove the InheritanceContext on InternalTarget");

                // Swap the brush pointing to the visual.  The cache brush will re-parent the visual to the dummy.
                viewport2DVisual3D.InternalVisualBrush.Visual = null;
                viewport2DVisual3D.InternalBitmapCacheBrush.Target = viewport2DVisual3D.Visual;

                // setting the cache brush to use this new child should not invalidate our previous condition
                Debug.Assert(viewport2DVisual3D.InternalBitmapCacheBrush.InternalTarget == null
                             || viewport2DVisual3D.InternalBitmapCacheBrush.InternalTarget.InheritanceContext == null,
                    "Expected the InternalBitmapCacheBrush not to set the InheritanceContext");
            }

            if (newValue == null)
            {
                //
                // If we are swapping from using the BitmapCacheBrush to using the VisualBrush...
                //

                // Swap the brush pointing to the visual.  The cache brush will remove the dummy as the parent
                // of the visual.
                viewport2DVisual3D.InternalBitmapCacheBrush.Target = null;
                viewport2DVisual3D.InternalVisualBrush.Visual = viewport2DVisual3D.Visual;

                // Remove the dummy child and re-add the visual as the V2DV3D's child.
                viewport2DVisual3D.RemoveVisualChild(viewport2DVisual3D.InternalBitmapCacheBrush.InternalTarget);
                viewport2DVisual3D.AddVisualChild(viewport2DVisual3D.Visual);

                Debug.Assert(viewport2DVisual3D.Visual == null || viewport2DVisual3D.Visual.InheritanceContext == null,
                    "Expected AddVisualChild to remove the InheritanceContext on Visual");
            }

            // If we changed from using one brush to the other we need to regenerate the Material.
            if (oldValue == null || newValue == null) viewport2DVisual3D.GenerateMaterial();
        }
    }

    protected override Visual3D GetVisual3DChild(int index)
    {
        throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
    }

    internal override DependencyObject InternalGet2DOr3DVisualChild(int index)
    {
        var visualChild = Visual;

        if (index != 0 || visualChild == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        return visualChild;
    }

    private static void OnCachingHintChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewport2D = (Viewport2DVisual3D)d;

        RenderOptions.SetCachingHint(viewport2D.InternalVisualBrush, (CachingHint)e.NewValue);
    }


    private static void OnCacheInvalidationThresholdMinimumChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var viewport2D = (Viewport2DVisual3D)d;

        RenderOptions.SetCacheInvalidationThresholdMinimum(viewport2D.InternalVisualBrush, (double)e.NewValue);
    }

    private static void OnCacheInvalidationThresholdMaximumChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var viewport2D = (Viewport2DVisual3D)d;

        RenderOptions.SetCacheInvalidationThresholdMaximum(viewport2D.InternalVisualBrush, (double)e.NewValue);
    }
}