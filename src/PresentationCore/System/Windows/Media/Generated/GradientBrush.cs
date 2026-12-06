// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal;

namespace System.Windows.Media;

public abstract partial class GradientBrush : Brush
{
    internal const ColorInterpolationMode c_ColorInterpolationMode = ColorInterpolationMode.SRgbLinearInterpolation;
    internal const BrushMappingMode c_MappingMode = BrushMappingMode.RelativeToBoundingBox;
    internal const GradientSpreadMethod c_SpreadMethod = GradientSpreadMethod.Pad;


    public static readonly DependencyProperty ColorInterpolationModeProperty;
    public static readonly DependencyProperty MappingModeProperty;
    public static readonly DependencyProperty SpreadMethodProperty;
    public static readonly DependencyProperty GradientStopsProperty;
    internal static GradientStopCollection s_GradientStops = GradientStopCollection.Empty;


    static GradientBrush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_GradientStops == null || s_GradientStops.IsFrozen,
            "Detected context bound default value GradientBrush.s_GradientStops (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(GradientBrush);
        ColorInterpolationModeProperty =
            RegisterProperty("ColorInterpolationMode",
                typeof(ColorInterpolationMode),
                typeofThis,
                ColorInterpolationMode.SRgbLinearInterpolation,
                ColorInterpolationModePropertyChanged,
                ValidateEnums.IsColorInterpolationModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        MappingModeProperty =
            RegisterProperty("MappingMode",
                typeof(BrushMappingMode),
                typeofThis,
                BrushMappingMode.RelativeToBoundingBox,
                MappingModePropertyChanged,
                ValidateEnums.IsBrushMappingModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        SpreadMethodProperty =
            RegisterProperty("SpreadMethod",
                typeof(GradientSpreadMethod),
                typeofThis,
                GradientSpreadMethod.Pad,
                SpreadMethodPropertyChanged,
                ValidateEnums.IsGradientSpreadMethodValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        GradientStopsProperty =
            RegisterProperty("GradientStops",
                typeof(GradientStopCollection),
                typeofThis,
                new FreezableDefaultValueFactory(GradientStopCollection.Empty),
                GradientStopsPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public ColorInterpolationMode ColorInterpolationMode
    {
        get => (ColorInterpolationMode)GetValue(ColorInterpolationModeProperty);
        set => SetValueInternal(ColorInterpolationModeProperty, value);
    }

    public BrushMappingMode MappingMode
    {
        get => (BrushMappingMode)GetValue(MappingModeProperty);
        set => SetValueInternal(MappingModeProperty, value);
    }

    public GradientSpreadMethod SpreadMethod
    {
        get => (GradientSpreadMethod)GetValue(SpreadMethodProperty);
        set => SetValueInternal(SpreadMethodProperty, value);
    }

    public GradientStopCollection GradientStops
    {
        get => (GradientStopCollection)GetValue(GradientStopsProperty);
        set => SetValueInternal(GradientStopsProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    GradientStops
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new GradientBrush Clone()
    {
        return (GradientBrush)base.Clone();
    }

    public new GradientBrush CloneCurrentValue()
    {
        return (GradientBrush)base.CloneCurrentValue();
    }


    private static void ColorInterpolationModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GradientBrush)d;


        target.PropertyChanged(ColorInterpolationModeProperty);
    }

    private static void MappingModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GradientBrush)d;


        target.PropertyChanged(MappingModeProperty);
    }

    private static void SpreadMethodPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GradientBrush)d;


        target.PropertyChanged(SpreadMethodProperty);
    }

    private static void GradientStopsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (GradientBrush)d;


        target.PropertyChanged(GradientStopsProperty);
    }
}