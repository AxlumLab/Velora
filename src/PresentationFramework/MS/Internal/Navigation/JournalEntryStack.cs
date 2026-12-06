// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Navigation;

internal abstract class JournalEntryStack : IEnumerable, INotifyCollectionChanged
{
    protected JournalEntryFilter _filter;
    protected Journal _journal;

    private LimitedJournalEntryStackEnumerable _ljese;

    internal JournalEntryStack(Journal journal)
    {
        _journal = journal;
    }

    internal JournalEntryFilter Filter
    {
        get => _filter;
        set => _filter = value;
    }

    public abstract IEnumerator GetEnumerator();
    public event NotifyCollectionChangedEventHandler CollectionChanged;

    internal void OnCollectionChanged()
    {
        if (CollectionChanged != null)
            CollectionChanged(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    internal IEnumerable GetLimitedJournalEntryStackEnumerable()
    {
        _ljese ??= new LimitedJournalEntryStackEnumerable(this);
        return _ljese;
    }
}

internal class JournalEntryBackStack : JournalEntryStack
{
    public JournalEntryBackStack(Journal journal)
        : base(journal)
    {
    }

    public override IEnumerator GetEnumerator()
    {
        //Debug.WriteLine("Getting BackStack");
        return new JournalEntryStackEnumerator(_journal, _journal.CurrentIndex - 1, -1, Filter);
    }
}

internal class JournalEntryForwardStack : JournalEntryStack
{
    public JournalEntryForwardStack(Journal journal)
        : base(journal)
    {
    }

    public override IEnumerator GetEnumerator()
    {
        //Debug.WriteLine("Getting ForwardStack");
        return new JournalEntryStackEnumerator(_journal, _journal.CurrentIndex + 1, 1, Filter);
    }
}

internal class JournalEntryStackEnumerator : IEnumerator
{
    private readonly int _delta;
    private readonly JournalEntryFilter _filter;

    private readonly Journal _journal;
    private readonly int _start;
    private readonly int _version;
    private JournalEntry _current;
    private int _next;

    public JournalEntryStackEnumerator(Journal journal, int start, int delta, JournalEntryFilter filter)
    {
        _journal = journal;
        _version = journal.Version;
        _start = start;
        _delta = delta;
        _filter = filter;
        Reset();
    }

    public void Reset()
    {
        _next = _start;
        _current = null;
    }

    public bool MoveNext()
    {
        VerifyUnchanged();

        while (_next >= 0 && _next < _journal.TotalCount)
        {
            _current = _journal[_next];
            _next += _delta;
            if (_filter == null || _filter(_current))
            {
                Debug.Assert(_current != null, "If we are returning true, our current cannot be null");
                return true;
            }
        }

        _current = null;
        return false;
    }

    public object Current => _current;

    protected void VerifyUnchanged()
    {
        if (_version != _journal.Version) throw new InvalidOperationException(SR.EnumeratorVersionChanged);
    }
}

internal class LimitedJournalEntryStackEnumerable : IEnumerable, INotifyCollectionChanged
{
    private const uint DefaultMaxMenuEntries = 9; // the maximum number of items in the dropdown menus

    private readonly IEnumerable _ieble;

    internal LimitedJournalEntryStackEnumerable(IEnumerable ieble)
    {
        _ieble = ieble;
        var ichildnotify = ieble as INotifyCollectionChanged;
        ichildnotify?.CollectionChanged += PropogateCollectionChanged;
    }

    public IEnumerator GetEnumerator()
    {
        return new LimitedJournalEntryStackEnumerator(_ieble, DefaultMaxMenuEntries);
    }

    public event NotifyCollectionChangedEventHandler CollectionChanged;

    internal void PropogateCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (CollectionChanged != null) CollectionChanged(this, e);
    }
}

internal class LimitedJournalEntryStackEnumerator : IEnumerator
{
    private readonly IEnumerator _ienum;
    private readonly uint _viewLimit;

    private uint _itemsReturned;

    internal LimitedJournalEntryStackEnumerator(IEnumerable ieble, uint viewLimit)
    {
        _ienum = ieble.GetEnumerator();
        _viewLimit = viewLimit;
    }

    public void Reset()
    {
        _itemsReturned = 0;
        _ienum.Reset();
    }

    public bool MoveNext()
    {
        bool success;
        if (_itemsReturned == _viewLimit)
        {
            success = false;
        }
        else
        {
            success = _ienum.MoveNext();
            if (success) _itemsReturned++;
        }

        return success;
    }

    public object Current => _ienum.Current;
}