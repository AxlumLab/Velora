// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Documents;
using MS.Internal;

//
// Description: A misspelled word in a TextBox or RichTextBox.
//

namespace System.Windows.Controls;

public class SpellingError
{
    // End position of the error text.


    // Speller associated with this error.
    private readonly Speller _speller;

    // Start position of the error text.


    // Creates a new instance.
    internal SpellingError(Speller speller, ITextPointer start, ITextPointer end)
    {
        Invariant.Assert(start.CompareTo(end) < 0);

        _speller = speller;
        Start = start.GetFrozenPointer(LogicalDirection.Forward);
        End = end.GetFrozenPointer(LogicalDirection.Backward);
    }


    public IEnumerable<string> Suggestions => _speller.GetSuggestionsForError(this);


    internal ITextPointer Start { get; }

    internal ITextPointer End { get; }


    public void Correct(string correctedText)
    {
        correctedText ??= string.Empty; // Parity with TextBox.Text.

        ITextRange range = new TextRange(Start, End);
        range.Text = correctedText;
    }

    public void IgnoreAll()
    {
        _speller.IgnoreAll(TextRangeBase.GetTextInternal(Start, End));
    }
}