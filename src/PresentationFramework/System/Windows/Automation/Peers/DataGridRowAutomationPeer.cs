// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

public sealed class DataGridRowAutomationPeer : FrameworkElementAutomationPeer
{
    public DataGridRowAutomationPeer(DataGridRow owner)
        : base(owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
    }


    internal AutomationPeer RowHeaderAutomationPeer
    {
        get
        {
            var dataGridRowHeader = OwningDataGridRow.RowHeader;
            if (dataGridRowHeader != null) return CreatePeerForElement(dataGridRowHeader);

            return null;
        }
    }

    private AutomationPeer DetailsPresenterAutomationPeer
    {
        get
        {
            var dataGridDetailsPresenter = OwningDataGridRow.DetailsPresenter;
            if (dataGridDetailsPresenter != null) return CreatePeerForElement(dataGridDetailsPresenter);

            return null;
        }
    }

    private DataGridRow OwningDataGridRow => (DataGridRow)Owner;


    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.DataItem;
    }

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        // see whether the DataGridRow uses the standard control template
        var cellsPresenter = OwningDataGridRow.CellsPresenter;
        if (cellsPresenter != null && cellsPresenter.ItemsHost != null)
        {
            // this is the normal case
            List<AutomationPeer> children = new(3);

            // Step 1: Add row header if exists
            var dataGridRowHeaderAutomationPeer = RowHeaderAutomationPeer;
            if (dataGridRowHeaderAutomationPeer != null) children.Add(dataGridRowHeaderAutomationPeer);

            // Step 2: Add all cells
            if (EventsSource is DataGridItemAutomationPeer itemPeer) children.AddRange(itemPeer.GetCellItemPeers());

            // Step 3: Add DetailsPresenter last if exists
            var dataGridDetailsPresenterAutomationPeer = DetailsPresenterAutomationPeer;
            if (dataGridDetailsPresenterAutomationPeer != null) children.Add(dataGridDetailsPresenterAutomationPeer);

            return children;
        }

        // in the unusual case where the app uses a non-standard control template
        // for the DataGridRow, fall back to the base implementation
        return base.GetChildrenCore();
    }
}