// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

internal interface ISealable
{
    bool CanSeal { get; }

    bool IsSealed { get; }

    void Seal();
}