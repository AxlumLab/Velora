// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;

namespace System.Windows.Controls;

public sealed class CalendarDateRange : INotifyPropertyChanged
{
    private DateTime _end;
    private DateTime _start;

    public CalendarDateRange() :
        this(DateTime.MinValue, DateTime.MaxValue)
    {
    }

    public CalendarDateRange(DateTime day) :
        this(day, day)
    {
    }

    public CalendarDateRange(DateTime start, DateTime end)
    {
        _start = start;
        _end = end;
    }


    public DateTime End
    {
        get => CoerceEnd(_start, _end);

        set
        {
            var newEnd = CoerceEnd(_start, value);
            if (newEnd != End)
            {
                OnChanging(new CalendarDateRangeChangingEventArgs(_start, newEnd));
                _end = value;
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(End)));
            }
        }
    }

    public DateTime Start
    {
        get => _start;

        set
        {
            if (_start != value)
            {
                var oldEnd = End;
                var newEnd = CoerceEnd(value, _end);

                OnChanging(new CalendarDateRangeChangingEventArgs(value, newEnd));

                _start = value;

                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Start)));

                if (newEnd != oldEnd) OnPropertyChanged(new PropertyChangedEventArgs(nameof(End)));
            }
        }
    }


    public event PropertyChangedEventHandler PropertyChanged;


    internal event EventHandler<CalendarDateRangeChangingEventArgs> Changing;


    internal bool ContainsAny(CalendarDateRange range)
    {
        return range.End >= Start && End >= range.Start;
    }


    private void OnChanging(CalendarDateRangeChangingEventArgs e)
    {
        var handler = Changing;
        if (handler != null) handler(this, e);
    }

    private void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        var handler = PropertyChanged;
        if (handler != null) handler(this, e);
    }

    private static DateTime CoerceEnd(DateTime start, DateTime end)
    {
        return DateTime.Compare(start, end) <= 0 ? end : start;
    }
}