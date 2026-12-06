// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Effects;

public sealed partial class BevelBitmapEffect : BitmapEffect
{
    internal const double c_BevelWidth = 5.0;
    internal const double c_Relief = 0.3;
    internal const double c_LightAngle = 135.0;
    internal const double c_Smoothness = 0.2;
    internal const EdgeProfile c_EdgeProfile = EdgeProfile.Linear;


    public static readonly DependencyProperty BevelWidthProperty;
    public static readonly DependencyProperty ReliefProperty;
    public static readonly DependencyProperty LightAngleProperty;
    public static readonly DependencyProperty SmoothnessProperty;
    public static readonly DependencyProperty EdgeProfileProperty;


    static BevelBitmapEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BevelBitmapEffect);
        BevelWidthProperty =
            RegisterProperty("BevelWidth",
                typeof(double),
                typeofThis,
                5.0,
                BevelWidthPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ReliefProperty =
            RegisterProperty("Relief",
                typeof(double),
                typeofThis,
                0.3,
                ReliefPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        LightAngleProperty =
            RegisterProperty("LightAngle",
                typeof(double),
                typeofThis,
                135.0,
                LightAnglePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        SmoothnessProperty =
            RegisterProperty("Smoothness",
                typeof(double),
                typeofThis,
                0.2,
                SmoothnessPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        EdgeProfileProperty =
            RegisterProperty("EdgeProfile",
                typeof(EdgeProfile),
                typeofThis,
                EdgeProfile.Linear,
                null,
                ValidateEnums.IsEdgeProfileValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double BevelWidth
    {
        get => (double)GetValue(BevelWidthProperty);
        set => SetValueInternal(BevelWidthProperty, value);
    }

    public double Relief
    {
        get => (double)GetValue(ReliefProperty);
        set => SetValueInternal(ReliefProperty, value);
    }

    public double LightAngle
    {
        get => (double)GetValue(LightAngleProperty);
        set => SetValueInternal(LightAngleProperty, value);
    }

    public double Smoothness
    {
        get => (double)GetValue(SmoothnessProperty);
        set => SetValueInternal(SmoothnessProperty, value);
    }

    public EdgeProfile EdgeProfile
    {
        get => (EdgeProfile)GetValue(EdgeProfileProperty);
        set => SetValueInternal(EdgeProfileProperty, value);
    }


    public new BevelBitmapEffect Clone()
    {
        return (BevelBitmapEffect)base.Clone();
    }

    public new BevelBitmapEffect CloneCurrentValue()
    {
        return (BevelBitmapEffect)base.CloneCurrentValue();
    }


    private static void BevelWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BevelBitmapEffect)d;


        target.PropertyChanged(BevelWidthProperty);
    }

    private static void ReliefPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BevelBitmapEffect)d;


        target.PropertyChanged(ReliefProperty);
    }

    private static void LightAnglePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BevelBitmapEffect)d;


        target.PropertyChanged(LightAngleProperty);
    }

    private static void SmoothnessPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BevelBitmapEffect)d;


        target.PropertyChanged(SmoothnessProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BevelBitmapEffect();
    }
}