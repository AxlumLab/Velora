// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public sealed class DataGridColumnHeaderAutomationPeer : ButtonBaseAutomationPeer
{
    public DataGridColumnHeaderAutomationPeer(DataGridColumnHeader owner)
        : base(owner)
    {
    }


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.HeaderItem;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    // AutomationControlType.HeaderItem must return IsContentElement false.
    // See http://msdn.microsoft.com/en-us/library/ms742202.aspx
    protected override bool IsContentElementCore()
    {
        return false;
    }
}