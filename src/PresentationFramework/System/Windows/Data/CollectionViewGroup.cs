// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A CollectionViewGroup, as created by a CollectionView according to a GroupDescription.
//
// See spec at Grouping.mht
//

using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Data;

public abstract class CollectionViewGroup : INotifyPropertyChanged
{
    protected CollectionViewGroup(object name)
    {
        Name = name;
        ProtectedItems = new ObservableCollection<object>();
        Items = new ReadOnlyObservableCollection<object>(ProtectedItems);
    }


    public object Name { get; }

    public ReadOnlyObservableCollection<object> Items { get; }

    public int ItemCount { get; private set; }

    public abstract bool IsBottomLevel { get; }


    protected ObservableCollection<object> ProtectedItems { get; }

    protected int ProtectedItemCount
    {
        get => ItemCount;
        set
        {
            ItemCount = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(ItemCount)));
        }
    }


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
}