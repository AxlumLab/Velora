// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public class RangeBaseAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
    public RangeBaseAutomationPeer(RangeBase owner) : base(owner)
    {
    }

    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    void IRangeValueProvider.SetValue(double val)
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        SetValueCore(val);
    }


    double IRangeValueProvider.Value => ((RangeBase)Owner).Value;

    bool IRangeValueProvider.IsReadOnly => !IsEnabled();

    double IRangeValueProvider.Maximum => ((RangeBase)Owner).Maximum;

    double IRangeValueProvider.Minimum => ((RangeBase)Owner).Minimum;

    double IRangeValueProvider.LargeChange => ((RangeBase)Owner).LargeChange;

    double IRangeValueProvider.SmallChange => ((RangeBase)Owner).SmallChange;

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue)
            return this;
        return base.GetPattern(patternInterface);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseMinimumPropertyChangedEvent(double oldValue, double newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MinimumProperty, oldValue, newValue);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseMaximumPropertyChangedEvent(double oldValue, double newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MaximumProperty, oldValue, newValue);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseValuePropertyChangedEvent(double oldValue, double newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    internal virtual void SetValueCore(double val)
    {
        var owner = (RangeBase)Owner;
        ArgumentOutOfRangeException.ThrowIfLessThan(val, owner.Minimum);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(val, owner.Maximum);

        owner.Value = val;
    }
}