// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//      Defines a node in the composition scene graph.

using System.Globalization;
using System.Windows.Diagnostics;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Composition;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Internal.Media;
using MS.Internal.Media3D;


// PUBLIC API EXPOSURE RULES
//
// If you expose a public/protected API you need to check a couple things:
//
// A) Call the correct version of VerifyAPI.  This checks the following
//      1) That the calling thread has entered the context of this object
//      2) That the current object is not disposed.
//      3) If another object is passed in, that it has the same
//         context affinity as this object.  This should be used for
//         arguments to the API
//      4) That the current permissions are acceptable.
//
// B) That other arguments are not disposed if needed.
//
//

namespace System.Windows.Media;

// this class is used to wrap the Map struct into an object so
// that we can use it with the UncommonField infrastructure.
internal class MapClass
{
    public DUCE.Map<bool> _map_ofBrushes;

    internal MapClass()
    {
        _map_ofBrushes = new DUCE.Map<bool>();
    }

    internal bool IsEmpty => _map_ofBrushes.IsEmpty();
}

public abstract class Visual : DependencyObject, DUCE.IResource
{
    private const VisualProxyFlags c_ProxyFlagsDirtyMask =
        VisualProxyFlags.IsSubtreeDirtyForRender
        | VisualProxyFlags.IsContentDirty
        | VisualProxyFlags.IsTransformDirty
        | VisualProxyFlags.IsGuidelineCollectionDirty
        | VisualProxyFlags.IsClipDirty
        | VisualProxyFlags.IsOpacityDirty
        | VisualProxyFlags.IsOpacityMaskDirty
        | VisualProxyFlags.IsOffsetDirty
        | VisualProxyFlags.IsEdgeModeDirty
        | VisualProxyFlags.IsEffectDirty
        | VisualProxyFlags.IsBitmapScalingModeDirty
        | VisualProxyFlags.IsScrollableAreaClipDirty
        | VisualProxyFlags.IsClearTypeHintDirty
        | VisualProxyFlags.IsCacheModeDirty
        | VisualProxyFlags.IsTextRenderingModeDirty
        | VisualProxyFlags.IsTextHintingModeDirty;


    private const VisualProxyFlags c_Viewport3DProxyFlagsDirtyMask =
        VisualProxyFlags.Viewport3DVisual_IsCameraDirty
        | VisualProxyFlags.Viewport3DVisual_IsViewportDirty;

    private const uint TreeLevelLimit = 0x7FF;


    internal static readonly UncommonField<BitmapEffectState> BitmapEffectStateField = new();

    //
    // Store the cyclic brushes that hold on to this visual. Also store the corresponding
    // number of channel, on which that cyclic brush holds on to this visual.
    //
    private static readonly UncommonField<Dictionary<ICyclicBrush, int>> CyclicBrushToChannelsMapField
        = new();

    //
    // Store the channels on which cyclic brushes hold on to this visual. Also store the
    // corresponding number of cyclic brushes on that channel, holding on to this visual.
    //
    private static readonly UncommonField<Dictionary<DUCE.Channel, int>> ChannelsToCyclicBrushMapField
        = new();

    internal static readonly UncommonField<int> DpiIndex = new();
    private static readonly UncommonField<Geometry> ClipField = new();
    private static readonly UncommonField<double> OpacityField = new(1.0);
    private static readonly UncommonField<Brush> OpacityMaskField = new();
    private static readonly UncommonField<EdgeMode> EdgeModeField = new();
    private static readonly UncommonField<BitmapScalingMode> BitmapScalingModeField = new();
    private static readonly UncommonField<ClearTypeHint> ClearTypeHintField = new();

    private static readonly UncommonField<Transform> TransformField = new();
    private static readonly UncommonField<Effect> EffectField = new();
    private static readonly UncommonField<CacheMode> CacheModeField = new();

    private static readonly UncommonField<DoubleCollection> GuidelinesXField = new();
    private static readonly UncommonField<DoubleCollection> GuidelinesYField = new();

    private static readonly UncommonField<AncestorChangedEventHandler> AncestorChangedEventField
        = new();

    private static readonly UncommonField<BitmapEffectState> UserProvidedBitmapEffectData = new();

    private static readonly UncommonField<Rect?> ScrollableAreaClipField = new(null);

    private static readonly UncommonField<TextRenderingMode> TextRenderingModeField = new();
    private static readonly UncommonField<TextHintingMode> TextHintingModeField = new();


    // bbox in inner coordinate space of this node including its children.
    private Rect _bboxSubgraph = Rect.Empty;
    private VisualFlags _flags;

    private Vector _offset;

    // We may have to change the API so that we can save
    // here. For now that is good enough.
    internal DependencyObject _parent;

    // index in parent child array. no meaning if parent is null.
    // note that we maintain in debug that the _parentIndex is -1 if the parent is null.
    // Exception: children added to TextBoxView and InkPresenter.
    internal int _parentIndex;

    internal VisualProxy _proxy;


    internal Visual(DUCE.ResourceType resourceType)
    {
#if DEBUG
        _parentIndex = -1;
#endif

        switch (resourceType)
        {
            case DUCE.ResourceType.TYPE_VISUAL:
                // Default setting
                break;

            case DUCE.ResourceType.TYPE_VIEWPORT3DVISUAL:
                SetFlags(true, VisualFlags.IsViewport3DVisual);
                break;

            default:
                Debug.Fail("TYPE_VISUAL or TYPE_VIEWPORT3DVISUAL expected.");
                break;
        }
    }


    protected Visual() : this(DUCE.ResourceType.TYPE_VISUAL)
    {
    }


    // Are we in the process of iterating the visual children.
    // This flag is set during a descendents walk, for property invalidation.
    internal bool IsVisualChildrenIterationInProgress
    {
        get => CheckFlagsAnd(VisualFlags.IsVisualChildrenIterationInProgress);

        set => SetFlags(value, VisualFlags.IsVisualChildrenIterationInProgress);
    }


    internal bool IsRootElement
    {
        get => CheckFlagsAnd(VisualFlags.ShouldPostRender);

        set => SetFlags(value, VisualFlags.ShouldPostRender);
    }

    internal Rect VisualContentBounds
    {
        get
        {
            // Probably too restrictive. Let's see who wants it during OnRender.
            VerifyAPIReadWrite();

            return GetContentBounds();
        }
    }


    internal Rect VisualDescendantBounds
    {
        get
        {
            // Probably too restrictive. Let's see who wants it during OnRender.
            VerifyAPIReadWrite();

            var bboxSubgraph = CalculateSubgraphBoundsInnerSpace();

            // If bounding box has NaN, then we set the bounding box to infinity.
            if (DoubleUtil.RectHasNaN(bboxSubgraph))
            {
                bboxSubgraph.X = double.NegativeInfinity;
                bboxSubgraph.Y = double.NegativeInfinity;
                bboxSubgraph.Width = double.PositiveInfinity;
                bboxSubgraph.Height = double.PositiveInfinity;
            }

            return bboxSubgraph;
        }
    }


    protected virtual int VisualChildrenCount => 0;

    internal int InternalVisualChildrenCount =>
        // Call the right virtual method.
        VisualChildrenCount;

    internal virtual int InternalVisual2DOr3DChildrenCount =>
        // Call the right virtual method.
        VisualChildrenCount;

    internal bool HasVisualChildren => (_flags & VisualFlags.HasChildren) != 0;

    //This is used by LayoutManager as a perf optimization for layout updates.
    //During layout updates, LM needs to find which areas of the visual tree
    //are higher in the tree - they have to be processed first to avoid multiple
    //updates of lower descendants. The tree level counter is maintained by
    //UIElement.PropagateResume/SuspendLayout methods and uses 8 bits in VisualFlags to
    //keep the count.
    internal uint TreeLevel
    {
        get => ((uint)_flags & 0xFFE00000) >> 21;
        set
        {
            if (value > TreeLevelLimit)
                throw new InvalidOperationException(SR.Format(SR.LayoutManager_DeepRecursion, TreeLevelLimit));

            _flags = (VisualFlags)(((uint)_flags & 0x001FFFFF) | (value << 21));
        }
    }


    protected DependencyObject VisualParent
    {
        get
        {
            VerifyAPIReadOnly();

            return InternalVisualParent;
        }
    }

    internal DependencyObject InternalVisualParent => _parent;


