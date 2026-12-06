// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Xaml;

public interface IXamlLineInfoConsumer
{
    bool ShouldProvideLineInfo { get; }
    void SetLineInfo(int lineNumber, int linePosition);
}