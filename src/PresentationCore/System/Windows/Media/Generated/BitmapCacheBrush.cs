// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class BitmapCacheBrush : Brush
{
    internal const bool c_AutoLayoutContent = true;
    internal const bool c_AutoWrapTarget = false;


    public static readonly DependencyProperty TargetProperty;
    public static readonly DependencyProperty BitmapCacheProperty;
    public static readonly DependencyProperty AutoLayoutContentProperty;
    internal static readonly DependencyProperty InternalTargetProperty;
    internal static readonly DependencyProperty AutoWrapTargetProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static BitmapCacheBrush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BitmapCacheBrush);
        StaticInitialize(typeofThis);
        TargetProperty =
            RegisterProperty("Target",
                typeof(Visual),
                typeofThis,
                null,
                TargetPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        BitmapCacheProperty =
            RegisterProperty("BitmapCache",
                typeof(BitmapCache),
                typeofThis,
                null,
                BitmapCachePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        AutoLayoutContentProperty =
            RegisterProperty("AutoLayoutContent",
                typeof(bool),
                typeofThis,
                true,
                AutoLayoutContentPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        InternalTargetProperty =
            RegisterProperty("InternalTarget",
                typeof(Visual),
                typeofThis,
                null,
                InternalTargetPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        AutoWrapTargetProperty =
            RegisterProperty("AutoWrapTarget",
                typeof(bool),
                typeofThis,
                false,
                AutoWrapTargetPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Visual Target
    {
        get => (Visual)GetValue(TargetProperty);
        set => SetValueInternal(TargetProperty, value);
    }

    public BitmapCache BitmapCache
    {
        get => (BitmapCache)GetValue(BitmapCacheProperty);
        set => SetValueInternal(BitmapCacheProperty, value);
    }

    public bool AutoLayoutContent
    {
        get => (bool)GetValue(AutoLayoutContentProperty);
        set => SetValueInternal(AutoLayoutContentProperty, BooleanBoxes.Box(value));
    }

    internal Visual InternalTarget
    {
        get => (Visual)GetValue(InternalTargetProperty);
        set => SetValueInternal(InternalTargetProperty, value);
    }

    internal bool AutoWrapTarget
    {
        get => (bool)GetValue(AutoWrapTargetProperty);
        set => SetValueInternal(AutoWrapTargetProperty, BooleanBoxes.Box(value));
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Target
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new BitmapCacheBrush Clone()
    {
        return (BitmapCacheBrush)base.Clone();
    }

    public new BitmapCacheBrush CloneCurrentValue()
    {
        return (BitmapCacheBrush)base.CloneCurrentValue();
    }


    private static void TargetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCacheBrush)d;


        target.PropertyChanged(TargetProperty);
    }

    private static void BitmapCachePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (BitmapCacheBrush)d;


        var oldV = (BitmapCache)e.OldValue;
        var newV = (BitmapCache)e.NewValue;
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

        target.PropertyChanged(BitmapCacheProperty);
    }

    private static void AutoLayoutContentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCacheBrush)d;


        target.PropertyChanged(AutoLayoutContentProperty);
    }

    private static void InternalTargetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCacheBrush)d;


        var oldV = (Visual)e.OldValue;

        //
        // If the Visual required layout but it is changed before we do Layout
        // on that Visual, then we dont want the async LayoutCallback method to run,
        // nor do we want the LayoutUpdated handler to run. So we abort/remove them.
        //
        if (target._pendingLayout)
        {
            //
            // Visual has to be a UIElement since _pendingLayout flag is
            // true only if we added the LayoutUpdated handler which can
            // only be done on UIElement.
            //
            var element = (UIElement)oldV;
            Debug.Assert(element != null);
            element.LayoutUpdated -= target.OnLayoutUpdated;

            Debug.Assert(target._DispatcherLayoutResult != null);
            Debug.Assert(target._DispatcherLayoutResult.Status == DispatcherOperationStatus.Pending);
            var abortStatus = target._DispatcherLayoutResult.Abort();
            Debug.Assert(abortStatus);

            target._pendingLayout = false;
        }

        var newV = (Visual)e.NewValue;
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

        target.PropertyChanged(InternalTargetProperty);
    }

    private static void AutoWrapTargetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapCacheBrush)d;


        target.PropertyChanged(AutoWrapTargetProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BitmapCacheBrush();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vTransform = Transform;
            var vRelativeTransform = RelativeTransform;
            var vBitmapCache = BitmapCache;
            var vInternalTarget = InternalTarget;

            // Obtain handles for properties that implement DUCE.IResource
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);
            DUCE.ResourceHandle hRelativeTransform;
            if (vRelativeTransform == null ||
                ReferenceEquals(vRelativeTransform, Transform.Identity)
               )
                hRelativeTransform = DUCE.ResourceHandle.Null;
            else
                hRelativeTransform = ((DUCE.IResource)vRelativeTransform).GetHandle(channel);
            var hBitmapCache = vBitmapCache != null
                ? ((DUCE.IResource)vBitmapCache).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Obtain handles for properties that implement DUCE.IResource
            var hInternalTarget = vInternalTarget != null
                ? ((DUCE.IResource)vInternalTarget).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Obtain handles for animated properties
            var hOpacityAnimations = GetAnimationResourceHandle(OpacityProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_BITMAPCACHEBRUSH data;
            unsafe
            {
                data.Type = MILCMD.MilCmdBitmapCacheBrush;
                data.Handle = _duceResource.GetHandle(channel);
                if (hOpacityAnimations.IsNull) data.Opacity = Opacity;
                data.hOpacityAnimations = hOpacityAnimations;
                data.hTransform = hTransform;
                data.hRelativeTransform = hRelativeTransform;
                data.hBitmapCache = hBitmapCache;
                data.hInternalTarget = hInternalTarget;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_BITMAPCACHEBRUSH));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_BITMAPCACHEBRUSH))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);
            var vRelativeTransform = RelativeTransform;
            if (vRelativeTransform != null) ((DUCE.IResource)vRelativeTransform).AddRefOnChannel(channel);
            var vBitmapCache = BitmapCache;
            if (vBitmapCache != null) ((DUCE.IResource)vBitmapCache).AddRefOnChannel(channel);
            var vInternalTarget = InternalTarget;
            vInternalTarget?.AddRefOnChannelForCyclicBrush(this, channel);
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
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).ReleaseOnChannel(channel);
            var vRelativeTransform = RelativeTransform;
            if (vRelativeTransform != null) ((DUCE.IResource)vRelativeTransform).ReleaseOnChannel(channel);
            var vBitmapCache = BitmapCache;
            if (vBitmapCache != null) ((DUCE.IResource)vBitmapCache).ReleaseOnChannel(channel);
            var vInternalTarget = InternalTarget;
            vInternalTarget?.ReleaseOnChannelForCyclicBrush(this, channel);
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
}