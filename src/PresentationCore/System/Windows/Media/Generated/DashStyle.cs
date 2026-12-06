// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

public sealed partial class DashStyle : Animatable, DUCE.IResource
{
    internal const double c_Offset = 0.0;


    public static readonly DependencyProperty OffsetProperty;
    public static readonly DependencyProperty DashesProperty;
    internal static DoubleCollection s_Dashes = DoubleCollection.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static DashStyle()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Dashes == null || s_Dashes.IsFrozen,
            "Detected context bound default value DashStyle.s_Dashes (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(DashStyle);
        OffsetProperty =
            RegisterProperty("Offset",
                typeof(double),
                typeofThis,
                0.0,
                OffsetPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        DashesProperty =
            RegisterProperty("Dashes",
                typeof(DoubleCollection),
                typeofThis,
                new FreezableDefaultValueFactory(DoubleCollection.Empty),
                DashesPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double Offset
    {
        get => (double)GetValue(OffsetProperty);
        set => SetValueInternal(OffsetProperty, value);
    }

    public DoubleCollection Dashes
    {
        get => (DoubleCollection)GetValue(DashesProperty);
        set => SetValueInternal(DashesProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Dashes
    //
    internal override int EffectiveValuesInitialSize => 1;

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_DASHSTYLE))
            {
                AddRefOnChannelAnimations(channel);


                UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
            }

            return _duceResource.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_duceResource.IsOnChannel(channel));

            if (_duceResource.ReleaseOnChannel(channel)) ReleaseOnChannelAnimations(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle h;
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            h = _duceResource.GetHandle(channel);
        }

        return h;
    }

    int DUCE.IResource.GetChannelCount()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        // in a lock already
        return _duceResource.GetChannel(index);
    }


    public new DashStyle Clone()
    {
        return (DashStyle)base.Clone();
    }

    public new DashStyle CloneCurrentValue()
    {
        return (DashStyle)base.CloneCurrentValue();
    }


    private static void OffsetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DashStyle)d;


        target.PropertyChanged(OffsetProperty);
    }

    private static void DashesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DashStyle)d;


        target.PropertyChanged(DashesProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DashStyle();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vDashes = Dashes;

            // Obtain handles for animated properties
            var hOffsetAnimations = GetAnimationResourceHandle(OffsetProperty, channel);

            // Store the count of this resource's contained collections in local variables.
            var DashesCount = vDashes == null ? 0 : vDashes.Count;

            // Pack & send command packet
            DUCE.MILCMD_DASHSTYLE data;
            unsafe
            {
                data.Type = MILCMD.MilCmdDashStyle;
                data.Handle = _duceResource.GetHandle(channel);
                if (hOffsetAnimations.IsNull) data.Offset = Offset;
                data.hOffsetAnimations = hOffsetAnimations;
                data.DashesSize = (uint)(sizeof(double) * DashesCount);

                channel.BeginCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_DASHSTYLE),
                    (int)data.DashesSize
                );


                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < DashesCount; i++)
                {
                    var resource = vDashes.Internal_GetItem(i);
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(double)
                    );
                }

                channel.EndCommand();
            }
        }
    }
}