// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Pairing of value and the number of positions sharing that value.
//
//


using System.Collections;
using MS.Utility;

namespace MS.Internal.Generic;

internal struct Span<T>
{
    internal T Value;
    internal int Length;

    internal Span(T value, int length)
    {
        Value = value;
        Length = length;
    }
}

internal struct SpanVector<T> : IEnumerable<Span<T>>
{
    private FrugalStructList<Span<T>> _spanList;


    internal SpanVector(T defaultValue)
        : this(defaultValue, new FrugalStructList<Span<T>>())
    {
    }


    private SpanVector(
        T defaultValue,
        FrugalStructList<Span<T>> spanList
    )
    {
        DefaultValue = defaultValue;
        _spanList = spanList;
    }


    public IEnumerator<Span<T>> GetEnumerator()
    {
        return new SpanEnumerator<T>(this);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }


    private void Add(Span<T> span)
    {
        _spanList.Add(span);
    }


    internal void Delete(int index, int count)
    {
        // Do removes highest index to lowest to minimize the number
        // of array entires copied.
        for (var i = index + count - 1; i >= index; --i) _spanList.RemoveAt(i);
    }


    private void Insert(int index, int count)
    {
        for (var i = 0; i < count; i++)
            _spanList.Insert(index, new Span<T>());
    }


    internal void Set(int first, int length, T value)
    {
        // Identify first span affected by update

        var fs = 0; // First affected span index
        var fc = 0; // Character position at start of first affected span

        while (fs < Count
               && fc + _spanList[fs].Length <= first)
        {
            fc += _spanList[fs].Length;
            fs++;
        }

        // If the span list terminated before first, just add the new span

        if (fs >= Count)
        {
            // Ran out of Spans before reaching first

            Debug.Assert(fc <= first);

            if (fc < first)
                // Create default run up to first
                Add(new Span<T>(DefaultValue, first - fc));

            if (Count > 0
                && _spanList[Count - 1].Value.Equals(value))
            {
                // New Element matches end Element, just extend end Element
                var lastSpan = _spanList[Count - 1];
                _spanList[Count - 1] = new Span<T>(lastSpan.Value, lastSpan.Length + length);
            }
            else
            {
                Add(new Span<T>(value, length));
            }

            return;
        }

        // fs = index of first span partly or completely updated
        // fc = character index at start of fs

        // Now find the last span affected by the update

        var ls = fs;
        var lc = fc;

        while (ls < Count
               && lc + _spanList[ls].Length <= first + length)
        {
            lc += _spanList[ls].Length;
            ls++;
        }

        // ls = first span following update to remain unchanged in part or in whole
        // lc = character index at start of ls

        // expand update region backwards to include existing Spans of identical
        // Element type

        if (first == fc)
        {
            // Item at [fs] is completely replaced. Check prior item

            if (fs > 0
                && _spanList[fs - 1].Value.Equals(value))
            {
                // Expand update area over previous run of equal classification
                fs--;
                fc -= _spanList[fs].Length;
                first = fc;
                length += _spanList[fs].Length;
            }
        }
        else
        {
            // Item at [fs] is partially replaced. Check if it is same as update
            if (_spanList[fs].Value.Equals(value))
            {
                // Expand update area back to start of first affected equal valued run
                length = first + length - fc;
                first = fc;
            }
        }

        // Expand update region forwards to include existing Spans of identical
        // Element type

        if (ls < Count
            && _spanList[ls].Value.Equals(value))
        {
            // Extend update region to end of existing split run

            length = lc + _spanList[ls].Length - first;
            lc += _spanList[ls].Length;
            ls++;
        }

        // If no old Spans remain beyond area affected by update, handle easily:

        if (ls >= Count)
        {
            // None of the old span list extended beyond the update region

            if (fc < first)
            {
                // Updated region leaves some of [fs]

                if (Count != fs + 2)
                    if (!Resize(fs + 2))
                        throw new OutOfMemoryException();

                var currentSpan = _spanList[fs];
                _spanList[fs] = new Span<T>(currentSpan.Value, first - fc);
                _spanList[fs + 1] = new Span<T>(value, length);
            }
            else
            {
                // Updated item replaces [fs]
                if (Count != fs + 1)
                    if (!Resize(fs + 1))
                        throw new OutOfMemoryException();

                _spanList[fs] = new Span<T>(value, length);
            }

            return; // DONE
        }

        // Record partial elementtype at end, if any

        var trailingValue = new Span<T>().Value;
        var trailingLength = 0;

        if (first + length > lc)
        {
            trailingValue = _spanList[ls].Value;
            trailingLength = lc + _spanList[ls].Length - (first + length);
        }

        // Calculate change in number of Spans

        var spanDelta = 1 // The new span
                        + (first > fc ? 1 : 0) // part span at start
                        - (ls - fs); // existing affected span count

        // Note part span at end doesn't affect the calculation - the run may need
        // updating, but it doesn't need creating.

        if (spanDelta < 0)
        {
            Delete(fs + 1, -spanDelta);
        }
        else if (spanDelta > 0)
        {
            Insert(fs + 1, spanDelta);

            // Initialize inserted Spans
            for (var i = 0; i < spanDelta; i++) _spanList[fs + 1 + i] = new Span<T>();
        }

        // Assign Element values

        // Correct Length of split span before updated range

        if (fc < first)
        {
            var currentSpan = _spanList[fs];
            _spanList[fs] = new Span<T>(currentSpan.Value, first - fc);
            fs++;
        }

        // Record Element type for updated range

        _spanList[fs] = new Span<T>(value, length);
        fs++;

        // Correct Length of split span following updated range

        if (lc < first + length) _spanList[fs] = new Span<T>(trailingValue, trailingLength);

        // Phew, all done ....
    }


