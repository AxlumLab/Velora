// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: This file contains the implementation of RadialGradientBrush.
//              The RadialGradientBrush is a GradientBrush which defines its
//              Gradient as a radial interpolation within an Ellipse.
//
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class RadialGradientBrush : GradientBrush
{
    public RadialGradientBrush()
    {
    }

    public RadialGradientBrush(Color startColor,
        Color endColor)
    {
        GradientStops.Add(new GradientStop(startColor, 0.0));
        GradientStops.Add(new GradientStop(endColor, 1.0));
    }

    public RadialGradientBrush(GradientStopCollection gradientStopCollection)
        : base(gradientStopCollection)
    {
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
            var hCenterAnimations = GetAnimationResourceHandle(CenterProperty, channel);
            var hRadiusXAnimations = GetAnimationResourceHandle(RadiusXProperty, channel);
            var hRadiusYAnimations = GetAnimationResourceHandle(RadiusYProperty, channel);
            var hGradientOriginAnimations = GetAnimationResourceHandle(GradientOriginProperty, channel);

            DUCE.MILCMD_RADIALGRADIENTBRUSH data;
            unsafe
            {
                data.Type = MILCMD.MilCmdRadialGradientBrush;
                data.Handle = _duceResource.GetHandle(channel);
                var tempOpacity = Opacity;
                DUCE.CopyBytes((byte*)&data.Opacity, (byte*)&tempOpacity, 8);
                data.hOpacityAnimations = hOpacityAnimations;
                data.hTransform = hTransform;
                data.hRelativeTransform = hRelativeTransform;
                data.ColorInterpolationMode = ColorInterpolationMode;
                data.MappingMode = MappingMode;
                data.SpreadMethod = SpreadMethod;

                var tempCenter = Center;
                DUCE.CopyBytes((byte*)&data.Center, (byte*)&tempCenter, 16);
                data.hCenterAnimations = hCenterAnimations;
                var tempRadiusX = RadiusX;
                DUCE.CopyBytes((byte*)&data.RadiusX, (byte*)&tempRadiusX, 8);
                data.hRadiusXAnimations = hRadiusXAnimations;
                var tempRadiusY = RadiusY;
                DUCE.CopyBytes((byte*)&data.RadiusY, (byte*)&tempRadiusY, 8);
                data.hRadiusYAnimations = hRadiusYAnimations;
                var tempGradientOrigin = GradientOrigin;
                DUCE.CopyBytes((byte*)&data.GradientOrigin, (byte*)&tempGradientOrigin, 16);
                data.hGradientOriginAnimations = hGradientOriginAnimations;

                // GradientStopCollection:  Need to enforce upper-limit of gradient stop capacity

                var count = vGradientStops == null ? 0 : vGradientStops.Count;
                data.GradientStopsSize = (uint)(sizeof(DUCE.MIL_GRADIENTSTOP) * count);

                channel.BeginCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_RADIALGRADIENTBRUSH),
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
}