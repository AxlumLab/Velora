// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Italic element. 
//    Xaml markup helper for indicating italicized content.
//    Equivalent to a Span with FontStyle property set to FontStyles.Italic.
//    Can contain other inline elements.
//

namespace System.Windows.Documents;

public class Italic : Span
{
    static Italic()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Italic), new FrameworkPropertyMetadata(typeof(Italic)));
    }

    public Italic()
    {
    }

    public Italic(Inline childInline) : base(childInline)
    {
    }

    public Italic(Inline childInline, TextPointer insertionPosition) : base(childInline, insertionPosition)
    {
    }

    public Italic(TextPointer start, TextPointer end) : base(start, end)
    {
    }
}