// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//          This event is fired when the application starts  - once that application�s Run() 
//          method has been called. 
//
//          The developer will typically hook this event if they want to take action at startup time 
//

using MS.Internal;

namespace System.Windows;

public class StartupEventArgs : EventArgs
{
    private string[] _args;

    internal StartupEventArgs()
    {
        PerformDefaultAction = true;
    }


    public string[] Args
    {
        get
        {
            _args ??= GetCmdLineArgs();
            return _args;
        }
    }

    internal bool PerformDefaultAction { get; set; }


    private string[] GetCmdLineArgs()
    {
        var args = Environment.GetCommandLineArgs();
        Invariant.Assert(args.Length >= 1);

        var newLength = args.Length - 1;
        newLength = newLength >= 0 ? newLength : 0;

        var retValue = new string[newLength];

        for (var i = 1; i < args.Length; i++) retValue[i - 1] = args[i];

        return retValue;
    }
}