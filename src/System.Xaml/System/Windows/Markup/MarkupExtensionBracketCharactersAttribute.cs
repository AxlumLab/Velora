// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Markup;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public sealed class MarkupExtensionBracketCharactersAttribute : Attribute
{
    public MarkupExtensionBracketCharactersAttribute(char openingBracket, char closingBracket)
    {
        OpeningBracket = openingBracket;
        ClosingBracket = closingBracket;
    }

    public char OpeningBracket { get; }
    public char ClosingBracket { get; }
}