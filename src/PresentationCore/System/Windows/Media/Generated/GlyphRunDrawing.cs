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

public sealed partial class GlyphRunDrawing : Drawing
{
    public static readonly DependencyProperty GlyphRunProperty;
    public static readonly DependencyProperty ForegroundBrushProperty;


    internal DUCE.MultiChannelResource _duceResource;


    static GlyphRunDrawing()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(GlyphRunDrawing);
        GlyphRunProperty =
            RegisterProperty("GlyphRun",
                typeof(GlyphRun),
                typeofThis,
                null,
                GlyphRunPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ForegroundBrushProperty =
            RegisterProperty("ForegroundBrush",
                typeof(Brush),
                typeofThis,
                null,
                ForegroundBrushPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public GlyphRun GlyphRun
    {
        get => (GlyphRun)GetValue(GlyphRunProperty);
        set => SetValueInternal(GlyphRunProperty, value);
    }

    public Brush ForegroundBrush
    {
        get => (Brush)GetValue(ForegroundBrushProperty);
        set => SetValueInternal(ForegroundBrushProperty, value);
    }


    public new GlyphRunDrawing Clone()
    {
        return (GlyphRunDrawing)base.Clone();
    }

    public new GlyphRunDrawing CloneCurrentValue()
    {
        return (GlyphRunDrawing)base.CloneCurrentValue();
    }


    private static void GlyphRunPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GlyphRunDrawing)d;


        var oldV = (GlyphRun)e.OldValue;
        var newV = (GlyphRun)e.NewValue;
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

        target.PropertyChanged(GlyphRunProperty);
    }

    private static void ForegroundBrushPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (GlyphRunDrawing)d;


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

        target.PropertyChanged(ForegroundBrushProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GlyphRunDrawing();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vGlyphRun = GlyphRun;
            var vForegroundBrush = ForegroundBrush;

            // Obtain handles for properties that implement DUCE.IResource
            var hGlyphRun = vGlyphRun != null
                ? ((DUCE.IResource)vGlyphRun).GetHandle(channel)
                : DUCE.ResourceHandle.Null;
            var hForegroundBrush = vForegroundBrush != null
                ? ((DUCE.IResource)vForegroundBrush).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Pack & send command packet
            DUCE.MILCMD_GLYPHRUNDRAWING data;
            unsafe
            {
                data.Type = MILCMD.MilCmdGlyphRunDrawing;
                data.Handle = _duceResource.GetHandle(channel);
                data.hGlyphRun = hGlyphRun;
                data.hForegroundBrush = hForegroundBrush;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_GLYPHRUNDRAWING));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_GLYPHRUNDRAWING))
        {
            var vGlyphRun = GlyphRun;
            if (vGlyphRun != null) ((DUCE.IResource)vGlyphRun).AddRefOnChannel(channel);
            var vForegroundBrush = ForegroundBrush;
            if (vForegroundBrush != null) ((DUCE.IResource)vForegroundBrush).AddRefOnChannel(channel);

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
            var vGlyphRun = GlyphRun;
            if (vGlyphRun != null) ((DUCE.IResource)vGlyphRun).ReleaseOnChannel(channel);
            var vForegroundBrush = ForegroundBrush;
            if (vForegroundBrush != null) ((DUCE.IResource)vForegroundBrush).ReleaseOnChannel(channel);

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