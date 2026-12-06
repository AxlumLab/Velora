// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Creates ITfThreadMgr instances, the root object of the Text
//              Services Framework.
//
//

using System.Threading;
using MS.Win32;

namespace System.Windows.Input;

internal static class InputProcessorProfilesLoader
{
    internal static UnsafeNativeMethods.ITfInputProcessorProfiles Load()
    {
        Debug.Assert(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA, "Load called on MTA thread!");

        if (UnsafeNativeMethods.TF_CreateInputProcessorProfiles(
                out UnsafeNativeMethods.ITfInputProcessorProfiles obj) == NativeMethods.S_OK) return obj;
        return null;
    }
}