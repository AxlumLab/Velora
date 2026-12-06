// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Bounding rectangle of text range and text run
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public sealed class TextBounds
{
    internal TextBounds(
        Rect bounds,
        FlowDirection flowDirection,
        IList<TextRunBounds> runBounds
    )
    {
        Rectangle = bounds;
        FlowDirection = flowDirection;
        TextRunBounds = runBounds;
    }


    public Rect Rectangle { get; }


    public IList<TextRunBounds> TextRunBounds { get; }


    public FlowDirection FlowDirection { get; }
}

public sealed class TextRunBounds
{
    internal TextRunBounds(
        Rect bounds,
        int cpFirst,
        int cpEnd,
        TextRun textRun
    )
    {
        TextSourceCharacterIndex = cpFirst;
        Length = cpEnd - cpFirst;
        Rectangle = bounds;
        TextRun = textRun;
    }


    public int TextSourceCharacterIndex { get; }


    public int Length { get; }


    public Rect Rectangle { get; }


    public TextRun TextRun { get; }
}