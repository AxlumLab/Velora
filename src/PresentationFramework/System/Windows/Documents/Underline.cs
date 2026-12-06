// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Underline element. 
//    Xaml markup helper for indicating superscript content.
//    Equivalent to a Span with TextDecorations property set to TextDecorations.Underlined.
//    Can contain other inline elements.
//

namespace System.Windows.Documents;

public class Underline : Span
{
    static Underline()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Underline), new FrameworkPropertyMetadata(typeof(Underline)));
    }

    public Underline()
    {
    }

    public Underline(Inline childInline) : base(childInline)
    {
    }

    public Underline(Inline childInline, TextPointer insertionPosition) : base(childInline, insertionPosition)
    {
    }

    public Underline(TextPointer start, TextPointer end) : base(start, end)
    {
    }
}