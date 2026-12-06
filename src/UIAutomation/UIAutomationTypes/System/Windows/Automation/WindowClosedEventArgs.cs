// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: WindowClosedEventArgs event args class

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal sealed class WindowClosedEventArgs  : AutomationEventArgs
#else
public sealed class WindowClosedEventArgs : AutomationEventArgs
#endif
{
    private readonly int[] _runtimeId;


    public WindowClosedEventArgs(int[] runtimeId)
        : base(WindowPatternIdentifiers.WindowClosedEvent)
    {
        ArgumentNullException.ThrowIfNull(runtimeId);
        _runtimeId = (int[])runtimeId.Clone();
    }


    public int[] GetRuntimeId()
    {
        return (int[])_runtimeId.Clone();
    }
}