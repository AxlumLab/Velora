// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;

// This is a variant of WeakHashtable that works when the keys are value-types.
// In particular:
//  1. Do not create weak references to a value-type key.  That makes no sense -
//      the GC system doesn't manage the key itself, but only boxes holding the
//      key.  The lifetime of a particular box is irrelevant, and the "lifetime"
//      concept doesn't apply to a value-type.
//  2. Use value-semantics in equality tests.  (Object.Equals, not Object.ReferenceEquals).
//      Reference-semantics tests whether the two boxes are the same, which
//      is largely a coincidence of how the boxes arrived here.
//  3. A few small perf or style improvements over the WeakHashtable code.

namespace MS.Internal;

internal sealed class WeakObjectHashtable : Hashtable, IWeakHashtable
{
    private static readonly IEqualityComparer _comparer = new WeakKeyComparer();

    private long _lastGlobalMem;
    private int _lastHashCount;

    internal WeakObjectHashtable()
        : base(_comparer)
    {
    }

    public void SetWeak(object key, object value)
    {
        ScavengeKeys();
        WrapKey(ref key);
        this[key] = value;
    }

    public object UnwrapKey(object key)
    {
        return key is EqualityWeakReference keyRef ? keyRef.Target : key;
    }

    private void WrapKey(ref object key)
    {
        if (key != null && !key.GetType().IsValueType) key = new EqualityWeakReference(key);
    }

    private void ScavengeKeys()
    {
        var hashCount = Count;

        if (hashCount == 0) return;

        if (_lastHashCount == 0)
        {
            _lastHashCount = hashCount;
            return;
        }

        var globalMem = GC.GetTotalMemory(false);

        if (_lastGlobalMem == 0)
        {
            _lastGlobalMem = globalMem;
            return;
        }

        var memDelta = globalMem - _lastGlobalMem;
        long hashDelta = hashCount - _lastHashCount;

        if (memDelta < 0 && hashDelta >= 0)
        {
            // Perform a scavenge through our keys, looking
            // for dead references.
            ArrayList cleanupList = null;
            foreach (var o in Keys)
                if (o is EqualityWeakReference wr && !wr.IsAlive)
                {
                    cleanupList ??= new ArrayList();

                    cleanupList.Add(wr);
                }

            if (cleanupList != null)
                foreach (var o in cleanupList)
                    Remove(o);
        }

        _lastGlobalMem = globalMem;
        _lastHashCount = hashCount;
    }

    private class WeakKeyComparer : IEqualityComparer
    {
        bool IEqualityComparer.Equals(object x, object y)
        {
            if (x == null) return y == null;

            if (y == null || x.GetHashCode() != y.GetHashCode()) return false;

            if (ReferenceEquals(x, y)) return true;

            EqualityWeakReference wY;

            if (x is EqualityWeakReference wX)
            {
                x = wX.Target;
                if (x == null)
                    // if a reference-type key has been GC'd, the weak-ref
                    // wrapper can only match itself.  We've already checked
                    // that via ReferenceEquals.
                    return false;
            }

            if ((wY = y as EqualityWeakReference) != null)
            {
                y = wY.Target;
                if (y == null)
                    // if a reference-type key has been GC'd, the weak-ref
                    // wrapper can only match itself.  We've already checked
                    // that via ReferenceEquals.
                    return false;
            }

            return Equals(x, y);
        }

        int IEqualityComparer.GetHashCode(object obj)
        {
            return obj.GetHashCode();
        }
    }

    internal sealed class EqualityWeakReference
    {
        private readonly int _hashCode;
        private readonly WeakReference _weakRef;

        internal EqualityWeakReference(object o)
        {
            _weakRef = new WeakReference(o);
            _hashCode = o.GetHashCode();
        }

        public bool IsAlive => _weakRef.IsAlive;

        public object Target => _weakRef.Target;

        public override bool Equals(object o)
        {
            if (o == null) return false;

            if (o.GetHashCode() != _hashCode) return false;

            if (o == this || ReferenceEquals(o, Target)) return true;

            return false;
        }

        public override int GetHashCode()
        {
            return _hashCode;
        }
    }
}