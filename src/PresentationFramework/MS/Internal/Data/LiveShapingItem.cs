// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A proxy for a source item, used in live shaping.
//

using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace MS.Internal.Data;

internal class LiveShapingItem : DependencyObject
{
    private static readonly DependencyProperty StartingIndexProperty =
        DependencyProperty.Register("StartingIndex", typeof(int), typeof(LiveShapingItem));

    private static readonly DependencyProperty ParentGroupsProperty =
        DependencyProperty.Register("ParentGroups", typeof(object), typeof(LiveShapingItem));

    private PrivateFlags _flags;

    internal LiveShapingItem(object item, LiveShapingList list, bool filtered = false, LiveShapingBlock block = null,
        bool oneTime = false)
    {
        Block = block;

        list.InitializeItem(this, item, filtered, oneTime);

        ForwardChanges = !oneTime;
    }

    internal object Item { get; set; }

    internal LiveShapingBlock Block { get; set; }

    private LiveShapingList List => Block.List;

    internal bool IsSortDirty
    {
        get => TestFlag(PrivateFlags.IsSortDirty);
        set => ChangeFlag(PrivateFlags.IsSortDirty, value);
    }

    internal bool IsSortPendingClean
    {
        get => TestFlag(PrivateFlags.IsSortPendingClean);
        set => ChangeFlag(PrivateFlags.IsSortPendingClean, value);
    }

    internal bool IsFilterDirty
    {
        get => TestFlag(PrivateFlags.IsFilterDirty);
        set => ChangeFlag(PrivateFlags.IsFilterDirty, value);
    }

    internal bool IsGroupDirty
    {
        get => TestFlag(PrivateFlags.IsGroupDirty);
        set => ChangeFlag(PrivateFlags.IsGroupDirty, value);
    }

    internal bool FailsFilter
    {
        get => TestFlag(PrivateFlags.FailsFilter);
        set => ChangeFlag(PrivateFlags.FailsFilter, value);
    }

    internal bool ForwardChanges
    {
        get => TestFlag(PrivateFlags.ForwardChanges);
        set => ChangeFlag(PrivateFlags.ForwardChanges, value);
    }

    internal bool IsDeleted
    {
        get => TestFlag(PrivateFlags.IsDeleted);
        set => ChangeFlag(PrivateFlags.IsDeleted, value);
    }

    internal int StartingIndex
    {
        get => (int)GetValue(StartingIndexProperty);
        set => SetValue(StartingIndexProperty, value);
    }

    internal List<CollectionViewGroupInternal> ParentGroups =>
        GetValue(ParentGroupsProperty) as List<CollectionViewGroupInternal>;

    internal CollectionViewGroupInternal ParentGroup => GetValue(ParentGroupsProperty) as CollectionViewGroupInternal;

    internal void FindPosition(out RBFinger<LiveShapingItem> oldFinger, out RBFinger<LiveShapingItem> newFinger,
        Comparison<LiveShapingItem> comparison)
    {
        Block.FindPosition(this, out oldFinger, out newFinger, comparison);
    }

    internal RBFinger<LiveShapingItem> GetFinger()
    {
        return Block.GetFinger(this);
    }

    internal int GetAndClearStartingIndex()
    {
        var result = StartingIndex;
        ClearValue(StartingIndexProperty);
        return result;
    }

    internal void SetBinding(string path, DependencyProperty dp, bool oneTime = false, bool enableXT = false)
    {
        if (enableXT && oneTime)
            enableXT = false;

        if (!LookupEntry(dp.GlobalIndex).Found)
        {
            if (!string.IsNullOrEmpty(path))
            {
                Binding binding;
                if (SystemXmlHelper.IsXmlNode(Item))
                    binding = new Binding
                    {
                        XPath = path
                    };
                else
                    binding = new Binding(path);

                binding.Source = Item;
                if (oneTime)
                    binding.Mode = BindingMode.OneTime;

                //BindingExpressionBase beb = BindingOperations.SetBinding(this, dp, binding);
                // we need to set the cross-thread flag before the binding is
                // attached, in case the source raises PropertyChanged events
                // right away.  So don't call BO.SetBinding, but imitate its effect
                var beb = binding.CreateBindingExpression(this, dp);
                if (enableXT)
                    beb.TargetWantsCrossThreadNotifications = true;
                SetValue(dp, beb);
            }
            else if (!oneTime)
            {
                // when the path is empty, react to any property change
                if (Item is INotifyPropertyChanged inpc)
                    PropertyChangedEventManager.AddHandler(inpc, OnPropertyChanged, string.Empty);
            }
        }
    }

    internal object GetValue(string path, DependencyProperty dp)
    {
        if (!string.IsNullOrEmpty(path))
        {
            SetBinding(path, dp); // set up the binding, if not already done
            return GetValue(dp); // return the value
        }

        // when the path is empty, just return the item itself
        return Item;
    }

    internal void Clear()
    {
        List.ClearItem(this);
    }

    // if a sort property changes on a foreign thread, we must mark the item
    // as sort-dirty immediately, in case the UI thread is trying to restore
    // live sorting.   The item is no longer necessarily in the right position,
    // and so should not participate in comparisons.
    internal void OnCrossThreadPropertyChange(DependencyProperty dp)
    {
        List.OnItemPropertyChangedCrossThread(this, dp);
    }

    internal void AddParentGroup(CollectionViewGroupInternal group)
    {
        var o = GetValue(ParentGroupsProperty);

        if (o == null)
        {
            // no parents yet, store a singleton
            SetValue(ParentGroupsProperty, group);
        }
        else if (o is not List<CollectionViewGroupInternal> list)
        {
            // one parent, store a list
            list = new List<CollectionViewGroupInternal>(2);
            list.Add(o as CollectionViewGroupInternal);
            list.Add(group);
            SetValue(ParentGroupsProperty, list);
        }
        else
        {
            // many parents, add to the list
            list.Add(group);
        }
    }

    internal void RemoveParentGroup(CollectionViewGroupInternal group)
    {
        var o = GetValue(ParentGroupsProperty);

        if (o is not List<CollectionViewGroupInternal> list)
        {
            // one parent, remove it
            if (o == group) ClearValue(ParentGroupsProperty);
        }
        else
        {
            // many parents, remove from the list
            list.Remove(group);
            if (list.Count == 1)
                // collapse a singleton list
                SetValue(ParentGroupsProperty, list[0]);
        }
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (ForwardChanges) List.OnItemPropertyChanged(this, e.Property);
    }

    private void OnPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        List.OnItemPropertyChanged(this, null);
    }

    private bool TestFlag(PrivateFlags flag)
    {
        return (_flags & flag) != 0;
    }

    private void ChangeFlag(PrivateFlags flag, bool value)
    {
        if (value) _flags |= flag;
        else _flags &= ~flag;
    }

    [Flags]
    private enum PrivateFlags
    {
        IsSortDirty = 0x00000001, // sort property has changed (even cross-thread)
        IsSortPendingClean = 0x00000002, // item is on the SortDirtyItems list
        IsFilterDirty = 0x00000004, // filter property has changed
        IsGroupDirty = 0x00000008, // grouping property has changed
        FailsFilter = 0x00000010, // item fails the filter
        ForwardChanges = 0x00000020, // inform list of changes
        IsDeleted = 0x00000040 // item is deleted - no live shaping needed
    }
}