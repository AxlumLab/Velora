// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media;

public abstract partial class TileBrush : Brush
{
    internal const BrushMappingMode c_ViewportUnits = BrushMappingMode.RelativeToBoundingBox;
    internal const BrushMappingMode c_ViewboxUnits = BrushMappingMode.RelativeToBoundingBox;
    internal const Stretch c_Stretch = Stretch.Fill;
    internal const TileMode c_TileMode = TileMode.None;
    internal const AlignmentX c_AlignmentX = AlignmentX.Center;
    internal const AlignmentY c_AlignmentY = AlignmentY.Center;
    internal const CachingHint c_CachingHint = CachingHint.Unspecified;
    internal const double c_CacheInvalidationThresholdMinimum = 0.707;
    internal const double c_CacheInvalidationThresholdMaximum = 1.414;


    public static readonly DependencyProperty ViewportUnitsProperty;
    public static readonly DependencyProperty ViewboxUnitsProperty;
    public static readonly DependencyProperty ViewportProperty;
    public static readonly DependencyProperty ViewboxProperty;
    public static readonly DependencyProperty StretchProperty;
    public static readonly DependencyProperty TileModeProperty;
    public static readonly DependencyProperty AlignmentXProperty;
    public static readonly DependencyProperty AlignmentYProperty;
    internal static Rect s_Viewport = new(0, 0, 1, 1);
    internal static Rect s_Viewbox = new(0, 0, 1, 1);


    static TileBrush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        RenderOptions.CachingHintProperty.OverrideMetadata(
            typeof(TileBrush),
            new UIPropertyMetadata(CachingHint.Unspecified,
                CachingHintPropertyChanged));

        RenderOptions.CacheInvalidationThresholdMinimumProperty.OverrideMetadata(
            typeof(TileBrush),
            new UIPropertyMetadata(0.707,
                CacheInvalidationThresholdMinimumPropertyChanged));

        RenderOptions.CacheInvalidationThresholdMaximumProperty.OverrideMetadata(
            typeof(TileBrush),
            new UIPropertyMetadata(1.414,
                CacheInvalidationThresholdMaximumPropertyChanged));

        // Initializations
        var typeofThis = typeof(TileBrush);
        ViewportUnitsProperty =
            RegisterProperty("ViewportUnits",
                typeof(BrushMappingMode),
                typeofThis,
                BrushMappingMode.RelativeToBoundingBox,
                ViewportUnitsPropertyChanged,
                ValidateEnums.IsBrushMappingModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ViewboxUnitsProperty =
            RegisterProperty("ViewboxUnits",
                typeof(BrushMappingMode),
                typeofThis,
                BrushMappingMode.RelativeToBoundingBox,
                ViewboxUnitsPropertyChanged,
                ValidateEnums.IsBrushMappingModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ViewportProperty =
            RegisterProperty("Viewport",
                typeof(Rect),
                typeofThis,
                new Rect(0, 0, 1, 1),
                ViewportPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        ViewboxProperty =
            RegisterProperty("Viewbox",
                typeof(Rect),
                typeofThis,
                new Rect(0, 0, 1, 1),
                ViewboxPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        StretchProperty =
            RegisterProperty("Stretch",
                typeof(Stretch),
                typeofThis,
                Stretch.Fill,
                StretchPropertyChanged,
                ValidateEnums.IsStretchValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        TileModeProperty =
            RegisterProperty("TileMode",
                typeof(TileMode),
                typeofThis,
                TileMode.None,
                TileModePropertyChanged,
                ValidateEnums.IsTileModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        AlignmentXProperty =
            RegisterProperty("AlignmentX",
                typeof(AlignmentX),
                typeofThis,
                AlignmentX.Center,
                AlignmentXPropertyChanged,
                ValidateEnums.IsAlignmentXValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        AlignmentYProperty =
            RegisterProperty("AlignmentY",
                typeof(AlignmentY),
                typeofThis,
                AlignmentY.Center,
                AlignmentYPropertyChanged,
                ValidateEnums.IsAlignmentYValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public BrushMappingMode ViewportUnits
    {
        get => (BrushMappingMode)GetValue(ViewportUnitsProperty);
        set => SetValueInternal(ViewportUnitsProperty, value);
    }

    public BrushMappingMode ViewboxUnits
    {
        get => (BrushMappingMode)GetValue(ViewboxUnitsProperty);
        set => SetValueInternal(ViewboxUnitsProperty, value);
    }

    public Rect Viewport
    {
        get => (Rect)GetValue(ViewportProperty);
        set => SetValueInternal(ViewportProperty, value);
    }

    public Rect Viewbox
    {
        get => (Rect)GetValue(ViewboxProperty);
        set => SetValueInternal(ViewboxProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValueInternal(StretchProperty, value);
    }

    public TileMode TileMode
    {
        get => (TileMode)GetValue(TileModeProperty);
        set => SetValueInternal(TileModeProperty, value);
    }

    public AlignmentX AlignmentX
    {
        get => (AlignmentX)GetValue(AlignmentXProperty);
        set => SetValueInternal(AlignmentXProperty, value);
    }

    public AlignmentY AlignmentY
    {
        get => (AlignmentY)GetValue(AlignmentYProperty);
        set => SetValueInternal(AlignmentYProperty, value);
    }


    public new TileBrush Clone()
    {
        return (TileBrush)base.Clone();
    }

    public new TileBrush CloneCurrentValue()
    {
        return (TileBrush)base.CloneCurrentValue();
    }


    private static void ViewportUnitsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(ViewportUnitsProperty);
    }

    private static void ViewboxUnitsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(ViewboxUnitsProperty);
    }

    private static void ViewportPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(ViewportProperty);
    }

    private static void ViewboxPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(ViewboxProperty);
    }

    private static void StretchPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(StretchProperty);
    }

    private static void TileModePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(TileModeProperty);
    }

    private static void AlignmentXPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(AlignmentXProperty);
    }

    private static void AlignmentYPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(AlignmentYProperty);
    }

    private static void CachingHintPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(RenderOptions.CachingHintProperty);
    }

    private static void CacheInvalidationThresholdMinimumPropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(RenderOptions.CacheInvalidationThresholdMinimumProperty);
    }

    private static void CacheInvalidationThresholdMaximumPropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var target = (TileBrush)d;


        target.PropertyChanged(RenderOptions.CacheInvalidationThresholdMaximumProperty);
    }
}