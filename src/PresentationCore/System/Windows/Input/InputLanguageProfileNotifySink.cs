// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: The source of the input language of the thread.
//
//

using MS.Win32;

namespace System.Windows.Input;

internal class InputLanguageProfileNotifySink : UnsafeNativeMethods.ITfLanguageProfileNotifySink
{
    // the owner of this sink.
    private readonly InputLanguageSource _target;

    internal InputLanguageProfileNotifySink(InputLanguageSource target)
    {
        _target = target;
    }


    public void OnLanguageChange(short langid, out bool accept)
    {
        accept = _target.OnLanguageChange(langid);
    }

    public void OnLanguageChanged()
    {
        _target.OnLanguageChanged();
    }
}