    protected internal Transform VisualTransform
    {
        get
        {
            VerifyAPIReadOnly();

            return TransformField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite(value);

            var transform = TransformField.GetValue(this);
            if (transform == value) return;

            var newTransform = value;

            // Add changed notifications for the new transform if necessary.
            if (newTransform != null && !newTransform.IsFrozen) newTransform.Changed += TransformChangedHandler;

            if (transform != null)
            {
                //
                // Remove changed notifications for the old transform if necessary.
                //

                if (!transform.IsFrozen) transform.Changed -= TransformChangedHandler;

                //
                // Disconnect the transform from this visual.
                //

                DisconnectAttachedResource(
                    VisualProxyFlags.IsTransformDirty,
                    transform);
            }

            //
            // Set the new clip and mark it dirty
            //

            TransformField.SetValue(this, newTransform);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsTransformDirty);

            TransformChanged(null, null);
        }
    }

    protected internal Effect VisualEffect
    {
        get
        {
            VerifyAPIReadOnly();

            return VisualEffectInternal;
        }
        protected set
        {
            VerifyAPIReadWrite(value);

            // Legacy BitmapEffects and new Effects cannot be mixed because the new image effect
            // pipeline may be used to emulate a legacy BitmapEffect.
            var bed = UserProvidedBitmapEffectData.GetValue(this);
            if (bed != null)
            {
                if (value != null) // UIElement has a tendency to set a lot of properties to null even if it
                    // never set a property to a different value in the first place.
                    // If a BitmapEffect is set, the user cannot set an Effect, since
                    // mixing of legacy BitmapEffects is not allowed with Effects.
                    throw new Exception(SR.Effect_CombinedLegacyAndNew);

                return;
            }

            VisualEffectInternal = value;
        }
    }

    internal Effect VisualEffectInternal
    {
        get
        {
            // Legacy BitmapEffects and new Effects cannot be mixed because the new image effect
            // pipeline may be used to emulate a legacy BitmapEffect. Therefore, if a BitmapEffect is
            // assigned to this node, the Effect is conceptually not set and null must be returned
            // from this getter. If no BitmapEffect is set on this node, the Effect has been provided
            // by the user and therefore the Effect is returned.

            if (NodeHasLegacyBitmapEffect) return null;

            return EffectField.GetValue(this);
        }

        set
        {
            var imageEffect = EffectField.GetValue(this);
            if (imageEffect == value) return;

            var newEffect = value;

            // Add changed notifications for the new Effect if necessary.
            if (newEffect != null && !newEffect.IsFrozen) newEffect.Changed += EffectChangedHandler;

            if (imageEffect != null)
            {
                //
                // Remove changed notifications for the old Effect if necessary.
                //

                if (!imageEffect.IsFrozen) imageEffect.Changed -= EffectChangedHandler;

                //
                // Disconnect the Effect from this visual.
                //

                DisconnectAttachedResource(
                    VisualProxyFlags.IsEffectDirty,
                    imageEffect);
            }

            //
            // Set the new effect and mark it dirty
            //

            SetFlags(newEffect != null, VisualFlags.NodeHasEffect);

            EffectField.SetValue(this, newEffect);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsEffectDirty);

            EffectChanged(null, null);
        }
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected internal BitmapEffect VisualBitmapEffect
    {
        get
        {
            VerifyAPIReadOnly();

            var bed = UserProvidedBitmapEffectData.GetValue(this);

            if (bed != null) return bed.BitmapEffect;

            return null;
        }

        protected set
        {
            VerifyAPIReadWrite(value);

            //
            // Figure out if a image effect has been provided by the user. If so, calling this API is illegal
            // since new Effects and legacy BitmapEffects cannot be mixed.

            var imageEffect = EffectField.GetValue(this);
            var bed = UserProvidedBitmapEffectData.GetValue(this);
            if (bed == null
                && imageEffect != null)

            {
                if (value != null) // Allowing incoming value of null because UIElements tend
                    // to aggressively set this property to null even if it has never been set.
                    // If no BitmapEffect is set and an Effect is set, the Effect has been
                    // provided by the user and not by emulation. Since mixing of legacy
                    // BitmapEffects is not allowed with Effects, setting a BitmapEffect is illegal.
                    throw new Exception(SR.Effect_CombinedLegacyAndNew);

                return;
            }


            //
            // To enable emulation of the legacy effects on top of the new effects pipeline, store the
            // bitmap effect information in our staging uncommon field: UserProvidedBitmapEffectData.

            var oldBitmapEffect = bed?.BitmapEffect;
            if (oldBitmapEffect == value) // If new and old value are the same, this set call can be treated as a no-op.
                return;

            var newBitmapEffect = value;

            if (newBitmapEffect == null)
            {
                Debug.Assert(bed != null,
                    "Must be non-null because otherwise the code would have earlied out where new value is compared against old value.");
                // The following line of code will effectively set the BitmapEffectInput property to null. This is strange behavior for WPF properties, but follows the
                // original BitmapEffects implementation.
                UserProvidedBitmapEffectData.SetValue(this, null);
            }
            else
            {
                if (bed == null)
                {
                    bed = new BitmapEffectState();
                    UserProvidedBitmapEffectData.SetValue(this, bed);
                }

                bed.BitmapEffect = newBitmapEffect;
            }

            if (newBitmapEffect != null && !newBitmapEffect.IsFrozen)
                newBitmapEffect.Changed += BitmapEffectEmulationChanged;
            if (oldBitmapEffect != null && !oldBitmapEffect.IsFrozen)
                oldBitmapEffect.Changed -= BitmapEffectEmulationChanged;

            // Notify about the bitmap effect changes to configure the new emulation.
            BitmapEffectEmulationChanged(null, null);
        }
    }


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected internal BitmapEffectInput VisualBitmapEffectInput
    {
        get
        {
            VerifyAPIReadOnly();

            var bed = UserProvidedBitmapEffectData.GetValue(this);

            if (bed != null) return bed.BitmapEffectInput;

            return null;
        }

        protected set
        {
            VerifyAPIReadWrite(value);

            //
            // Figure out if a image effect has been provided by the user. If so, calling this API is illegal
            // sinc new Effects and legacy BitmapEffects cannot be mixed.

            var imageEffect = EffectField.GetValue(this);
            var bed = UserProvidedBitmapEffectData.GetValue(this);
            if (bed == null && imageEffect != null)
            {
                if (value != null) // Allowing null because parser and UIElement tend to set this property to null
                    // even if it has never been set to non-null.
                    // If no BitmapEffect is set and an Effect is set, the Effect has been
                    // provided by the user. Since mixing of legacy BitmapEffects is not allowed with
                    // Effects, setting a BitmapEffect is illegal.
                    throw new Exception(SR.Effect_CombinedLegacyAndNew);

                return;
            }


            //
            // To enable emulation of the legacy effects on top of the new effects pipeline, store the
            // bitmap effect input information in our staging uncommon field: UserProvidedBitmapEffectData.

            var oldBitmapEffectInput = bed?.BitmapEffectInput;
            var newBitmapEffectInput = value;

            if (oldBitmapEffectInput ==
                newBitmapEffectInput) // If new and old value are the same, this set call can be treated as a no-op.
                return;

            // Make sure there is a BitmapEffectData instance allocated.
            if (bed == null)
            {
                bed = new BitmapEffectState();
                UserProvidedBitmapEffectData.SetValue(this, bed);
            }

            bed.BitmapEffectInput = newBitmapEffectInput;


            if (newBitmapEffectInput != null && !newBitmapEffectInput.IsFrozen)
                newBitmapEffectInput.Changed += BitmapEffectEmulationChanged;
            if (oldBitmapEffectInput != null && !oldBitmapEffectInput.IsFrozen)
                oldBitmapEffectInput.Changed -= BitmapEffectEmulationChanged;

            // Notify about the bitmap effect changes to configure the new emulation.
            BitmapEffectEmulationChanged(null, null);
        }
    }

    internal bool BitmapEffectEmulationDisabled
    {
        get => CheckFlagsAnd(VisualFlags.BitmapEffectEmulationDisabled);
        set
        {
            if (value != CheckFlagsAnd(VisualFlags.BitmapEffectEmulationDisabled))
            {
                SetFlags(value, VisualFlags.BitmapEffectEmulationDisabled);

                // Notify about the bitmap effect changes to configure the new emulation.
                BitmapEffectEmulationChanged(null, null);
            }
        }
    }

    internal BitmapEffect VisualBitmapEffectInternal
    {
        get
        {
            VerifyAPIReadOnly();

            if (NodeHasLegacyBitmapEffect) return BitmapEffectStateField.GetValue(this).BitmapEffect;

            return null;
        }

        set
        {
            var bitmapEffectState = BitmapEffectStateField.GetValue(this);

            var bitmapEffect = bitmapEffectState?.BitmapEffect;
            if (bitmapEffect == value) return;

            var newBitmapEffect = value;

            if (newBitmapEffect == null)
            {
                Debug.Assert(bitmapEffectState != null);

                BitmapEffectStateField.SetValue(this, null);
            }
            else
            {
                if (bitmapEffectState == null)
                {
                    bitmapEffectState = new BitmapEffectState();
                    BitmapEffectStateField.SetValue(this, bitmapEffectState);
                }

                bitmapEffectState.BitmapEffect = newBitmapEffect;

                Debug.Assert(EffectField.GetValue(this) == null,
                    "Not expecting both BitmapEffect and Effect to be set on the same node");
            }
        }
    }

    internal BitmapEffectInput VisualBitmapEffectInputInternal
    {
        get
        {
            VerifyAPIReadOnly();
            var bitmapEffectState = BitmapEffectStateField.GetValue(this);
            if (bitmapEffectState != null)
                return bitmapEffectState.BitmapEffectInput;

            return null;
        }

        set
        {
            VerifyAPIReadWrite();
            var bitmapEffectState = BitmapEffectStateField.GetValue(this);

            var bitmapEffectInput = bitmapEffectState?.BitmapEffectInput;
            if (bitmapEffectInput == value) return;

            var newBitmapEffectInput = value;

            if (bitmapEffectState == null)
            {
                bitmapEffectState = new BitmapEffectState();
                BitmapEffectStateField.SetValue(this, bitmapEffectState);
            }

            bitmapEffectState.BitmapEffectInput = newBitmapEffectInput;
        }
    }


    protected internal CacheMode VisualCacheMode
    {
        get
        {
            VerifyAPIReadOnly();

            return CacheModeField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite(value);

            var cacheMode = CacheModeField.GetValue(this);
            if (cacheMode == value) return;

            var newCacheMode = value;

            // Add changed notifications for the new cache mode if necessary.
            if (newCacheMode != null && !newCacheMode.IsFrozen) newCacheMode.Changed += CacheModeChangedHandler;

            if (cacheMode != null)
            {
                //
                // Remove changed notifications for the old cache mode if necessary.
                //

                if (!cacheMode.IsFrozen) cacheMode.Changed -= CacheModeChangedHandler;

                //
                // Disconnect the cache mode from this visual.
                //
                DisconnectAttachedResource(
                    VisualProxyFlags.IsCacheModeDirty,
                    cacheMode);
            }

            //
            // Set the new cache mode and mark it dirty
            //

            CacheModeField.SetValue(this, newCacheMode);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsCacheModeDirty);

            CacheModeChanged(null, null);
        }
    }

    protected internal Rect? VisualScrollableAreaClip
    {
        get
        {
            VerifyAPIReadOnly();

            return ScrollableAreaClipField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite();

            var currentValue = ScrollableAreaClipField.GetValue(this);

            if (currentValue != value)
            {
                ScrollableAreaClipField.SetValue(this, value);

                SetFlagsOnAllChannels(true, VisualProxyFlags.IsScrollableAreaClipDirty);

                ScrollableAreaClipChanged(null, null);
            }
        }
    }

    protected internal Geometry VisualClip
    {
        get
        {
            VerifyAPIReadOnly();

            return ClipField.GetValue(this);
        }
        protected set => ChangeVisualClip(value, false);
    }

    protected internal Vector VisualOffset
    {
        get =>
            // VerifyAPIReadOnly(); // Intentionally removed for performance reasons.
            _offset;
        protected set
        {
            VerifyAPIReadWrite();

            if (value != _offset) // Fuzzy comparison might be better here.
            {
                VisualFlags flags;

                _offset = value;

                SetFlagsOnAllChannels(true, VisualProxyFlags.IsOffsetDirty);

                flags = VisualFlags.IsSubtreeDirtyForPrecompute;

                PropagateFlags(
                    this,
                    flags,
                    VisualProxyFlags.IsSubtreeDirtyForRender);
            }
        }
    }

    protected internal double VisualOpacity
    {
        get
        {
            VerifyAPIReadOnly();

            return OpacityField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite();

            if (OpacityField.GetValue(this) == value) return;

            OpacityField.SetValue(this, value);

            // Microsoft: We need to do more here for animated opacity.

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsOpacityDirty);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);
        }
    }

    protected internal EdgeMode VisualEdgeMode
    {
        get
        {
            VerifyAPIReadOnly();

            return EdgeModeField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite();

            if (EdgeModeField.GetValue(this) == value) return;

            EdgeModeField.SetValue(this, value);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsEdgeModeDirty);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);
        }
    }

    protected internal BitmapScalingMode VisualBitmapScalingMode
    {
        get
        {
            VerifyAPIReadOnly();

            return BitmapScalingModeField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite();

            if (BitmapScalingModeField.GetValue(this) == value) return;

            BitmapScalingModeField.SetValue(this, value);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsBitmapScalingModeDirty);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);
        }
    }

    protected internal ClearTypeHint VisualClearTypeHint
    {
        get
        {
            VerifyAPIReadOnly();

            return ClearTypeHintField.GetValue(this);
        }
        set
        {
            VerifyAPIReadWrite();

            if (ClearTypeHintField.GetValue(this) == value) return;

            ClearTypeHintField.SetValue(this, value);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsClearTypeHintDirty);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);
        }
    }

    protected internal TextRenderingMode VisualTextRenderingMode
    {
        get
        {
            VerifyAPIReadOnly();

            return TextRenderingModeField.GetValue(this);
        }
        set
        {
            VerifyAPIReadWrite();

            if (TextRenderingModeField.GetValue(this) == value) return;

            TextRenderingModeField.SetValue(this, value);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsTextRenderingModeDirty);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);
        }
    }

    protected internal TextHintingMode VisualTextHintingMode
    {
        get
        {
            VerifyAPIReadOnly();

            return TextHintingModeField.GetValue(this);
        }
        set
        {
            VerifyAPIReadWrite();

            if (TextHintingModeField.GetValue(this) == value) return;

            TextHintingModeField.SetValue(this, value);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsTextHintingModeDirty);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);
        }
    }

    protected internal Brush VisualOpacityMask
    {
        get
        {
            VerifyAPIReadOnly();

            return OpacityMaskField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite(value);

            var opacityMask = OpacityMaskField.GetValue(this);
            if (opacityMask == value) return;

            var newOpacityMask = value;

            // Add changed notifications for the new opacity mask if necessary.
            if (newOpacityMask != null && !newOpacityMask.IsFrozen) newOpacityMask.Changed += OpacityMaskChangedHandler;

            if (opacityMask != null)
            {
                //
                // Remove changed notifications for the old opacity mask if necessary.
                //

                if (!opacityMask.IsFrozen) opacityMask.Changed -= OpacityMaskChangedHandler;

                //
                // Disconnect the opacity mask from this visual.
                //
                DisconnectAttachedResource(
                    VisualProxyFlags.IsOpacityMaskDirty,
                    opacityMask);
            }

            //
            // Set the new opacity mask and mark it dirty
            //

            OpacityMaskField.SetValue(this, newOpacityMask);

            SetFlagsOnAllChannels(true, VisualProxyFlags.IsOpacityMaskDirty);

            OpacityMaskChanged(null, null);
        }
    }


    protected internal DoubleCollection VisualXSnappingGuidelines
    {
        get
        {
            VerifyAPIReadOnly();

            return GuidelinesXField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite(value);

            var guidelines = GuidelinesXField.GetValue(this);
            if (guidelines == value) return;

            var newGuidelines = value;

            // Add changed notifications for the new guidelines if necessary.
            if (newGuidelines != null && !newGuidelines.IsFrozen) newGuidelines.Changed += GuidelinesChangedHandler;

            // Remove changed notifications for the old guidelines if necessary.
            if (guidelines != null && !guidelines.IsFrozen) guidelines.Changed -= GuidelinesChangedHandler;

            GuidelinesXField.SetValue(this, newGuidelines);

            GuidelinesChanged(null, null);
        }
    }


    protected internal DoubleCollection VisualYSnappingGuidelines
    {
        get
        {
            VerifyAPIReadOnly();

            return GuidelinesYField.GetValue(this);
        }
        protected set
        {
            VerifyAPIReadWrite(value);

            var guidelines = GuidelinesYField.GetValue(this);
            if (guidelines == value) return;

            var newGuidelines = value;

            // Add changed notifications for the new guidelines if necessary.
            if (newGuidelines != null && !newGuidelines.IsFrozen) newGuidelines.Changed += GuidelinesChangedHandler;

            // Remove changed notifications for the old guidelines if necessary.
            if (guidelines != null && !guidelines.IsFrozen) guidelines.Changed -= GuidelinesChangedHandler;

            GuidelinesYField.SetValue(this, newGuidelines);

            GuidelinesChanged(null, null);
        }
    }


    internal EventHandler ClipChangedHandler => ClipChanged;

    internal EventHandler ScrollableAreaClipChangedHandler => ScrollableAreaClipChanged;

    internal EventHandler TransformChangedHandler => TransformChanged;


    internal EventHandler EffectChangedHandler => EffectChanged;

    internal EventHandler CacheModeChangedHandler => EffectChanged;

    internal EventHandler GuidelinesChangedHandler => GuidelinesChanged;

    internal EventHandler OpacityMaskChangedHandler => OpacityMaskChanged;

    internal EventHandler ContentsChangedHandler => ContentsChanged;


    private bool NodeHasLegacyBitmapEffect =>
        // NodeHasEffect flag is overloaded for both legacy
        // BitmapEffects and the newer Effects
        CheckFlagsAnd(VisualFlags.NodeHasEffect) &&
        BitmapEffectStateField.GetValue(this) != null;

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        return _proxy.GetHandle(channel);
    }

    DUCE.ResourceHandle DUCE.IResource.Get3DHandle(DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        return AddRefOnChannelCore(channel);
    }


    void DUCE.IResource.RemoveChildFromParent(
        DUCE.IResource parent,
        DUCE.Channel channel)
    {
        DUCE.CompositionNode.RemoveChild(
            parent.GetHandle(channel),
            _proxy.GetHandle(channel),
            channel);
    }

    int DUCE.IResource.GetChannelCount()
    {
        return _proxy.Count;
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return _proxy.GetChannel(index);
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        if (!IsOnChannel(channel)
            || CheckFlagsAnd(channel, VisualProxyFlags.IsDeleteResourceInProgress))
            return;

        // Set the flag to true to prevent re-entrancy.
        SetFlags(channel, true, VisualProxyFlags.IsDeleteResourceInProgress);

        try
        {
            // at this point the tree is not connected any more.
            SetFlags(channel, false, VisualProxyFlags.IsConnectedToParent);

            //
            // Before unmarshaling this visual and its subtree, check if there are any visual
            // brushes holding references to it. In such case, we want to keep this visual
            // in the marshaled state and wait for all the visual brushes to release their
            // references through ReleaseOnChannelForCyclicBrush.
            //

            //
            // RenderTargetBitmap and BitmapEffects use synchronous channels. If a
            // node on the synchronous channel is the root of a VisualBrush from another
            // channel, then the node will never be deleted. Instead we really need to
            // check if the node is the root of a VisualBrush _on the same channel_.
            // This check is more expensive so we'll leave the faster check first to avoid
            // the more expensive check which isn't necessary most of the time.
            //
            // If the node is the root of a VisualBrush and the VisualBrush is one of
            // the node's children then a cycle is created. All of the nodes on the
            // cycle will leak. On sync channels, this is particularly bad because
            // the user doesn't know about the sync channel and has no control over it.
            // We have a queue of sync channels that are reused and leaking can lead
            // to conflicts on channel reuse resulting in a crash.
            //
            // *** DANGER *** Fortunately, as of today, tree structure on a sync channel is
            // never manipulated. The tree gets built, the tree gets drawn, and the tree gets
            // released. Because of this, we can just always delete. In the future if that
            // changes, the isSynchronous check here will cause a problem. *** DANGER ***
            //


            if (!CheckFlagsOr(VisualFlags.NodeIsCyclicBrushRoot)
                // If we aren't a root of a CyclicBrush, then we aren't referenced
                // at all and we can go away
                || !channel.IsConnected
                // If the channel isn't connected, there's no reason to keep things alive
                || channel.IsSynchronous
                // If the channel is synchronous, the node isn't going to stick around
                // so just delete it. *** THIS IS DANGEROUS ***. See above for
                // more comments.
                || !IsCyclicBrushRootOnChannel(channel)
                // If we got to here, we are the root of a VisualBrush. We can go away
                // only if the VB is on a different channel. This check is more expensive
                // and not very common so we put it last.
               )
            {
                FreeContent(channel);

                // Free dependent DUCE resources.
                //
                // We don't need to free the dependent resources if they're
                // marked as dirty because when the flag is set, we also
                // disconnect the resource from the visual resource.

                var transform = TransformField.GetValue(this);
                if (transform != null
                    && !CheckFlagsAnd(channel, VisualProxyFlags.IsTransformDirty))
                    //
                    // Note that in this particular case, the transform is not
                    // really dirty. Namely because the visual is not marshalled.
                    //
                    ((DUCE.IResource)transform).ReleaseOnChannel(channel);

                var effect = EffectField.GetValue(this);
                if (effect != null
                    && !CheckFlagsAnd(channel, VisualProxyFlags.IsEffectDirty))
                    ((DUCE.IResource)effect).ReleaseOnChannel(channel);

                var clip = ClipField.GetValue(this);
                if (clip != null
                    && !CheckFlagsAnd(channel, VisualProxyFlags.IsClipDirty))
                    ((DUCE.IResource)clip).ReleaseOnChannel(channel);

                var opacityMask = OpacityMaskField.GetValue(this);
                if (opacityMask != null
                    && !CheckFlagsAnd(channel, VisualProxyFlags.IsOpacityMaskDirty))
                    ((DUCE.IResource)opacityMask).ReleaseOnChannel(channel);

                var cacheMode = CacheModeField.GetValue(this);
                if (cacheMode != null
                    && !CheckFlagsAnd(channel, VisualProxyFlags.IsCacheModeDirty))
                    ((DUCE.IResource)cacheMode).ReleaseOnChannel(channel);

                //
                // Release the visual.
                //

                ReleaseOnChannelCore(channel);

                //
                // Finally, the children.
                //
                var count = VisualChildrenCount;

                for (var i = 0; i < count; i++)
                {
                    var visual = GetVisualChild(i);
                    if (visual != null) ((DUCE.IResource)visual).ReleaseOnChannel(channel);
                }
            }
        }
        finally
        {
            //
            // We need to reset this flag if we are still on channel since we
            // have only decreased the ref-count and not deleted the resource.
            //
            if (IsOnChannel(channel)) SetFlags(channel, false, VisualProxyFlags.IsDeleteResourceInProgress);
        }
    }


    internal bool IsOnChannel(DUCE.Channel channel)
    {
        return _proxy.IsOnChannel(channel);
    }

    internal virtual DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        var resourceType = DUCE.ResourceType.TYPE_VISUAL;

        if (CheckFlagsAnd(VisualFlags.IsViewport3DVisual)) resourceType = DUCE.ResourceType.TYPE_VIEWPORT3DVISUAL;

        _proxy.CreateOrAddRefOnChannel(this, channel, resourceType);

        return _proxy.GetHandle(channel);
    }

    internal virtual void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        _proxy.ReleaseOnChannel(channel);
    }


    internal virtual Rect GetContentBounds()
    {
        return Rect.Empty;
    }


    internal virtual void RenderContent(RenderContext ctx, bool isOnChannel)
    {
        /* do nothing */
    }

    internal virtual void RenderClose(IDrawingContent newContent)
    {
    }


    internal Rect CalculateSubgraphBoundsInnerSpace()
    {
        return CalculateSubgraphBoundsInnerSpace(false);
    }

    internal Rect CalculateSubgraphRenderBoundsInnerSpace()
    {
        return CalculateSubgraphBoundsInnerSpace(true);
    }

    internal virtual Rect CalculateSubgraphBoundsInnerSpace(bool renderBounds)
    {
        var bboxSubgraph = Rect.Empty;

        // Recursively calculate sub-graph bounds of children of this node. We get
        // the bounds of each child Visual in outer space which is this Visual's
        // inner space and union them together.

        var count = VisualChildrenCount;

        for (var i = 0; i < count; i++)
        {
            var child = GetVisualChild(i);
            if (child != null)
            {
                var bboxSubgraphChild = child.CalculateSubgraphBoundsOuterSpace(renderBounds);

                bboxSubgraph.Union(bboxSubgraphChild);
            }
        }

        // Get the content bounds of the Visual.  In the case that we're interested in render
        // bounds (i.e. what MIL will consider the size of the object), we set 0 area rects
        // to be empty so that they don't union to create larger sized rects.
        var contentBounds = GetContentBounds();
        if (renderBounds && IsEmptyRenderBounds(ref contentBounds /* ref for perf - not modified */))
            contentBounds = Rect.Empty;

        // Union the content bounds to the sub-graph bounds so that we end up with the
        // bounds of the whole sub-graph in inner space and return it.
        bboxSubgraph.Union(contentBounds);

        return bboxSubgraph;
    }


    internal Rect CalculateSubgraphBoundsOuterSpace()
    {
        return CalculateSubgraphBoundsOuterSpace(false);
    }

    internal Rect CalculateSubgraphRenderBoundsOuterSpace()
    {
        return CalculateSubgraphBoundsOuterSpace(true);
    }

    private Rect CalculateSubgraphBoundsOuterSpace(bool renderBounds)
    {
        var bboxSubgraph = Rect.Empty;

        // Get the inner space bounding box of this node and then transform it into outer
        // space.

        bboxSubgraph = CalculateSubgraphBoundsInnerSpace(renderBounds);

        // Apply Effect

        if (CheckFlagsAnd(VisualFlags.NodeHasEffect))
        {
            Rect effectBounds;

            var effect = EffectField.GetValue(this);
            if (effect != null)
            {
                // The Effect always deals in unit bounds, so transform the
                // unit rect and then map back into the world space bounds
                // defined by bboxSubgraph.

                Rect unitBounds = new(0, 0, 1, 1);
                var unitTransformedBounds = effect.EffectMapping.TransformBounds(unitBounds);
                effectBounds = Effect.UnitToWorld(unitTransformedBounds, bboxSubgraph);

                bboxSubgraph.Union(effectBounds);
            }
            else
            {
                Debug.Assert(BitmapEffectStateField.GetValue(this) != null);
                // BitmapEffects are deprecated so they no longer affect bounds.
            }
        }

        // Apply Clip.

        var clip = ClipField.GetValue(this);
        if (clip != null) bboxSubgraph.Intersect(clip.Bounds);

        // Apply Transform.
        var transform = TransformField.GetValue(this);

        if (transform != null && !transform.IsIdentity)
        {
            var m = transform.Value;
            MatrixUtil.TransformRect(ref bboxSubgraph, ref m);
        }

        // Apply Offset.
        if (!bboxSubgraph.IsEmpty)
        {
            bboxSubgraph.X += _offset.X;
            bboxSubgraph.Y += _offset.Y;
        }

        // Apply scrollable-area clip.
        var scrollClip = ScrollableAreaClipField.GetValue(this);
        if (scrollClip.HasValue) bboxSubgraph.Intersect(scrollClip.Value);

        // If bounding box has NaN, then we set the bounding box to infinity.
        if (DoubleUtil.RectHasNaN(bboxSubgraph))
        {
            bboxSubgraph.X = double.NegativeInfinity;
            bboxSubgraph.Y = double.NegativeInfinity;
            bboxSubgraph.Width = double.PositiveInfinity;
            bboxSubgraph.Height = double.PositiveInfinity;
        }

        return bboxSubgraph;
    }

    private bool IsEmptyRenderBounds(ref Rect bounds)
    {
        return bounds.Width <= 0 || bounds.Height <= 0;
    }


    internal virtual void FreeContent(DUCE.Channel channel)
    {
        Debug.Assert(IsOnChannel(channel));
        Debug.Assert(!CheckFlagsAnd(channel, VisualProxyFlags.IsContentNodeConnected));
    }

    private bool IsCyclicBrushRootOnChannel(DUCE.Channel channel)
    {
        var isCyclicBrushRootOnChannel = false;

        var channelsToCyclicBrushMap =
            ChannelsToCyclicBrushMapField.GetValue(this);

        if (channelsToCyclicBrushMap != null)
            if (channelsToCyclicBrushMap.TryGetValue(channel, out var references))
                isCyclicBrushRootOnChannel = references > 0;

        return isCyclicBrushRootOnChannel;
    }

    internal virtual void AddRefOnChannelForCyclicBrush(
        ICyclicBrush cyclicBrush,
        DUCE.Channel channel)
    {
        //
        // Since the ICyclicBrush to visual relationship is being created on this channel,
        // we need to update the number of cyclic brushes using this visual on this channel.
        //
        var channelsToCyclicBrushMap =
            ChannelsToCyclicBrushMapField.GetValue(this);
        if (channelsToCyclicBrushMap == null)
        {
            channelsToCyclicBrushMap = new Dictionary<DUCE.Channel, int>();
            ChannelsToCyclicBrushMapField.SetValue(this, channelsToCyclicBrushMap);
        }

        if (!channelsToCyclicBrushMap.ContainsKey(channel))
        {
            // If on this channel we were not previously using this Visual as the root
            // node of a VisualBrush, set the flag indicating that it is the root now.
            // Also set the number of uses on this channel to 1.
            SetFlags(true, VisualFlags.NodeIsCyclicBrushRoot);

            channelsToCyclicBrushMap[channel] = 1;
        }
        else
        {
            Debug.Assert(channelsToCyclicBrushMap[channel] > 0);

            channelsToCyclicBrushMap[channel] += 1;
        }


        //
        // Since the ICyclicBrush to visual relationship is being created on this channel,
        // we need to update the number of times this cyclic brush is used across all
        // channels.
        //
        var cyclicBrushToChannelsMap =
            CyclicBrushToChannelsMapField.GetValue(this);

        if (cyclicBrushToChannelsMap == null)
        {
            cyclicBrushToChannelsMap = new Dictionary<ICyclicBrush, int>();
            CyclicBrushToChannelsMapField.SetValue(this, cyclicBrushToChannelsMap);
        }

        if (!cyclicBrushToChannelsMap.ContainsKey(cyclicBrush))
        {
            cyclicBrushToChannelsMap[cyclicBrush] = 1;
        }
        else
        {
            Debug.Assert(cyclicBrushToChannelsMap[cyclicBrush] > 0);

            cyclicBrushToChannelsMap[cyclicBrush] += 1;
        }

        //
        // Render the brush's visual.
        //

        cyclicBrush.RenderForCyclicBrush(channel, false);
    }


    internal virtual void ReleaseOnChannelForCyclicBrush(
        ICyclicBrush cyclicBrush,
        DUCE.Channel channel)
    {
        // Update the number of times this visual brush uses this visual across all channels.
        var cyclicBrushToChannelsMap =
            CyclicBrushToChannelsMapField.GetValue(this);

        Debug.Assert(cyclicBrushToChannelsMap != null);
        Debug.Assert(cyclicBrushToChannelsMap.ContainsKey(cyclicBrush));
        Debug.Assert(cyclicBrushToChannelsMap[cyclicBrush] > 0);


        if (cyclicBrushToChannelsMap[cyclicBrush] == 1)
            //
            // If the ICyclicBrush no longer uses this Visual across all channels, then
            // we can remove it from the map.
            //
            cyclicBrushToChannelsMap.Remove(cyclicBrush);
        else
            // Decrease the number os times this ICyclicBrush uses this Visual across all channels
            cyclicBrushToChannelsMap[cyclicBrush] -= 1;

        // Decrease the number of ICyclicBrush using the visual as root on this channel
        var channelsToCyclicBrushMap =
            ChannelsToCyclicBrushMapField.GetValue(this);
        Debug.Assert(channelsToCyclicBrushMap != null);
        Debug.Assert(channelsToCyclicBrushMap.ContainsKey(channel));
        Debug.Assert(channelsToCyclicBrushMap[channel] > 0);

        channelsToCyclicBrushMap[channel] -= 1;

        //
        // If on this channel, there are no more ICyclicBrushes using this visual as
        // a root then we need to remove the flag saying that the visual is a visual
        // brush root and make sure that the dependant resources are released in
        // case we are no longer connected to the visual tree.
        //

        if (channelsToCyclicBrushMap[channel] == 0)
        {
            channelsToCyclicBrushMap.Remove(channel);

            SetFlags(false, VisualFlags.NodeIsCyclicBrushRoot);

            PropagateFlags(
                this,
                VisualFlags.None,
                VisualProxyFlags.IsSubtreeDirtyForRender);

            //
            // If we do not have a parent or we have already disconnected from
            // the parent and we are also not the root then we need to clear out
            // the tree.
            //
            if ((_parent == null
                 || !CheckFlagsAnd(channel, VisualProxyFlags.IsConnectedToParent))
                && !IsRootElement)
                ((DUCE.IResource)this).ReleaseOnChannel(channel);
        }
    }


    internal void VerifyAPIReadOnly()
    {
        // Verify that we are executing on the right context
        VerifyAccess();
    }

    internal void VerifyAPIReadOnly(DependencyObject value)
    {
        VerifyAPIReadOnly();

        // Make sure the value is on the same context as the visual.
        // AssertSameContext handles null and Dispatcher-free values.
        MediaSystem.AssertSameContext(this, value);
    }

    internal void VerifyAPIReadWrite()
    {
        VerifyAPIReadOnly();

        // Verify the correct access permissions
        MediaContext.From(Dispatcher).VerifyWriteAccess();
    }

    internal void VerifyAPIReadWrite(DependencyObject value)
    {
        VerifyAPIReadWrite();

        // Make sure the value is on the same context as the visual.
        // AssertSameContext handles null and Dispatcher-free values.
        MediaSystem.AssertSameContext(this, value);
    }


    internal void Precompute()
    {
        if (CheckFlagsAnd(VisualFlags.IsSubtreeDirtyForPrecompute))
            // Disable processing of the queue during blocking operations to prevent unrelated reentrancy.
            using (Dispatcher.DisableProcessing())
            {
                var mediaContext = MediaContext.From(Dispatcher);

                try
                {
                    mediaContext.PushReadOnlyAccess();


                    PrecomputeRecursive(out var bboxSubgraph);
                }
                finally
                {
                    mediaContext.PopReadOnlyAccess();
                }
            }
    }

    internal virtual void PrecomputeContent()
    {
        _bboxSubgraph = GetHitTestBounds();

        // If bounding box has NaN, then we set the bounding box to infinity.
        if (DoubleUtil.RectHasNaN(_bboxSubgraph))
        {
            _bboxSubgraph.X = double.NegativeInfinity;
            _bboxSubgraph.Y = double.NegativeInfinity;
            _bboxSubgraph.Width = double.PositiveInfinity;
            _bboxSubgraph.Height = double.PositiveInfinity;
        }
    }

    internal void PrecomputeRecursive(out Rect bboxSubgraph)
    {
        // Simple loop detection to avoid stack overflow in cyclic Visual
        // scenarios. This fix is only aimed at mitigating a very common
        // VisualBrush scenario.
        var canEnter = Enter();

        if (canEnter)
            try
            {
                if (CheckFlagsAnd(VisualFlags.IsSubtreeDirtyForPrecompute))
                {
                    PrecomputeContent();

                    var childCount = VisualChildrenCount;

                    for (var i = 0; i < childCount; i++)
                    {
                        var child = GetVisualChild(i);
                        if (child != null)
                        {
                            child.PrecomputeRecursive(out var bboxSubgraphChild);

                            _bboxSubgraph.Union(bboxSubgraphChild);
                        }
                    }

                    SetFlags(false, VisualFlags.IsSubtreeDirtyForPrecompute);
                }

                // Bounding boxes are cached in inner space (below offset, transform, and clip).
                // Before returning them we need
                // to transform them into outer space.
                bboxSubgraph = _bboxSubgraph;

                var clip = ClipField.GetValue(this);
                if (clip != null) bboxSubgraph.Intersect(clip.Bounds);

                var transform = TransformField.GetValue(this);

                if (transform != null && !transform.IsIdentity)
                {
                    var m = transform.Value;
                    MatrixUtil.TransformRect(ref bboxSubgraph, ref m);
                }

                if (!bboxSubgraph.IsEmpty)
                {
                    bboxSubgraph.X += _offset.X;
                    bboxSubgraph.Y += _offset.Y;
                }

                var scrollClip = ScrollableAreaClipField.GetValue(this);
                if (scrollClip.HasValue) bboxSubgraph.Intersect(scrollClip.Value);

                // If child's bounding box has NaN, then we set the bounding box to infinity.
                if (DoubleUtil.RectHasNaN(bboxSubgraph))
                {
                    bboxSubgraph.X = double.NegativeInfinity;
                    bboxSubgraph.Y = double.NegativeInfinity;
                    bboxSubgraph.Width = double.PositiveInfinity;
                    bboxSubgraph.Height = double.PositiveInfinity;
                }
            }
            finally
            {
                Exit();
            }
        else
            bboxSubgraph = new Rect();
    }

    internal void Render(RenderContext ctx, uint childIndex)
    {
        var channel = ctx.Channel;

        //
        // Currently everything is sent to the compositor. IsSubtreeDirtyForRender
        // indicates that something in the sub-graph of this Visual needs to have an update
        // sent to the compositor. Hence traverse if this bit is set. Also traverse when the
        // sub-graph has not yet been sent to the compositor.
        //

        if (CheckFlagsAnd(channel, VisualProxyFlags.IsSubtreeDirtyForRender)
            || !IsOnChannel(channel))
            RenderRecursive(ctx);


        //
        // Connect the root visual to the composition root if necessary.
        //

        if (IsOnChannel(channel)
            && !CheckFlagsAnd(channel, VisualProxyFlags.IsConnectedToParent)
            && !ctx.Root.IsNull)
        {
            DUCE.CompositionNode.InsertChildAt(
                ctx.Root,
                _proxy.GetHandle(channel),
                childIndex,
                channel);

            SetFlags(
                channel,
                true,
                VisualProxyFlags.IsConnectedToParent);
        }
    }

    internal virtual void RenderRecursive(
        RenderContext ctx)
    {
        // Simple loop detection to avoid stack overflow in cyclic Visual
        // scenarios. This fix is only aimed at mitigating a very common
        // VisualBrush scenario.
        var canEnter = Enter();

        if (canEnter)
            try
            {
                var channel = ctx.Channel;
                var handle = DUCE.ResourceHandle.Null;
                var flags = VisualProxyFlags.None;

                //
                // See if this visual is already on that channel
                //
                var isOnChannel = IsOnChannel(channel);

                //
                // Ensure that the visual resource for this Visual
                // is being sent to our current channel.
                //
                if (isOnChannel)
                {
                    //
                    // Good, we're already on channel. Get the handle and flags.
                    //
                    handle = _proxy.GetHandle(channel);
                    flags = _proxy.GetFlags(channel);
                }
                else
                {
                    //
                    // Create the visual resource on the current channel.
                    //
                    // Need to update all set properties.
                    //
                    handle = ((DUCE.IResource)this).AddRefOnChannel(channel);

                    // we need to set the Viewport3D flags, if the visual is not
                    // on channel so that the viewport sends all its resources
                    // to the compositor. we need the explicit set, because
                    // the update happens during RenderContent and we have no
                    // other way to pass the flags
                    //
                    // We do that for all visuals. the flags will be ignored
                    // if the visual is not a Viewport3D visual
                    SetFlags(channel, true, c_Viewport3DProxyFlagsDirtyMask);

                    flags = c_ProxyFlagsDirtyMask;
                }

                UpdateCacheMode(channel, handle, flags, isOnChannel);
                UpdateTransform(channel, handle, flags, isOnChannel);
                UpdateClip(channel, handle, flags, isOnChannel);
                UpdateOffset(channel, handle, flags, isOnChannel);
                UpdateEffect(channel, handle, flags, isOnChannel);
                UpdateGuidelines(channel, handle, flags, isOnChannel);
                UpdateContent(ctx, flags, isOnChannel);
                UpdateOpacity(channel, handle, flags, isOnChannel);
                UpdateOpacityMask(channel, handle, flags, isOnChannel);
                UpdateRenderOptions(channel, handle, flags, isOnChannel);
                UpdateChildren(ctx, handle);
                UpdateScrollableAreaClip(channel, handle, flags, isOnChannel);

                //
                // Finally, reset the dirty flags for this visual (at this point,
                // we have handled them all).
                SetFlags(channel, false, VisualProxyFlags.IsSubtreeDirtyForRender);
            }
            finally
            {
                Exit();
            }
    }

    internal bool Enter()
    {
        if (CheckFlagsAnd(VisualFlags.ReentrancyFlag)) return false;

        SetFlags(true, VisualFlags.ReentrancyFlag);
        return true;
    }

    internal void Exit()
    {
        Debug.Assert(CheckFlagsAnd(VisualFlags.ReentrancyFlag)); // Exit must be matched with Enter. See Enter comments.
        SetFlags(false, VisualFlags.ReentrancyFlag);
    }

    private void UpdateOpacity(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Opacity ----------------------------------------------------------------------------
        if ((flags & VisualProxyFlags.IsOpacityDirty) != 0)
        {
            var opacity = OpacityField.GetValue(this);

            if (isOnChannel || !(opacity >= 1.0))
                //
                // Opacity is 1.0 by default -- do not send it for new visuals.
                //
                DUCE.CompositionNode.SetAlpha(
                    handle,
                    opacity,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsOpacityDirty);
        }
    }

    private void UpdateOpacityMask(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Opacity Mask ----------------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsOpacityMaskDirty) != 0)
        {
            var opacityMask = OpacityMaskField.GetValue(this);

            if (opacityMask != null)
                //
                // Set the new opacity mask resource on the visual.
                // If opacityMask is null we don't need to do this.
                // Also note that the old opacity mask was disconnected
                // in the OpacityMask property setter.
                //
                DUCE.CompositionNode.SetAlphaMask(
                    handle,
                    ((DUCE.IResource)opacityMask).AddRefOnChannel(channel),
                    channel);
            else if (isOnChannel) /* opacityMask == null */
                DUCE.CompositionNode.SetAlphaMask(
                    handle,
                    DUCE.ResourceHandle.Null,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsOpacityMaskDirty);
        }
    }

    private void UpdateTransform(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Transform -------------------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsTransformDirty) != 0)
        {
            var transform = TransformField.GetValue(this);

            if (transform != null)
                //
                // Set the new transform resource on the visual.
                // If transform is null we don't need to do this.
                // Also note that the old transform was disconnected
                // in the Transform property setter.
                //
                DUCE.CompositionNode.SetTransform(
                    handle,
                    ((DUCE.IResource)transform).AddRefOnChannel(channel),
                    channel);
            else if (isOnChannel) /* transform == null */
                DUCE.CompositionNode.SetTransform(
                    handle,
                    DUCE.ResourceHandle.Null,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsTransformDirty);
        }
    }

    private void UpdateEffect(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Effect  -------------------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsEffectDirty) != 0)
        {
            var effect = EffectField.GetValue(this);

            if (effect != null)
                //
                // Set the new effect resource on the visual.
                // If effect is null we don't need to do this.
                // Also note that the old effect was disconnected
                // in the Effect property setter.
                //
                DUCE.CompositionNode.SetEffect(
                    handle,
                    ((DUCE.IResource)effect).AddRefOnChannel(channel),
                    channel);
            else if (isOnChannel) /* effect == null */
                DUCE.CompositionNode.SetEffect(
                    handle,
                    DUCE.ResourceHandle.Null,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsEffectDirty);
        }
    }

    private void UpdateCacheMode(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Cache Mode  -------------------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsCacheModeDirty) != 0)
        {
            var cacheMode = CacheModeField.GetValue(this);

            if (cacheMode != null)
                //
                // Set the new cache mode resource on the visual.
                // If cacheMode is null we don't need to do this.
                // Also note that the old cache mode was disconnected
                // in the CacheMode property setter.
                //
                DUCE.CompositionNode.SetCacheMode(
                    handle,
                    ((DUCE.IResource)cacheMode).AddRefOnChannel(channel),
                    channel);
            else if (isOnChannel) /* cacheMode == null */
                DUCE.CompositionNode.SetCacheMode(
                    handle,
                    DUCE.ResourceHandle.Null,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsCacheModeDirty);
        }
    }

    private void UpdateClip(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Clip ------------------------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsClipDirty) != 0)
        {
            var clip = ClipField.GetValue(this);

            if (clip != null)
                //
                // Set the new clip resource on the composition node.
                // If clip is null we don't need to do this.  Also note
                // that the old clip was disconnected in the Clip
                // property setter.
                //
                DUCE.CompositionNode.SetClip(
                    handle,
                    ((DUCE.IResource)clip).AddRefOnChannel(channel),
                    channel);
            else if (isOnChannel) /* clip == null */
                DUCE.CompositionNode.SetClip(
                    handle,
                    DUCE.ResourceHandle.Null,
                    channel);

            SetFlags(channel, false, VisualProxyFlags.IsClipDirty);
        }
    }

    private void UpdateScrollableAreaClip(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        if ((flags & VisualProxyFlags.IsScrollableAreaClipDirty) != 0)
        {
            var scrollableArea = ScrollableAreaClipField.GetValue(this);

            if (isOnChannel || scrollableArea != null)
                DUCE.CompositionNode.SetScrollableAreaClip(
                    handle,
                    scrollableArea,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsScrollableAreaClipDirty);
        }
    }


    private void UpdateOffset(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Offset --------------------------------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsOffsetDirty) != 0)
        {
            if (isOnChannel || _offset != new Vector())
                //
                // Offset is (0, 0) by default so do not update it for new visuals.
                //
                DUCE.CompositionNode.SetOffset(
                    handle,
                    _offset.X,
                    _offset.Y,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsOffsetDirty);
        }
    }

    private void UpdateGuidelines(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        // Guidelines --------------------------------------------------------------------

        if ((flags & VisualProxyFlags.IsGuidelineCollectionDirty) != 0)
        {
            var guidelinesX = GuidelinesXField.GetValue(this);
            var guidelinesY = GuidelinesYField.GetValue(this);

            if (isOnChannel || guidelinesX != null || guidelinesY != null)
                //
                // Guidelines are null by default, so do not update them for new visuals.
                //
                DUCE.CompositionNode.SetGuidelineCollection(
                    handle,
                    guidelinesX,
                    guidelinesY,
                    channel);
            SetFlags(channel, false, VisualProxyFlags.IsGuidelineCollectionDirty);
        }
    }

    private void UpdateRenderOptions(DUCE.Channel channel,
        DUCE.ResourceHandle handle,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        if ((flags & VisualProxyFlags.IsEdgeModeDirty) != 0 ||
            (flags & VisualProxyFlags.IsBitmapScalingModeDirty) != 0 ||
            (flags & VisualProxyFlags.IsClearTypeHintDirty) != 0 ||
            (flags & VisualProxyFlags.IsTextRenderingModeDirty) != 0 ||
            (flags & VisualProxyFlags.IsTextHintingModeDirty) != 0)
        {
            MilRenderOptions renderOptions = new();

            // EdgeMode ----------------------------------------------------------------------------
            // "isOnChannel" (if true) indicates that this Visual was on channel
            // previous to this update.  If this is the case, all changes to the EdgeMode
            // must be reflected in the composition node.  If "isOnChannel" is false it means
            // that this Visual has just been added to a channel.  In this case, we can
            // skip an EdgeMode update if the EdgeMode is Unspecified, as this is the default
            // behavior.
            var edgeMode = EdgeModeField.GetValue(this);
            if (isOnChannel || edgeMode != EdgeMode.Unspecified)
            {
                renderOptions.Flags |= MilRenderOptionFlags.EdgeMode;
                renderOptions.EdgeMode = edgeMode;
            }

            // ImageScalingMode ----------------------------------------------------------------------------
            var bitmapScalingMode = BitmapScalingModeField.GetValue(this);
            if (isOnChannel || bitmapScalingMode != BitmapScalingMode.Unspecified)
            {
                renderOptions.Flags |= MilRenderOptionFlags.BitmapScalingMode;
                renderOptions.BitmapScalingMode = bitmapScalingMode;
            }

            var clearTypeHint = ClearTypeHintField.GetValue(this);
            if (isOnChannel || clearTypeHint != ClearTypeHint.Auto)
            {
                renderOptions.Flags |= MilRenderOptionFlags.ClearTypeHint;
                renderOptions.ClearTypeHint = clearTypeHint;
            }

            var textRenderingMode = TextRenderingModeField.GetValue(this);
            if (isOnChannel || textRenderingMode != TextRenderingMode.Auto)
            {
                renderOptions.Flags |= MilRenderOptionFlags.TextRenderingMode;
                renderOptions.TextRenderingMode = textRenderingMode;
            }

            var textHintingMode = TextHintingModeField.GetValue(this);
            if (isOnChannel || textHintingMode != TextHintingMode.Auto)
            {
                renderOptions.Flags |= MilRenderOptionFlags.TextHintingMode;
                renderOptions.TextHintingMode = textHintingMode;
            }

            if (renderOptions.Flags != 0)
                DUCE.CompositionNode.SetRenderOptions(
                    handle,
                    renderOptions,
                    channel);
            SetFlags(
                channel,
                false,
                VisualProxyFlags.IsEdgeModeDirty |
                VisualProxyFlags.IsBitmapScalingModeDirty |
                VisualProxyFlags.IsClearTypeHintDirty |
                VisualProxyFlags.IsTextRenderingModeDirty |
                VisualProxyFlags.IsTextHintingModeDirty
            );
        }
    }

    private void UpdateContent(RenderContext ctx,
        VisualProxyFlags flags,
        bool isOnChannel)
    {
        //
        // Hookup content to the Visual
        //

        if ((flags & VisualProxyFlags.IsContentDirty) != 0)
        {
            RenderContent(ctx, isOnChannel);
            SetFlags(ctx.Channel, false, VisualProxyFlags.IsContentDirty);
        }
    }

    private void UpdateChildren(RenderContext ctx,
        DUCE.ResourceHandle handle)
    {
        var channel = ctx.Channel;

        //
        // Visit children of this visual.
        //
        //
        // If content node is connected child node indicies need to be offset by one.
        //

        var connectedChildIndex =
            CheckFlagsAnd(channel, VisualProxyFlags.IsContentNodeConnected) ? (uint)1 : 0;

        var isChildrenZOrderDirty = CheckFlagsAnd(channel, VisualProxyFlags.IsChildrenZOrderDirty);
        var childCount = VisualChildrenCount;

        //
        // If the visual children have been re-ordered, enqueue a packet to RemoveAllChildren,
        // then reinsert all the children.  The parent visual will release the children when
        // the RemoveAllChildren packet, but the managed visuals will still have references
        // to them so that they won't be destructed and recreated.
        //
        if (isChildrenZOrderDirty)
            DUCE.CompositionNode.RemoveAllChildren(
                handle,
                channel);

        for (var i = 0; i < childCount; i++)
        {
            var child = GetVisualChild(i);
            if (child != null)
            {
                //
                // Recurse if the child visual is dirty
                // or it has not been marshalled yet.
                //
                if (child.CheckFlagsAnd(channel, VisualProxyFlags.IsSubtreeDirtyForRender)
                    || !child.IsOnChannel(channel))
                    child.RenderRecursive(ctx);

                //
                // Make sure that all the marshaled children are
                // connected to the parent visual or that the ZOrder
                // of the children has changed.
                //
                if (child.IsOnChannel(channel))
                {
                    var isConnectedToParent = child.CheckFlagsAnd(channel, VisualProxyFlags.IsConnectedToParent);

                    if (!isConnectedToParent || isChildrenZOrderDirty)
                    {
                        DUCE.CompositionNode.InsertChildAt(
                            handle,
                            ((DUCE.IResource)child).GetHandle(channel),
                            connectedChildIndex,
                            channel);

                        child.SetFlags(
                            channel,
                            true,
                            VisualProxyFlags.IsConnectedToParent);
                    }

                    connectedChildIndex++;
                }
            }
        }

        SetFlags(channel, false, VisualProxyFlags.IsChildrenZOrderDirty);
    }


    internal void InvalidateHitTestBounds()
    {
        VerifyAPIReadWrite();

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.None);
    }


    internal virtual Rect GetHitTestBounds()
    {
        return GetContentBounds();
    }


    internal HitTestResult HitTest(Point point)
    {
        return HitTest(point, true);
    }

    internal HitTestResult HitTest(Point point, bool include2DOn3D)
    {
        // 

        TopMostHitResult result = new();

        VisualTreeHelper.HitTest(
            this,
            include2DOn3D ? null : new HitTestFilterCallback(result.NoNested2DFilter),
            result.HitTestResult,
            new PointHitTestParameters(point));

        return result._hitResult;
    }

    internal void HitTest(
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        HitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(resultCallback);

        ArgumentNullException.ThrowIfNull(hitTestParameters);

        VerifyAPIReadWrite();

        Precompute();


        if (hitTestParameters is PointHitTestParameters pointParams)
        {
            // Because we call dynamic code during the hit testing walk we need to back up
            // the original hit point in case the user's delegate throws an exception so that
            // we can restore it.
            var backupHitPoint = pointParams.HitPoint;

            try
            {
                HitTestPoint(filterCallback, resultCallback, pointParams);
            }
            catch
            {
                // If an exception occured, restore the user's hit point and rethrow.
                pointParams.SetHitPoint(backupHitPoint);

                throw;
            }
            finally
            {
                Debug.Assert(Point.Equals(pointParams.HitPoint, backupHitPoint),
                    "Failed to restore user's hit point back to the original coordinate system.");
            }
        }
        else
        {
            if (hitTestParameters is GeometryHitTestParameters geometryParams)
            {
                // Because we call dynamic code during the hit testing walk we need to ensure
                // that if the user's delegate throws an exception we restore the original
                // transform on the hit test geometry.
#if DEBUG
                // Internally we replace the hit geometry with a copy which is guaranteed to have
                // a MatrixTransform so we do not need to worry about null dereferences here.
                var originalMatrix = geometryParams.InternalHitGeometry.Transform.Value;
#endif // DEBUG
                try
                {
                    HitTestGeometry(filterCallback, resultCallback, geometryParams);
                }
                catch
                {
                    geometryParams.EmergencyRestoreOriginalTransform();

                    throw;
                }
#if DEBUG
                finally
                {
                    Debug.Assert(Matrix.Equals(geometryParams.InternalHitGeometry.Transform.Value, originalMatrix),
                        "Failed to restore user's hit geometry back to the original coordinate system.");
                }
#endif // DEBUG
            }
            else
            {
                // This should never happen, users can not extend the abstract HitTestParameters class.
                Invariant.Assert(false,
                    string.Format(CultureInfo.InvariantCulture,
                        "'{0}' HitTestParameters are not supported on {1}.",
                        hitTestParameters.GetType().Name, GetType().Name));
            }
        }
    }

    internal HitTestResultBehavior HitTestPoint(
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        PointHitTestParameters pointParams)
    {
        // we do not need parameter checks because they are done in HitTest()

        var clip = VisualClip;

        // Before we continue hit-testing we check against the hit-test bounds for the sub-graph.
        // If the point is not with-in the hit-test bounds, the sub-graph can be skipped.
        if (_bboxSubgraph.Contains(pointParams.HitPoint) &&
            (null == clip || clip.FillContains(pointParams.HitPoint))) // Check that the hit-point is with-in the clip.
        {
            //
            // Determine if there is a special filter behavior defined for this
            // Visual.
            //

            var filter = HitTestFilterBehavior.Continue;
            if (filterCallback != null)
            {
                filter = filterCallback(this);

                if (filter == HitTestFilterBehavior.ContinueSkipSelfAndChildren) return HitTestResultBehavior.Continue;

                if (filter == HitTestFilterBehavior.Stop) return HitTestResultBehavior.Stop;
            }

            // if there is a bitmap effect transform the point
            // Backup the hit point so that we can restore it later on.
            var originalHitPoint = pointParams.HitPoint;
            var hitPoint = originalHitPoint;

            if (CheckFlagsAnd(VisualFlags.NodeHasEffect))
            {
                var imageEffect = EffectField.GetValue(this);
                if (imageEffect != null)
                {
                    var effectHitTestInverse = imageEffect.EffectMapping.Inverse;

                    // only do work if the transform isn't the identity transform
                    if (effectHitTestInverse != Transform.Identity)
                    {
                        var ok = false;

                        // Convert to unit space
                        var unitHitPoint = Effect.WorldToUnit(originalHitPoint, _bboxSubgraph);
                        if (unitHitPoint != null)
                        {
                            Point transformedPt = new();

                            // Do the transform
                            if (effectHitTestInverse.TryTransform(unitHitPoint.Value, out transformedPt))
                            {
                                // Convert back to world space
                                var worldSpace = Effect.UnitToWorld(transformedPt, _bboxSubgraph);
                                if (worldSpace != null)
                                {
                                    hitPoint = worldSpace.Value;
                                    ok = true;
                                }
                            }
                        }

                        if (!ok) return HitTestResultBehavior.Continue;
                    }
                }
                else
                {
                    Debug.Assert(BitmapEffectStateField.GetValue(this) != null);
                    // BitmapEffects are deprecated so they no longer affect hit testing.
                }
            }


            //
            // Hit test against the children.
            //
            if (filter != HitTestFilterBehavior.ContinueSkipChildren)
            {
                var childCount = VisualChildrenCount;
                for (var i = childCount - 1; i >= 0; i--)
                {
                    var child = GetVisualChild(i);
                    if (child != null)
                    {
                        // Hit the scollClip bounds first, which are in the child's outer-space.
                        var scrollClip = ScrollableAreaClipField.GetValue(child);
                        if (scrollClip.HasValue && !scrollClip.Value.Contains(hitPoint))
                            // Skip child if the point is not within the ScrollableClip.
                            continue;

                        //
                        // Transform the hit-test point below offset and transform.
                        //

                        var newHitPoint = hitPoint;

                        // Apply the offset.
                        newHitPoint -= child._offset;

                        // If we have a transform, apply the transform.
                        var childTransform = TransformField.GetValue(child);
                        if (childTransform != null)
                        {
                            var inv = childTransform.Value;

                            // If we can't invert the transform, the child is not hitable. This makes sense since
                            // the node's rendered content is degenerate, i.e. does not really take up any space.
                            // Skip the child by continuing in the loop.
                            if (!inv.HasInverse) continue;

                            inv.Invert();

                            newHitPoint *= inv;
                        }

                        // Set the new hittesting point into the hittest params.
                        pointParams.SetHitPoint(newHitPoint);

                        // Perform the hit-test against the child.
                        var result =
                            child.HitTestPoint(filterCallback, resultCallback, pointParams);

                        // Restore the hit-test point.
                        pointParams.SetHitPoint(originalHitPoint);


                        if (result == HitTestResultBehavior.Stop) return HitTestResultBehavior.Stop;
                    }
                }
            }

            //
            // Hit test against the content of this Visual.
            //

            if (filter != HitTestFilterBehavior.ContinueSkipSelf)
            {
                // set the transformed hit point
                pointParams.SetHitPoint(hitPoint);

                var result = HitTestPointInternal(filterCallback, resultCallback, pointParams);

                // restore the hit point back to its original
                pointParams.SetHitPoint(originalHitPoint);

                if (result == HitTestResultBehavior.Stop) return HitTestResultBehavior.Stop;
            }
        }

        return HitTestResultBehavior.Continue;
    }

    // provides a transform that goes between the Visual's coordinate space
    // and that after applying the transforms that bring it to outer space.
    internal GeneralTransform TransformToOuterSpace()
    {
        var m = Matrix.Identity;
        GeneralTransformGroup group = null;
        GeneralTransform result = null;

        if (CheckFlagsAnd(VisualFlags.NodeHasEffect))
        {
            var effect = EffectField.GetValue(this);
            if (effect != null)
            {
                var gt = effect.CoerceToUnitSpaceGeneralTransform(
                    effect.EffectMapping,
                    VisualDescendantBounds);

                var affineTransform = gt.AffineTransform;
                if (affineTransform != null)
                {
                    var cm = affineTransform.Value;
                    MatrixUtil.MultiplyMatrix(ref m, ref cm);
                }
                else
                {
                    group = new GeneralTransformGroup();
                    group.Children.Add(gt);
                }
            }
            else
            {
                var bitmapEffectState = BitmapEffectStateField.GetValue(this);
                // If we have an effect on this node and it isn't an Effect, it must be a BitmapEffect.
                // Since BitmapEffects are deprecated and ignored, they do not change a Visual's transform.
                Debug.Assert(bitmapEffectState != null);
            }
        }

        var transform = TransformField.GetValue(this);
        if (transform != null)
        {
            var cm = transform.Value;
            MatrixUtil.MultiplyMatrix(ref m, ref cm);
        }

        m.Translate(_offset.X, _offset.Y); // Consider having a bit that indicates that we have a non-null offset.

        if (group == null)
        {
            result = new MatrixTransform(m);
        }
        else
        {
            group.Children.Add(new MatrixTransform(m));
            result = group;
        }

        result.Freeze();
        return result;
    }

    internal HitTestResultBehavior HitTestGeometry(
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        GeometryHitTestParameters geometryParams)
    {
        // we do not need parameter checks because they are done in HitTest()
        var clip = VisualClip;
        if (clip != null)
        {
            // HitTest with a Geometry and a clip should hit test with
            // the intersection of the geometry and the clip, not the entire geometry
            var intersectionDetail = clip.FillContainsWithDetail(geometryParams.InternalHitGeometry);

            Debug.Assert(intersectionDetail != IntersectionDetail.NotCalculated);
            if (intersectionDetail == IntersectionDetail.Empty)
                // bail out if there is a clip and this region is not inside
                return HitTestResultBehavior.Continue;
        }

        //
        // Check if the geometry intersects with our hittest bounds.
        // If not, the Visual is not hit-testable at all.

        if (_bboxSubgraph.IntersectsWith(geometryParams.Bounds))
        {
            //
            // Determine if there is a special filter behavior defined for this
            // Visual.
            //

            var filter = HitTestFilterBehavior.Continue;

            if (filterCallback != null)
            {
                filter = filterCallback(this);

                if (filter == HitTestFilterBehavior.ContinueSkipSelfAndChildren) return HitTestResultBehavior.Continue;

                if (filter == HitTestFilterBehavior.Stop) return HitTestResultBehavior.Stop;
            }

            //
            // Hit-test against the children.
            //

            var childCount = VisualChildrenCount;

            if (filter != HitTestFilterBehavior.ContinueSkipChildren)
                for (var i = childCount - 1; i >= 0; i--)
                {
                    var child = GetVisualChild(i);
                    if (child != null)
                    {
                        // Hit the scollClip bounds first, which are in the child's outer-space.
                        var scrollClip = ScrollableAreaClipField.GetValue(child);
                        if (scrollClip.HasValue)
                        {
                            // Hit-testing with a Geometry and a clip should hit test with
                            // the intersection of the geometry and the clip, not the entire geometry
                            RectangleGeometry rectClip = new(scrollClip.Value);
                            var intersectionDetail =
                                rectClip.FillContainsWithDetail(geometryParams.InternalHitGeometry);

                            Debug.Assert(intersectionDetail != IntersectionDetail.NotCalculated);
                            if (intersectionDetail == IntersectionDetail.Empty)
                                // Skip child if there is a scrollable clip and this region is not inside it.
                                continue;
                        }

                        // Transform the geometry below offset and transform.
                        var inv = Matrix.Identity;
                        inv.Translate(-child._offset.X, -child._offset.Y);

                        var childTransform = TransformField.GetValue(child);
                        if (childTransform != null)
                        {
                            var m = childTransform.Value;

                            // If we can't invert the transform, the child is not hitable. This makes sense since
                            // the node's rendered content is degnerated, i.e. does not really take up any space.
                            // Skipping the child by continuing the loop.
                            if (!m.HasInverse) continue;

                            // Inverse the transform.
                            m.Invert();

                            // Multiply the inverse and the offset together.
                            // inv = inv * m;
                            MatrixUtil.MultiplyMatrix(ref inv, ref m);
                        }

                        // Push the transform on the geometry params.
                        geometryParams.PushMatrix(ref inv);

                        // Hit-Test against the children.
                        var result =
                            child.HitTestGeometry(filterCallback, resultCallback, geometryParams);

                        // Pop the transform from the geometry params.
                        geometryParams.PopMatrix();

                        // Process the result.
                        if (result == HitTestResultBehavior.Stop) return HitTestResultBehavior.Stop;
                    }
                }

            //
            // Hit-test against the content of the Visual.
            //

            if (filter != HitTestFilterBehavior.ContinueSkipSelf)
            {
                var hitResult = HitTestCore(geometryParams);

                if (hitResult != null)
                {
                    Debug.Assert(resultCallback != null);

                    return resultCallback(hitResult);
                }
            }
        }

        return HitTestResultBehavior.Continue;
    }


    internal virtual HitTestResultBehavior HitTestPointInternal(
        HitTestFilterCallback filterCallback,
        HitTestResultCallback resultCallback,
        PointHitTestParameters hitTestParameters)
    {
        var hitResult = HitTestCore(hitTestParameters);

        if (hitResult != null) return resultCallback(hitResult);

        return HitTestResultBehavior.Continue;
    }

    protected virtual HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);

        // If we don't have a clip, or if the clip contains the point, keep going.
        if (GetHitTestBounds().Contains(hitTestParameters.HitPoint))
            return new PointHitTestResult(this, hitTestParameters.HitPoint);

        return null;
    }

    protected virtual GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);

        IntersectionDetail intersectionDetail;

        RectangleGeometry contentGeometry = new(GetHitTestBounds());

        intersectionDetail = contentGeometry.FillContainsWithDetail(hitTestParameters.InternalHitGeometry);
        Debug.Assert(intersectionDetail != IntersectionDetail.NotCalculated);

        if (intersectionDetail != IntersectionDetail.Empty) return new GeometryHitTestResult(this, intersectionDetail);


        return null;
    }

    protected virtual Visual GetVisualChild(int index)
    {
        throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
    }

    internal Visual InternalGetVisualChild(int index)
    {
        // Call the right virtual method.
        return GetVisualChild(index);
    }

    internal virtual DependencyObject InternalGet2DOr3DVisualChild(int index)
    {
        // Call the right virtual method.
        return GetVisualChild(index);
    }

    internal void InternalAddVisualChild(Visual child)
    {
        AddVisualChild(child);
    }

    internal void InternalRemoveVisualChild(Visual child)
    {
        RemoveVisualChild(child);
    }

    protected void AddVisualChild(Visual child)
    {
        if (child == null) return;

        if (child._parent != null) throw new ArgumentException(SR.Visual_HasParent);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(this);

        SetFlags(true, VisualFlags.HasChildren);

        // Set the parent pointer.

        child._parent = this;

        //
        // The child might be dirty. Hence we need to propagate dirty information
        // from the parent and from the child.
        //

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        PropagateFlags(
            child,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        //
        // Resume layout.
        //
        UIElement.PropagateResumeLayout(this, child);

        if (HwndTarget.IsProcessPerMonitorDpiAware == true && HwndTarget.IsPerMonitorDpiScalingEnabled)
        {
            var flag1 = CheckFlagsAnd(VisualFlags.DpiScaleFlag1);
            var flag2 = CheckFlagsAnd(VisualFlags.DpiScaleFlag2);
            var index = 0; // dummy value;
            if (flag1 && flag2) index = DpiIndex.GetValue(this);

            child.RecursiveSetDpiScaleVisualFlags(new DpiRecursiveChangeArgs(new DpiFlags(flag1, flag2, index),
                child.GetDpi(), GetDpi()));
        }

        // Fire notifications
        OnVisualChildrenChanged(child, null);
        child.FireOnVisualParentChanged(null);
        VisualDiagnostics.OnVisualChildChanged(this, child, true);
    }

    protected void RemoveVisualChild(Visual child)
    {
        if (child == null || child._parent == null) return;

        if (child._parent != this) throw new ArgumentException(SR.Visual_NotChild);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(this);

        VisualDiagnostics.OnVisualChildChanged(this, child, false);

        if (InternalVisual2DOr3DChildrenCount == 0) SetFlags(false, VisualFlags.HasChildren);

        //
        // Remove the child on all channels its current parent is marshalled to.
        //

        for (var i = 0; i < _proxy.Count; i++)
        {
            var channel = _proxy.GetChannel(i);

            if (child.CheckFlagsAnd(channel, VisualProxyFlags.IsConnectedToParent))
            {
                child.SetFlags(channel, false, VisualProxyFlags.IsConnectedToParent);
                var childResource = (DUCE.IResource)child;
                childResource.RemoveChildFromParent(this, channel);
                childResource.ReleaseOnChannel(channel);
            }
        }

        // Set the parent pointer to null.

        child._parent = null;

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        UIElement.PropagateSuspendLayout(child);

        // Fire notifications
        child.FireOnVisualParentChanged(this);
        OnVisualChildrenChanged(null, child);
    }

    internal void InvalidateZOrder()
    {
        //  if we don't have any children, there is nothing to do
        if (VisualChildrenCount == 0)
            return;

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsChildrenZOrderDirty);

        //  This is a workaround
        //  Input system needs to be notified about the changes on screen to be able to re-hittest
        InputManager.SafeCurrentNotifyHitTestInvalidated();
    }


    // These 2 method will be REMOVED once Hamid is back and can
    // explain why Window needs to Bypass layout for setting Flow Direction.
    // These methods are only called from InternalSetLayoutTransform which is called only from Window
    internal void InternalSetOffsetWorkaround(Vector offset)
    {
        VisualOffset = offset;
    }

    internal void InternalSetTransformWorkaround(Transform transform)
    {
        VisualTransform = transform;
    }


    // <summary>
    // This handler reconfigures the bitmap effects pipeline whenever anything changes. It is
    // responsible for figuring out if a legacy effect can be emulated on the new pipeline or
    // not.
    // </summary>
    internal void BitmapEffectEmulationChanged(object sender, EventArgs args)
    {
        var bed = UserProvidedBitmapEffectData.GetValue(this);
        var currentBitmapEffect = bed?.BitmapEffect;
        var currentBitmapEffectInput = bed?.BitmapEffectInput;

        // Note that when this method is called, a legacy BitmapEffect has been set or reset on
        // the Visual by the user. The next step is to try to emulate the effect in case the current
        // effect is non null or reset the emulation layer if the user has set the effect to null.

        if (currentBitmapEffect == null)
        {
            // This means the effect has been disconnected from this Visual. Setting the internal
            // bitmap effect property and the image effect property to null to disconnect all the
            // effects. The Effect property needs to be set to null because the effect might
            // be emulated.
            VisualBitmapEffectInternal = null;
            VisualBitmapEffectInputInternal = null;
            VisualEffectInternal = null;
        }
        else if (currentBitmapEffectInput != null)
        {
            // If a BitmapEffectInput is specified, make sure the legacy effect is not being
            // emulated using the Effect pipeline since the new pipeline does not support
            // BitmapEffecInputs.
            VisualEffectInternal = null;
            VisualBitmapEffectInternal = currentBitmapEffect;
            VisualBitmapEffectInputInternal = currentBitmapEffectInput;
        }
        else if (RenderCapability.IsShaderEffectSoftwareRenderingSupported &&
                 currentBitmapEffect.CanBeEmulatedUsingEffectPipeline() &&
                 !CheckFlagsAnd(VisualFlags.BitmapEffectEmulationDisabled))
        {
            // If we can emulate the effect switch to emulating it.
            VisualBitmapEffectInternal = null;
            VisualBitmapEffectInputInternal = null;
            var emulatingEffect = currentBitmapEffect.GetEmulatingEffect();
            Debug.Assert(currentBitmapEffect.IsFrozen == emulatingEffect.IsFrozen);

            VisualEffectInternal = emulatingEffect;
        }
        else
        {
            // Cannot emulate the effect, using legacy pipeline.
            VisualEffectInternal = null;
            VisualBitmapEffectInputInternal = null;
            VisualBitmapEffectInternal = currentBitmapEffect;
        }
    }

    internal void ChangeVisualClip(Geometry newClip, bool dontSetWhenClose)
    {
        VerifyAPIReadWrite(newClip);

        var oldClip = ClipField.GetValue(this);
        if (oldClip == newClip ||
            (dontSetWhenClose && oldClip != null && newClip != null && oldClip.AreClose(newClip)))
            return;

        // Add changed notifications for the new clip if necessary.
        if (newClip != null && !newClip.IsFrozen) newClip.Changed += ClipChangedHandler;

        if (oldClip != null)
        {
            //
            // Remove changed notifications for the old clip if necessary.
            //

            if (!oldClip.IsFrozen) oldClip.Changed -= ClipChangedHandler;

            //
            // Disconnect the clip from this visual.
            //

            DisconnectAttachedResource(
                VisualProxyFlags.IsClipDirty,
                oldClip);
        }

        //
        // Set the new clip and mark it dirty
        //

        ClipField.SetValue(this, newClip);

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsClipDirty);

        ClipChanged(null, null);
    }


    internal void DisconnectAttachedResource(
        VisualProxyFlags correspondingFlag,
        DUCE.IResource attachedResource)
    {
        //
        // We need a special case for the content (corresponding
        // to the IsContentConnected flag).
        //

        var needToReleaseContent =
            correspondingFlag == VisualProxyFlags.IsContentConnected;


        //
        // Iterate over the channels this visual is being marshaled to
        //

        for (var i = 0; i < _proxy.Count; i++)
        {
            var channel = _proxy.GetChannel(i);
            var flags = _proxy.GetFlags(i);

            //
            // See if the corresponding flag is set...
            //

            var correspondingFlagSet =
                (flags & correspondingFlag) != 0;


            //
            // We want to perform an action if IsContentConnected
            // flag is set or a Is*Dirty flag is not set:
            //

            if (correspondingFlagSet == needToReleaseContent)
            {
                //
                // Set the flag so that during render we send
                // update to the compositor.
                //
                SetFlags(channel, true, correspondingFlag);

                attachedResource.ReleaseOnChannel(channel);


                if (needToReleaseContent)
                    //
                    // Mark the content of this visual as disconnected.
                    //
                    _proxy.SetFlags(i, false, VisualProxyFlags.IsContentConnected);
            }
        }
    }


    internal virtual DrawingGroup GetDrawing()
    {
        VerifyAPIReadOnly();

        // Default implementation returns null for Visual's that
        // don't have drawings
        return null;
    }


    internal virtual void FireOnVisualParentChanged(DependencyObject oldParent)
    {
        // Call the ParentChanged virtual before firing the Ancestor Changed Event
        OnVisualParentChanged(oldParent);

        // Clean up bits when the tree is Cut or Pasted.

        // If we are attaching to a tree then
        // send the bit up if we need to.
        if (oldParent == null)
        {
            Debug.Assert(_parent != null, "If oldParent is null, current parent should != null.");

            if (CheckFlagsAnd(VisualFlags.SubTreeHoldsAncestorChanged))
                SetTreeBits(
                    _parent,
                    VisualFlags.SubTreeHoldsAncestorChanged,
                    VisualFlags.RegisteredForAncestorChanged);
        }
        // If we are cutting a sub tree off then
        // clear the bit in the main tree above if we need to.
        else
        {
            if (CheckFlagsAnd(VisualFlags.SubTreeHoldsAncestorChanged))
                ClearTreeBits(
                    oldParent,
                    VisualFlags.SubTreeHoldsAncestorChanged,
                    VisualFlags.RegisteredForAncestorChanged);
        }

        // Fire the Ancestor changed Event on the nodes.
        AncestorChangedEventArgs args = new(this, oldParent);
        ProcessAncestorChangedNotificationRecursive(this, args);
    }


    protected internal virtual void OnVisualParentChanged(DependencyObject oldParent)
    {
    }

    protected internal virtual void OnVisualChildrenChanged(
        DependencyObject visualAdded,
        DependencyObject visualRemoved)
    {
    }

    protected virtual void OnDpiChanged(
        DpiScale oldDpi,
        DpiScale newDpi)
    {
    }


    internal event AncestorChangedEventHandler VisualAncestorChanged
    {
        add
        {
            var newHandler = AncestorChangedEventField.GetValue(this);

            if (newHandler == null)
                newHandler = value;
            else
                newHandler += value;

            AncestorChangedEventField.SetValue(this, newHandler);

            SetTreeBits(
                this,
                VisualFlags.SubTreeHoldsAncestorChanged,
                VisualFlags.RegisteredForAncestorChanged);
        }

        remove
        {
            // check that we are Disabling a node that was previously Enabled
            if (CheckFlagsAnd(VisualFlags.SubTreeHoldsAncestorChanged))
                ClearTreeBits(
                    this,
                    VisualFlags.SubTreeHoldsAncestorChanged,
                    VisualFlags.RegisteredForAncestorChanged);

            // if we are Disabling a Visual that was not Enabled then this
            // search should fail.  But it is safe to check.
            var newHandler = AncestorChangedEventField.GetValue(this);

            if (newHandler != null)
            {
                newHandler -= value;

                if (newHandler == null)
                    AncestorChangedEventField.ClearValue(this);
                else
                    AncestorChangedEventField.SetValue(this, newHandler);
            }
        }
    }


    internal static void ProcessAncestorChangedNotificationRecursive(DependencyObject e, AncestorChangedEventArgs args)
    {
        if (e is Visual3D)
        {
            Visual3D.ProcessAncestorChangedNotificationRecursive(e, args);
        }
        else
        {
            var eAsVisual = e as Visual;

            // If the flag is not set, then we are Done.
            if (!eAsVisual.CheckFlagsAnd(VisualFlags.SubTreeHoldsAncestorChanged)) return;

            // If there is a handler on this node, then fire it.
            var handler = AncestorChangedEventField.GetValue(eAsVisual);

            if (handler != null) handler(eAsVisual, args);

            // Decend into the children.
            var count = eAsVisual.InternalVisual2DOr3DChildrenCount;

            for (var i = 0; i < count; i++)
            {
                var childVisual = eAsVisual.InternalGet2DOr3DVisualChild(i);
                if (childVisual != null) ProcessAncestorChangedNotificationRecursive(childVisual, args);
            }
        }
    }


    public bool IsAncestorOf(DependencyObject descendant)
    {
        VisualTreeUtils.AsNonNullVisual(descendant, out var visual, out var visual3D);

        // x86 branch prediction skips the branch on first encounter.  We favor 2D.
        if (visual3D != null) return visual3D.IsDescendantOf(this);

        return visual.IsDescendantOf(this);
    }

    public bool IsDescendantOf(DependencyObject ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);

        VisualTreeUtils.EnsureVisual(ancestor);

        // Walk up the parent chain of the descendant until we run out
        // of 2D parents or we find the ancestor.
        DependencyObject current = this;

        while (current != null && current != ancestor)
            if (current is Visual currentAsVisual)
            {
                current = currentAsVisual._parent;
            }
            else
            {
                if (current is Visual3D currentAsVisual3D)
                    current = currentAsVisual3D.InternalVisualParent;
                else
                    current = null;
            }

        return current == ancestor;
    }


    internal void SetFlagsToRoot(bool value, VisualFlags flag)
    {
        var current = this;

        do
        {
            current.SetFlags(value, flag);


            var currentParent = current._parent as Visual;

            // if the cast to currentParent failed and yet current._parent is not null then
            // we have a 3D element.  Call SetFlagsToRoot on it instead.
            if (current._parent != null && currentParent == null)
            {
                ((Visual3D)current._parent).SetFlagsToRoot(value, flag);
                return;
            }

            current = currentParent;
        } while (current != null);
    }


    internal DependencyObject FindFirstAncestorWithFlagsAnd(VisualFlags flag)
    {
        var current = this;

        do
        {
            if (current.CheckFlagsAnd(flag))
                // The other Visual crossed through this Visual's parent chain. Hence this is our
                // common ancestor.
                return current;

            var parent = current._parent;

            // first attempt to see if parent is a Visual, in which case we continue the loop.
            // Otherwise see if it's a Visual3D, and call the similar method on it.
            current = parent as Visual;
            if (current == null)
                if (parent is Visual3D parentAsVisual3D)
                    return parentAsVisual3D.FindFirstAncestorWithFlagsAnd(flag);
        } while (current != null);

        return null;
    }


    public DependencyObject FindCommonVisualAncestor(DependencyObject otherVisual)
    {
        VerifyAPIReadOnly(otherVisual);

        ArgumentNullException.ThrowIfNull(otherVisual);

        // Since we can't rely on code running in the CLR, we need to first make sure
        // that the FindCommonAncestor flag is not set. It is enought to ensure this
        // on one path to the root Visual.

        // Later, when we get from the CLR the "RunForSure" section support, we can replace
        // this algorithm with one that is linear in the distance of the two visuals to
        // their common ancestor.

        SetFlagsToRoot(false, VisualFlags.FindCommonAncestor);

        // Walk up the other visual's parent chain and set the FindCommonAncestor flag.
        VisualTreeUtils.SetFlagsToRoot(otherVisual, true, VisualFlags.FindCommonAncestor);

        // Now see if the other Visual's parent chain crosses our parent chain.
        return FindFirstAncestorWithFlagsAnd(VisualFlags.FindCommonAncestor);
    }


    internal virtual void InvalidateForceInheritPropertyOnChildren(DependencyProperty property)
    {
        UIElement.InvalidateForceInheritPropertyOnChildren(this, property);
    }


    public GeneralTransform TransformToAncestor(
        Visual ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);

        VerifyAPIReadOnly(ancestor);

        return InternalTransformToAncestor(ancestor, false);
    }

    public GeneralTransform2DTo3D TransformToAncestor(Visual3D ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);

        VerifyAPIReadOnly(ancestor);

        return InternalTransformToAncestor(ancestor, false);
    }

    public GeneralTransform TransformToDescendant(Visual descendant)
    {
        ArgumentNullException.ThrowIfNull(descendant);

        VerifyAPIReadOnly(descendant);

        return descendant.InternalTransformToAncestor(this, true);
    }


    public GeneralTransform TransformToVisual(Visual visual)
    {
        var ancestor = FindCommonVisualAncestor(visual);

        if (ancestor is not Visual ancestorAsVisual) throw new InvalidOperationException(SR.Visual_NoCommonAncestor);


        var isSimple0 = TrySimpleTransformToAncestor(ancestorAsVisual,
            false,
            out var g0,
            out var m0);


        var isSimple1 = visual.TrySimpleTransformToAncestor(ancestorAsVisual,
            true,
            out var g1,
            out var m1);

        // combine the transforms
        // if both transforms are simple Matrix transforms, just multiply them and
        // return the result.
        if (isSimple0 && isSimple1)
        {
            MatrixUtil.MultiplyMatrix(ref m0, ref m1);
            MatrixTransform m = new(m0);
            m.Freeze();
            return m;
        }

        // Handle the case where 0 is simple and 1 is complex.
        if (isSimple0)
        {
            g0 = new MatrixTransform(m0);
            g0.Freeze();
        }
        else if (isSimple1)
        {
            g1 = new MatrixTransform(m1);
            g1.Freeze();
        }

        // If inverse was requested, TrySimpleTransformToAncestor can return null
        // add the transform only if it is not null
        if (g1 != null)
        {
            GeneralTransformGroup group = new();
            group.Children.Add(g0);
            group.Children.Add(g1);
            group.Freeze();
            return group;
        }

        return g0;
    }

    private GeneralTransform InternalTransformToAncestor(Visual ancestor, bool inverse)
    {
        var isSimple = TrySimpleTransformToAncestor(ancestor,
            inverse,
            out var generalTransform,
            out var simpleTransform);

        if (isSimple)
        {
            MatrixTransform matrixTransform = new(simpleTransform);
            matrixTransform.Freeze();
            return matrixTransform;
        }

        return generalTransform;
    }

    internal bool TrySimpleTransformToAncestor(Visual ancestor,
        bool inverse,
        out GeneralTransform generalTransform,
        out Matrix simpleTransform)
    {
        Debug.Assert(ancestor != null);

        // flag to indicate if we have a case where we do multile 2D->3D->2D transitions
        var embedded2Don3D = false;

        DependencyObject g = this;
        var m = Matrix.Identity;

        // Keep this null until it's needed
        GeneralTransformGroup group = null;

        // This while loop will walk up the visual tree until we encounter the ancestor.
        // As it does so, it will accumulate the descendent->ancestor transform.
        // In most cases, this is simply a matrix, though if we encounter a bitmap effect we
        // will need to use a general transform group to store the transform.
        // We will accumulate the current transform in a matrix until we encounter a bitmap effect,
        // at which point we will add the matrix's current value and the bitmap effect's transforms
        // to the GeneralTransformGroup and continue to accumulate further transforms in the matrix again.
        // At the end of this loop, we will have 0 or more transforms in the GeneralTransformGroup
        // and the matrix which, if not identity, should be appended to the GeneralTransformGroup.
        // If, as is commonly the case, this loop terminates without encountering a bitmap effect
        // we will simply use the Matrix.

        while (VisualTreeHelper.GetParent(g) != null && g != ancestor)
            if (g is Visual gAsVisual)
            {
                if (gAsVisual.CheckFlagsAnd(VisualFlags.NodeHasEffect))
                {
                    // Only check for Effect, not legacy BitmapEffect.  Previous
                    // version had an incorrect BitmapEffect implementation
                    // here, and there's no need to improve on our
                    // BitmapEffect implementation if it didn't work
                    // before.
                    var imageEffect = EffectField.GetValue(gAsVisual);
                    if (imageEffect != null)
                    {
                        var gt = imageEffect.CoerceToUnitSpaceGeneralTransform(
                            imageEffect.EffectMapping,
                            gAsVisual.VisualDescendantBounds);

                        var affineTransform = gt.AffineTransform;
                        if (affineTransform != null)
                        {
                            var cm = affineTransform.Value;
                            MatrixUtil.MultiplyMatrix(ref m, ref cm);
                        }
                        else
                        {
                            group ??= new GeneralTransformGroup();

                            group.Children.Add(new MatrixTransform(m));
                            m = Matrix.Identity;

                            group.Children.Add(gt);
                        }
                    }
                }

                var transform = TransformField.GetValue(gAsVisual);
                if (transform != null)
                {
                    var cm = transform.Value;
                    MatrixUtil.MultiplyMatrix(ref m, ref cm);
                }

                m.Translate(gAsVisual._offset.X,
                    gAsVisual._offset.Y); // Consider having a bit that indicates that we have a non-null offset.
                g = gAsVisual._parent;
            }
            else
            {
                // we just hit a Visual3D - use a GeneralTransform to go from 2D -> 3D -> 2D
                // and then return to the tree using the 2D parent - the general transform will deal with the
                // actual transformation.  This Visual3D also must be a Viewport2DVisual3D since this is the only
                // Visual3D that can have a 2D child.
                var gAsVisual3D = g as Viewport2DVisual3D;

                group ??= new GeneralTransformGroup();

                group.Children.Add(new MatrixTransform(m));
                m = Matrix.Identity;

                Visual visualForGenTransform = null;
                if (embedded2Don3D)
                {
                    visualForGenTransform = gAsVisual3D.Visual;
                }
                else
                {
                    visualForGenTransform = this;
                    embedded2Don3D = true;
                }

                group.Children.Add(new GeneralTransform2DTo3DTo2D(gAsVisual3D, visualForGenTransform));

                g = VisualTreeHelper.GetContainingVisual2D(gAsVisual3D);
            }

        if (g != ancestor)
            throw new InvalidOperationException(inverse ? SR.Visual_NotADescendant : SR.Visual_NotAnAncestor);

        // At this point, we will have 0 or more transforms in the GeneralTransformGroup
        // and the matrix which, if not identity, should be appended to the GeneralTransformGroup.
        // If, as is commonly the case, this loop terminates without encountering a bitmap effect
        // we will simply use the Matrix.

        // Assert that a non-null group implies at least one child
        Debug.Assert(group == null || group.Children.Count > 0);

        // Do we have a group?
        if (group != null)
        {
            if (!m.IsIdentity) group.Children.Add(new MatrixTransform(m));

            if (inverse) group = (GeneralTransformGroup)group.Inverse;

            // group can be null if it does not have an inverse
            group?.Freeze();

            // Initialize out params
            generalTransform = group;
            simpleTransform = new Matrix();
            return false; // simple transform failed
        }
        // If not, the entire transform is stored in the matrix

        // Initialize out params
        generalTransform = null;

        if (inverse)
        {
            if (!m.HasInverse)
            {
                simpleTransform = new Matrix();
                return false; // inversion failed, so simple transform failed.
            }

            m.Invert();
        }

        simpleTransform = m;
        return true; // simple transform succeeded
    }

    private GeneralTransform2DTo3D InternalTransformToAncestor(Visual3D ancestor, bool inverse)
    {
        if (TrySimpleTransformToAncestor(ancestor,
                out var transformTo3D))
        {
            transformTo3D.Freeze();
            return transformTo3D;
        }

        return null;
    }

    internal bool TrySimpleTransformToAncestor(Visual3D ancestor,
        out GeneralTransform2DTo3D transformTo3D)
    {
        Debug.Assert(ancestor != null);

        // get the 3D object that contains this visual
        // this must be a Viewport2DVisual3D since this is the only 3D class that can contain 2D content as a child

        // if containingVisual3D is null then ancestor is not the ancestor
        if (VisualTreeHelper.GetContainingVisual3D(this) is not Viewport2DVisual3D containingVisual3D)
            throw new InvalidOperationException(SR.Visual_NotAnAncestor);

        var transform2D = TransformToAncestor(containingVisual3D.Visual);
        var transform3D = containingVisual3D.TransformToAncestor(ancestor);
        transformTo3D = new GeneralTransform2DTo3D(transform2D, containingVisual3D, transform3D);

        return true;
    }

    internal DpiScale GetDpi()
    {
        DpiScale dpi;
        lock (UIElement.DpiLock)
        {
            if (UIElement.DpiScaleXValues.Count == 0)
                // This is for scenarios where an HWND hasn't been created yet.
                return UIElement.EnsureDpiScale();

            // initialized to system DPI as a fallback value
            dpi = new DpiScale(UIElement.DpiScaleXValues[0], UIElement.DpiScaleYValues[0]);

            var index = 0;
            index = CheckFlagsAnd(VisualFlags.DpiScaleFlag1) ? index | 1 : index;
            index = CheckFlagsAnd(VisualFlags.DpiScaleFlag2) ? index | 2 : index;

            if (index < 3 && UIElement.DpiScaleXValues[index] != 0 && UIElement.DpiScaleYValues[index] != 0)
            {
                dpi = new DpiScale(UIElement.DpiScaleXValues[index], UIElement.DpiScaleYValues[index]);
            }

            else if (index >= 3)
            {
                var actualIndex = DpiIndex.GetValue(this);
                dpi = new DpiScale(UIElement.DpiScaleXValues[actualIndex], UIElement.DpiScaleYValues[actualIndex]);
            }
        }

        return dpi;
    }

    public Point PointToScreen(Point point)
    {
        VerifyAPIReadOnly();

        var inputSource = PresentationSource.FromVisual(this);

        if (inputSource == null) throw new InvalidOperationException(SR.Visual_NoPresentationSource);

        // Translate the point from the visual to the root.
        var gUp = TransformToAncestor(inputSource.RootVisual);
        if (gUp == null || !gUp.TryTransform(point, out point))
            throw new InvalidOperationException(SR.Visual_CannotTransformPoint);

        // Translate the point from the root to the screen
        point = PointUtil.RootToClient(point, inputSource);
        point = PointUtil.ClientToScreen(point, inputSource);

        return point;
    }

    public Point PointFromScreen(Point point)
    {
        VerifyAPIReadOnly();

        var inputSource = PresentationSource.FromVisual(this);

        if (inputSource == null) throw new InvalidOperationException(SR.Visual_NoPresentationSource);

        // Translate the point from the screen to the root
        point = PointUtil.ScreenToClient(point, inputSource);
        point = PointUtil.ClientToRoot(point, inputSource);

        // Translate the point from the root to the visual.
        var gDown = inputSource.RootVisual.TransformToDescendant(this);
        if (gDown == null || !gDown.TryTransform(point, out point))
            throw new InvalidOperationException(SR.Visual_CannotTransformPoint);

        return point;
    }

    internal void ClipChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }

    internal void ScrollableAreaClipChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }

    internal void TransformChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }

    internal void EffectChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }

    internal void CacheModeChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }

    internal void GuidelinesChanged(object sender, EventArgs args)
    {
        SetFlagsOnAllChannels(
            true,
            VisualProxyFlags.IsGuidelineCollectionDirty);

        PropagateChangedFlags();
    }

    internal void OpacityMaskChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }

    internal virtual void ContentsChanged(object sender, EventArgs args)
    {
        PropagateChangedFlags();
    }


    internal void SetFlagsOnAllChannels(
        bool value,
        VisualProxyFlags flagsToChange)
    {
        _proxy.SetFlagsOnAllChannels(
            value,
            flagsToChange);
    }


    internal void SetFlags(
        DUCE.Channel channel,
        bool value,
        VisualProxyFlags flagsToChange)
    {
        _proxy.SetFlags(
            channel,
            value,
            flagsToChange);
    }


    internal void SetFlags(bool value, VisualFlags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    internal void SetDpiScaleVisualFlags(DpiRecursiveChangeArgs args)
    {
        _flags = args.DpiScaleFlag1 ? _flags | VisualFlags.DpiScaleFlag1 : _flags & ~VisualFlags.DpiScaleFlag1;
        _flags = args.DpiScaleFlag2 ? _flags | VisualFlags.DpiScaleFlag2 : _flags & ~VisualFlags.DpiScaleFlag2;
        if (args.DpiScaleFlag1 && args.DpiScaleFlag2) DpiIndex.SetValue(this, args.Index);

        if (!args.OldDpiScale.Equals(args.NewDpiScale)) OnDpiChanged(args.OldDpiScale, args.NewDpiScale);
    }

    internal void RecursiveSetDpiScaleVisualFlags(DpiRecursiveChangeArgs args)
    {
        SetDpiScaleVisualFlags(args);
        var count = InternalVisualChildrenCount;
        for (var i = 0; i < count; i++)
        {
            var cv = InternalGetVisualChild(i);
            cv?.RecursiveSetDpiScaleVisualFlags(args);
        }
    }


    internal bool CheckFlagsOnAllChannels(VisualProxyFlags flagsToCheck)
    {
        return _proxy.CheckFlagsOnAllChannels(flagsToCheck);
    }


    internal bool CheckFlagsAnd(
        DUCE.Channel channel,
        VisualProxyFlags flagsToCheck)
    {
        return (_proxy.GetFlags(channel) & flagsToCheck) == flagsToCheck;
    }


    internal bool CheckFlagsAnd(VisualFlags flags)
    {
        return (_flags & flags) == flags;
    }

    internal bool CheckFlagsOr(
        DUCE.Channel channel,
        VisualProxyFlags flagsToCheck)
    {
        return (_proxy.GetFlags(channel) & flagsToCheck) != VisualProxyFlags.None;
    }


    internal bool CheckFlagsOr(VisualFlags flags)
    {
        return flags == 0 || (_flags & flags) > 0;
    }

    internal static void SetTreeBits(
        DependencyObject e,
        VisualFlags treeFlag,
        VisualFlags nodeFlag)
    {
        Visual eAsVisual;
        Visual3D eAsVisual3D;

        if (e != null)
        {
            eAsVisual = e as Visual;
            if (eAsVisual != null)
                eAsVisual.SetFlags(true, nodeFlag);
            else
                ((Visual3D)e).SetFlags(true, nodeFlag);
        }

        while (null != e)
        {
            eAsVisual = e as Visual;
            if (eAsVisual != null)
            {
                // if the bit is already set, then we're done.
                if (eAsVisual.CheckFlagsAnd(treeFlag))
                    return;

                eAsVisual.SetFlags(true, treeFlag);
            }
            else
            {
                eAsVisual3D = e as Visual3D;

                // if the bit is already set, then we're done.
                if (eAsVisual3D.CheckFlagsAnd(treeFlag))
                    return;

                eAsVisual3D.SetFlags(true, treeFlag);
            }

            e = VisualTreeHelper.GetParent(e);
        }
    }


    internal static void ClearTreeBits(
        DependencyObject e,
        VisualFlags treeFlag,
        VisualFlags nodeFlag)
    {
        Visual eAsVisual;
        Visual3D eAsVisual3D;

        // This bit might not be set, but checking costs as much as setting
        // So it is faster to just clear it everytime.
        if (e != null)
        {
            eAsVisual = e as Visual;
            if (eAsVisual != null)
                eAsVisual.SetFlags(false, nodeFlag);
            else
                ((Visual3D)e).SetFlags(false, nodeFlag);
        }

        while (e != null)
        {
            eAsVisual = e as Visual;
            if (eAsVisual != null)
            {
                if (eAsVisual.CheckFlagsAnd(nodeFlag)) return; // Done;   if a parent also has the Node bit set.

                if (DoAnyChildrenHaveABitSet(eAsVisual, treeFlag)) return; // Done;   if a other subtrees are set.

                eAsVisual.SetFlags(false, treeFlag);
            }
            else
            {
                eAsVisual3D = e as Visual3D;

                if (eAsVisual3D.CheckFlagsAnd(nodeFlag)) return; // Done;   if a parent also has the Node bit set.

                if (Visual3D.DoAnyChildrenHaveABitSet(eAsVisual3D,
                        treeFlag)) return; // Done;   if a other subtrees are set.

                eAsVisual3D.SetFlags(false, treeFlag);
            }

            e = VisualTreeHelper.GetParent(e);
        }
    }


    private static bool DoAnyChildrenHaveABitSet(
        Visual pe,
        VisualFlags flag)
    {
        var count = pe.VisualChildrenCount;
        for (var i = 0; i < count; i++)
        {
            var v = pe.GetVisualChild(i);
            if (v != null && v.CheckFlagsAnd(flag)) return true;
        }

        return false;
    }


    internal static void PropagateFlags(
        Visual e,
        VisualFlags flags,
        VisualProxyFlags proxyFlags)
    {
        while (e != null &&
               (!e.CheckFlagsAnd(flags) || !e.CheckFlagsOnAllChannels(proxyFlags)))
        {
            if (e.CheckFlagsOr(VisualFlags.ShouldPostRender))
            {
                var mctx = MediaContext.From(e.Dispatcher);

                if (mctx.Channel != null) mctx.PostRender();
            }
            else if (e.CheckFlagsAnd(VisualFlags.NodeIsCyclicBrushRoot))
            {
                //
                // For visuals that are root nodes in visual brushes we
                // need to fire OnChanged on the owning brushes.
                //

                var cyclicBrushToChannelsMap =
                    CyclicBrushToChannelsMapField.GetValue(e);

                Debug.Assert(cyclicBrushToChannelsMap != null,
                    "Visual brush roots need to have the visual brush to channels map!");


                //
                // Iterate over the visual brushes and fire the OnChanged event.
                //

                foreach (var cyclicBrush in cyclicBrushToChannelsMap.Keys) cyclicBrush.FireOnChanged();
            }

            e.SetFlags(true, flags);
            e.SetFlagsOnAllChannels(true, proxyFlags);

            if (e._parent == null)
                // Stop propagating.  We are at the root of the 2D subtree.
                return;

            if (e._parent is not Visual parentAsVisual)
            {
                // if the parent is not null (saw this with earlier null check) and is not a Visual
                // it must be a Visual3D - continue the propagation
                Visual3D.PropagateFlags((Visual3D)e._parent, flags, proxyFlags);
                return;
            }

            e = parentAsVisual;
        }
    }

    internal void PropagateChangedFlags()
    {
        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);
    }


    internal class TopMostHitResult
    {
        internal HitTestResult _hitResult;

        internal HitTestResultBehavior HitTestResult(HitTestResult result)
        {
            _hitResult = result;

            return HitTestResultBehavior.Stop;
        }

        internal HitTestFilterBehavior NoNested2DFilter(DependencyObject potentialHitTestTarget)
        {
            if (potentialHitTestTarget is Viewport2DVisual3D) return HitTestFilterBehavior.ContinueSkipChildren;

            return HitTestFilterBehavior.Continue;
        }
    }

    internal delegate void AncestorChangedEventHandler(object sender, AncestorChangedEventArgs e);
}