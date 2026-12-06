// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Automation.Peers;

public class GridViewCellAutomationPeer : FrameworkElementAutomationPeer, ITableItemProvider
{
    private readonly ListViewAutomationPeer _listviewAP;

    internal GridViewCellAutomationPeer(ContentPresenter owner, ListViewAutomationPeer parent)
        : base(owner)
    {
        Invariant.Assert(parent != null);
        _listviewAP = parent;
    }

    internal GridViewCellAutomationPeer(TextBlock owner, ListViewAutomationPeer parent)
        : base(owner)
    {
        Invariant.Assert(parent != null);
        _listviewAP = parent;
    }

    internal int Column { get; set; }

    internal int Row { get; set; }


    IRawElementProviderSimple[] ITableItemProvider.GetRowHeaderItems()
    {
        //If there are no row headers, return an empty array 
        return [];
    }

    IRawElementProviderSimple[] ITableItemProvider.GetColumnHeaderItems()
    {
        if (_listviewAP.Owner is ListView listview && listview.View is GridView)
        {
            var gridview = listview.View as GridView;
            if (gridview.HeaderRowPresenter != null && gridview.HeaderRowPresenter.ActualColumnHeaders.Count > Column)
            {
                var header = gridview.HeaderRowPresenter.ActualColumnHeaders[Column];
                var peer = FromElement(header);
                if (peer != null) return [ProviderFromPeer(peer)];
            }
        }

        return [];
    }


    int IGridItemProvider.Row => Row;
    int IGridItemProvider.Column => Column;
    int IGridItemProvider.RowSpan => 1;
    int IGridItemProvider.ColumnSpan => 1;
    IRawElementProviderSimple IGridItemProvider.ContainingGrid => ProviderFromPeer(_listviewAP);

    protected override string GetClassNameCore()
    {
        return Owner.GetType().Name;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        if (Owner is TextBlock) return AutomationControlType.Text;

        return AutomationControlType.Custom;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface is PatternInterface.GridItem or PatternInterface.TableItem) return this;

        return base.GetPattern(patternInterface);
    }

    protected override bool IsControlElementCore()
    {
        var includeInvisibleItems = IncludeInvisibleElementsInControlView;
        if (Owner is TextBlock)
            // We only want this peer to show up in the Control view if it is visible
            // For compat we allow falling back to legacy behavior (returning true always)
            // based on AppContext flags, IncludeInvisibleElementsInControlView evaluates them.
            return includeInvisibleItems || Owner.IsVisible;

        var children = GetChildrenAutomationPeer(Owner, includeInvisibleItems);
        return children != null && children.Count >= 1;
    }


    private List<AutomationPeer> GetChildrenAutomationPeer(Visual parent, bool includeInvisibleItems)
    {
        Invariant.Assert(parent != null);

        List<AutomationPeer> children = null;

        iterate(parent, includeInvisibleItems,
            delegate(AutomationPeer peer)
            {
                children ??= new List<AutomationPeer>();

                children.Add(peer);
                return false;
            });

        return children;
    }

    //
    private static bool iterate(Visual parent, bool includeInvisibleItems, IteratorCallback callback)
    {
        var done = false;

        AutomationPeer peer = null;

        var count = parent.InternalVisualChildrenCount;
        for (var i = 0; i < count && !done; i++)
        {
            var child = parent.InternalGetVisualChild(i);
            if (child != null
                && child.CheckFlagsAnd(VisualFlags.IsUIElement)
                && (includeInvisibleItems || ((UIElement)child).IsVisible)
                && (peer = CreatePeerForElement((UIElement)child)) != null)
                done = callback(peer);
            else
                done = iterate(child, includeInvisibleItems, callback);
        }

        return done;
    }

    private delegate bool IteratorCallback(AutomationPeer peer);
}