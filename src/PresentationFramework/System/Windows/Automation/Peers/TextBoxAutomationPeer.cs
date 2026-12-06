// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

public class TextBoxAutomationPeer : TextAutomationPeer, IValueProvider
{
    private TextAdaptor _textPattern;

    public TextBoxAutomationPeer(TextBox owner) : base(owner)
    {
        _textPattern = new TextAdaptor(this, owner.TextContainer);
    }

    bool IValueProvider.IsReadOnly
    {
        get
        {
            var owner = (TextBox)Owner;
            return owner.IsReadOnly;
        }
    }

    string IValueProvider.Value
    {
        get
        {
            var owner = (TextBox)Owner;
            return owner.Text;
        }
    }

    void IValueProvider.SetValue(string value)
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (TextBox)Owner;

        if (owner.IsReadOnly) throw new ElementNotEnabledException();
        ArgumentNullException.ThrowIfNull(value);

        owner.Text = value;
    }

    protected override string GetClassNameCore()
    {
        return "TextBox";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Edit;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;

        if (patternInterface == PatternInterface.Value)
            returnValue = this;

        if (patternInterface == PatternInterface.Text)
        {
            _textPattern ??= new TextAdaptor(this, ((TextBoxBase)Owner).TextContainer);

            return _textPattern;
        }

        if (patternInterface == PatternInterface.Scroll)
        {
            var owner = (TextBox)Owner;
            if (owner.ScrollViewer != null)
            {
                returnValue = owner.ScrollViewer.CreateAutomationPeer();
                ((AutomationPeer)returnValue).EventsSource = this;
            }
        }

        if (patternInterface == PatternInterface.SynchronizedInput) returnValue = base.GetPattern(patternInterface);
        return returnValue;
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