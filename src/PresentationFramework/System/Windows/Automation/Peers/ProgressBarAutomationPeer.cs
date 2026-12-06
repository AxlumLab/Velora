// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public class ProgressBarAutomationPeer : RangeBaseAutomationPeer, IRangeValueProvider
{
    public ProgressBarAutomationPeer(ProgressBar owner) : base(owner)
    {
    }

    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    void IRangeValueProvider.SetValue(double val)
    {
        throw new InvalidOperationException(SR.ProgressBarReadOnly);
    }

    bool IRangeValueProvider.IsReadOnly => true;

    double IRangeValueProvider.LargeChange => double.NaN;

    double IRangeValueProvider.SmallChange => double.NaN;

    protected override string GetClassNameCore()
    {
        return "ProgressBar";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.ProgressBar;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        // Indeterminate ProgressBar should not support RangeValue pattern
        if (patternInterface == PatternInterface.RangeValue && ((ProgressBar)Owner).IsIndeterminate)
            return null;

        return base.GetPattern(patternInterface);
    }
}