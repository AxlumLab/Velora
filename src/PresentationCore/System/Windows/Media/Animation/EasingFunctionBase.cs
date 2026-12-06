// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Animation;

public abstract class EasingFunctionBase : Freezable, IEasingFunction
{
    public static readonly DependencyProperty EasingModeProperty =
        DependencyProperty.Register(
            "EasingMode",
            typeof(EasingMode),
            typeof(EasingFunctionBase),
            new PropertyMetadata(EasingMode.EaseOut));

    public EasingMode EasingMode
    {
        get => (EasingMode)GetValue(EasingModeProperty);
        set => SetValueInternal(EasingModeProperty, value);
    }

    public double Ease(double normalizedTime)
    {
        return EasingMode switch
        {
            EasingMode.EaseIn => EaseInCore(normalizedTime),
            EasingMode.EaseOut => 1.0 -
                                  EaseInCore(1.0 -
                                             normalizedTime), // EaseOut is the same as EaseIn, except time is reversed & the result is flipped.
            _ => normalizedTime < 0.5
                ? EaseInCore(normalizedTime * 2.0) * 0.5
                : (1.0 - EaseInCore((1.0 - normalizedTime) * 2.0)) * 0.5 +
                  0.5 // EaseInOut is a combination of EaseIn & EaseOut fit to the 0-1, 0-1 range.
        };
    }

    protected abstract double EaseInCore(double normalizedTime);
}