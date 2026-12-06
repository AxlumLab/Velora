// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Block element. 
//    Block element - an abstract class, a base for elements allowed 
//    as siblings of Paragraphs.
//

using System.ComponentModel;
using System.Windows.Media;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;
// TypeConverter
// Brush
// Text DPI restrictions

// PTS restrictions

namespace System.Windows.Documents;

public abstract class Block : TextElement
{
    public static readonly DependencyProperty IsHyphenationEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsHyphenationEnabled",
            typeof(bool),
            typeof(Block),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty MarginProperty =
        DependencyProperty.Register(
            "Margin",
            typeof(Thickness),
            typeof(Block),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidMargin);

    public static readonly DependencyProperty PaddingProperty =
        DependencyProperty.Register(
            "Padding",
            typeof(Thickness),
            typeof(Block),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidPadding);

    public static readonly DependencyProperty BorderThicknessProperty =
        DependencyProperty.Register(
            "BorderThickness",
            typeof(Thickness),
            typeof(Block),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidBorderThickness);

    public static readonly DependencyProperty BorderBrushProperty =
        DependencyProperty.Register(
            "BorderBrush",
            typeof(Brush),
            typeof(Block),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextAlignmentProperty =
        DependencyProperty.RegisterAttached(
            "TextAlignment",
            typeof(TextAlignment),
            typeof(Block),
            new FrameworkPropertyMetadata(
                TextAlignment.Left,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits),
            IsValidTextAlignment);

    public static readonly DependencyProperty FlowDirectionProperty =
        FrameworkElement.FlowDirectionProperty.AddOwner(typeof(Block));

    public static readonly DependencyProperty LineHeightProperty =
        DependencyProperty.RegisterAttached(
            "LineHeight",
            typeof(double),
            typeof(Block),
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits),
            IsValidLineHeight);

    public static readonly DependencyProperty LineStackingStrategyProperty =
        DependencyProperty.RegisterAttached(
            "LineStackingStrategy",
            typeof(LineStackingStrategy),
            typeof(Block),
            new FrameworkPropertyMetadata(
                LineStackingStrategy.MaxHeight,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits),
            IsValidLineStackingStrategy);

    public static readonly DependencyProperty BreakPageBeforeProperty =
        DependencyProperty.Register(
            "BreakPageBefore",
            typeof(bool),
            typeof(Block),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static readonly DependencyProperty BreakColumnBeforeProperty =
        DependencyProperty.Register(
            "BreakColumnBefore",
            typeof(bool),
            typeof(Block),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static readonly DependencyProperty ClearFloatersProperty =
        DependencyProperty.Register(
            "ClearFloaters",
            typeof(WrapDirection),
            typeof(Block),
            new FrameworkPropertyMetadata(
                WrapDirection.None,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidWrapDirection);


    public BlockCollection SiblingBlocks
    {
        get
        {
            if (Parent == null) return null;

            return new BlockCollection(this, /*isOwnerParent*/false);
        }
    }

    public Block NextBlock => NextElement as Block;

    public Block PreviousBlock => PreviousElement as Block;

    public bool IsHyphenationEnabled
    {
        get => (bool)GetValue(IsHyphenationEnabledProperty);
        set => SetValue(IsHyphenationEnabledProperty, value);
    }

    public Thickness Margin
    {
        get => (Thickness)GetValue(MarginProperty);
        set => SetValue(MarginProperty, value);
    }

    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public FlowDirection FlowDirection
    {
        get => (FlowDirection)GetValue(FlowDirectionProperty);
        set => SetValue(FlowDirectionProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    public bool BreakPageBefore
    {
        get => (bool)GetValue(BreakPageBeforeProperty);
        set => SetValue(BreakPageBeforeProperty, value);
    }

    public bool BreakColumnBefore
    {
        get => (bool)GetValue(BreakColumnBeforeProperty);
        set => SetValue(BreakColumnBeforeProperty, value);
    }

    public WrapDirection ClearFloaters
    {
        get => (WrapDirection)GetValue(ClearFloatersProperty);
        set => SetValue(ClearFloatersProperty, value);
    }


    internal override bool IsIMEStructuralElement => true;

    public static void SetIsHyphenationEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsHyphenationEnabledProperty, value);
    }

    public static bool GetIsHyphenationEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsHyphenationEnabledProperty);
    }

    public static void SetTextAlignment(DependencyObject element, TextAlignment value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextAlignmentProperty, value);
    }

    public static TextAlignment GetTextAlignment(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (TextAlignment)element.GetValue(TextAlignmentProperty);
    }

    public static void SetLineHeight(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(LineHeightProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public static double GetLineHeight(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (double)element.GetValue(LineHeightProperty);
    }

    public static void SetLineStackingStrategy(DependencyObject element, LineStackingStrategy value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(LineStackingStrategyProperty, value);
    }

    public static LineStackingStrategy GetLineStackingStrategy(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (LineStackingStrategy)element.GetValue(LineStackingStrategyProperty);
    }


    internal static bool IsValidMargin(object o)
    {
        var t = (Thickness)o;
        return IsValidThickness(t, /*allow NaN*/true);
    }

    internal static bool IsValidPadding(object o)
    {
        var t = (Thickness)o;
        return IsValidThickness(t, /*allow NaN*/true);
    }

    internal static bool IsValidBorderThickness(object o)
    {
        var t = (Thickness)o;
        return IsValidThickness(t, /*allow NaN*/false);
    }


    private static bool IsValidLineHeight(object o)
    {
        var lineHeight = (double)o;
        var minLineHeight = TextDpi.MinWidth;
        double maxLineHeight = Math.Min(1000000, PTS.MaxFontSize);

        if (double.IsNaN(lineHeight)) return true;
        if (lineHeight < minLineHeight) return false;
        if (lineHeight > maxLineHeight) return false;
        return true;
    }

    private static bool IsValidLineStackingStrategy(object o)
    {
        var value = (LineStackingStrategy)o;
        return value is LineStackingStrategy.MaxHeight
            or LineStackingStrategy.BlockLineHeight;
    }

    private static bool IsValidTextAlignment(object o)
    {
        var value = (TextAlignment)o;
        return value is TextAlignment.Center
            or TextAlignment.Justify
            or TextAlignment.Left
            or TextAlignment.Right;
    }

    private static bool IsValidWrapDirection(object o)
    {
        var value = (WrapDirection)o;
        return value is WrapDirection.None
            or WrapDirection.Left
            or WrapDirection.Right
            or WrapDirection.Both;
    }

    internal static bool IsValidThickness(Thickness t, bool allowNaN)
    {
        double maxThickness = Math.Min(1000000, PTS.MaxPageSize);
        if (!allowNaN)
            if (double.IsNaN(t.Left) || double.IsNaN(t.Right) || double.IsNaN(t.Top) || double.IsNaN(t.Bottom))
                return false;

        if (!double.IsNaN(t.Left) && (t.Left < 0 || t.Left > maxThickness)) return false;
        if (!double.IsNaN(t.Right) && (t.Right < 0 || t.Right > maxThickness)) return false;
        if (!double.IsNaN(t.Top) && (t.Top < 0 || t.Top > maxThickness)) return false;
        if (!double.IsNaN(t.Bottom) && (t.Bottom < 0 || t.Bottom > maxThickness)) return false;
        return true;
    }
}