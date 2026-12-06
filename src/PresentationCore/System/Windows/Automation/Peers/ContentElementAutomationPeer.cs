// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Automation element for ContentElements
//

using System.Windows.Input;
using MS.Internal.Automation;
// AccessKeyManager
// SR

namespace System.Windows.Automation.Peers;

public class ContentElementAutomationPeer : AutomationPeer
{
    private SynchronizedInputAdaptor _synchronizedInputPattern;

    public ContentElementAutomationPeer(ContentElement owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Owner = owner;
    }

    public ContentElement Owner { get; }

    public static AutomationPeer CreatePeerForElement(ContentElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.CreateAutomationPeer();
    }

    public static AutomationPeer FromElement(ContentElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetAutomationPeer();
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        return null;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        //Support synchronized input
        if (patternInterface == PatternInterface.SynchronizedInput)
        {
            // Adaptor object is used here to avoid loading UIA assemblies in non-UIA scenarios.
            _synchronizedInputPattern ??= new SynchronizedInputAdaptor(Owner);
            return _synchronizedInputPattern;
        }

        return null;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetAutomationIdCore()
    {
        return AutomationProperties.GetAutomationId(Owner);
    }

    protected override string GetNameCore()
    {
        return AutomationProperties.GetName(Owner);
    }

    protected override string GetHelpTextCore()
    {
        return AutomationProperties.GetHelpText(Owner);
    }

    protected override Rect GetBoundingRectangleCore()
    {
        return Rect.Empty;
    }

    protected override bool IsOffscreenCore()
    {
        var behavior = AutomationProperties.GetIsOffscreenBehavior(Owner);

        return behavior switch
        {
            IsOffscreenBehavior.Onscreen => false,
            _ => true
        };
    }

    protected override AutomationOrientation GetOrientationCore()
    {
        return AutomationOrientation.None;
    }

    protected override string GetItemTypeCore()
    {
        return string.Empty;
    }

    protected override string GetClassNameCore()
    {
        return string.Empty;
    }

    protected override string GetItemStatusCore()
    {
        return string.Empty;
    }

    protected override bool IsRequiredForFormCore()
    {
        return false;
    }

    protected override bool IsKeyboardFocusableCore()
    {
        return Keyboard.IsFocusable(Owner);
    }

    protected override bool HasKeyboardFocusCore()
    {
        return Owner.IsKeyboardFocused;
    }

    protected override bool IsEnabledCore()
    {
        return Owner.IsEnabled;
    }

    protected override bool IsDialogCore()
    {
        return AutomationProperties.GetIsDialog(Owner);
    }

    protected override bool IsPasswordCore()
    {
        return false;
    }

    protected override bool IsContentElementCore()
    {
        return true;
    }

    protected override bool IsControlElementCore()
    {
        return false;
    }

    protected override AutomationPeer GetLabeledByCore()
    {
        return null;
    }

    protected override string GetAcceleratorKeyCore()
    {
        return string.Empty;
    }

    protected override string GetAccessKeyCore()
    {
        return AccessKeyManager.InternalGetAccessKeyCharacter(Owner);
    }

    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        return AutomationProperties.GetLiveSetting(Owner);
    }

    protected override int GetPositionInSetCore()
    {
        return AutomationProperties.GetPositionInSet(Owner);
    }

    protected override int GetSizeOfSetCore()
    {
        return AutomationProperties.GetSizeOfSet(Owner);
    }

    protected override AutomationHeadingLevel GetHeadingLevelCore()
    {
        return AutomationProperties.GetHeadingLevel(Owner);
    }

    protected override Point GetClickablePointCore()
    {
        return new Point(double.NaN, double.NaN);
    }

    protected override void SetFocusCore()
    {
        if (!Owner.Focus())
            throw new InvalidOperationException(SR.SetFocusFailed);
    }

    internal override Rect GetVisibleBoundingRectCore()
    {
        return GetBoundingRectangle();
    }
}