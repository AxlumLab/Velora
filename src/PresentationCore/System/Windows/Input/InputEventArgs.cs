// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class InputEventArgs : RoutedEventArgs
{
    public InputEventArgs(InputDevice inputDevice, int timestamp)
    {
        /* inputDevice parameter being null is valid*/
        /* timestamp parameter is valuetype, need not be checked */
        Device = inputDevice;
        Timestamp = timestamp;
    }

    public InputDevice Device { get; internal set; }

    public int Timestamp { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (InputEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}