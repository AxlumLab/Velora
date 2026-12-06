// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Interop;

public interface IWin32Window
{
    IntPtr Handle { get; }
}