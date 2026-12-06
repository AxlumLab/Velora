// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

public class DataGridColumnHeaderItemAutomationPeer : ItemAutomationPeer,
    IInvokeProvider, IScrollItemProvider, ITransformProvider, IVirtualizedItemProvider
{
    public DataGridColumnHeaderItemAutomationPeer(object item, DataGridColumn column,
        DataGridColumnHeadersPresenterAutomationPeer peer)
        : base(item, peer)
    {
        Column = column;
    }


    internal override bool AncestorsInvalid
    {
        get => base.AncestorsInvalid;
        set
        {
            base.AncestorsInvalid = value;
            if (value)
                return;
            AutomationPeer wrapperPeer = OwningColumnHeaderPeer;
            wrapperPeer?.AncestorsInvalid = false;
        }
    }

    internal DataGridColumnHeader OwningHeader => GetWrapper() as DataGridColumnHeader;

    internal DataGrid OwningDataGrid => Column.DataGridOwner;

    internal DataGridColumn Column { get; }

    internal DataGridColumnHeaderAutomationPeer OwningColumnHeaderPeer =>
        GetWrapperPeer() as DataGridColumnHeaderAutomationPeer;

    void IInvokeProvider.Invoke()
    {
        if (GetWrapperPeer() is UIElementAutomationPeer wrapperPeer)
            ((DataGridColumnHeader)wrapperPeer.Owner).Invoke();
        else
            ThrowElementNotAvailableException();
    }


    void IScrollItemProvider.ScrollIntoView()
    {
        if (Column != null && OwningDataGrid != null) OwningDataGrid.ScrollIntoView(null, Column);
    }


    bool ITransformProvider.CanMove => false;

    bool ITransformProvider.CanResize
    {
        get
        {
            if (Column != null)
                return Column.CanUserResize;
            return false;
        }
    }

    bool ITransformProvider.CanRotate => false;

    void ITransformProvider.Move(double x, double y)
    {
        throw new InvalidOperationException(SR.DataGridColumnHeaderItemAutomationPeer_Unsupported);
    }

    void ITransformProvider.Resize(double width, double height)
    {
        if (OwningDataGrid != null && Column.CanUserResize)
            Column.Width = new DataGridLength(width);
        else
            throw new InvalidOperationException(SR.DataGridColumnHeaderItemAutomationPeer_Unresizable);
    }

    void ITransformProvider.Rotate(double degrees)
    {
        throw new InvalidOperationException(SR.DataGridColumnHeaderItemAutomationPeer_Unsupported);
    }


    void IVirtualizedItemProvider.Realize()
    {
        if (OwningDataGrid != null)
            OwningDataGrid.ScrollIntoView(null, Column);
    }


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.HeaderItem;
    }

    protected override string GetClassNameCore()
    {
        var wrapperPeer = GetWrapperPeer();
        if (wrapperPeer != null) return wrapperPeer.GetClassName();

        ThrowElementNotAvailableException();
        return string.Empty;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        switch (patternInterface)
        {
            case PatternInterface.Invoke:
            {
                if (Column != null && Column.CanUserSort) return this;

                break;
            }

            case PatternInterface.ScrollItem:
            {
                if (Column != null) return this;
                break;
            }

            case PatternInterface.Transform:
            {
                if (Column != null && Column.CanUserResize) return this;

                break;
            }
            case PatternInterface.VirtualizedItem:
            {
                if (Column != null) return this;

                break;
            }
        }

        return null;
    }

    // AutomationControlType.HeaderItem must return IsContentElement false.
    // See http://msdn.microsoft.com/en-us/library/ms742202.aspx
    protected override bool IsContentElementCore()
    {
        return false;
    }
}