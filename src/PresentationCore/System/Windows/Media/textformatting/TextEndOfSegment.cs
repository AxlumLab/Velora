// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text modification API
//
//  Spec:      http://avalon/text/DesignDocsAndSpecs/Text%20Formatting%20API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextEndOfSegment : TextRun
{
    public TextEndOfSegment(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        Length = length;
    }


    public sealed override CharacterBufferReference CharacterBufferReference => new();


    public sealed override int Length { get; }


    public sealed override TextRunProperties Properties => null;
}