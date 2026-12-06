// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MS.Internal;
// ObservableCollection<T>
// NotifyCollectionChangedEventHandler
// DesignerSerializationVisibility

// Helper


namespace System.Windows.Controls;

[Serializable]
public class GridViewColumnCollection : ObservableCollection<GridViewColumn>
{
    // index of column in _columns
    // GridViewColumn this[i] in public interface is _columns[_actualIndices[i]]


    // internal storage of CollumnCollection

    private bool _inViewMode;

    // EventArgs for _internalCollectionChanged event.
    // We should raise internal event just before ColletonChanged event of base class,
    // but can't pass this to OnCollectionChanged method as parameter. So store it as a class member.
    [NonSerialized] private GridViewColumnCollectionChangedEventArgs _internalEventArg;

    private bool _isImmutable;

    // The GridView that we're in
    [NonSerializedAttribute] private DependencyObject _owner;

    // Column list. Columns in this list are organized in the order 
    // that they were inserted into this collection. So Move operation 
    // won't change this list.
    internal List<GridViewColumn> ColumnCollection { get; } = new();

    // Actual index list of GridViewColumn in ColumnCollection
    // this[i] == ColumnCollection[IndexList[i]]
    internal List<int> IndexList { get; } = new();


    // The GridView that we're in
    internal DependencyObject Owner
    {
        get => _owner;
        set
        {
            if (value != _owner)
            {
                if (value == null)
                    foreach (var c in ColumnCollection)
                        InheritanceContextHelper.RemoveContextFromObject(_owner, c);
                else
                    foreach (var c in ColumnCollection)
                        InheritanceContextHelper.ProvideContextForObject(value, c);

                _owner = value;
            }
        }
    }

    // the Owner is GridView
    internal bool InViewMode
    {
        get => _inViewMode;
        set => _inViewMode = value;
    }

    // GridViewHeaderRowPresenter will set this field to true once reorder is started.
    private bool IsImmutable
    {
        get => _isImmutable;
        set => _isImmutable = value;
    }


    protected override void ClearItems()
    {
        VerifyAccess();
        _internalEventArg = ClearPreprocess();
        base.ClearItems();
    }

    protected override void RemoveItem(int index)
    {
        VerifyAccess();
        _internalEventArg = RemoveAtPreprocess(index);
        base.RemoveItem(index);
    }

    protected override void InsertItem(int index, GridViewColumn column)
    {
        VerifyAccess();
        _internalEventArg = InsertPreprocess(index, column);
        base.InsertItem(index, column);
    }

    protected override void SetItem(int index, GridViewColumn column)
    {
        VerifyAccess();
        _internalEventArg = SetPreprocess(index, column);
        if (_internalEventArg != null) // the new column is equals to the old one. 
            base.SetItem(index, column);
    }

    protected override void MoveItem(int oldIndex, int newIndex)
    {
        if (oldIndex != newIndex)
        {
            VerifyAccess();
            _internalEventArg = MovePreprocess(oldIndex, newIndex);
            base.MoveItem(oldIndex, newIndex);
        }
    }

