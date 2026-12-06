// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Media.Animation;

public class BackEase : EasingFunctionBase
{
    public static readonly DependencyProperty AmplitudeProperty =
        DependencyProperty.Register(
            "Amplitude",
            typeof(double),
            typeof(BackEase),
            new PropertyMetadata(1.0));

    public double Amplitude
    {
        get => (double)GetValue(AmplitudeProperty);
        set => SetValueInternal(AmplitudeProperty, value);
    }

    protected override double EaseInCore(double normalizedTime)
    {
        var amp = Math.Max(0.0, Amplitude);
        return Math.Pow(normalizedTime, 3.0) - normalizedTime * amp * Math.Sin(Math.PI * normalizedTime);
    }

    protected override Freezable CreateInstanceCore()
    {
        return new BackEase();
    }
}