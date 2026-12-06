// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of text marker properties
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public abstract class TextMarkerProperties
{
    public abstract double Offset { get; }


    public abstract TextSource TextSource { get; }
}