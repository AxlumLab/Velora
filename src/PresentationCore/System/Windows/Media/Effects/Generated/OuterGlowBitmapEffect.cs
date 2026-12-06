// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Effects;

public sealed partial class OuterGlowBitmapEffect : BitmapEffect
{
    internal const double c_GlowSize = 5.0;
    internal const double c_Noise = 0.0;
    internal const double c_Opacity = 1.0;


    public static readonly DependencyProperty GlowColorProperty;
    public static readonly DependencyProperty GlowSizeProperty;
    public static readonly DependencyProperty NoiseProperty;
    public static readonly DependencyProperty OpacityProperty;


    internal static Color s_GlowColor = Colors.Gold;


    static OuterGlowBitmapEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(OuterGlowBitmapEffect);
        GlowColorProperty =
            RegisterProperty("GlowColor",
                typeof(Color),
                typeofThis,
                Colors.Gold,
                GlowColorPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        GlowSizeProperty =
            RegisterProperty("GlowSize",
                typeof(double),
                typeofThis,
                5.0,
                GlowSizePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        NoiseProperty =
            RegisterProperty("Noise",
                typeof(double),
                typeofThis,
                0.0,
                NoisePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        OpacityProperty =
            RegisterProperty("Opacity",
                typeof(double),
                typeofThis,
                1.0,
                OpacityPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Color GlowColor
    {
        get => (Color)GetValue(GlowColorProperty);
        set => SetValueInternal(GlowColorProperty, value);
    }

    public double GlowSize
    {
        get => (double)GetValue(GlowSizeProperty);
        set => SetValueInternal(GlowSizeProperty, value);
    }

    public double Noise
    {
        get => (double)GetValue(NoiseProperty);
        set => SetValueInternal(NoiseProperty, value);
    }

    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValueInternal(OpacityProperty, value);
    }


    public new OuterGlowBitmapEffect Clone()
    {
        return (OuterGlowBitmapEffect)base.Clone();
    }

    public new OuterGlowBitmapEffect CloneCurrentValue()
    {
        return (OuterGlowBitmapEffect)base.CloneCurrentValue();
    }


    private static void GlowColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (OuterGlowBitmapEffect)d;


        target.PropertyChanged(GlowColorProperty);
    }

    private static void GlowSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (OuterGlowBitmapEffect)d;


        target.PropertyChanged(GlowSizeProperty);
    }

    private static void NoisePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (OuterGlowBitmapEffect)d;


        target.PropertyChanged(NoiseProperty);
    }

    private static void OpacityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (OuterGlowBitmapEffect)d;


        target.PropertyChanged(OpacityProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new OuterGlowBitmapEffect();
    }
}