// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implements Avalon CursorInteropHelper class, which helps
//              interop b/w Cursor handles and Avalon Cursor objects.
//
//
// 06/30/05     jdmack      Created

using System.Runtime.InteropServices;
using System.Windows.Input;

namespace System.Windows.Interop;

public static class CursorInteropHelper
{
    public static Cursor Create(SafeHandle cursorHandle)
    {
        return CriticalCreate(cursorHandle);
    }


    internal static Cursor CriticalCreate(SafeHandle cursorHandle)
    {
        return new Cursor(cursorHandle);
    }
}