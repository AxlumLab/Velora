// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;

namespace System.Windows.Controls;

public class SelectedCellsChangedEventArgs : EventArgs
{
    public SelectedCellsChangedEventArgs(List<DataGridCellInfo> addedCells, List<DataGridCellInfo> removedCells)
    {
        ArgumentNullException.ThrowIfNull(addedCells);
        ArgumentNullException.ThrowIfNull(removedCells);

        AddedCells = addedCells.AsReadOnly();
        RemovedCells = removedCells.AsReadOnly();
    }

    public SelectedCellsChangedEventArgs(ReadOnlyCollection<DataGridCellInfo> addedCells,
        ReadOnlyCollection<DataGridCellInfo> removedCells)
    {
        ArgumentNullException.ThrowIfNull(addedCells);
        ArgumentNullException.ThrowIfNull(removedCells);

        AddedCells = addedCells;
        RemovedCells = removedCells;
    }

    internal SelectedCellsChangedEventArgs(DataGrid owner, VirtualizedCellInfoCollection addedCells,
        VirtualizedCellInfoCollection removedCells)
    {
        AddedCells = addedCells ?? VirtualizedCellInfoCollection.MakeEmptyCollection(owner);
        RemovedCells = removedCells ?? VirtualizedCellInfoCollection.MakeEmptyCollection(owner);

        Debug.Assert(AddedCells.IsReadOnly, "_addedCells should have ended up as read-only.");
        Debug.Assert(RemovedCells.IsReadOnly, "_removedCells should have ended up as read-only.");
    }

    public IList<DataGridCellInfo> AddedCells { get; }

    public IList<DataGridCellInfo> RemovedCells { get; }
}