    internal int Count => _spanList.Count;


    internal T DefaultValue { get; }


    internal Span<T> this[int index] => _spanList[index];


    private bool Resize(int targetCount)
    {
        if (targetCount > Count)
            for (var c = 0; c < targetCount - Count; c++)
                _spanList.Add(new Span<T>());
        else if (targetCount < Count) Delete(targetCount, Count - targetCount);

        return true;
    }


    private struct SpanEnumerator<U> : IEnumerator<Span<U>>
    {
        private SpanVector<U> _vector;
        private int _current;


        internal SpanEnumerator(SpanVector<U> vector)
        {
            _vector = vector;
            _current = -1;
        }


        void IDisposable.Dispose()
        {
        }


        public Span<U> Current => _vector[_current];


        object IEnumerator.Current => Current;


        public bool MoveNext()
        {
            _current++;
            return _current < _vector.Count;
        }

        public void Reset()
        {
            _current = -1;
        }
    }
}

internal struct SpanRider<T>
{
    private const int MaxCch = int.MaxValue;

    private SpanVector<T> _vector;
    private readonly Span<T> _defaultSpan;
    private int _current; // current span


    internal SpanRider(SpanVector<T> vector)
    {
        _defaultSpan = new Span<T>(vector.DefaultValue, MaxCch);
        _vector = vector;
        _current = 0;
        CurrentPosition = 0;
        CurrentSpanStart = 0;
        Length = 0;
        At(0);
    }


    internal bool At(int cp)
    {
#if DEBUG
        {
            // Check that current position details are valid
            var dcp = 0;
            var i = 0;

            // advance to current value start
            while (dcp < CurrentSpanStart && i < _vector.Count)
            {
                dcp += _vector[i].Length;
                i++;
            }

            Debug.Assert(
                i <= _vector.Count // current value is within valid range
                && i == _current // current value is valid
                && dcp == CurrentSpanStart // current value start is valid
                && (i == _vector.Count
                    || CurrentPosition <= dcp + _vector[i].Length), // current cp is within range of current value
                "Span vector is corrupted!"
            );
        }
#endif

        if (cp < CurrentSpanStart)
            // Need to start from 0 again
            CurrentPosition = CurrentSpanStart = _current = Length = 0;

        // Advance to value containing cp

        Span<T> span = new();

        while (_current < _vector.Count
               && CurrentSpanStart + (span = _vector[_current]).Length <= cp)
        {
            CurrentSpanStart += span.Length;
            _current++;
        }

        if (_current < _vector.Count)
        {
            Length = _vector[_current].Length - cp + CurrentSpanStart;
            CurrentPosition = cp;
            return true;
        }

        Length = _defaultSpan.Length;
        CurrentPosition = Math.Min(cp, CurrentSpanStart);
        return false;
    }


    internal int CurrentSpanStart { get; private set; }


    internal int Length { get; private set; }


    internal int CurrentPosition { get; private set; }


    internal T CurrentValue => _current >= _vector.Count ? _defaultSpan.Value : _vector[_current].Value;
}