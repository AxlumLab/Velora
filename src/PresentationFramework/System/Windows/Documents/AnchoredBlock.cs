// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: AnchoredBlock element. 
//    AnchoredBlock element - an abstract class used as a base for
//    TextElements incorporated (anchored) into text flow on inline level,
//    but appearing visually in separate block.
//    Derived concrete classes are: Floater and Figure.
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;
// TypeConverter
// Brush

// ContentProperty

namespace System.Windows.Documents;

[ContentProperty("Blocks")]
public abstract class AnchoredBlock : Inline
{
    public static readonly DependencyProperty MarginProperty =
        Block.MarginProperty.AddOwner(
            typeof(AnchoredBlock),
            new FrameworkPropertyMetadata(
                new Thickness(double.NaN),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty PaddingProperty =
        Block.PaddingProperty.AddOwner(
            typeof(AnchoredBlock),
            new FrameworkPropertyMetadata(
                new Thickness(double.NaN),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty BorderThicknessProperty =
        Block.BorderThicknessProperty.AddOwner(
            typeof(AnchoredBlock),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty BorderBrushProperty =
        Block.BorderBrushProperty.AddOwner(
            typeof(AnchoredBlock),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(typeof(AnchoredBlock));

    public static readonly DependencyProperty LineHeightProperty =
        Block.LineHeightProperty.AddOwner(typeof(AnchoredBlock));

    public static readonly DependencyProperty LineStackingStrategyProperty =
        Block.LineStackingStrategyProperty.AddOwner(typeof(AnchoredBlock));


    protected AnchoredBlock(Block block, TextPointer insertionPosition)
    {
        insertionPosition?.TextContainer.BeginChange();
        try
        {
            // This will throw InvalidOperationException if schema validity is violated.
            insertionPosition?.InsertInline(this);

            if (block != null) Blocks.Add(block);
        }
        finally
        {
            insertionPosition?.TextContainer.EndChange();
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => new(this, /*isOwnerParent*/true);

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


    internal override bool IsIMEStructuralElement => true;


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBlocks(XamlDesignerSerializationManager manager)
    {
        return manager != null && manager.XmlWriter == null;
    }
}