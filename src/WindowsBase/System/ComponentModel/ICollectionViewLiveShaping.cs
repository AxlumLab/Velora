// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;

namespace System.ComponentModel;

public interface ICollectionViewLiveShaping
{
    bool CanChangeLiveSorting { get; }

    bool CanChangeLiveFiltering { get; }

    bool CanChangeLiveGrouping { get; }


    bool? IsLiveSorting { get; set; }

    bool? IsLiveFiltering { get; set; }

    bool? IsLiveGrouping { get; set; }


    ObservableCollection<string> LiveSortingProperties { get; }

    ObservableCollection<string> LiveFilteringProperties { get; }

    ObservableCollection<string> LiveGroupingProperties { get; }
}