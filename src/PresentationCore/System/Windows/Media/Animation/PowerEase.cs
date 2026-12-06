// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Animation;

public class PowerEase : EasingFunctionBase
{
    public static readonly DependencyProperty PowerProperty =
        DependencyProperty.Register(
            "Power",
            typeof(double),
            typeof(PowerEase),
            new PropertyMetadata(2.0));

    public double Power
    {
        get => (double)GetValue(PowerProperty);
        set => SetValueInternal(PowerProperty, value);
    }

    protected override double EaseInCore(double normalizedTime)
    {
        var power = Math.Max(0.0, Power);
        return Math.Pow(normalizedTime, power);
    }

    protected override Freezable CreateInstanceCore()
    {
        return new PowerEase();
    }
}