// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Defines an Enum type which is used by InkCanvas' Clipboard supports.
//
// Features:
//

namespace System.Windows.Controls;

public enum InkCanvasClipboardFormat
{
    InkSerializedFormat = 0,
    Text,
    Xaml
}