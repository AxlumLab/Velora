// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using MS.Internal;

namespace System.Windows.Media.Animation;

public class ExponentialEase : EasingFunctionBase
{
    public static readonly DependencyProperty ExponentProperty =
        DependencyProperty.Register(
            "Exponent",
            typeof(double),
            typeof(ExponentialEase),
            new PropertyMetadata(2.0));

    public double Exponent
    {
        get => (double)GetValue(ExponentProperty);
        set => SetValueInternal(ExponentProperty, value);
    }

    protected override double EaseInCore(double normalizedTime)
    {
        var factor = Exponent;
        if (DoubleUtil.IsZero(factor)) return normalizedTime;

        return (Math.Exp(factor * normalizedTime) - 1.0) / (Math.Exp(factor) - 1.0);
    }

    protected override Freezable CreateInstanceCore()
    {
        return new ExponentialEase();
    }
}