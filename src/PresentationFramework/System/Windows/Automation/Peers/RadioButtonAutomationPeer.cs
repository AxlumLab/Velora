// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using MS.Internal.KnownBoxes;

namespace System.Windows.Automation.Peers;

public class RadioButtonAutomationPeer : ToggleButtonAutomationPeer, ISelectionItemProvider
{
    public RadioButtonAutomationPeer(RadioButton owner) : base(owner)
    {
    }

    void ISelectionItemProvider.Select()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        ((RadioButton)Owner).SetCurrentValueInternal(RadioButton.IsCheckedProperty, BooleanBoxes.TrueBox);
    }


    void ISelectionItemProvider.AddToSelection()
    {
        if (((RadioButton)Owner).IsChecked != true)
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
    }


    void ISelectionItemProvider.RemoveFromSelection()
    {
        // If RadioButton is checked - RemoveFromSelection is invalid operation
        if (((RadioButton)Owner).IsChecked == true)
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
    }


    bool ISelectionItemProvider.IsSelected => ((RadioButton)Owner).IsChecked == true;


    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => null;

    protected override string GetClassNameCore()
    {
        return "RadioButton";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.RadioButton;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem) return this;

        if (patternInterface == PatternInterface.SynchronizedInput) return base.GetPattern(patternInterface);

        return null;
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal override void RaiseToggleStatePropertyChangedEvent(bool? oldValue, bool? newValue)
    {
        RaisePropertyChangedEvent(
            SelectionItemPatternIdentifiers.IsSelectedProperty,
            oldValue == true,
            newValue == true);
    }
}