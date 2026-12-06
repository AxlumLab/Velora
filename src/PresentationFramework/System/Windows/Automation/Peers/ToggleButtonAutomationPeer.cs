// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public class ToggleButtonAutomationPeer : ButtonBaseAutomationPeer, IToggleProvider
{
    public ToggleButtonAutomationPeer(ToggleButton owner) : base(owner)
    {
    }

    void IToggleProvider.Toggle()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (ToggleButton)Owner;
        owner.OnToggle();
    }

    ToggleState IToggleProvider.ToggleState
    {
        get
        {
            var owner = (ToggleButton)Owner;
            return ConvertToToggleState(owner.IsChecked);
        }
    }

    protected override string GetClassNameCore()
    {
        return "Button";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Button;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Toggle) return this;

        return base.GetPattern(patternInterface);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal virtual void RaiseToggleStatePropertyChangedEvent(bool? oldValue, bool? newValue)
    {
        if (oldValue != newValue)
            RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty, ConvertToToggleState(oldValue),
                ConvertToToggleState(newValue));
    }

    private static ToggleState ConvertToToggleState(bool? value)
    {
        return value switch
        {
            true => ToggleState.On,
            false => ToggleState.Off,
            _ => ToggleState.Indeterminate
        };
    }
}