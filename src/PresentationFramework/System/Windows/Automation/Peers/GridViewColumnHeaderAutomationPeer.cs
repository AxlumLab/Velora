// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public class GridViewColumnHeaderAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, ITransformProvider
{
    public GridViewColumnHeaderAutomationPeer(GridViewColumnHeader owner)
        : base(owner)
    {
    }

    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var owner = (GridViewColumnHeader)Owner;
        owner.AutomationClick();
    }


    bool ITransformProvider.CanMove => false;

    //Note: CanResize can be false if Max/MinWidth,Height has been added on GridViewColumn/ColumnHeader
    bool ITransformProvider.CanResize => true;
    bool ITransformProvider.CanRotate => false;

    //Note: Don't support Move so far, if users do need this feature to reorder columns, 
    //we can consider to add it later. (One concern is GVCH doesn't support reorder by moving itself)
    void ITransformProvider.Move(double x, double y)
    {
        throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
    }

    void ITransformProvider.Resize(double width, double height)
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);

        if (Owner is GridViewColumnHeader header)
        {
            header.Column?.Width = width;

            header.Height = height;
        }
    }

    void ITransformProvider.Rotate(double degrees)
    {
        throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.HeaderItem;
    }

    // AutomationControlType.HeaderItem must return IsContentElement false.
    // See http://msdn.microsoft.com/en-us/library/ms742202.aspx
    protected override bool IsContentElementCore()
    {
        return false;
    }

    protected override string GetClassNameCore()
    {
        return "GridViewColumnHeader";
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface is PatternInterface.Invoke or PatternInterface.Transform) return this;

        return base.GetPattern(patternInterface);
    }
}