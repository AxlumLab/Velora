// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implementation of text paragraph break control 
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextEndOfParagraph : TextEndOfLine
{
    public TextEndOfParagraph(int length) : base(length)
    {
    }


    public TextEndOfParagraph(
        int length,
        TextRunProperties textRunProperties
    )
        : base(
            length,
            textRunProperties
        )
    {
    }
}