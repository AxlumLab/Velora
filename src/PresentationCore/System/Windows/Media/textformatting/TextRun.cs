// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of text run
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public abstract class TextRun
{
    public abstract CharacterBufferReference CharacterBufferReference { get; }


    public abstract int Length { get; }


    public abstract TextRunProperties Properties { get; }
}