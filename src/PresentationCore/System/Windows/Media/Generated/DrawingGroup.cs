// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;
using System.Windows.Media.Effects;
using MS.Internal;

namespace System.Windows.Media;

public sealed partial class DrawingGroup : Drawing
{
    internal const double c_Opacity = 1.0;
    internal const EdgeMode c_EdgeMode = EdgeMode.Unspecified;
    internal const BitmapScalingMode c_BitmapScalingMode = BitmapScalingMode.Unspecified;
    internal const ClearTypeHint c_ClearTypeHint = ClearTypeHint.Auto;


    public static readonly DependencyProperty ChildrenProperty;
    public static readonly DependencyProperty ClipGeometryProperty;
    public static readonly DependencyProperty OpacityProperty;
    public static readonly DependencyProperty OpacityMaskProperty;
    public static readonly DependencyProperty TransformProperty;
    public static readonly DependencyProperty GuidelineSetProperty;
    public static readonly DependencyProperty BitmapEffectProperty;
    public static readonly DependencyProperty BitmapEffectInputProperty;

    internal static DrawingCollection s_Children = DrawingCollection.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static DrawingGroup()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Children == null || s_Children.IsFrozen,
            "Detected context bound default value DrawingGroup.s_Children (See OS Bug #947272).");


        RenderOptions.EdgeModeProperty.OverrideMetadata(
            typeof(DrawingGroup),
            new UIPropertyMetadata(EdgeMode.Unspecified,
                EdgeModePropertyChanged));

        RenderOptions.BitmapScalingModeProperty.OverrideMetadata(
            typeof(DrawingGroup),
            new UIPropertyMetadata(BitmapScalingMode.Unspecified,
                BitmapScalingModePropertyChanged));

        RenderOptions.ClearTypeHintProperty.OverrideMetadata(
            typeof(DrawingGroup),
            new UIPropertyMetadata(ClearTypeHint.Auto,
                ClearTypeHintPropertyChanged));

        // Initializations
        var typeofThis = typeof(DrawingGroup);
        ChildrenProperty =
            RegisterProperty("Children",
                typeof(DrawingCollection),
                typeofThis,
                new FreezableDefaultValueFactory(DrawingCollection.Empty),
                ChildrenPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ClipGeometryProperty =
            RegisterProperty("ClipGeometry",
                typeof(Geometry),
                typeofThis,
                null,
                ClipGeometryPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        OpacityProperty =
            RegisterProperty("Opacity",
                typeof(double),
                typeofThis,
                1.0,
                OpacityPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        OpacityMaskProperty =
            RegisterProperty("OpacityMask",
                typeof(Brush),
                typeofThis,
                null,
                OpacityMaskPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        TransformProperty =
            RegisterProperty("Transform",
                typeof(Transform),
                typeofThis,
                null,
                TransformPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        GuidelineSetProperty =
            RegisterProperty("GuidelineSet",
                typeof(GuidelineSet),
                typeofThis,
                null,
                GuidelineSetPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        BitmapEffectProperty =
            RegisterProperty("BitmapEffect",
                typeof(BitmapEffect),
                typeofThis,
                null,
                BitmapEffectPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        BitmapEffectInputProperty =
            RegisterProperty("BitmapEffectInput",
                typeof(BitmapEffectInput),
                typeofThis,
                null,
                BitmapEffectInputPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public DrawingCollection Children
    {
        get => (DrawingCollection)GetValue(ChildrenProperty);
        set => SetValueInternal(ChildrenProperty, value);
    }

    public Geometry ClipGeometry
    {
        get => (Geometry)GetValue(ClipGeometryProperty);
        set => SetValueInternal(ClipGeometryProperty, value);
    }

    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValueInternal(OpacityProperty, value);
    }

    public Brush OpacityMask
    {
        get => (Brush)GetValue(OpacityMaskProperty);
        set => SetValueInternal(OpacityMaskProperty, value);
    }

    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValueInternal(TransformProperty, value);
    }

    public GuidelineSet GuidelineSet
    {
        get => (GuidelineSet)GetValue(GuidelineSetProperty);
        set => SetValueInternal(GuidelineSetProperty, value);
    }

    public BitmapEffect BitmapEffect
    {
        get => (BitmapEffect)GetValue(BitmapEffectProperty);
        set => SetValueInternal(BitmapEffectProperty, value);
    }

    public BitmapEffectInput BitmapEffectInput
    {
        get => (BitmapEffectInput)GetValue(BitmapEffectInputProperty);
        set => SetValueInternal(BitmapEffectInputProperty, value);
    }


    public new DrawingGroup Clone()
    {
        return (DrawingGroup)base.Clone();
    }

    public new DrawingGroup CloneCurrentValue()
    {
        return (DrawingGroup)base.CloneCurrentValue();
    }


    private static void ChildrenPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (DrawingGroup)d;


        // If this is both non-null and mutable, we need to unhook the Changed event.
        DrawingCollection oldCollection = null;
        DrawingCollection newCollection = null;

        if (e.OldValueSource != BaseValueSourceInternal.Default || e.IsOldValueModified)
        {
            oldCollection = (DrawingCollection)e.OldValue;
            if (oldCollection != null && !oldCollection.IsFrozen)
            {
                oldCollection.ItemRemoved -= target.ChildrenItemRemoved;
                oldCollection.ItemInserted -= target.ChildrenItemInserted;
            }
        }

        // If this is both non-null and mutable, we need to hook the Changed event.
        if (e.NewValueSource != BaseValueSourceInternal.Default || e.IsNewValueModified)
        {
            newCollection = (DrawingCollection)e.NewValue;
            if (newCollection != null && !newCollection.IsFrozen)
            {
                newCollection.ItemInserted += target.ChildrenItemInserted;
                newCollection.ItemRemoved += target.ChildrenItemRemoved;
            }
        }

        if (oldCollection != newCollection && target.Dispatcher != null)
            using (CompositionEngineLock.Acquire())
            {
                var targetResource = (DUCE.IResource)target;
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);

                    // resource shouldn't be null because
                    // 1) If the field is one of our collections, we don't allow null elements
                    // 2) Codegen already made sure the collection contains DUCE.IResources
                    // ... so we'll Assert it
                    if (newCollection != null)
                    {
                        var count = newCollection.Count;
                        for (var i = 0; i < count; i++)
                        {
                            var resource = newCollection.Internal_GetItem(i) as DUCE.IResource;
                            Debug.Assert(resource != null);
                            resource.AddRefOnChannel(channel);
                        }
                    }

                    if (oldCollection != null)
                    {
                        var count = oldCollection.Count;
                        for (var i = 0; i < count; i++)
                        {
                            var resource = oldCollection.Internal_GetItem(i) as DUCE.IResource;
                            Debug.Assert(resource != null);
                            resource.ReleaseOnChannel(channel);
                        }
                    }
                }
            }

        target.PropertyChanged(ChildrenProperty);
    }

    private static void ClipGeometryPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (DrawingGroup)d;


        var oldV = (Geometry)e.OldValue;
        var newV = (Geometry)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(ClipGeometryProperty);
    }

    private static void OpacityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DrawingGroup)d;


        target.PropertyChanged(OpacityProperty);
    }

    private static void OpacityMaskPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (DrawingGroup)d;


        var oldV = (Brush)e.OldValue;
        var newV = (Brush)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(OpacityMaskProperty);
    }

    private static void TransformPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (DrawingGroup)d;


        var oldV = (Transform)e.OldValue;
        var newV = (Transform)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(TransformProperty);
    }

    private static void GuidelineSetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (DrawingGroup)d;


        var oldV = (GuidelineSet)e.OldValue;
        var newV = (GuidelineSet)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(GuidelineSetProperty);
    }

    private static void EdgeModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DrawingGroup)d;


        target.PropertyChanged(RenderOptions.EdgeModeProperty);
    }

    private static void BitmapEffectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DrawingGroup)d;


        target.PropertyChanged(BitmapEffectProperty);
    }

    private static void BitmapEffectInputPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DrawingGroup)d;


        target.PropertyChanged(BitmapEffectInputProperty);
    }

    private static void BitmapScalingModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DrawingGroup)d;


        target.PropertyChanged(RenderOptions.BitmapScalingModeProperty);
    }

    private static void ClearTypeHintPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DrawingGroup)d;


        target.PropertyChanged(RenderOptions.ClearTypeHintProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DrawingGroup();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vChildren = Children;
            var vClipGeometry = ClipGeometry;
            var vOpacityMask = OpacityMask;
            var vTransform = Transform;
            var vGuidelineSet = GuidelineSet;

            // Obtain handles for properties that implement DUCE.IResource
            var hClipGeometry = vClipGeometry != null
                ? ((DUCE.IResource)vClipGeometry).GetHandle(channel)
                : DUCE.ResourceHandle.Null;
            var hOpacityMask = vOpacityMask != null
                ? ((DUCE.IResource)vOpacityMask).GetHandle(channel)
                : DUCE.ResourceHandle.Null;
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);
            var hGuidelineSet = vGuidelineSet != null
                ? ((DUCE.IResource)vGuidelineSet).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Obtain handles for animated properties
            var hOpacityAnimations = GetAnimationResourceHandle(OpacityProperty, channel);

            // Store the count of this resource's contained collections in local variables.
            var ChildrenCount = vChildren == null ? 0 : vChildren.Count;

            // Pack & send command packet
            DUCE.MILCMD_DRAWINGGROUP data;
            unsafe
            {
                data.Type = MILCMD.MilCmdDrawingGroup;
                data.Handle = _duceResource.GetHandle(channel);
                data.ChildrenSize = (uint)(sizeof(DUCE.ResourceHandle) * ChildrenCount);
                data.hClipGeometry = hClipGeometry;
                if (hOpacityAnimations.IsNull) data.Opacity = Opacity;
                data.hOpacityAnimations = hOpacityAnimations;
                data.hOpacityMask = hOpacityMask;
                data.hTransform = hTransform;
                data.hGuidelineSet = hGuidelineSet;
                data.EdgeMode = (EdgeMode)GetValue(RenderOptions.EdgeModeProperty);
                data.bitmapScalingMode = (BitmapScalingMode)GetValue(RenderOptions.BitmapScalingModeProperty);
                data.ClearTypeHint = (ClearTypeHint)GetValue(RenderOptions.ClearTypeHintProperty);

                channel.BeginCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_DRAWINGGROUP),
                    (int)data.ChildrenSize
                );


                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < ChildrenCount; i++)
                {
                    var resource = ((DUCE.IResource)vChildren.Internal_GetItem(i)).GetHandle(channel);
                    ;
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(DUCE.ResourceHandle)
                    );
                }

                channel.EndCommand();
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_DRAWINGGROUP))
        {
            var vClipGeometry = ClipGeometry;
            if (vClipGeometry != null) ((DUCE.IResource)vClipGeometry).AddRefOnChannel(channel);
            var vOpacityMask = OpacityMask;
            if (vOpacityMask != null) ((DUCE.IResource)vOpacityMask).AddRefOnChannel(channel);
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);
            var vGuidelineSet = GuidelineSet;
            if (vGuidelineSet != null) ((DUCE.IResource)vGuidelineSet).AddRefOnChannel(channel);

            var vChildren = Children;

            if (vChildren != null)
            {
                var count = vChildren.Count;
                for (var i = 0; i < count; i++)
                    ((DUCE.IResource)vChildren.Internal_GetItem(i)).AddRefOnChannel(channel);
            }

            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            var vClipGeometry = ClipGeometry;
            if (vClipGeometry != null) ((DUCE.IResource)vClipGeometry).ReleaseOnChannel(channel);
            var vOpacityMask = OpacityMask;
            if (vOpacityMask != null) ((DUCE.IResource)vOpacityMask).ReleaseOnChannel(channel);
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).ReleaseOnChannel(channel);
            var vGuidelineSet = GuidelineSet;
            if (vGuidelineSet != null) ((DUCE.IResource)vGuidelineSet).ReleaseOnChannel(channel);

            var vChildren = Children;

            if (vChildren != null)
            {
                var count = vChildren.Count;
                for (var i = 0; i < count; i++)
                    ((DUCE.IResource)vChildren.Internal_GetItem(i)).ReleaseOnChannel(channel);
            }

            ReleaseOnChannelAnimations(channel);
        }
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetChannel(index);
    }

    private void ChildrenItemInserted(object sender, object item)
    {
        if (Dispatcher != null)
        {
            var thisResource = (DUCE.IResource)this;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = thisResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = thisResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!thisResource.GetHandle(channel).IsNull);

                    // We're on a channel, which means our dependents are also on the channel.
                    var addResource = item as DUCE.IResource;
                    addResource?.AddRefOnChannel(channel);

                    UpdateResource(channel, true /* skip on channel check */);
                }
            }
        }
    }

    private void ChildrenItemRemoved(object sender, object item)
    {
        if (Dispatcher != null)
        {
            var thisResource = (DUCE.IResource)this;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = thisResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = thisResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!thisResource.GetHandle(channel).IsNull);

                    UpdateResource(channel, true /* is on channel check */);

                    // We're on a channel, which means our dependents are also on the channel.
                    var releaseResource = item as DUCE.IResource;
                    releaseResource?.ReleaseOnChannel(channel);
                }
            }
        }
    }
}