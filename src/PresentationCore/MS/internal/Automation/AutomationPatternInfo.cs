// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: class containing information about an automation property

using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace MS.Internal.Automation;

// struct containing information about an automation pattern
internal delegate object WrapObject(AutomationPeer peer, object iface, IntPtr hwnd);

internal class AutomationPatternInfo
{
    internal AutomationPatternInfo(
        AutomationPattern id,
        WrapObject wcpWrapper)
    {
        ID = id;
        WcpWrapper = wcpWrapper;
    }


    internal AutomationPattern ID { get; }

    internal WrapObject WcpWrapper { get; }
}