// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Public types for FlowDocument properties. 
//
//

namespace System.Windows;

public enum LineStackingStrategy
{
    BlockLineHeight,

    MaxHeight

    //InlineLineHeight,        

    //GridHeight,
}

public enum ColumnSpaceDistribution
{
    Left = 0,

    Right = 1,

    Between = 2
}

// NOTE: Do not change values - they have to be in sync with PTS enums: FSKREF & FSKALIGNFIG
public enum FigureVerticalAnchor
{
    PageTop = 0,

    PageCenter = 1,

    PageBottom = 2,

    ContentTop = 3,

    ContentCenter = 4,

    ContentBottom = 5,


    ParagraphTop = 6

    //ParagraphCenter = 7,      Not supported by PTS
    //ParagraphBottom = 8,      Not supported by PTS

    // Disabled
    // Anchor the figure to the top of the current character position.
    //CharacterTop    = 9,
    // Anchor the figure to the center of the current character position.
    //CharacterCenter = 10,
    // Anchor the figure to the bottom of the current character position.
    //CharacterBottom = 11,
}

// NOTE: Do not change values - they have to be in sync with PTS enums: FSKREF & FSKALIGNFIG
public enum FigureHorizontalAnchor
{
    PageLeft = 0,

    PageCenter = 1,

    PageRight = 2,

    ContentLeft = 3,

    ContentCenter = 4,

    ContentRight = 5,

    ColumnLeft = 6,

    ColumnCenter = 7,

    ColumnRight = 8

    // Disabled
    // Anchor the figure to the left of the current character position.
    //CharacterLeft   = 9,
    // Anchor the figure to the center of the current character position.
    //CharacterCenter = 10,
    // Anchor the figure to the right of the current character position.
    //CharacterRight  = 11,
}

// NOTE: Do not change values - they have to be in sync with PTS enums: FSKWRAP
public enum WrapDirection
{
    None = 0,

    Left = 1,

    Right = 2,

    Both = 3
}