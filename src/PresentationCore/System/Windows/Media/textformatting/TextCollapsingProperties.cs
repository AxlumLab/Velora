// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of text collapsing properties and related types
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public abstract class TextCollapsingProperties
{
    public abstract double Width { get; }


    public abstract TextRun Symbol { get; }


    public abstract TextCollapsingStyle Style { get; }
}

public sealed class TextCollapsedRange
{
    internal TextCollapsedRange(
        int cp,
        int length,
        double width
    )
    {
        TextSourceCharacterIndex = cp;
        Length = length;
        Width = width;
    }


    public int TextSourceCharacterIndex { get; }


    public int Length { get; }


    public double Width { get; }
}

public enum TextCollapsingStyle
{
    TrailingCharacter,

    TrailingWord
}