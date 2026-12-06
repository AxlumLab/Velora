// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implementation of text hidden content
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextHidden : TextRun
{
    public TextHidden(
        int length
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        Length = length;
    }


    public sealed override CharacterBufferReference CharacterBufferReference => new();


    public sealed override int Length { get; }


    public sealed override TextRunProperties Properties => null;
}