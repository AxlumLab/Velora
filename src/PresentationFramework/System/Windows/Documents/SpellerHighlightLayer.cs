// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Highlight rendering for the Speller.
//

using System.Collections.ObjectModel;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Documents;

// Highlight rendering for the Speller.
// The speller tags errors with red squigglies.
internal class SpellerHighlightLayer : HighlightLayer
{
    // Decorations for text flagged with a spelling error.
    private static readonly TextDecorationCollection _errorTextDecorations;


    // Assocated Speller.
    private readonly Speller _speller;


    // Static constructor.
    static SpellerHighlightLayer()
    {
        _errorTextDecorations = GetErrorTextDecorations();
    }

    // Constructor.
    internal SpellerHighlightLayer(Speller speller)
    {
        _speller = speller;
    }


    // Type identifying this layer for Highlights.GetHighlightValue calls.
    internal override Type OwnerType => typeof(SpellerHighlightLayer);


    // Returns a TextDecorationCollection used to tag spelling errors,
    // or DependencyProperty.UnsetValue if there's no error at the specified position.
    internal override object GetHighlightValue(StaticTextPointer textPosition, LogicalDirection direction)
    {
        object value;

        if (IsContentHighlighted(textPosition, direction))
            value = _errorTextDecorations;
        else
            value = DependencyProperty.UnsetValue;

        return value;
    }

    // Returns true iff the indicated content has scoping highlights.
    internal override bool IsContentHighlighted(StaticTextPointer textPosition, LogicalDirection direction)
    {
        return _speller.StatusTable.IsRunType(textPosition, direction, SpellerStatusTable.RunType.Error);
    }

    // Returns the position of the next highlight start or end in an
    // indicated direction, or null if there is no such position.
    internal override StaticTextPointer GetNextChangePosition(StaticTextPointer textPosition,
        LogicalDirection direction)
    {
        return _speller.StatusTable.GetNextErrorTransition(textPosition, direction);
    }

    // Raises a Changed event for any listeners, covering the
    // specified text.
    internal void FireChangedEvent(ITextPointer start, ITextPointer end)
    {
        if (Changed != null) Changed(this, new SpellerHighlightChangedEventArgs(start, end));
    }


    internal override event HighlightChangedEventHandler Changed;


    // Calculates TextDecorations for speller errors.
    private static TextDecorationCollection GetErrorTextDecorations()
    {
        //
        // Build a "squiggle" Brush.
        //
        // This works by hard-coding a 3 pixel high TextDecoration, and
        // then tiling horizontally.  (We can't scale the squiggle in
        // the vertical direction, there's no support to limit tiling
        // to just the horizontal from the MIL.)
        //

        DrawingGroup drawingGroup = new();
        var drawingContext = drawingGroup.Open();
        Pen pen = new(Brushes.Red, 0.33);

        // This is our tile:
        //
        //  x   x
        //   x x
        //    x
        //
        drawingContext.DrawLine(pen, new Point(0.0, 0.0), new Point(0.5, 1.0));
        drawingContext.DrawLine(pen, new Point(0.5, 1.0), new Point(1.0, 0.0));

        drawingContext.Close();

        DrawingBrush brush = new(drawingGroup)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 3, 3),
            ViewportUnits = BrushMappingMode.Absolute
        };

        TextDecoration textDecoration = new(
            TextDecorationLocation.Underline,
            new Pen(brush, 3),
            0,
            TextDecorationUnit.FontRecommended,
            TextDecorationUnit.Pixel);

        TextDecorationCollection decorationCollection = new();
        decorationCollection.Add(textDecoration);

        decorationCollection.Freeze();

        return decorationCollection;
    }


    // Argument for the Changed event, encapsulates a highlight change.
    private sealed class SpellerHighlightChangedEventArgs : HighlightChangedEventArgs
    {
        // Collection of changed content ranges.
        private readonly ReadOnlyCollection<TextSegment> _ranges;

        // Constructor.
        internal SpellerHighlightChangedEventArgs(ITextPointer start, ITextPointer end)
        {
            List<TextSegment> list;

            Invariant.Assert(start.CompareTo(end) < 0, "Bogus start/end combination!");

            list = new List<TextSegment>(1);
            list.Add(new TextSegment(start, end));

            _ranges = new ReadOnlyCollection<TextSegment>(list);
        }

        // Collection of changed content ranges.
        internal override IList<TextSegment> Ranges => _ranges;

        // Type identifying the owner of the changed layer.
        internal override Type OwnerType => typeof(SpellerHighlightLayer);
    }
}