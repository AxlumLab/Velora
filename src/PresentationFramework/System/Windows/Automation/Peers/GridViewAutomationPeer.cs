// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

public class GridViewAutomationPeer : IViewAutomationPeer, ITableProvider
{
    private readonly ListView _listview;


    private readonly GridView _owner;

    private int _oldColumnsCount;

    //Store the old items/columns count, this is used for firing RowCount changed event in IGridProvider
    private int _oldItemsCount;

    public GridViewAutomationPeer(GridView owner, ListView listview)
    {
        Invariant.Assert(owner != null);
        Invariant.Assert(listview != null);
        _owner = owner;
        _listview = listview;

        //Remember the items/columns count when GVAP is created, this is used for firing RowCount/ColumnCount changed event
        _oldItemsCount = _listview.Items.Count;
        _oldColumnsCount = _owner.Columns.Count;

        ((INotifyCollectionChanged)_owner.Columns).CollectionChanged += OnColumnCollectionChanged;
    }


    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders()
    {
        if (_owner.HeaderRowPresenter != null)
        {
            List<IRawElementProviderSimple> array = new(_owner.HeaderRowPresenter.ActualColumnHeaders.Count);

            if (UIElementAutomationPeer.FromElement(_listview) is ListViewAutomationPeer lvpeer)
                foreach (UIElement e in _owner.HeaderRowPresenter.ActualColumnHeaders)
                {
                    var peer = UIElementAutomationPeer.CreatePeerForElement(e);
                    if (peer != null) array.Add(ElementProxy.StaticWrap(peer, lvpeer));
                }

            return [.. array];
        }

        return [];
    }

    IRawElementProviderSimple[] ITableProvider.GetRowHeaders()
    {
        //If there are no row headers, return an empty array
        return [];
    }


    int IGridProvider.ColumnCount
    {
        get
        {
            if (_owner.HeaderRowPresenter != null) return _owner.HeaderRowPresenter.ActualColumnHeaders.Count;
            return _owner.Columns.Count;
        }
    }

    int IGridProvider.RowCount => _listview.Items.Count;

    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, ((IGridProvider)this).RowCount);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, ((IGridProvider)this).ColumnCount);

        //If item is virtualized, try to de-virtualize it
        if (_listview.ItemContainerGenerator.ContainerFromIndex(row) is not ListViewItem lvi)
        {
            var itemsHost = _listview.ItemsHost as VirtualizingPanel;
            itemsHost?.BringIndexIntoView(row);

            lvi = _listview.ItemContainerGenerator.ContainerFromIndex(row) as ListViewItem;

            if (lvi != null)
                //Must call Invoke here to force run the render process
                _listview.Dispatcher.Invoke(
                    DispatcherPriority.Loaded,
                    (DispatcherOperationCallback)delegate { return null; },
                    null);
        }

        //lvi is null, it is virtualized, so we can't return its cell
        if (lvi != null)
        {
            var lvpeer = UIElementAutomationPeer.FromElement(_listview);
            if (lvpeer != null)
            {
                var peer = UIElementAutomationPeer.FromElement(lvi);
                if (peer != null)
                {
                    // use the GridViewItemAutomationPeer, if available
                    var eventSource = peer.EventsSource;
                    if (eventSource != null) peer = eventSource;

                    var columns = peer.GetChildren();
                    if (columns.Count > column) return ElementProxy.StaticWrap(columns[column], lvpeer);
                }
            }
        }

        return null;
    }

    AutomationControlType IViewAutomationPeer.GetAutomationControlType()
    {
        return AutomationControlType.DataGrid;
    }

    object IViewAutomationPeer.GetPattern(PatternInterface patternInterface)
    {
        object ret = null;
        switch (patternInterface)
        {
            case PatternInterface.Grid:
            case PatternInterface.Table:
                ret = this;
                break;
        }

        return ret;
    }

    List<AutomationPeer> IViewAutomationPeer.GetChildren(List<AutomationPeer> children)
    {
        //Add GridViewHeaderRowPresenter as the first child of ListView
        if (_owner.HeaderRowPresenter != null)
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(_owner.HeaderRowPresenter);
            if (peer != null)
            {
                //If children is null, we still need to create an empty list to insert HeaderRowPresenter
                children ??= new List<AutomationPeer>();

                children.Insert(0, peer);
            }
        }

        return children;
    }

    ItemAutomationPeer IViewAutomationPeer.CreateItemAutomationPeer(object item)
    {
        var lvAP = UIElementAutomationPeer.FromElement(_listview) as ListViewAutomationPeer;
        return new GridViewItemAutomationPeer(item, lvAP);
    }

    void IViewAutomationPeer.ItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        if (UIElementAutomationPeer.FromElement(_listview) is ListViewAutomationPeer peer)
        {
            if (_oldItemsCount != _listview.Items.Count)
                peer.RaisePropertyChangedEvent(GridPatternIdentifiers.RowCountProperty, _oldItemsCount,
                    _listview.Items.Count);
            _oldItemsCount = _listview.Items.Count;
        }
    }

    //Called when the view is detached from the listview
    // Note: see bug 1555137 for details.
    // Never inline, as we don't want to unnecessarily link the
    // automation DLL via the ITableProvider, IGridProvider interface type initialization.
    [MethodImpl(MethodImplOptions.NoInlining)]
    void IViewAutomationPeer.ViewDetached()
    {
        ((INotifyCollectionChanged)_owner.Columns).CollectionChanged -= OnColumnCollectionChanged;
    }


    private void OnColumnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (_oldColumnsCount != _owner.Columns.Count)
        {
            var peer = UIElementAutomationPeer.FromElement(_listview) as ListViewAutomationPeer;
            Invariant.Assert(peer != null);
            peer?.RaisePropertyChangedEvent(GridPatternIdentifiers.ColumnCountProperty, _oldColumnsCount,
                _owner.Columns.Count);
        }

        _oldColumnsCount = _owner.Columns.Count;

        var lvPeer = UIElementAutomationPeer.FromElement(_listview);
        if (lvPeer != null)
        {
            var list = lvPeer.GetChildren();
            if (list != null)
                foreach (var peer in list)
                    peer.InvalidatePeer();
        }
    }


    internal static Visual FindVisualByType(Visual parent, Type type)
    {
        if (parent != null)
        {
            var count = parent.InternalVisualChildrenCount;
            for (var i = 0; i < count; i++)
            {
                var visual = parent.InternalGetVisualChild(i);
                if (!type.IsInstanceOfType(visual)) visual = FindVisualByType(visual, type);

                if (visual != null) return visual;
            }
        }

        return null;
    }
}