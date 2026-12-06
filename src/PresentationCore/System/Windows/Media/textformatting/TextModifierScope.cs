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

internal sealed class TextModifierScope
{
    internal TextModifierScope(TextModifierScope parentScope, TextModifier modifier, int cp)
    {
        ParentScope = parentScope;
        TextModifier = modifier;
        TextSourceCharacterIndex = cp;
    }

    public TextModifierScope ParentScope { get; private set; }

    public TextModifier TextModifier { get; }

    public int TextSourceCharacterIndex { get; }

    internal TextRunProperties ModifyProperties(TextRunProperties properties)
    {
        for (var scope = this; scope != null; scope = scope.ParentScope)
            properties = scope.TextModifier.ModifyProperties(properties);
        return properties;
    }

    internal TextModifierScope CloneStack()
    {
        TextModifierScope top = new(null, TextModifier, TextSourceCharacterIndex);
        var scope = top;

        for (var source = ParentScope; source != null; source = source.ParentScope)
        {
            scope.ParentScope = new TextModifierScope(null, source.TextModifier, source.TextSourceCharacterIndex);
            scope = scope.ParentScope;
        }

        return top;
    }
}