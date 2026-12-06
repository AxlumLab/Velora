// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Layout measurement of formatted text up to the point where text is
//             broken by line breaking.
//
//  Spec:      Text Formatting API.doc
//
//

namespace MS.Internal.TextFormatting;

internal interface ITextMetrics
{
    int Length { get; }


    int DependentLength { get; }


    int NewlineLength { get; }


    double Start { get; }


    double Width { get; }


    double WidthIncludingTrailingWhitespace { get; }


    double Height { get; }


    double MarkerHeight { get; }


    double Baseline { get; }


    double MarkerBaseline { get; }
}