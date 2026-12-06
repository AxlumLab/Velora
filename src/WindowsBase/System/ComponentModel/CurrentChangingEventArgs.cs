// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.ComponentModel;

public class CurrentChangingEventArgs : EventArgs
{
    private bool _cancel;

    public CurrentChangingEventArgs()
    {
        Initialize(true);
    }

    public CurrentChangingEventArgs(bool isCancelable)
    {
        Initialize(isCancelable);
    }


    public bool IsCancelable { get; private set; }

    public bool Cancel
    {
        get => _cancel;
        set
        {
            if (IsCancelable)
                _cancel = value;
            else if (value) throw new InvalidOperationException(SR.CurrentChangingCannotBeCanceled);
        }
    }

    private void Initialize(bool isCancelable)
    {
        IsCancelable = isCancelable;
    }
}

public delegate void CurrentChangingEventHandler(object sender, CurrentChangingEventArgs e);