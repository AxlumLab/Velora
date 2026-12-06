// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Implements a List element, a container for ListElementItems: '
//              block elements designed to be formatted with markers such as 
//              bullets and numbering. 
//

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.PtsHost.UnsafeNativeMethods;

// PTS restrictions

namespace System.Windows.Documents;

[ContentProperty("ListItems")]
public class List : Block
{
    public static readonly DependencyProperty MarkerStyleProperty =
        DependencyProperty.Register(
            "MarkerStyle",
            typeof(TextMarkerStyle),
            typeof(List),
            new FrameworkPropertyMetadata(
                TextMarkerStyle.Disc,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidMarkerStyle);

    public static readonly DependencyProperty MarkerOffsetProperty =
        DependencyProperty.Register(
            "MarkerOffset",
            typeof(double),
            typeof(List),
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidMarkerOffset);

    public static readonly DependencyProperty StartIndexProperty =
        DependencyProperty.Register(
            "StartIndex",
            typeof(int),
            typeof(List),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidStartIndex);


    static List()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(List), new FrameworkPropertyMetadata(typeof(List)));
    }

    public List()
    {
    }

    public List(ListItem listItem)
    {
        ArgumentNullException.ThrowIfNull(listItem);
        ListItems.Add(listItem);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ListItemCollection ListItems => new(this, /*isOwnerParent*/true);

    public TextMarkerStyle MarkerStyle
    {
        get => (TextMarkerStyle)GetValue(MarkerStyleProperty);
        set => SetValue(MarkerStyleProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MarkerOffset
    {
        get => (double)GetValue(MarkerOffsetProperty);
        set => SetValue(MarkerOffsetProperty, value);
    }

    public int StartIndex
    {
        get => (int)GetValue(StartIndexProperty);
        set => SetValue(StartIndexProperty, value);
    }


    internal int GetListItemIndex(ListItem item)
    {
        // Check for valid arg
        ArgumentNullException.ThrowIfNull(item);
        if (item.Parent != this) throw new InvalidOperationException(SR.ListElementItemNotAChildOfList);

        // Count ListItem siblings (not other element types) back to first item.
        var itemIndex = StartIndex;
        TextPointer textNav = new(ContentStart);
        while (textNav.CompareTo(ContentEnd) != 0)
            // ListItem is a content element, so look for ElementStart runs only
            if (textNav.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart)
            {
                DependencyObject element = textNav.GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);
                if (element is ListItem)
                {
                    if (element == item) break;
                    if (itemIndex < int.MaxValue) ++itemIndex;
                }

                // Skip entire content element content, because we are looking
                // only for immediate children.
                textNav.MoveToPosition(((TextElement)element).ElementEnd);
            }
            else
            {
                textNav.MoveToNextContextPosition(LogicalDirection.Forward);
            }

        return itemIndex;
    }

    internal void Apply(Block firstBlock, Block lastBlock)
    {
        Invariant.Assert(Parent == null, "Cannot Apply List Because It Is Inserted In The Tree Already.");
        Invariant.Assert(IsEmpty, "Cannot Apply List Because It Is Not Empty.");
        Invariant.Assert(firstBlock.Parent == lastBlock.Parent, "Cannot Apply List Because Block Are Not Siblings.");

        var textContainer = TextContainer;

        textContainer.BeginChange();
        try
        {
            // Wrap all block items into this List element
            Reposition(firstBlock.ElementStart, lastBlock.ElementEnd);

            // Add ListItem elements
            var block = firstBlock;
            while (block != null)
            {
                ListItem listItem;
                if (block is List)
                {
                    // To wrap List into list item we pull it into previous ListItem (if any) as sublist
                    listItem = block.ElementStart.GetAdjacentElement(LogicalDirection.Backward) as ListItem;
                    if (listItem != null)
                    {
                        // Wrap the List into preceding ListItem
                        listItem.Reposition(listItem.ContentStart, block.ElementEnd);
                    }
                    else
                    {
                        // No preceding ListItem. Create new one
                        listItem = new ListItem();
                        listItem.Reposition(block.ElementStart, block.ElementEnd);
                    }
                }
                else
                {
                    // To wrap paragraph into list item we need to create a new one
                    //  Decide what to do with other blocks: Table, Section
                    listItem = new ListItem();
                    listItem.Reposition(block.ElementStart, block.ElementEnd);

                    // MS Word-like heuristic: clear margin from a paragraph before wrapping it into a list item
                    // Note: using TextContainer to make sure that undo unit is created.
                    block.ClearValue(MarginProperty);
                    block.ClearValue(PaddingProperty);
                    block.ClearValue(Paragraph.TextIndentProperty);
                }

                // Stop when the last paragraph is covered
                block = block == lastBlock
                    ? null
                    : (Block)listItem.ElementEnd.GetAdjacentElement(LogicalDirection.Forward);
            }

            // We need to set appropriate FlowDirection property on the new List and its paragraph children. 
            // We take the FlowDirection value from the first paragraph's FlowDirection value.

            TextRangeEdit.SetParagraphProperty(ElementStart, ElementEnd,
                FlowDirectionProperty, firstBlock.GetValue(FlowDirectionProperty));
        }
        finally
        {
            textContainer.EndChange();
        }
    }


    private static bool IsValidMarkerStyle(object o)
    {
        var value = (TextMarkerStyle)o;
        return value is TextMarkerStyle.None
            or TextMarkerStyle.Disc
            or TextMarkerStyle.Circle
            or TextMarkerStyle.Square
            or TextMarkerStyle.Box
            or TextMarkerStyle.LowerRoman
            or TextMarkerStyle.UpperRoman
            or TextMarkerStyle.LowerLatin
            or TextMarkerStyle.UpperLatin
            or TextMarkerStyle.Decimal;
    }

    private static bool IsValidStartIndex(object o)
    {
        var value = (int)o;
        return value > 0;
    }

    private static bool IsValidMarkerOffset(object o)
    {
        var value = (double)o;
        double maxOffset = Math.Min(1000000, PTS.MaxPageSize);
        var minOffset = -maxOffset;

        if (double.IsNaN(value))
            // Default
            return true;
        if (value < minOffset || value > maxOffset) return false;
        return true;
    }
}