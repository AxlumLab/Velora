// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using MS.Internal;

namespace System.ComponentModel;

public abstract class GroupDescription : INotifyPropertyChanged
{
    private IComparer _customSort;


    protected GroupDescription()
    {
        GroupNames = new ObservableCollection<object>();
        GroupNames.CollectionChanged += OnGroupNamesChanged;
    }


    public ObservableCollection<object> GroupNames { get; }

    public SortDescriptionCollection SortDescriptions
    {
        get
        {
            if (SortDescriptionsInternal == null)
                SetSortDescriptions(new SortDescriptionCollection());
            return SortDescriptionsInternal;
        }
    }

    public IComparer CustomSort
    {
        get => _customSort;
        set
        {
            _customSort = value;
            SetSortDescriptions(null);
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(CustomSort)));
        }
    }


    internal SortDescriptionCollection SortDescriptionsInternal { get; private set; }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    protected virtual event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (PropertyChanged != null) PropertyChanged(this, e);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeGroupNames()
    {
        return GroupNames.Count > 0;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeSortDescriptions()
    {
        return SortDescriptionsInternal != null && SortDescriptionsInternal.Count > 0;
    }


    public abstract object GroupNameFromItem(object item, int level, CultureInfo culture);

    public virtual bool NamesMatch(object groupName, object itemName)
    {
        return Equals(groupName, itemName);
    }


    private void OnGroupNamesChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(GroupNames)));
    }

    // set new SortDescription collection; rehook collection change notification handler
    private void SetSortDescriptions(SortDescriptionCollection descriptions)
    {
        if (SortDescriptionsInternal != null)
            ((INotifyCollectionChanged)SortDescriptionsInternal).CollectionChanged -= SortDescriptionsChanged;

        var raiseChangeEvent = SortDescriptionsInternal != descriptions;

        SortDescriptionsInternal = descriptions;

        if (SortDescriptionsInternal != null)
        {
            Invariant.Assert(SortDescriptionsInternal.Count == 0, "must be empty SortDescription collection");
            ((INotifyCollectionChanged)SortDescriptionsInternal).CollectionChanged += SortDescriptionsChanged;
        }

        if (raiseChangeEvent) OnPropertyChanged(new PropertyChangedEventArgs(nameof(SortDescriptions)));
    }

    // SortDescription was added/removed, notify listeners
    private void SortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        // adding to SortDescriptions overrides custom sort
        if (SortDescriptionsInternal.Count > 0)
            if (_customSort != null)
            {
                _customSort = null;
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(CustomSort)));
            }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(SortDescriptions)));
    }
}