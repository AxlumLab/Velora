// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Effects;

public sealed partial class BlurBitmapEffect : BitmapEffect
{
    internal const double c_Radius = 5.0;
    internal const KernelType c_KernelType = KernelType.Gaussian;


    public static readonly DependencyProperty RadiusProperty;
    public static readonly DependencyProperty KernelTypeProperty;


    static BlurBitmapEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BlurBitmapEffect);
        RadiusProperty =
            RegisterProperty("Radius",
                typeof(double),
                typeofThis,
                5.0,
                RadiusPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        KernelTypeProperty =
            RegisterProperty("KernelType",
                typeof(KernelType),
                typeofThis,
                KernelType.Gaussian,
                null,
                ValidateEnums.IsKernelTypeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double Radius
    {
        get => (double)GetValue(RadiusProperty);
        set => SetValueInternal(RadiusProperty, value);
    }

    public KernelType KernelType
    {
        get => (KernelType)GetValue(KernelTypeProperty);
        set => SetValueInternal(KernelTypeProperty, value);
    }


    public new BlurBitmapEffect Clone()
    {
        return (BlurBitmapEffect)base.Clone();
    }

    public new BlurBitmapEffect CloneCurrentValue()
    {
        return (BlurBitmapEffect)base.CloneCurrentValue();
    }


    private static void RadiusPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BlurBitmapEffect)d;


        target.PropertyChanged(RadiusProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BlurBitmapEffect();
    }
}