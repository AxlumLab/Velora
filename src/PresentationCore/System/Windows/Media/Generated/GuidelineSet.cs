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
using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class GuidelineSet : Animatable, DUCE.IResource
{
    internal const bool c_IsDynamic = false;


    public static readonly DependencyProperty GuidelinesXProperty;
    public static readonly DependencyProperty GuidelinesYProperty;
    internal static readonly DependencyProperty IsDynamicProperty;

    internal static DoubleCollection s_GuidelinesX = DoubleCollection.Empty;
    internal static DoubleCollection s_GuidelinesY = DoubleCollection.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static GuidelineSet()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_GuidelinesX == null || s_GuidelinesX.IsFrozen,
            "Detected context bound default value GuidelineSet.s_GuidelinesX (See OS Bug #947272).");


        Debug.Assert(s_GuidelinesY == null || s_GuidelinesY.IsFrozen,
            "Detected context bound default value GuidelineSet.s_GuidelinesY (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(GuidelineSet);
        GuidelinesXProperty =
            RegisterProperty("GuidelinesX",
                typeof(DoubleCollection),
                typeofThis,
                new FreezableDefaultValueFactory(DoubleCollection.Empty),
                GuidelinesXPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        GuidelinesYProperty =
            RegisterProperty("GuidelinesY",
                typeof(DoubleCollection),
                typeofThis,
                new FreezableDefaultValueFactory(DoubleCollection.Empty),
                GuidelinesYPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        IsDynamicProperty =
            RegisterProperty("IsDynamic",
                typeof(bool),
                typeofThis,
                false,
                IsDynamicPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public DoubleCollection GuidelinesX
    {
        get => (DoubleCollection)GetValue(GuidelinesXProperty);
        set => SetValueInternal(GuidelinesXProperty, value);
    }

    public DoubleCollection GuidelinesY
    {
        get => (DoubleCollection)GetValue(GuidelinesYProperty);
        set => SetValueInternal(GuidelinesYProperty, value);
    }

    internal bool IsDynamic
    {
        get => (bool)GetValue(IsDynamicProperty);
        set => SetValueInternal(IsDynamicProperty, BooleanBoxes.Box(value));
    }

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_GUIDELINESET))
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


    public new GuidelineSet Clone()
    {
        return (GuidelineSet)base.Clone();
    }

    public new GuidelineSet CloneCurrentValue()
    {
        return (GuidelineSet)base.CloneCurrentValue();
    }


    private static void GuidelinesXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GuidelineSet)d;


        target.PropertyChanged(GuidelinesXProperty);
    }

    private static void GuidelinesYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GuidelineSet)d;


        target.PropertyChanged(GuidelinesYProperty);
    }

    private static void IsDynamicPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GuidelineSet)d;


        target.PropertyChanged(IsDynamicProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GuidelineSet();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vGuidelinesX = GuidelinesX;
            var vGuidelinesY = GuidelinesY;

            // Store the count of this resource's contained collections in local variables.
            var GuidelinesXCount = vGuidelinesX == null ? 0 : vGuidelinesX.Count;
            var GuidelinesYCount = vGuidelinesY == null ? 0 : vGuidelinesY.Count;

            // Pack & send command packet
            DUCE.MILCMD_GUIDELINESET data;
            unsafe
            {
                data.Type = MILCMD.MilCmdGuidelineSet;
                data.Handle = _duceResource.GetHandle(channel);
                data.GuidelinesXSize = (uint)(sizeof(double) * GuidelinesXCount);
                data.GuidelinesYSize = (uint)(sizeof(double) * GuidelinesYCount);
                data.IsDynamic = CompositionResourceManager.BooleanToUInt32(IsDynamic);

                channel.BeginCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_GUIDELINESET),
                    (int)(data.GuidelinesXSize +
                          data.GuidelinesYSize)
                );


                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < GuidelinesXCount; i++)
                {
                    var resource = vGuidelinesX.Internal_GetItem(i);
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(double)
                    );
                }

                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < GuidelinesYCount; i++)
                {
                    var resource = vGuidelinesY.Internal_GetItem(i);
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