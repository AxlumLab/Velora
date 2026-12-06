// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Animation;

public abstract class ThicknessKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(ThicknessKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Thickness),
            typeof(ThicknessKeyFrame),
            new PropertyMetadata());

    protected ThicknessKeyFrame()
    {
    }

    protected ThicknessKeyFrame(Thickness value)
        : this()
    {
        Value = value;
    }

    protected ThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Thickness Value
    {
        get => (Thickness)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Thickness)value;
    }


    public Thickness InterpolateValue(
        Thickness baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Thickness InterpolateValueCore(
        Thickness baseValue,
        double keyFrameProgress);
}