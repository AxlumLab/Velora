// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace System.Windows.Media.Animation;

public class ClockCollection : ICollection<Clock>
{
    private readonly Clock _owner;


    internal ClockCollection(Clock owner)
    {
        Debug.Assert(owner != null, "ClockCollection must have a non-null owner.");
        _owner = owner;
    }

    private ClockCollection()
    {
        Debug.Fail("Parameterless constructor is illegal for ClockCollection.");
    }


    public Clock this[int index]
    {
        get
        {
            //                 _owner.VerifyAccess();

            List<Clock> list = null;

            if (_owner is ClockGroup clockGroup) list = clockGroup.InternalChildren;

            if (list == null) throw new ArgumentOutOfRangeException(nameof(index));

            return list[index];
        }
    }


    public int Count
    {
        get
        {
            //                 _owner.VerifyAccess();
            if (_owner is ClockGroup clockGroup)
            {
                var childList = clockGroup.InternalChildren;
                if (childList != null) return childList.Count;
            }

            return 0;
        }
    }

    public bool IsReadOnly => true;


    public void Clear()
    {
        throw new NotSupportedException();
    }

    public void Add(Clock item)
    {
        throw new NotSupportedException();
    }

    public bool Remove(Clock item)
    {
        throw new NotSupportedException();
    }

    public bool Contains(Clock item)
    {
        ArgumentNullException.ThrowIfNull(item);

        foreach (var t in this)
            // the enumerator will not contain nulls
            if (t.Equals(item))
                return true;

        return false;
    }

    public void CopyTo(Clock[] array, int index)
    {
        //             _owner.VerifyAccess();


        if (_owner is ClockGroup clockGroup)
        {
            var list = clockGroup.InternalChildren;

            // Get free parameter validation from Array.Copy
            list?.CopyTo(array, index);
        }

        // Need to perform parameter validation in the list == null case
    }


    IEnumerator<Clock> IEnumerable<Clock>.GetEnumerator()
    {
        //             _owner.VerifyAccess();

        List<Clock> list = null;

        if (_owner is ClockGroup clockGroup) list = clockGroup.InternalChildren;

        if (list != null) return list.GetEnumerator();

        return new ClockEnumerator(_owner);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return new ClockEnumerator(_owner);
    }

    public override bool Equals(object obj)
    {
        if (obj is ClockCollection) return this == (ClockCollection)obj;

        return false;
    }

    public static bool Equals(ClockCollection objA, ClockCollection objB)
    {
        return objA == objB;
    }

    public static bool operator ==(ClockCollection objA, ClockCollection objB)
    {
        if (ReferenceEquals(objA, objB))
            // Exact same object.
            return true;

        if (ReferenceEquals(objA, null)
            || ReferenceEquals(objB, null))
            // One is null, the other isn't.
            return false;

        // Both are non-null.
        return objA._owner == objB._owner;
    }

    public static bool operator !=(ClockCollection objA, ClockCollection objB)
    {
        return !(objA == objB);
    }

    public override int GetHashCode()
    {
        return _owner.GetHashCode();
    }


    internal struct ClockEnumerator : IEnumerator<Clock>
    {
        internal ClockEnumerator(Clock owner)
        {
            _owner = owner;
        }


        public void Dispose()
        {
            // The enumerator doesn't do much, so we don't have to do
            // anything to dispose it.
        }


        Clock IEnumerator<Clock>.Current => throw new InvalidOperationException(SR.Timing_EnumeratorOutOfRange);


        object IEnumerator.Current => ((IEnumerator<Clock>)this).Current;

        void IEnumerator.Reset()
        {
            throw new NotImplementedException();
        }


        public bool MoveNext()
        {
            // If the collection is no longer empty, it means it was
            // modified and we should thrown an exception. Otherwise, we
            // are still valid, but the collection is empty so we should
            // just return false.

            //                 _owner.VerifyAccess();


            if (_owner is ClockGroup clockGroup && clockGroup.InternalChildren != null)
                throw new InvalidOperationException(SR.Timing_EnumeratorInvalidated);

            return false;
        }


        private readonly Clock _owner;
    }
}