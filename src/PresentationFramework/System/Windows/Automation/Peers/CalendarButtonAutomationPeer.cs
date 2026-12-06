// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public sealed class CalendarButtonAutomationPeer : FrameworkElementAutomationPeer
{
    public CalendarButtonAutomationPeer(Button owner)
        : base(owner)
    {
    }


    private bool IsDayButton => Owner is CalendarDayButton;


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Button;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return IsDayButton
            ? SR.CalendarAutomationPeer_DayButtonLocalizedControlType
            : SR.CalendarAutomationPeer_CalendarButtonLocalizedControlType;
    }
}