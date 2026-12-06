// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//+-----------------------------------------------------------------------
//
//
//
//  Contents:  Generic span types
//
//             [As of this creation, C# has no real generic type system]
//

using System.Collections;
using MS.Utility;

namespace MS.Internal;

internal class SpanVector : IEnumerable
{
    private static readonly Equals _referenceEquals = ReferenceEquals;
    private static readonly Equals _equals = Equals;

    private FrugalStructList<Span> _spans;

    public SpanVector(object defaultObject)
        : this(
            defaultObject,
            new FrugalStructList<Span>()
        )
    {
    }

    internal SpanVector(
        object defaultObject,
        FrugalStructList<Span> spans
    )
    {
        Default = defaultObject;
        _spans = spans;
    }

    public int Count => _spans.Count;

    public object Default { get; }

    public Span this[int index] => _spans[index];


    public IEnumerator GetEnumerator()
    {
        return new SpanEnumerator(this);
    }

    private void Add(Span span)
    {
        _spans.Add(span);
    }

    internal virtual void Delete(int index, int count, ref SpanPosition latestPosition)
    {
        DeleteInternal(index, count);

        if (index <= latestPosition.Index)
            latestPosition = new SpanPosition();
    }

    private void DeleteInternal(int index, int count)
    {
        // Do removes highest index to lowest to minimize the number
        // of array entires copied.
        for (var i = index + count - 1; i >= index; --i) _spans.RemoveAt(i);
    }

    private void Insert(int index, int count)
    {
        for (var c = 0; c < count; c++)
            _spans.Insert(index, new Span(null, 0));
    }


    internal bool FindSpan(int cp, SpanPosition latestPosition, out SpanPosition spanPosition)
    {
        Debug.Assert(cp >= 0);

        var spanCount = _spans.Count;
        int spanIndex, spanCP;

        if (cp == 0)
        {
            // CP zero always corresponds to span index zero
            spanIndex = 0;
            spanCP = 0;
        }
        else if (cp >= latestPosition.CP || cp * 2 < latestPosition.CP)
        {
            // One of the following is true:
            //  1.  cp is after the latest position (the most recently accessed span)
            //  2.  cp is closer to zero than to the latest position
            if (cp >= latestPosition.CP)
            {
                // case 1: scan forward from the latest position
                spanIndex = latestPosition.Index;
                spanCP = latestPosition.CP;
            }
            else
            {
                // case 2: scan forward from the start of the span vector
                spanIndex = 0;
                spanCP = 0;
            }

            // Scan forward until we find the Span that contains the specified CP or
            // reach the end of the SpanVector
            for (; spanIndex < spanCount; ++spanIndex)
            {
                var spanLength = _spans[spanIndex].Length;

                if (cp < spanCP + spanLength) break;

                spanCP += spanLength;
            }
        }
        else
        {
            // The specified CP is before the latest position but closer to it than to zero;
            // therefore scan backwards from the latest position
            spanIndex = latestPosition.Index;
            spanCP = latestPosition.CP;

            while (spanCP > cp)
            {
                Debug.Assert(spanIndex > 0);
                spanCP -= _spans[--spanIndex].Length;
            }
        }

        // Return index and cp of span in out param.
        spanPosition = new SpanPosition(spanIndex, spanCP);

        // Return true if the span is in range.
        return spanIndex != spanCount;
    }


    public void SetValue(int first, int length, object element)
    {
        Set(first, length, element, _equals, new SpanPosition());
    }

    public SpanPosition SetValue(int first, int length, object element, SpanPosition spanPosition)
    {
        return Set(first, length, element, _equals, spanPosition);
    }

    public void SetReference(int first, int length, object element)
    {
        Set(first, length, element, _referenceEquals, new SpanPosition());
    }

    public SpanPosition SetReference(int first, int length, object element, SpanPosition spanPosition)
    {
        return Set(first, length, element, _referenceEquals, spanPosition);
    }


