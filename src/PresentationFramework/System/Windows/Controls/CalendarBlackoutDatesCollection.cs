// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;

namespace System.Windows.Controls;

public sealed class CalendarBlackoutDatesCollection : ObservableCollection<CalendarDateRange>
{
    private readonly Thread _dispatcherThread;
    private readonly Calendar _owner;


    public CalendarBlackoutDatesCollection(Calendar owner)
    {
        _owner = owner;
        _dispatcherThread = Thread.CurrentThread;
    }


    public void AddDatesInPast()
    {
        Add(new CalendarDateRange(DateTime.MinValue, DateTime.Today.AddDays(-1)));
    }

    public bool Contains(DateTime date)
    {
        return null != GetContainingDateRange(date);
    }

    public bool Contains(DateTime start, DateTime end)
    {
        DateTime rangeStart, rangeEnd;
        var n = Count;

        if (DateTime.Compare(end, start) > -1)
        {
            rangeStart = DateTimeHelper.DiscardTime(start).Value;
            rangeEnd = DateTimeHelper.DiscardTime(end).Value;
        }
        else
        {
            rangeStart = DateTimeHelper.DiscardTime(end).Value;
            rangeEnd = DateTimeHelper.DiscardTime(start).Value;
        }

        for (var i = 0; i < n; i++)
            if (DateTime.Compare(this[i].Start, rangeStart) == 0 && DateTime.Compare(this[i].End, rangeEnd) == 0)
                return true;

        return false;
    }

    public bool ContainsAny(CalendarDateRange range)
    {
        foreach (var item in this)
            if (item.ContainsAny(range))
                return true;

        return false;
    }

    internal DateTime? GetNonBlackoutDate(DateTime? requestedDate, int dayInterval)
    {
        Debug.Assert(dayInterval != 0);

        var currentDate = requestedDate;
        CalendarDateRange range = null;

        if (requestedDate == null) return null;

        if ((range = GetContainingDateRange((DateTime)currentDate)) == null) return requestedDate;

        do
        {
            if (dayInterval > 0)
                // Moving Forwards.
                // The DateRanges require start <= end
                currentDate = DateTimeHelper.AddDays(range.End, dayInterval);
            else
                //Moving backwards.
                currentDate = DateTimeHelper.AddDays(range.Start, dayInterval);
        } while (currentDate != null && (range = GetContainingDateRange((DateTime)currentDate)) != null);


        return currentDate;
    }


    protected override void ClearItems()
    {
        if (!IsValidThread())
            throw new NotSupportedException(SR.CalendarCollection_MultiThreadedCollectionChangeNotSupported);

        foreach (var item in Items) UnRegisterItem(item);

        base.ClearItems();
        _owner.UpdateCellItems();
    }

    protected override void InsertItem(int index, CalendarDateRange item)
    {
        if (!IsValidThread())
            throw new NotSupportedException(SR.CalendarCollection_MultiThreadedCollectionChangeNotSupported);

        if (IsValid(item))
        {
            RegisterItem(item);
            base.InsertItem(index, item);
            _owner.UpdateCellItems();
        }
        else
        {
            throw new ArgumentOutOfRangeException(SR.Calendar_UnSelectableDates);
        }
    }

    protected override void RemoveItem(int index)
    {
        if (!IsValidThread())
            throw new NotSupportedException(SR.CalendarCollection_MultiThreadedCollectionChangeNotSupported);

        if (index >= 0 && index < Count) UnRegisterItem(Items[index]);

        base.RemoveItem(index);
        _owner.UpdateCellItems();
    }

    protected override void SetItem(int index, CalendarDateRange item)
    {
        if (!IsValidThread())
            throw new NotSupportedException(SR.CalendarCollection_MultiThreadedCollectionChangeNotSupported);

        if (IsValid(item))
        {
            CalendarDateRange oldItem = null;
            if (index >= 0 && index < Count) oldItem = Items[index];

            base.SetItem(index, item);

            UnRegisterItem(oldItem);
            RegisterItem(Items[index]);

            _owner.UpdateCellItems();
        }
        else
        {
            throw new ArgumentOutOfRangeException(SR.Calendar_UnSelectableDates);
        }
    }


    private void RegisterItem(CalendarDateRange item)
    {
        if (item != null)
        {
            item.Changing += Item_Changing;
            item.PropertyChanged += Item_PropertyChanged;
        }
    }

    private void UnRegisterItem(CalendarDateRange item)
    {
        if (item != null)
        {
            item.Changing -= Item_Changing;
            item.PropertyChanged -= Item_PropertyChanged;
        }
    }

    private void Item_Changing(object sender, CalendarDateRangeChangingEventArgs e)
    {
        if (sender is CalendarDateRange item)
            if (!IsValid(e.Start, e.End))
                throw new ArgumentOutOfRangeException(SR.Calendar_UnSelectableDates);
    }

    private void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (sender is CalendarDateRange) _owner.UpdateCellItems();
    }

    private bool IsValid(CalendarDateRange item)
    {
        return IsValid(item.Start, item.End);
    }

    private bool IsValid(DateTime start, DateTime end)
    {
        foreach (object child in _owner.SelectedDates)
        {
            var day = child as DateTime?;
            Debug.Assert(day != null);
            if (DateTimeHelper.InRange(day.Value, start, end)) return false;
        }

        return true;
    }

    private bool IsValidThread()
    {
        return Thread.CurrentThread == _dispatcherThread;
    }

    private CalendarDateRange GetContainingDateRange(DateTime date)
    {
        for (var i = 0; i < Count; i++)
            if (DateTimeHelper.InRange(date, this[i]))
                return this[i];

        return null;
    }
}