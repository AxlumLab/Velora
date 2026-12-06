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

public abstract class TextModifier : TextRun
{
    public sealed override CharacterBufferReference CharacterBufferReference => new();

    public abstract bool HasDirectionalEmbedding { get; }

    public abstract FlowDirection FlowDirection { get; }

    public abstract TextRunProperties ModifyProperties(TextRunProperties properties);
}