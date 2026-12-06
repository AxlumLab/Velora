// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class QueryCursorEventArgs : MouseEventArgs
{
    private Cursor _cursor;

    public QueryCursorEventArgs(MouseDevice mouse, int timestamp) : base(mouse, timestamp)
    {
    }

    public QueryCursorEventArgs(MouseDevice mouse, int timestamp, StylusDevice stylusDevice) : base(mouse, timestamp,
        stylusDevice)
    {
    }

    public Cursor Cursor
    {
        get => _cursor;
        set => _cursor = value ?? Cursors.None;
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (QueryCursorEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}