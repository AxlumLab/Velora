// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Diagnostics;
using System.Windows.Markup;
using System.Windows.Media.Composition;
using System.Windows.Media.Effects;
using MS.Internal;
using MS.Internal.Media;
using MS.Internal.Media3D;

namespace System.Windows.Media.Media3D;

[ContentProperty("Children")]
public sealed class Viewport3DVisual : Visual, DUCE.IResource, IVisual3DContainer
{
    public static readonly DependencyProperty CameraProperty =
        DependencyProperty.Register(
            "Camera",
            typeof(Camera),
            typeof(Viewport3DVisual),
            new PropertyMetadata(
                FreezableOperations.GetAsFrozen(new PerspectiveCamera()),
                CameraPropertyChanged),
            delegate { return MediaContext.CurrentMediaContext.WriteAccessEnabled; });

    public static readonly DependencyProperty ViewportProperty =
        DependencyProperty.Register(
            "Viewport",
            typeof(Rect),
            typeof(Viewport3DVisual),
            new PropertyMetadata(Rect.Empty, ViewportPropertyChanged),
            delegate { return MediaContext.CurrentMediaContext.WriteAccessEnabled; });

    private Rect3D _bboxChildrenSubgraph3D;

    private DependencyObject _inheritanceContextForChildren;


    private VisualProxy _proxy3D;

    public Viewport3DVisual() : base(DUCE.ResourceType.TYPE_VIEWPORT3DVISUAL)
    {
        Children = new Visual3DCollection(this);
    }


    public DependencyObject Parent => VisualParent;

    public Geometry Clip
    {
        get => VisualClip;
        set => VisualClip = value;
    }

    public double Opacity
    {
        get => VisualOpacity;
        set => VisualOpacity = value;
    }

