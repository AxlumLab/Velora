// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: ListItem acts by default like a Paragraph, but with 
//              different margins/padding and features to support markers 
//              such as bullets and numbering. 
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;
// ContentProperty
// TypeConverter

// Brush

namespace System.Windows.Documents;

[ContentProperty("Blocks")]
public class ListItem : TextElement
{
    public static readonly DependencyProperty MarginProperty =
        Block.MarginProperty.AddOwner(
            typeof(ListItem),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty PaddingProperty =
        Block.PaddingProperty.AddOwner(
            typeof(ListItem),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty BorderThicknessProperty =
        Block.BorderThicknessProperty.AddOwner(
            typeof(ListItem),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty BorderBrushProperty =
        Block.BorderBrushProperty.AddOwner(
            typeof(ListItem),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(typeof(ListItem));

    public static readonly DependencyProperty FlowDirectionProperty =
        Block.FlowDirectionProperty.AddOwner(typeof(ListItem));

    public static readonly DependencyProperty LineHeightProperty =
        Block.LineHeightProperty.AddOwner(typeof(ListItem));

    public static readonly DependencyProperty LineStackingStrategyProperty =
        Block.LineStackingStrategyProperty.AddOwner(typeof(ListItem));


    public ListItem()
    {
    }

    public ListItem(Paragraph paragraph)
    {
        ArgumentNullException.ThrowIfNull(paragraph);

        Blocks.Add(paragraph);
    }


    public List List => Parent as List;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => new(this, /*isOwnerParent*/true);

    public ListItemCollection SiblingListItems
    {
        get
        {
            if (Parent == null) return null;

            return new ListItemCollection(this, /*isOwnerParent*/false);
        }
    }

    public ListItem NextListItem => NextElement as ListItem;

    public ListItem PreviousListItem => PreviousElement as ListItem;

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


    internal override bool IsIMEStructuralElement => true;


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBlocks(XamlDesignerSerializationManager manager)
    {
        return manager != null && manager.XmlWriter == null;
    }
}