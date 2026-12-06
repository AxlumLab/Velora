// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class DrawingBrush : TileBrush
{
    public static readonly DependencyProperty DrawingProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static DrawingBrush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(DrawingBrush);
        DrawingProperty =
            RegisterProperty("Drawing",
                typeof(Drawing),
                typeofThis,
                null,
                DrawingPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Drawing Drawing
    {
        get => (Drawing)GetValue(DrawingProperty);
        set => SetValueInternal(DrawingProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Drawing
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new DrawingBrush Clone()
    {
        return (DrawingBrush)base.Clone();
    }

    public new DrawingBrush CloneCurrentValue()
    {
        return (DrawingBrush)base.CloneCurrentValue();
    }


    private static void DrawingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (DrawingBrush)d;


        var oldV = (Drawing)e.OldValue;
        var newV = (Drawing)e.NewValue;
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

        target.PropertyChanged(DrawingProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DrawingBrush();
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
            var vDrawing = Drawing;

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
            var hDrawing = vDrawing != null ? ((DUCE.IResource)vDrawing).GetHandle(channel) : DUCE.ResourceHandle.Null;

            // Obtain handles for animated properties
            var hOpacityAnimations = GetAnimationResourceHandle(OpacityProperty, channel);
            var hViewportAnimations = GetAnimationResourceHandle(ViewportProperty, channel);
            var hViewboxAnimations = GetAnimationResourceHandle(ViewboxProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_DRAWINGBRUSH data;
            unsafe
            {
                data.Type = MILCMD.MilCmdDrawingBrush;
                data.Handle = _duceResource.GetHandle(channel);
                if (hOpacityAnimations.IsNull) data.Opacity = Opacity;
                data.hOpacityAnimations = hOpacityAnimations;
                data.hTransform = hTransform;
                data.hRelativeTransform = hRelativeTransform;
                data.ViewportUnits = ViewportUnits;
                data.ViewboxUnits = ViewboxUnits;
                if (hViewportAnimations.IsNull) data.Viewport = Viewport;
                data.hViewportAnimations = hViewportAnimations;
                if (hViewboxAnimations.IsNull) data.Viewbox = Viewbox;
                data.hViewboxAnimations = hViewboxAnimations;
                data.Stretch = Stretch;
                data.TileMode = TileMode;
                data.AlignmentX = AlignmentX;
                data.AlignmentY = AlignmentY;
                data.CachingHint = (CachingHint)GetValue(RenderOptions.CachingHintProperty);
                data.CacheInvalidationThresholdMinimum =
                    (double)GetValue(RenderOptions.CacheInvalidationThresholdMinimumProperty);
                data.CacheInvalidationThresholdMaximum =
                    (double)GetValue(RenderOptions.CacheInvalidationThresholdMaximumProperty);
                data.hDrawing = hDrawing;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_DRAWINGBRUSH));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_DRAWINGBRUSH))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);
            var vRelativeTransform = RelativeTransform;
            if (vRelativeTransform != null) ((DUCE.IResource)vRelativeTransform).AddRefOnChannel(channel);
            var vDrawing = Drawing;
            if (vDrawing != null) ((DUCE.IResource)vDrawing).AddRefOnChannel(channel);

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
            var vDrawing = Drawing;
            if (vDrawing != null) ((DUCE.IResource)vDrawing).ReleaseOnChannel(channel);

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