    public Brush OpacityMask
    {
        get => VisualOpacityMask;
        set => VisualOpacityMask = value;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapEffect BitmapEffect
    {
        get => VisualBitmapEffect;
        set => VisualBitmapEffect = value;
    }


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapEffectInput BitmapEffectInput
    {
        get => VisualBitmapEffectInput;
        set => VisualBitmapEffectInput = value;
    }

    public Rect ContentBounds => VisualContentBounds;

    public Transform Transform
    {
        get => VisualTransform;
        set => VisualTransform = value;
    }

    public Vector Offset
    {
        get => VisualOffset;
        set => VisualOffset = value;
    }

    public Rect DescendantBounds => VisualDescendantBounds;

    public Camera Camera
    {
        get => (Camera)GetValue(CameraProperty);

        set => SetValue(CameraProperty, value);
    }

    public Rect Viewport
    {
        get => (Rect)GetValue(ViewportProperty);

        set => SetValue(ViewportProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children { get; }

    internal override int InternalVisual2DOr3DChildrenCount => Children.Count;

    //
    // NOTE: Must only be called after PrecomputeContent().
    //
    private Rect3D BBoxSubgraph
    {
        get
        {
            Debug_VerifyCachedSubgraphBounds();

            return _bboxChildrenSubgraph3D;
        }
    }

    int DUCE.IResource.GetChannelCount()
    {
        return _proxy.Count;
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return _proxy.GetChannel(index);
    }

    DUCE.ResourceHandle DUCE.IResource.Get3DHandle(DUCE.Channel channel)
    {
        return _proxy3D.GetHandle(channel);
    }


    // CS0536: Intreface implementation must be public or explicit so we re-expose
    // the internal methods as an explicit implementation of an internal interface.
    void IVisual3DContainer.VerifyAPIReadOnly()
    {
        VerifyAPIReadOnly();
    }

    void IVisual3DContainer.VerifyAPIReadOnly(DependencyObject other)
    {
        VerifyAPIReadOnly(other);
    }

    void IVisual3DContainer.VerifyAPIReadWrite()
    {
        VerifyAPIReadWrite();
    }

    void IVisual3DContainer.VerifyAPIReadWrite(DependencyObject other)
    {
        VerifyAPIReadWrite(other);
    }

    // NOTE:  The code here is highly similar to AddChildCore in ModelVisual3D,
    //        but slightly different because the parent is 2D here.
    void IVisual3DContainer.AddChild(Visual3D child)
    {
        // It is invalid to modify the children collection that we
        // might be iterating during a property invalidation tree walk.
        if (IsVisualChildrenIterationInProgress)
            throw new InvalidOperationException(SR.CannotModifyVisualChildrenDuringTreeWalk);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(this);

        Debug.Assert(child != null);
        Debug.Assert(child.InternalVisualParent == null);

        child.SetParent(this);

        // set the inheritance context so databinding, etc... work
        _inheritanceContextForChildren?.ProvideSelfAsInheritanceContext(child, null);

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        // The child already might be dirty. Hence we need to propagate dirty information
        // from the parent and from the child.
        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        Visual3D.PropagateFlags(
            child,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        // We do not currently support layout in 3D
        // UIElement.PropagateResumeLayout(child);

        // Fire notifications
        OnVisualChildrenChanged(child, null);

        child.FireOnVisualParentChanged(null);
        VisualDiagnostics.OnVisualChildChanged(this, child, true);
    }

    // NOTE:  The code here is highly similar to RemoveChildCore in ModelVisual3D,
    //        but slightly different because the parent is 2D here.
    void IVisual3DContainer.RemoveChild(Visual3D child)
    {
        var index = child.ParentIndex;

        // It is invalid to modify the children collection that we
        // might be iterating during a property invalidation tree walk.
        if (IsVisualChildrenIterationInProgress)
            throw new InvalidOperationException(SR.CannotModifyVisualChildrenDuringTreeWalk);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(this);

        Debug.Assert(child != null);
        Debug.Assert(child.InternalVisualParent == this);

        VisualDiagnostics.OnVisualChildChanged(this, child, false);

        child.SetParent((Visual)null); // CS0121: Call is ambigious without casting null to Visual.

        // remove the inheritance context
        _inheritanceContextForChildren?.RemoveSelfAsInheritanceContext(child, null);

        //
        // Remove the child on all channels this visual is marshalled to.
        //

        for (int i = 0, limit = _proxy3D.Count; i < limit; i++)
        {
            var channel = _proxy3D.GetChannel(i);

            if (child.CheckFlagsAnd(channel, VisualProxyFlags.IsConnectedToParent))
            {
                child.SetFlags(channel, false, VisualProxyFlags.IsConnectedToParent);
                var childResource = (DUCE.IResource)child;
                childResource.RemoveChildFromParent(this, channel);
                childResource.ReleaseOnChannel(channel);
            }
        }

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        //
        // Force a full precompute and render pass for this visual.
        //

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        // We do not currently support layout in 3D
        // UIElement.PropagateSuspendLayout(child);

        child.FireOnVisualParentChanged(this);

        OnVisualChildrenChanged(null, child);
    }

    int IVisual3DContainer.GetChildrenCount()
    {
        return InternalVisual2DOr3DChildrenCount;
    }

    Visual3D IVisual3DContainer.GetChild(int index)
    {
        return (Visual3D)InternalGet2DOr3DVisualChild(index);
    }

    public new HitTestResult HitTest(Point point)
    {
        return base.HitTest(point);
    }

    public new void HitTest(HitTestFilterCallback filterCallback, HitTestResultCallback resultCallback,
        HitTestParameters hitTestParameters)
    {
        base.HitTest(filterCallback, resultCallback, hitTestParameters);
    }

    private static void CameraPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var owner = (Viewport3DVisual)d;

        if (!e.IsASubPropertyChange)
        {
            if (e.OldValue != null)
                owner.DisconnectAttachedResource(
                    VisualProxyFlags.Viewport3DVisual_IsCameraDirty,
                    (DUCE.IResource)e.OldValue);

            owner.SetFlagsOnAllChannels(true,
                VisualProxyFlags.Viewport3DVisual_IsCameraDirty | VisualProxyFlags.IsContentDirty);
        }

        owner.ContentsChanged(owner, EventArgs.Empty);
    }

    private static void ViewportPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var owner = (Viewport3DVisual)d;

        Debug.Assert(!e.IsASubPropertyChange,
            "How are we receiving sub property changes from a struct?");

        owner.SetFlagsOnAllChannels(true,
            VisualProxyFlags.Viewport3DVisual_IsViewportDirty | VisualProxyFlags.IsContentDirty);
        owner.ContentsChanged(owner, EventArgs.Empty);
    }

    internal override DependencyObject InternalGet2DOr3DVisualChild(int index)
    {
        return Children[index];
    }

    internal override HitTestResultBehavior HitTestPointInternal(
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        PointHitTestParameters hitTestParameters)
    {
        if (Children.Count != 0)
        {
            var rayParams =
                Camera.RayFromViewportPoint(
                    hitTestParameters.HitPoint,
                    Viewport.Size,
                    BBoxSubgraph,
                    out var distanceAdjustment);

            var result = Visual3D.HitTestChildren(filterCallback, rayParams, this);

            return rayParams.RaiseCallback(resultCallback, filterCallback, result, distanceAdjustment);
        }

        return HitTestResultBehavior.Continue;
    }

    protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
    {
        throw new NotSupportedException(
            SR.Format(SR.HitTest_Invalid, nameof(GeometryHitTestParameters), GetType().Name));
    }

    internal Point WorldToViewport(Point4D point)
    {
        var aspectRatio = M3DUtil.GetAspectRatio(Viewport.Size);
        var camera = Camera;

        if (camera != null)
        {
            var viewProjMatrix = camera.GetViewMatrix() * camera.GetProjectionMatrix(aspectRatio);
            point *= viewProjMatrix;

            Point point2D = new(point.X / point.W, point.Y / point.W);
            point2D *= M3DUtil.GetHomogeneousToViewportTransform(Viewport);

            return point2D;
        }

        return new Point(0, 0);
    }

    internal override Rect GetHitTestBounds()
    {
        return CalculateSubgraphBoundsInnerSpace();
    }

    internal override Rect CalculateSubgraphBoundsInnerSpace(bool renderBounds)
    {
        var camera = Camera;

        if (camera == null) return Rect.Empty;

        //
        // Cache the 3D bounding box for future use. Here we are relying on
        // the fact that this method is called by PrecomputeContent(),
        // which is called prior to all usages of _bboxChildrenSubgraph3D.
        //
        _bboxChildrenSubgraph3D = ComputeSubgraphBounds3D();

        if (_bboxChildrenSubgraph3D.IsEmpty)
            // Attempting to project empty bounds will result in NaNs which
            // which will ruin descendant bounds for the 2D tree.  We handle
            // this explicitly and early exit with the correct answer.
            return Rect.Empty;

        var viewport = Viewport;

        // Common Case: Viewport3DVisual in a collasped UIElement.
        if (viewport.IsEmpty)
            // Creating a 3D homogenous space to 2D viewport space transform
            // with an empty rectangle will result in NaNs which ruin the
            // descendant bounds for the 2D tree.  We handle this explicitly
            // and early exit with the correct answer.
            //
            // (Usage of Visibility="Collapsed" attribute in avalon Viewport3D element triggers assertion failed: IsWellOrdered())
            return Rect.Empty;

        var aspectRatio = M3DUtil.GetAspectRatio(viewport.Size);
        var viewProjMatrix = camera.GetViewMatrix() * camera.GetProjectionMatrix(aspectRatio);
        var projectedBounds2D = MILUtilities.ProjectBounds(ref viewProjMatrix, ref _bboxChildrenSubgraph3D);
        var homoToLocal = M3DUtil.GetHomogeneousToViewportTransform(viewport);
        MatrixUtil.TransformRect(ref projectedBounds2D, ref homoToLocal);

        return projectedBounds2D;
    }

    internal Rect3D ComputeSubgraphBounds3D()
    {
        var bboxChildrenSubgraph3D = Rect3D.Empty;

        for (int i = 0, count = Children.InternalCount; i < count; i++)
        {
            var child = Children.InternalGetItem(i);

            bboxChildrenSubgraph3D.Union(child.CalculateSubgraphBoundsOuterSpace());
        }

        return bboxChildrenSubgraph3D;
    }

    [Conditional("DEBUG")]
    private void Debug_VerifyCachedSubgraphBounds()
    {
        var currentBounds = Rect3D.Empty;
        currentBounds = ComputeSubgraphBounds3D();

        var cachedBounds = _bboxChildrenSubgraph3D;

        // The funny boolean logic below avoids asserts when the cached
        // bounds contain NaNs.  (NaN != NaN)
        var boundsAreEqual =
            !(cachedBounds.X < currentBounds.X || cachedBounds.X > currentBounds.X) &&
            !(cachedBounds.Y < currentBounds.Y || cachedBounds.Y > currentBounds.Y) &&
            !(cachedBounds.Z < currentBounds.Z || cachedBounds.Z > currentBounds.Z) &&
            !(cachedBounds.SizeX < currentBounds.SizeX || cachedBounds.SizeX > currentBounds.SizeX) &&
            !(cachedBounds.SizeY < currentBounds.SizeY || cachedBounds.SizeY > currentBounds.SizeY) &&
            !(cachedBounds.SizeZ < currentBounds.SizeZ || cachedBounds.SizeZ > currentBounds.SizeZ);

        if (!boundsAreEqual) Debug.Fail("Cached bbox subgraph is incorrect!");
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        var handle =
            base.AddRefOnChannelCore(channel);

        var created = _proxy3D.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_VISUAL3D);

        Debug.Assert(
            _proxy.Count == _proxy3D.Count,
            "Viewport has been marshalled to a different number of channels than the 3D content.");

        // If we are creating the Viewport3DVisual/Visual3D for the first
        // time on this channel we need to connect the 3D root.

        if (created)
            DUCE.Viewport3DVisualNode.Set3DChild(
                handle,
                _proxy3D.GetHandle(channel),
                channel);

        return handle;
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(
            _proxy.Count == _proxy3D.Count,
            "Viewport has been marshalled to a different number of channels than the 3D content.");

        base.ReleaseOnChannelCore(channel);

        _proxy3D.ReleaseOnChannel(channel);
    }

    internal override void PrecomputeContent()
    {
        base.PrecomputeContent();

        if (Children != null)
            for (int i = 0, count = Children.InternalCount; i < count; i++)
            {
                var child = Children.InternalGetItem(i);

                // This merely tells the Visual3Ds to update their bounds
                // caches if necessary. Later on we'll get the cached bounds
                // from calling Visual3D.CalculateSubgraphBounds
                child?.PrecomputeRecursive(out var bboxSubgraphChildIgnored);
            }
    }

    internal override void RenderContent(RenderContext ctx, bool isOnChannel)
    {
        var channel = ctx.Channel;

        //
        // At this point, the visual has to be marshalled. Force
        // marshalling of the camera and viewport in case we have
        // just created a new visual resource.
        //

        Debug.Assert(IsOnChannel(channel));
        var flags = _proxy.GetFlags(channel);


        //
        // Make sure the camera resource is being marshalled properly.
        //

        if ((flags & VisualProxyFlags.Viewport3DVisual_IsCameraDirty) != 0)
        {
            var camera = Camera;
            if (camera != null)
                DUCE.Viewport3DVisualNode.SetCamera(
                    ((DUCE.IResource)this).GetHandle(channel),
                    ((DUCE.IResource)camera).AddRefOnChannel(channel),
                    channel);
            else if (isOnChannel) /* camera == null */
                DUCE.Viewport3DVisualNode.SetCamera(
                    ((DUCE.IResource)this).GetHandle(channel),
                    DUCE.ResourceHandle.Null,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.Viewport3DVisual_IsCameraDirty);
        }


        //
        // Set the viewport if it's dirty.
        //

        if ((flags & VisualProxyFlags.Viewport3DVisual_IsViewportDirty) != 0)
        {
            DUCE.Viewport3DVisualNode.SetViewport(
                ((DUCE.IResource)this).GetHandle(channel),
                Viewport,
                channel);
            SetFlags(channel, false, VisualProxyFlags.Viewport3DVisual_IsViewportDirty);
        }


        //we only want to recurse in the children if the visual does not have a bitmap effect
        //or we are in the BitmapVisualManager render pass

        // Visit children of this node -----------------------------------------------------------------------

        Debug.Assert(!CheckFlagsAnd(channel, VisualProxyFlags.IsContentNodeConnected),
            "Only HostVisuals are expected to have a content node.");

        if (Children != null)
            for (uint i = 0; i < Children.InternalCount; i++)
            {
                var child = Children.InternalGetItem((int)i);

                if (child != null)
                {
                    if (child.CheckFlagsAnd(channel,
                            VisualProxyFlags.IsSubtreeDirtyForRender) || // or the visual is dirty
                        !child.IsOnChannel(channel)) // or the child has not been marshalled yet.
                        child.RenderRecursive(ctx);

                    if (child.IsOnChannel(channel))
                        if (!child.CheckFlagsAnd(channel, VisualProxyFlags.IsConnectedToParent))
                        {
                            DUCE.Visual3DNode.InsertChildAt(
                                _proxy3D.GetHandle(channel),
                                ((DUCE.IResource)child).GetHandle(channel),
                                i,
                                channel);

                            child.SetFlags(channel, true, VisualProxyFlags.IsConnectedToParent);
                        }
                }
            }
    }

    internal override void FreeContent(DUCE.Channel channel)
    {
        Debug.Assert(IsOnChannel(channel));
        var camera = Camera;

        if (camera != null)
            if (!CheckFlagsAnd(channel, VisualProxyFlags.Viewport3DVisual_IsCameraDirty))
            {
                ((DUCE.IResource)camera).ReleaseOnChannel(channel);

                SetFlagsOnAllChannels(true, VisualProxyFlags.Viewport3DVisual_IsCameraDirty);
            }

        if (Children != null)
            for (var i = 0; i < Children.InternalCount; i++)
            {
                var visual = Children.InternalGetItem(i);
                ((DUCE.IResource)visual).ReleaseOnChannel(channel);
            }

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        base.FreeContent(channel);
    }

    // Notify the Viewport3DVisual that the Visual3D subtree it hosts
    // has been modified.
    internal void Visual3DTreeChanged()
    {
        // The Visual3D tree is plugged into the 2D Visual tree via the
        // same extensibility point we use for "content".
        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        ContentsChanged(this, EventArgs.Empty);
    }


    // Because 2D Visuals and FEs do not participate in inheritance context
    // we allow this backdoor for a Viewport3D to set itself as the inheritance
    // context of the Visual3DCollection it exposes as Children.
    internal void SetInheritanceContextForChildren(DependencyObject inheritanceContextForChildren)
    {
        _inheritanceContextForChildren = inheritanceContextForChildren;
    }
}