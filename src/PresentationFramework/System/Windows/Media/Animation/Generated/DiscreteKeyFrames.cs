// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Animation;

public class DiscreteThicknessKeyFrame : ThicknessKeyFrame
{
    public DiscreteThicknessKeyFrame()
    {
    }

    public DiscreteThicknessKeyFrame(Thickness value)
        : base(value)
    {
    }

    public DiscreteThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteThicknessKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}