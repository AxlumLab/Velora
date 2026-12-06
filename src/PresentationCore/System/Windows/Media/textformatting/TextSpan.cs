// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  A simple pairing of an object of type T and a run length
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public class TextSpan<T>
{
    public TextSpan(
        int length,
        T value
    )
    {
        Length = length;
        Value = value;
    }


    public int Length { get; }


    public T Value { get; }
}