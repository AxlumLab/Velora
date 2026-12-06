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

public class EasingThicknessKeyFrame : ThicknessKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingThicknessKeyFrame));

    public EasingThicknessKeyFrame()
    {
    }

    public EasingThicknessKeyFrame(Thickness value)
        : this()
    {
        Value = value;
    }

    public EasingThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingThicknessKeyFrame(Thickness value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingThicknessKeyFrame();
    }


    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateThickness(baseValue, Value, keyFrameProgress);
    }
}