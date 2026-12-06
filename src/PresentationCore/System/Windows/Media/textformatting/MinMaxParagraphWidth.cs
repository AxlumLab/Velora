// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  MinMaxParagraphWidth represents two values - the smallest and largest possible 
//             paragraph width that can fully contain specified text content.
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public struct MinMaxParagraphWidth : IEquatable<MinMaxParagraphWidth>
{
    internal MinMaxParagraphWidth(
        double minWidth,
        double maxWidth
    )
    {
        MinWidth = minWidth;
        MaxWidth = maxWidth;
    }


    public double MinWidth { get; }


    public double MaxWidth { get; }

    public override int GetHashCode()
    {
        return MinWidth.GetHashCode() ^ MaxWidth.GetHashCode();
    }


    public bool Equals(MinMaxParagraphWidth value)
    {
        return this == value;
    }


    public override bool Equals(object obj)
    {
        if (obj is not MinMaxParagraphWidth)
            return false;
        return this == (MinMaxParagraphWidth)obj;
    }


    public static bool operator ==(
        MinMaxParagraphWidth left,
        MinMaxParagraphWidth right
    )
    {
        return left.MinWidth == right.MinWidth
               && left.MaxWidth == right.MaxWidth;
    }


    public static bool operator !=(
        MinMaxParagraphWidth left,
        MinMaxParagraphWidth right
    )
    {
        return !(left == right);
    }
}