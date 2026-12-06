// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Span class - inline element grouping several other inline elements
//

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal;
// Invariant.Assert
// ContentProperty

// DesignerSerializationVisibility

namespace System.Windows.Documents;

[ContentProperty("Inlines")]
public class Span : Inline
{
    public Span()
    {
    }

    public Span(Inline childInline) : this(childInline, null)
    {
    }

    public Span(Inline childInline, TextPointer insertionPosition)
    {
        insertionPosition?.TextContainer.BeginChange();
        try
        {
            // This will throw InvalidOperationException if schema validity is violated.
            insertionPosition?.InsertInline(this);

            if (childInline != null) Inlines.Add(childInline);
        }
        finally
        {
            insertionPosition?.TextContainer.EndChange();
        }
    }

    public Span(TextPointer start, TextPointer end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        if (start.TextContainer != end.TextContainer)
            throw new ArgumentException(SR.Format(SR.InDifferentTextContainers, "start", "end"));
        if (start.CompareTo(end) > 0) throw new ArgumentException(SR.Format(SR.BadTextPositionOrder, "start", "end"));

        start.TextContainer.BeginChange();
        try
        {
            start = TextRangeEditTables.EnsureInsertionPosition(start);
            Invariant.Assert(start.Parent is Run);
            end = TextRangeEditTables.EnsureInsertionPosition(end);
            Invariant.Assert(end.Parent is Run);

            if (start.Paragraph != end.Paragraph)
                throw new ArgumentException(SR.Format(SR.InDifferentParagraphs, "start", "end"));

            // If start or end positions have a Hyperlink ancestor, we cannot split them.
            Inline nonMergeableAncestor;
            if ((nonMergeableAncestor = start.GetNonMergeableInlineAncestor()) != null)
                throw new InvalidOperationException(SR.Format(SR.TextSchema_CannotSplitElement,
                    nonMergeableAncestor.GetType().Name));
            if ((nonMergeableAncestor = end.GetNonMergeableInlineAncestor()) != null)
                throw new InvalidOperationException(SR.Format(SR.TextSchema_CannotSplitElement,
                    nonMergeableAncestor.GetType().Name));

            var commonAncestor = GetCommonAncestor((TextElement)start.Parent, (TextElement)end.Parent);

            while (start.Parent != commonAncestor) start = SplitElement(start);
            while (end.Parent != commonAncestor) end = SplitElement(end);

            if (start.Parent is Run) start = SplitElement(start);
            if (end.Parent is Run) end = SplitElement(end);

            Invariant.Assert(start.Parent == end.Parent);
            Invariant.Assert(TextSchema.IsValidChild( /*position*/start, /*childType*/typeof(Span)));

            Reposition(start, end);
        }
        finally
        {
            start.TextContainer.EndChange();
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines => new(this, /*isOwnerParent*/true);


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInlines(XamlDesignerSerializationManager manager)
    {
        return manager != null && manager.XmlWriter == null;
    }


    // Splits the parent TextElement of a TextPointer, returning a TextPointer
    // between the two split halves.
    // If the TextPointer is adjacent to one of the TextElement's edges,
    // this method does not split the element, and instead returns a pointer
    // adjacent to the bordered edge, outside the TextElemetn scope.
    private TextPointer SplitElement(TextPointer position)
    {
        if (position.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementStart)
            position = position.GetNextContextPosition(LogicalDirection.Backward);
        else if (position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementEnd)
            position = position.GetNextContextPosition(LogicalDirection.Forward);
        else
            position = TextRangeEdit.SplitElement(position);

        return position;
    }
}