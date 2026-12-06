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

public sealed partial class LineGeometry : Geometry
{
    public static readonly DependencyProperty StartPointProperty;
    public static readonly DependencyProperty EndPointProperty;

    internal static Point s_StartPoint = new();
    internal static Point s_EndPoint = new();


    internal DUCE.MultiChannelResource _duceResource;


    static LineGeometry()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(LineGeometry);
        StartPointProperty =
            RegisterProperty("StartPoint",
                typeof(Point),
                typeofThis,
                new Point(),
                StartPointPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        EndPointProperty =
            RegisterProperty("EndPoint",
                typeof(Point),
                typeofThis,
                new Point(),
                EndPointPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Point StartPoint
    {
        get => (Point)GetValue(StartPointProperty);
        set => SetValueInternal(StartPointProperty, value);
    }

    public Point EndPoint
    {
        get => (Point)GetValue(EndPointProperty);
        set => SetValueInternal(EndPointProperty, value);
    }


    public new LineGeometry Clone()
    {
        return (LineGeometry)base.Clone();
    }

    public new LineGeometry CloneCurrentValue()
    {
        return (LineGeometry)base.CloneCurrentValue();
    }


    private static void StartPointPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (LineGeometry)d;


        target.PropertyChanged(StartPointProperty);
    }

    private static void EndPointPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (LineGeometry)d;


        target.PropertyChanged(EndPointProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LineGeometry();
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

            // Obtain handles for properties that implement DUCE.IResource
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);

            // Obtain handles for animated properties
            var hStartPointAnimations = GetAnimationResourceHandle(StartPointProperty, channel);
            var hEndPointAnimations = GetAnimationResourceHandle(EndPointProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_LINEGEOMETRY data;
            unsafe
            {
                data.Type = MILCMD.MilCmdLineGeometry;
                data.Handle = _duceResource.GetHandle(channel);
                data.hTransform = hTransform;
                if (hStartPointAnimations.IsNull) data.StartPoint = StartPoint;
                data.hStartPointAnimations = hStartPointAnimations;
                if (hEndPointAnimations.IsNull) data.EndPoint = EndPoint;
                data.hEndPointAnimations = hEndPointAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_LINEGEOMETRY));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_LINEGEOMETRY))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);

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