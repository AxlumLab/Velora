// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace System.Windows.Controls;

internal class DataGridColumnHeaderCollection : IEnumerable, INotifyCollectionChanged, IDisposable
{
    private readonly ObservableCollection<DataGridColumn> _columns;

    public DataGridColumnHeaderCollection(ObservableCollection<DataGridColumn> columns)
    {
        _columns = columns;

        _columns?.CollectionChanged += OnColumnsChanged;
    }


    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _columns?.CollectionChanged -= OnColumnsChanged;
    }


    public IEnumerator GetEnumerator()
    {
        return new ColumnHeaderCollectionEnumerator(_columns);
    }


    public event NotifyCollectionChangedEventHandler CollectionChanged;

    public DataGridColumn ColumnFromIndex(int index)
    {
        if (index >= 0 && index < _columns.Count) return _columns[index];

        return null;
    }


    internal void NotifyHeaderPropertyChanged(DataGridColumn column, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(e.Property == DataGridColumn.HeaderProperty,
            "We only want to know about the header property changing");
        Debug.Assert(_columns.Contains(column));

        NotifyCollectionChangedEventArgs args = new(
            NotifyCollectionChangedAction.Replace,
            e.NewValue,
            e.OldValue,
            _columns.IndexOf(column));

        FireCollectionChanged(args);
    }

    private void OnColumnsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        var newArgs = e.Action switch
        {
            NotifyCollectionChangedAction.Add => new NotifyCollectionChangedEventArgs(e.Action,
                HeadersFromColumns(e.NewItems), e.NewStartingIndex),
            NotifyCollectionChangedAction.Remove => new NotifyCollectionChangedEventArgs(e.Action,
                HeadersFromColumns(e.OldItems), e.OldStartingIndex),
            NotifyCollectionChangedAction.Move => new NotifyCollectionChangedEventArgs(e.Action,
                HeadersFromColumns(e.OldItems), e.NewStartingIndex, e.OldStartingIndex),
            NotifyCollectionChangedAction.Replace => new NotifyCollectionChangedEventArgs(e.Action,
                HeadersFromColumns(e.NewItems), HeadersFromColumns(e.OldItems), e.OldStartingIndex),
            _ => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset)
        };
        FireCollectionChanged(newArgs);
    }

    private void FireCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        if (CollectionChanged != null) CollectionChanged(this, args);
    }

    private static object[] HeadersFromColumns(IList columns)
    {
        var headers = new object[columns.Count];

        for (var i = 0; i < columns.Count; i++)
            if (columns[i] is DataGridColumn column)
                headers[i] = column.Header;
            else
                headers[i] = null;

        return headers;
    }

    private class ColumnHeaderCollectionEnumerator : IEnumerator, IDisposable
    {
        private readonly ObservableCollection<DataGridColumn> _columns;


        private int _current;

        public ColumnHeaderCollectionEnumerator(ObservableCollection<DataGridColumn> columns)
        {
            if (columns != null)
            {
                _columns = columns;
                _columns.CollectionChanged += OnColumnsChanged;
            }

            _current = -1;
        }


        private bool HasChanged { get; set; }

        private bool IsValid => _columns != null && _current >= 0 && _current < _columns.Count && !HasChanged;


        public void Dispose()
        {
            GC.SuppressFinalize(this);
            _columns?.CollectionChanged -= OnColumnsChanged;
        }


        public object Current
        {
            get
            {
                if (IsValid)
                {
                    var column = _columns[_current];

                    if (column != null) return column.Header;

                    return null;
                }

                throw new InvalidOperationException();
            }
        }

        public bool MoveNext()
        {
            if (HasChanged) throw new InvalidOperationException();

            if (_columns != null && _current < _columns.Count - 1)
            {
                _current++;
                return true;
            }

            return false;
        }

        public void Reset()
        {
            if (HasChanged) throw new InvalidOperationException();

            _current = -1;
        }

        private void OnColumnsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            HasChanged = true;
        }
    }
}