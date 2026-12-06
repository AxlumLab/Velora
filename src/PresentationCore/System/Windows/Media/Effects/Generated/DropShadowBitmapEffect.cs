// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Effects;

public sealed partial class DropShadowBitmapEffect : BitmapEffect
{
    internal const double c_ShadowDepth = 5.0;
    internal const double c_Direction = 315.0;
    internal const double c_Noise = 0.0;
    internal const double c_Opacity = 1.0;
    internal const double c_Softness = 0.5;


    public static readonly DependencyProperty ShadowDepthProperty;
    public static readonly DependencyProperty ColorProperty;
    public static readonly DependencyProperty DirectionProperty;
    public static readonly DependencyProperty NoiseProperty;
    public static readonly DependencyProperty OpacityProperty;
    public static readonly DependencyProperty SoftnessProperty;
    internal static Color s_Color = Colors.Black;


    static DropShadowBitmapEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(DropShadowBitmapEffect);
        ShadowDepthProperty =
            RegisterProperty("ShadowDepth",
                typeof(double),
                typeofThis,
                5.0,
                ShadowDepthPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ColorProperty =
            RegisterProperty("Color",
                typeof(Color),
                typeofThis,
                Colors.Black,
                ColorPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        DirectionProperty =
            RegisterProperty("Direction",
                typeof(double),
                typeofThis,
                315.0,
                DirectionPropertyChanged,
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
        SoftnessProperty =
            RegisterProperty("Softness",
                typeof(double),
                typeofThis,
                0.5,
                SoftnessPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public double ShadowDepth
    {
        get => (double)GetValue(ShadowDepthProperty);
        set => SetValueInternal(ShadowDepthProperty, value);
    }

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValueInternal(ColorProperty, value);
    }

    public double Direction
    {
        get => (double)GetValue(DirectionProperty);
        set => SetValueInternal(DirectionProperty, value);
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

    public double Softness
    {
        get => (double)GetValue(SoftnessProperty);
        set => SetValueInternal(SoftnessProperty, value);
    }


    public new DropShadowBitmapEffect Clone()
    {
        return (DropShadowBitmapEffect)base.Clone();
    }

    public new DropShadowBitmapEffect CloneCurrentValue()
    {
        return (DropShadowBitmapEffect)base.CloneCurrentValue();
    }


    private static void ShadowDepthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowBitmapEffect)d;


        target.PropertyChanged(ShadowDepthProperty);
    }

    private static void ColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowBitmapEffect)d;


        target.PropertyChanged(ColorProperty);
    }

    private static void DirectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowBitmapEffect)d;


        target.PropertyChanged(DirectionProperty);
    }

    private static void NoisePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowBitmapEffect)d;


        target.PropertyChanged(NoiseProperty);
    }

    private static void OpacityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowBitmapEffect)d;


        target.PropertyChanged(OpacityProperty);
    }

    private static void SoftnessPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (DropShadowBitmapEffect)d;


        target.PropertyChanged(SoftnessProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DropShadowBitmapEffect();
    }
}