// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace System.Windows;

public struct LocalValueEnumerator : IEnumerator
{
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        if (obj is LocalValueEnumerator other)
            return Count == other.Count &&
                   _index == other._index &&
                   _snapshot == other._snapshot;

        // being compared against something that isn't a LocalValueEnumerator.
        return false;
    }

    public static bool operator ==(LocalValueEnumerator obj1, LocalValueEnumerator obj2)
    {
        return obj1.Equals(obj2);
    }

    public static bool operator !=(LocalValueEnumerator obj1, LocalValueEnumerator obj2)
    {
        return !(obj1 == obj2);
    }

    public LocalValueEntry Current
    {
        get
        {
            if (_index == -1)
                // IEnumerator.Current is documented to throw this exception
                throw new InvalidOperationException(SR.LocalValueEnumerationReset);

            if (_index >= Count)
                // IEnumerator.Current is documented to throw this exception
                throw new InvalidOperationException(SR.LocalValueEnumerationOutOfBounds);

            return _snapshot[_index];
        }
    }

    object IEnumerator.Current => Current;

    public bool MoveNext()
    {
        _index++;

        return _index < Count;
    }

    public void Reset()
    {
        _index = -1;
    }

    public int Count { get; }

    internal LocalValueEnumerator(LocalValueEntry[] snapshot, int count)
    {
        _index = -1;
        Count = count;
        _snapshot = snapshot;
    }

    private int _index;
    private readonly LocalValueEntry[] _snapshot;
}

public struct LocalValueEntry
{
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        var other = (LocalValueEntry)obj;

        return _dp == other._dp &&
               _value == other._value;
    }

    public static bool operator ==(LocalValueEntry obj1, LocalValueEntry obj2)
    {
        return obj1.Equals(obj2);
    }

    public static bool operator !=(LocalValueEntry obj1, LocalValueEntry obj2)
    {
        return !(obj1 == obj2);
    }

    public DependencyProperty Property => _dp;

    public object Value => _value;

    internal LocalValueEntry(DependencyProperty dp, object value)
    {
        _dp = dp;
        _value = value;
    }

    // Internal here because we need to change these around when building
    //  the snapshot for the LocalValueEnumerator, and we can't make internal
    //  setters when we have public getters.
    internal DependencyProperty _dp;
    internal object _value;
}