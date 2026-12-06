// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Bold element. 
//     Xaml markup helper for indicating bolded content.
//     Equivalent to a Span with FontWeight property set to FontWeights.Bold.
//     Can contain other inline elements.
//

namespace System.Windows.Documents;

public class Bold : Span
{
    static Bold()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Bold), new FrameworkPropertyMetadata(typeof(Bold)));
    }

    public Bold()
    {
    }

    public Bold(Inline childInline) : base(childInline)
    {
    }

    public Bold(Inline childInline, TextPointer insertionPosition) : base(childInline, insertionPosition)
    {
    }

    public Bold(TextPointer start, TextPointer end) : base(start, end)
    {
    }
}