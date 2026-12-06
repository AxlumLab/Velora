// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Figure element. 
//

using System.ComponentModel;
using MS.Internal.PtsHost.UnsafeNativeMethods;
// TypeConverter

// PTS restrictions

namespace System.Windows.Documents;

public class Figure : AnchoredBlock
{
    public static readonly DependencyProperty HorizontalAnchorProperty =
        DependencyProperty.Register(
            "HorizontalAnchor",
            typeof(FigureHorizontalAnchor),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                FigureHorizontalAnchor.ColumnRight,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidHorizontalAnchor);

    public static readonly DependencyProperty VerticalAnchorProperty =
        DependencyProperty.Register(
            "VerticalAnchor",
            typeof(FigureVerticalAnchor),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                FigureVerticalAnchor.ParagraphTop,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidVerticalAnchor);

    public static readonly DependencyProperty HorizontalOffsetProperty =
        DependencyProperty.Register(
            "HorizontalOffset",
            typeof(double),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidOffset);

    public static readonly DependencyProperty VerticalOffsetProperty =
        DependencyProperty.Register(
            "VerticalOffset",
            typeof(double),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidOffset);

    public static readonly DependencyProperty CanDelayPlacementProperty =
        DependencyProperty.Register(
            "CanDelayPlacement",
            typeof(bool),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static readonly DependencyProperty WrapDirectionProperty =
        DependencyProperty.Register(
            "WrapDirection",
            typeof(WrapDirection),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                WrapDirection.Both,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidWrapDirection);

    public static readonly DependencyProperty WidthProperty =
        DependencyProperty.Register(
            "Width",
            typeof(FigureLength),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                new FigureLength(1.0, FigureUnitType.Auto),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty HeightProperty =
        DependencyProperty.Register(
            "Height",
            typeof(FigureLength),
            typeof(Figure),
            new FrameworkPropertyMetadata(
                new FigureLength(1.0, FigureUnitType.Auto),
                FrameworkPropertyMetadataOptions.AffectsMeasure));


    public Figure() : this(null)
    {
    }

    public Figure(Block childBlock) : this(childBlock, null)
    {
    }

    public Figure(Block childBlock, TextPointer insertionPosition) : base(childBlock, insertionPosition)
    {
    }

    public FigureHorizontalAnchor HorizontalAnchor
    {
        get => (FigureHorizontalAnchor)GetValue(HorizontalAnchorProperty);
        set => SetValue(HorizontalAnchorProperty, value);
    }

    public FigureVerticalAnchor VerticalAnchor
    {
        get => (FigureVerticalAnchor)GetValue(VerticalAnchorProperty);
        set => SetValue(VerticalAnchorProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double HorizontalOffset
    {
        get => (double)GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double VerticalOffset
    {
        get => (double)GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    public bool CanDelayPlacement
    {
        get => (bool)GetValue(CanDelayPlacementProperty);
        set => SetValue(CanDelayPlacementProperty, value);
    }

    public WrapDirection WrapDirection
    {
        get => (WrapDirection)GetValue(WrapDirectionProperty);
        set => SetValue(WrapDirectionProperty, value);
    }

    public FigureLength Width
    {
        get => (FigureLength)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    public FigureLength Height
    {
        get => (FigureLength)GetValue(HeightProperty);
        set => SetValue(HeightProperty, value);
    }


    private static bool IsValidHorizontalAnchor(object o)
    {
        var value = (FigureHorizontalAnchor)o;
        return value is FigureHorizontalAnchor.ContentCenter
            or FigureHorizontalAnchor.ContentLeft
            or FigureHorizontalAnchor.ContentRight
            or FigureHorizontalAnchor.PageCenter
            or FigureHorizontalAnchor.PageLeft
            or FigureHorizontalAnchor.PageRight
            or FigureHorizontalAnchor.ColumnCenter
            or FigureHorizontalAnchor.ColumnLeft
            or FigureHorizontalAnchor.ColumnRight;
        // || value == FigureHorizontalAnchor.CharacterCenter
        // || value == FigureHorizontalAnchor.CharacterLeft
        // || value == FigureHorizontalAnchor.CharacterRight;
    }

    private static bool IsValidVerticalAnchor(object o)
    {
        var value = (FigureVerticalAnchor)o;
        return value is FigureVerticalAnchor.ContentBottom
            or FigureVerticalAnchor.ContentCenter
            or FigureVerticalAnchor.ContentTop
            or FigureVerticalAnchor.PageBottom
            or FigureVerticalAnchor.PageCenter
            or FigureVerticalAnchor.PageTop
            or FigureVerticalAnchor.ParagraphTop;
        // || value == FigureVerticalAnchor.CharacterBottom
        // || value == FigureVerticalAnchor.CharacterCenter
        // || value == FigureVerticalAnchor.CharacterTop;
    }

    private static bool IsValidWrapDirection(object o)
    {
        var value = (WrapDirection)o;
        return value is WrapDirection.Both
            or WrapDirection.None
            or WrapDirection.Left
            or WrapDirection.Right;
    }

    private static bool IsValidOffset(object o)
    {
        var offset = (double)o;
        double maxOffset = Math.Min(1000000, PTS.MaxPageSize);
        var minOffset = -maxOffset;
        if (double.IsNaN(offset)) return false;
        if (offset < minOffset || offset > maxOffset) return false;
        return true;
    }
}