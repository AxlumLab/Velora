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

public class SplineThicknessKeyFrame : ThicknessKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineThicknessKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineThicknessKeyFrame()
    {
    }

    public SplineThicknessKeyFrame(Thickness value)
        : this()
    {
        Value = value;
    }

    public SplineThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineThicknessKeyFrame(Thickness value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineThicknessKeyFrame();
    }


    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateThickness(baseValue, Value, splineProgress);
    }
}