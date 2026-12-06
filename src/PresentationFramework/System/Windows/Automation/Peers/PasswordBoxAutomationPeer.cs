// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: The AutomationPeer for PasswordBox.
//

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

public class PasswordBoxAutomationPeer : TextAutomationPeer, IValueProvider
{
    private TextAdaptor _textPattern;

    public PasswordBoxAutomationPeer(PasswordBox owner) : base(owner)
    {
    }

    bool IValueProvider.IsReadOnly => false;

    string IValueProvider.Value
    {
        get
        {
            //  We shouldn't throw InvalidOperationException, return an empty string instead
            if (AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures) throw new InvalidOperationException();

            return string.Empty;
        }
    }

    void IValueProvider.SetValue(string value)
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (PasswordBox)Owner;

        ArgumentNullException.ThrowIfNull(value);

        owner.Password = value;
    }

    protected override string GetClassNameCore()
    {
        return "PasswordBox";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Edit;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;

        if (patternInterface == PatternInterface.Value)
        {
            returnValue = this;
        }
        else if (patternInterface == PatternInterface.Text)
        {
            _textPattern ??= new TextAdaptor(this, ((PasswordBox)Owner).TextContainer);

            returnValue = _textPattern;
        }
        else if (patternInterface == PatternInterface.Scroll)
        {
            var owner = (PasswordBox)Owner;
            if (owner.ScrollViewer != null)
            {
                returnValue = owner.ScrollViewer.CreateAutomationPeer();
                ((AutomationPeer)returnValue).EventsSource = this;
            }
        }
        else
        {
            returnValue = base.GetPattern(patternInterface);
        }

        return returnValue;
    }

    protected override bool IsPasswordCore()
    {
        return true;
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseValuePropertyChangedEvent(string oldValue, string newValue)
    {
        if (oldValue != newValue) RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseIsReadOnlyPropertyChangedEvent(bool oldValue, bool newValue)
    {
        if (oldValue != newValue)
            RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, oldValue, newValue);
    }

    internal override List<AutomationPeer> GetAutomationPeersFromRange(ITextPointer start, ITextPointer end)
    {
        return new List<AutomationPeer>();
    }
}