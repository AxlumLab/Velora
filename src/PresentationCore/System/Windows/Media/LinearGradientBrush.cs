// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: This file contains the implementation of LinearGradientBrush.
//              The LinearGradientBrush is a GradientBrush which defines its
//              Gradient as a linear interpolation between two parallel lines.
//
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class LinearGradientBrush : GradientBrush
{
    public LinearGradientBrush()
    {
    }

    public LinearGradientBrush(Color startColor,
        Color endColor,
        double angle)
    {
        EndPoint = EndPointFromAngle(angle);

        GradientStops.Add(new GradientStop(startColor, 0.0));
        GradientStops.Add(new GradientStop(endColor, 1.0));
    }

    public LinearGradientBrush(Color startColor,
        Color endColor,
        Point startPoint,
        Point endPoint)
    {
        StartPoint = startPoint;
        EndPoint = endPoint;

        GradientStops.Add(new GradientStop(startColor, 0.0));
        GradientStops.Add(new GradientStop(endColor, 1.0));
    }

    public LinearGradientBrush(GradientStopCollection gradientStopCollection)
        : base(gradientStopCollection)
    {
    }

    public LinearGradientBrush(GradientStopCollection gradientStopCollection,
        double angle) : base(gradientStopCollection)
    {
        EndPoint = EndPointFromAngle(angle);
    }

    public LinearGradientBrush(GradientStopCollection gradientStopCollection,
        Point startPoint,
        Point endPoint) : base(gradientStopCollection)
    {
        StartPoint = startPoint;
        EndPoint = endPoint;
    }


    private void ManualUpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            var vTransform = Transform;
            var vRelativeTransform = RelativeTransform;
            var vGradientStops = GradientStops;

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
            var hOpacityAnimations = GetAnimationResourceHandle(OpacityProperty, channel);
            var hStartPointAnimations = GetAnimationResourceHandle(StartPointProperty, channel);
            var hEndPointAnimations = GetAnimationResourceHandle(EndPointProperty, channel);

            unsafe
            {
                DUCE.MILCMD_LINEARGRADIENTBRUSH data;
                data.Type = MILCMD.MilCmdLinearGradientBrush;
                data.Handle = _duceResource.GetHandle(channel);
                var tempOpacity = Opacity;
                DUCE.CopyBytes((byte*)&data.Opacity, (byte*)&tempOpacity, 8);
                data.hOpacityAnimations = hOpacityAnimations;
                data.hTransform = hTransform;
                data.hRelativeTransform = hRelativeTransform;
                data.ColorInterpolationMode = ColorInterpolationMode;
                data.MappingMode = MappingMode;
                data.SpreadMethod = SpreadMethod;

                var tempStartPoint = StartPoint;
                DUCE.CopyBytes((byte*)&data.StartPoint, (byte*)&tempStartPoint, 16);
                data.hStartPointAnimations = hStartPointAnimations;
                var tempEndPoint = EndPoint;
                DUCE.CopyBytes((byte*)&data.EndPoint, (byte*)&tempEndPoint, 16);
                data.hEndPointAnimations = hEndPointAnimations;

                // GradientStopCollection:  Need to enforce upper-limit of gradient stop capacity

                var count = vGradientStops == null ? 0 : vGradientStops.Count;
                data.GradientStopsSize = (uint)(sizeof(DUCE.MIL_GRADIENTSTOP) * count);

                channel.BeginCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_LINEARGRADIENTBRUSH),
                    sizeof(DUCE.MIL_GRADIENTSTOP) * count
                );

                for (var i = 0; i < count; i++)
                {
                    DUCE.MIL_GRADIENTSTOP stopCmd;
                    var gradStop = vGradientStops.Internal_GetItem(i);

                    var temp = gradStop.Offset;
                    DUCE.CopyBytes((byte*)&stopCmd.Position, (byte*)&temp, sizeof(double));
                    stopCmd.Color = CompositionResourceManager.ColorToMilColorF(gradStop.Color);

                    channel.AppendCommandData(
                        (byte*)&stopCmd,
                        sizeof(DUCE.MIL_GRADIENTSTOP)
                    );
                }

                channel.EndCommand();
            }
        }
    }

    private Point EndPointFromAngle(double angle)
    {
        // Convert the angle from degrees to radians
        angle = angle * (1.0 / 180.0) * Math.PI;

        return new Point(Math.Cos(angle), Math.Sin(angle));
    }
}