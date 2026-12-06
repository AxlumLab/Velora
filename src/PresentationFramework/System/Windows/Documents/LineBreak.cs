// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: LineBreak element. 
//

using System.Windows.Markup;

// TrimSurrondingWhitespace

namespace System.Windows.Documents;

[TrimSurroundingWhitespace]
public class LineBreak : Inline
{
    public LineBreak()
    {
    }

    public LineBreak(TextPointer insertionPosition)
    {
        insertionPosition?.TextContainer.BeginChange();
        try
        {
            // This will throw InvalidOperationException if schema validity is violated.
            insertionPosition?.InsertInline(this);
        }
        finally
        {
            insertionPosition?.TextContainer.EndChange();
        }
    }
}