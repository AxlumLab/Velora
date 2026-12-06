// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal class InputReportEventArgs : InputEventArgs
{
    public InputReportEventArgs(InputDevice inputDevice,
        InputReport report) : base(inputDevice, report != null ? report.Timestamp : -1)
    {
        ArgumentNullException.ThrowIfNull(report);

        Report = report;
    }

    public InputReport Report { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (InputReportEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}