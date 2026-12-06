// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls.Primitives;

public class DataGridRowsPresenter : VirtualizingStackPanel
{
    private DataGrid _owner;

    internal Size AvailableSize { get; private set; }


    internal DataGrid Owner
    {
        get
        {
            _owner ??= ItemsControl.GetItemsOwner(this) as DataGrid;

            return _owner;
        }
    }

    internal void InternalBringIndexIntoView(int index)
    {
        BringIndexIntoView(index);
    }

    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);

        if (newIsItemsHost)
        {
            var dataGrid = Owner;
            if (dataGrid != null)
                // ItemsHost should be the "root" element which has
                // IsItemsHost = true on it.  In the case of grouping,
                // IsItemsHost is true on all panels which are generating
                // content.  Thus, we care only about the panel which
                // is generating content for the ItemsControl.
                if (dataGrid.ItemContainerGenerator is IItemContainerGenerator generator &&
                    generator == generator.GetItemContainerGeneratorForPanel(this))
                    dataGrid.InternalItemsHost = this;
        }
        else
        {
            // No longer the items host, clear out the property on the DataGrid
            if (_owner != null && _owner.InternalItemsHost == this) _owner.InternalItemsHost = null;

            _owner = null;
        }
    }

    protected override void OnViewportSizeChanged(Size oldViewportSize, Size newViewportSize)
    {
        var dataGrid = Owner;
        if (dataGrid != null)
        {
            var scrollContentPresenter = dataGrid.InternalScrollContentPresenter;
            if (scrollContentPresenter == null || scrollContentPresenter.CanContentScroll)
                dataGrid.OnViewportSizeChanged(oldViewportSize, newViewportSize);
        }
    }


    protected override Size MeasureOverride(Size constraint)
    {
        AvailableSize = constraint;
        return base.MeasureOverride(constraint);
    }


    protected override void OnCleanUpVirtualizedItem(CleanUpVirtualizedItemEventArgs e)
    {
        base.OnCleanUpVirtualizedItem(e);

        if (e.UIElement != null &&
            Validation.GetHasError(e.UIElement))
            e.Cancel = true;
    }
}