    private SpanPosition Set(int first, int length, object element, Equals equals, SpanPosition spanPosition)
    {
        var inRange = FindSpan(first, spanPosition, out spanPosition);

        // fs = index of first span partly or completely updated
        // fc = character index at start of fs
        var fs = spanPosition.Index;
        var fc = spanPosition.CP;

        // Find the span that contains the first affected cp
        if (!inRange)
        {
            // The first cp is past the end of the last span
            if (fc < first)
                // Create default run up to first
                Add(new Span(Default, first - fc));

            if (Count > 0
                && equals(_spans[Count - 1].Element, element))
            {
                // New Element matches end Element, just extend end Element
                _spans[Count - 1].Length += length;

                // Make sure fs and fc still agree
                if (fs == Count) fc += length;
            }
            else
            {
                Add(new Span(element, length));
            }
        }
        else
        {
            // Now find the last span affected by the update

            var ls = fs;
            var lc = fc;
            while (ls < Count
                   && lc + _spans[ls].Length <= first + length)
            {
                lc += _spans[ls].Length;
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
                    && equals(_spans[fs - 1].Element, element))
                {
                    // Expand update area over previous run of equal classification
                    fs--;
                    fc -= _spans[fs].Length;
                    first = fc;
                    length += _spans[fs].Length;
                }
            }
            else
            {
                // Item at [fs] is partially replaced. Check if it is same as update
                if (equals(_spans[fs].Element, element))
                {
                    // Expand update area back to start of first affected equal valued run
                    length = first + length - fc;
                    first = fc;
                }
            }

            // Expand update region forwards to include existing Spans of identical
            // Element type

            if (ls < Count
                && equals(_spans[ls].Element, element))
            {
                // Extend update region to end of existing split run

                length = lc + _spans[ls].Length - first;
                lc += _spans[ls].Length;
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
                    _spans[fs].Length = first - fc;
                    _spans[fs + 1] = new Span(element, length);
                }
                else
                {
                    // Updated item replaces [fs]
                    if (Count != fs + 1)
                        if (!Resize(fs + 1))
                            throw new OutOfMemoryException();
                    _spans[fs] = new Span(element, length);
                }
            }
            else
            {
                // Record partial elementtype at end, if any

                object trailingElement = null;
                var trailingLength = 0;

                if (first + length > lc)
                {
                    trailingElement = _spans[ls].Element;
                    trailingLength = lc + _spans[ls].Length - (first + length);
                }

                // Calculate change in number of Spans

                var spanDelta = 1 // The new span
                                + (first > fc ? 1 : 0) // part span at start
                                - (ls - fs); // existing affected span count

                // Note part span at end doesn't affect the calculation - the run may need
                // updating, but it doesn't need creating.

                if (spanDelta < 0)
                {
                    DeleteInternal(fs + 1, -spanDelta);
                }
                else if (spanDelta > 0)
                {
                    Insert(fs + 1, spanDelta);
                    // Initialize inserted Spans
                    for (var i = 0; i < spanDelta; i++) _spans[fs + 1 + i] = new Span(null, 0);
                }

                // Assign Element values

                // Correct Length of split span before updated range

                if (fc < first)
                {
                    _spans[fs].Length = first - fc;
                    fs++;
                    fc = first;
                }

                // Record Element type for updated range

                _spans[fs] = new Span(element, length);
                fs++;
                fc += length;

                // Correct Length of split span following updated range

                if (lc < first + length) _spans[fs] = new Span(trailingElement, trailingLength);
            }
        }

        // Return a known valid span position.
        return new SpanPosition(fs, fc);
    }

    private bool Resize(int targetCount)
    {
        if (targetCount > Count)
            for (var c = 0; c < targetCount - Count; c++)
                _spans.Add(new Span(null, 0));
        else if (targetCount < Count) DeleteInternal(targetCount, Count - targetCount);

        return true;
    }
}

internal delegate bool Equals(object first, object second);

internal sealed class SpanEnumerator : IEnumerator
{
    private readonly SpanVector _spans;
    private int _current; // current span

    internal SpanEnumerator(SpanVector spans)
    {
        _spans = spans;
        _current = -1;
    }

    public object Current => _spans[_current];

    public bool MoveNext()
    {
        _current++;
        return _current < _spans.Count ? true : false;
    }

    public void Reset()
    {
        _current = -1;
    }
}

internal struct SpanPosition
{
    internal SpanPosition(int spanIndex, int spanCP)
    {
        Index = spanIndex;
        CP = spanCP;
    }

    internal int Index { get; }

    internal int CP { get; }
}

internal struct SpanRider
{
    public SpanRider(SpanVector spans) : this(spans, new SpanPosition(), 0)
    {
    }

    public SpanRider(SpanVector spans, SpanPosition latestPosition) : this(spans, latestPosition, latestPosition.CP)
    {
    }

    public SpanRider(SpanVector spans, SpanPosition latestPosition, int cp)
    {
        _spans = spans;
        _spanPosition = new SpanPosition();
        CurrentPosition = 0;
        Length = 0;
        At(latestPosition, cp);
    }

    public bool At(int cp)
    {
        return At(_spanPosition, cp);
    }

    public bool At(SpanPosition latestPosition, int cp)
    {
        var inRange = _spans.FindSpan(cp, latestPosition, out _spanPosition);
        if (inRange)
        {
            // cp is in range:
            //  - Length is the distance to the end of the span
            //  - CurrentPosition is cp
            Length = _spans[_spanPosition.Index].Length - (cp - _spanPosition.CP);
            CurrentPosition = cp;
        }
        else
        {
            // cp is out of range:
            //  - Length is the default span length
            //  - CurrentPosition is the end of the last span
            Length = int.MaxValue;
            CurrentPosition = _spanPosition.CP;
        }

        return inRange;
    }

    public int CurrentSpanStart => _spanPosition.CP;

    public int Length { get; private set; }

    public int CurrentPosition { get; private set; }

    public object CurrentElement =>
        _spanPosition.Index >= _spans.Count ? _spans.Default : _spans[_spanPosition.Index].Element;

    public int CurrentSpanIndex => _spanPosition.Index;

    public SpanPosition SpanPosition => _spanPosition;


    private readonly SpanVector _spans; // vector of spans
    private SpanPosition _spanPosition; // index and cp of current span
}