    // Override OnCollectionChanged method to ensure InternalCollectionChanged event is raised before public one.

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        OnInternalCollectionChanged();
        base.OnCollectionChanged(e);
    }


    internal event NotifyCollectionChangedEventHandler InternalCollectionChanged
    {
        add => _internalCollectionChanged += value;
        remove => _internalCollectionChanged -= value;
    }

    internal void BlockWrite()
    {
        Debug.Assert(!IsImmutable, "IsImmutable is true before BlockWrite");
        IsImmutable = true;
    }

    internal void UnblockWrite()
    {
        Debug.Assert(IsImmutable, "IsImmutable is flase before UnblockWrite");
        IsImmutable = false;
    }


    private void OnInternalCollectionChanged()
    {
        if (_internalCollectionChanged != null && _internalEventArg != null)
        {
            _internalCollectionChanged(this, _internalEventArg);
            // This class member is used as parameter, so clear it after used.
            // For details, see definition.
            _internalEventArg = null;
        }
    }

    private void ColumnPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (_internalCollectionChanged != null && sender is GridViewColumn column)
            _internalCollectionChanged(this, new GridViewColumnCollectionChangedEventArgs(column, e.PropertyName));
    }

    private GridViewColumnCollectionChangedEventArgs MovePreprocess(int oldIndex, int newIndex)
    {
        Debug.Assert(oldIndex != newIndex, "oldIndex==newIndex when perform move action.");

        VerifyIndexInRange(oldIndex);
        VerifyIndexInRange(newIndex);

        var actualIndex = IndexList[oldIndex];

        if (oldIndex < newIndex)
            for (var targetIndex = oldIndex; targetIndex < newIndex; targetIndex++)
                IndexList[targetIndex] = IndexList[targetIndex + 1];
        else //if (oldIndex > newIndex)
            for (var targetIndex = oldIndex; targetIndex > newIndex; targetIndex--)
                IndexList[targetIndex] = IndexList[targetIndex - 1];

        IndexList[newIndex] = actualIndex;

        return new GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction.Move,
            ColumnCollection[actualIndex], newIndex, oldIndex, actualIndex);
    }

    private GridViewColumnCollectionChangedEventArgs ClearPreprocess()
    {
        var list = new GridViewColumn[Count];
        if (Count > 0) CopyTo(list, 0);

        // reset columns *before* remove
        foreach (var c in ColumnCollection)
        {
            c.ResetPrivateData();
            ((INotifyPropertyChanged)c).PropertyChanged -= ColumnPropertyChanged;

            InheritanceContextHelper.RemoveContextFromObject(_owner, c);
        }

        ColumnCollection.Clear();
        IndexList.Clear();

        return new GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset, list);
    }

    private GridViewColumnCollectionChangedEventArgs RemoveAtPreprocess(int index)
    {
        VerifyIndexInRange(index);

        var actualIndex = IndexList[index];
        var column = ColumnCollection[actualIndex];

        column.ResetPrivateData();
        ((INotifyPropertyChanged)column).PropertyChanged -= ColumnPropertyChanged;

        ColumnCollection.RemoveAt(actualIndex);

        UpdateIndexList(actualIndex, index);

        UpdateActualIndexInColumn(actualIndex);

        InheritanceContextHelper.RemoveContextFromObject(_owner, column);

        return new GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, column, index,
            actualIndex);
    }

    // Remove the index of the removed column in _actualIndices
    // Correct index in _actualIndices which is bigger than actualIndex
    private void UpdateIndexList(int actualIndex, int index)
    {
        for (var sourceIndex = 0; sourceIndex < index; sourceIndex++)
        {
            var i = IndexList[sourceIndex];
            if (i > actualIndex) IndexList[sourceIndex] = i - 1;
        }

        for (var sourceIndex = index + 1; sourceIndex < IndexList.Count; sourceIndex++)
        {
            var i = IndexList[sourceIndex];
            if (i < actualIndex)
                IndexList[sourceIndex - 1] = i;
            else if (i > actualIndex) IndexList[sourceIndex - 1] = i - 1;
        }

        IndexList.RemoveAt(IndexList.Count - 1);
    }

    // pack the actual indeices in columns from after the removed one
    private void UpdateActualIndexInColumn(int iStart)
    {
        for (var i = iStart; i < ColumnCollection.Count; i++) ColumnCollection[i].ActualIndex = i;
    }

    private GridViewColumnCollectionChangedEventArgs InsertPreprocess(int index, GridViewColumn column)
    {
        var count = ColumnCollection.Count;
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, count);

        ValidateColumnForInsert(column);

        ColumnCollection.Add(column);
        column.ActualIndex = count;

        IndexList.Insert(index, count);

        //
        // NOTE: 
        //
        //  To prevent a useless (if not error prone) event from being fired, we need to call 
        //  {ProvideContextForObject()} before {column.PropertyChanged += ...}.
        //
        //  Below is the case when a column property change event can be fired before the event
        //  that this column was added into the collection. 
        // 
        //  1. add a new column to the ColumnCollection, e.g.
        //
        //         <GridViewColumn CellTemplate="{DynamicResource ...}" .../>
        //
        //  2. once column is connected to the collection, DynamicResource will start loading
        //      the template
        //
        //  3. #1 will trigger a collection change event which will be fired when this method 
        //      is accomplished.
        //
        //  4. #2 will trigger a property change event which will be fired at the middle of this 
        //      method.
        //
        //  Ultimately, RowPresenter will receive both #3 and #4. But from above, #4 will come
        //      before #3. Therefore #4 is totally useless because #3 is unknown yet.
        //

        InheritanceContextHelper.ProvideContextForObject(_owner, column);

        ((INotifyPropertyChanged)column).PropertyChanged += ColumnPropertyChanged;

        return new GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, column, index,
            count /* actual index*/);
    }

    // This[index] = newColumn
    private GridViewColumnCollectionChangedEventArgs SetPreprocess(int index, GridViewColumn newColumn)
    {
        VerifyIndexInRange(index);

        var oldColumn = this[index];

        if (oldColumn != newColumn)
        {
            var oldColumnActualIndex = IndexList[index];

            RemoveAtPreprocess(index);
            InsertPreprocess(index, newColumn);

            // NOTE: Insert Preprocess already updated InheritanceContext. 
            // Don't update here again.

            return new GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newColumn,
                oldColumn, index, oldColumnActualIndex);
        }

        return null;
    }

    private void VerifyIndexInRange(int index, [CallerArgumentExpression(nameof(index))] string indexName = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index, indexName);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, IndexList.Count, indexName);
    }

    // Throw if column is null or already existed in a GVCC
    private void ValidateColumnForInsert(GridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);

        if (column.ActualIndex >= 0)
            throw new InvalidOperationException(SR.ListView_NotAllowShareColumnToTwoColumnCollection);
    }

    private void VerifyAccess()
    {
        if (IsImmutable) throw new InvalidOperationException(SR.ListView_GridViewColumnCollectionIsReadOnly);

        // Although CheckReentrancy() is called in base class, we still need to call it here again,
        // otherwise, when Reentrancy is found and exception is thrown, our operation is done and can't be undo.
        CheckReentrancy();
    }

    private event NotifyCollectionChangedEventHandler _internalCollectionChanged;
}