// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of tab properties and related types
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextTabProperties
{
    public TextTabProperties(
        TextTabAlignment alignment,
        double location,
        int tabLeader,
        int aligningChar
    )
    {
        Alignment = alignment;
        Location = location;
        TabLeader = tabLeader;
        AligningCharacter = aligningChar;
    }


    public TextTabAlignment Alignment { get; }


    public double Location { get; }


    public int TabLeader { get; }


    public int AligningCharacter { get; }
}

public enum TextTabAlignment
{
    Left,

    Center,

    Right,

    Character
}