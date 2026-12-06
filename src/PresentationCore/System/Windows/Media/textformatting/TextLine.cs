// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text line API
//
//  Spec:      Text Formatting API.doc
//
//

using MS.Internal.FontCache;
using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

public abstract class TextLine : ITextMetrics, IDisposable
{
    protected TextLine(double pixelsPerDip)
    {
        PixelsPerDip = pixelsPerDip;
    }

    protected TextLine()
    {
    }

    public double PixelsPerDip { get; set; } = Util.PixelsPerDip;


    public abstract bool HasOverflowed { get; }


    public abstract bool HasCollapsed { get; }


    public virtual bool IsTruncated => false;


    public abstract int TrailingWhitespaceLength { get; }


    public abstract double TextHeight { get; }


    public abstract double Extent { get; }


    public abstract double TextBaseline { get; }


    public abstract double OverhangLeading { get; }


    public abstract double OverhangTrailing { get; }


    public abstract double OverhangAfter { get; }

    public abstract void Dispose();


    public abstract int Length { get; }


    public abstract int DependentLength { get; }


    public abstract int NewlineLength { get; }


    public abstract double Start { get; }


    public abstract double Width { get; }


    public abstract double WidthIncludingTrailingWhitespace { get; }


    public abstract double Height { get; }


    public abstract double Baseline { get; }


    public abstract double MarkerBaseline { get; }


    public abstract double MarkerHeight { get; }


    public abstract void Draw(
        DrawingContext drawingContext,
        Point origin,
        InvertAxes inversion
    );


    public abstract TextLine Collapse(
        params TextCollapsingProperties[] collapsingPropertiesList
    );


    public abstract IList<TextCollapsedRange> GetTextCollapsedRanges();


    public abstract CharacterHit GetCharacterHitFromDistance(
        double distance
    );


    public abstract double GetDistanceFromCharacterHit(
        CharacterHit characterHit
    );


    public abstract CharacterHit GetNextCaretCharacterHit(
        CharacterHit characterHit
    );


    public abstract CharacterHit GetPreviousCaretCharacterHit(
        CharacterHit characterHit
    );


    public abstract CharacterHit GetBackspaceCaretCharacterHit(
        CharacterHit characterHit
    );

    internal bool IsAtCaretCharacterHit(CharacterHit characterHit, int cpFirst)
    {
        // TrailingLength is used as a flag to indicate whether the character 
        // hit is on the leading or trailing edge of the character.
        if (characterHit.TrailingLength == 0)
        {
            var nextHit = GetNextCaretCharacterHit(characterHit);
            if (nextHit == characterHit)
                // At this point we only know that no caret stop is available 
                // after the input, we caliberate the input to the end of the line.
                nextHit = new CharacterHit(cpFirst + Length - 1, 1);

            var previousHit = GetPreviousCaretCharacterHit(nextHit);
            return previousHit == characterHit;
        }
        else
        {
            var previousHit = GetPreviousCaretCharacterHit(characterHit);
            var nextHit = GetNextCaretCharacterHit(previousHit);
            return nextHit == characterHit;
        }
    }


    public abstract IList<TextBounds> GetTextBounds(
        int firstTextSourceCharacterIndex,
        int textLength
    );


    public abstract IList<TextSpan<TextRun>> GetTextRunSpans();


    public abstract IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns();


    public abstract TextLineBreak GetTextLineBreak();
}

[Flags]
public enum InvertAxes
{
    None = 0,

    Horizontal = 1,

    Vertical = 2,

    Both = Horizontal | Vertical
}