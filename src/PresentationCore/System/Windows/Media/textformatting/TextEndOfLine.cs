// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implementation of text linebreak control 
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextEndOfLine : TextRun
{
    public TextEndOfLine(int length) : this(length, null)
    {
    }


    public TextEndOfLine(
        int length,
        TextRunProperties textRunProperties
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        if (textRunProperties != null && textRunProperties.Typeface == null)
            throw new ArgumentNullException("textRunProperties.Typeface");

        Length = length;
        Properties = textRunProperties;
    }


    public sealed override CharacterBufferReference CharacterBufferReference => new();


    public sealed override int Length { get; }


    public sealed override TextRunProperties Properties { get; }
}