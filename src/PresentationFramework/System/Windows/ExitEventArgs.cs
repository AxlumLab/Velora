// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//          This event will be called after Shutdown has been called. 
//
//          The developer will hook this event if they want to take action 
//          when the application exits.
//


namespace System.Windows;

public class ExitEventArgs : EventArgs
{
    internal int _exitCode;

    internal ExitEventArgs(int exitCode)
    {
        _exitCode = exitCode;
    }

    public int ApplicationExitCode
    {
        get => _exitCode;
        set => _exitCode = value;
    }
}