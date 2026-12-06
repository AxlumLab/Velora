// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Effects;

public sealed partial class EmbossBitmapEffect : BitmapEffect
{
    internal const double c_LightAngle = 45.0;
    internal const double c_Relief = 0.44;


    public static readonly DependencyProperty LightAngleProperty;
    public static readonly DependencyProperty ReliefProperty;


    static EmbossBitmapEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(EmbossBitmapEffect);
        LightAngleProperty =
            RegisterProperty("LightAngle",
                typeof(double),
                typeofThis,
                45.0,
                LightAnglePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ReliefProperty =
            RegisterProperty("Relief",
                typeof(double),
                typeofThis,
                0.44,
                ReliefPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double LightAngle
    {
        get => (double)GetValue(LightAngleProperty);
        set => SetValueInternal(LightAngleProperty, value);
    }

    public double Relief
    {
        get => (double)GetValue(ReliefProperty);
        set => SetValueInternal(ReliefProperty, value);
    }


    public new EmbossBitmapEffect Clone()
    {
        return (EmbossBitmapEffect)base.Clone();
    }

    public new EmbossBitmapEffect CloneCurrentValue()
    {
        return (EmbossBitmapEffect)base.CloneCurrentValue();
    }


    private static void LightAnglePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (EmbossBitmapEffect)d;


        target.PropertyChanged(LightAngleProperty);
    }

    private static void ReliefPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (EmbossBitmapEffect)d;


        target.PropertyChanged(ReliefProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EmbossBitmapEffect();
    }
}