// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: TextDecorations class
//

namespace System.Windows;

public static class TextDecorations
{
    static TextDecorations()
    {
        // Init Underline            
        TextDecoration td = new()
        {
            Location = TextDecorationLocation.Underline
        };
        Underline = new TextDecorationCollection();
        Underline.Add(td);
        Underline.Freeze();

        // Init strikethrough
        td = new TextDecoration
        {
            Location = TextDecorationLocation.Strikethrough
        };
        Strikethrough = new TextDecorationCollection();
        Strikethrough.Add(td);
        Strikethrough.Freeze();

        // Init overline
        td = new TextDecoration
        {
            Location = TextDecorationLocation.OverLine
        };
        OverLine = new TextDecorationCollection();
        OverLine.Add(td);
        OverLine.Freeze();

        // Init baseline
        td = new TextDecoration
        {
            Location = TextDecorationLocation.Baseline
        };
        Baseline = new TextDecorationCollection();
        Baseline.Add(td);
        Baseline.Freeze();
    }


    public static TextDecorationCollection Underline { get; }


    public static TextDecorationCollection Strikethrough { get; }

    public static TextDecorationCollection OverLine { get; }

    public static TextDecorationCollection Baseline { get; }
}