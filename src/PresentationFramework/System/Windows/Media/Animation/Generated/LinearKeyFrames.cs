// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal.PresentationFramework;

namespace System.Windows.Media.Animation;

public class LinearThicknessKeyFrame : ThicknessKeyFrame
{
    public LinearThicknessKeyFrame()
    {
    }

    public LinearThicknessKeyFrame(Thickness value)
        : base(value)
    {
    }

    public LinearThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearThicknessKeyFrame();
    }


    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateThickness(baseValue, Value, keyFrameProgress);
    }
}