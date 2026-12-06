// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;

// This was ripped from the BCL's WeakHashtable and the namespace was changed.
//
// This class doesn't work when the keys are value-types.
// If that's the case, use the class WeakObjectHashtable instead.

namespace MS.Internal;

internal sealed class WeakHashtable : Hashtable, IWeakHashtable
{
    private static readonly IEqualityComparer _comparer = new WeakKeyComparer();

    private long _lastGlobalMem;
    private int _lastHashCount;

    internal WeakHashtable()
        : base(_comparer)
    {
    }

    public override void Clear()
    {
        base.Clear();
    }

    public override void Remove(object key)
    {
        base.Remove(key);
    }

    public void SetWeak(object key, object value)
    {
        Debug.Assert(!key.GetType().IsValueType,
            "WeakHashtable doesn't support value-type keys.  Use WeakObjectHashtable instead.");
        ScavengeKeys();
        this[new EqualityWeakReference(key)] = value;
    }

    public object UnwrapKey(object key)
    {
        var keyRef = key as EqualityWeakReference;
        return keyRef?.Target;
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

        var memDelta = (globalMem - _lastGlobalMem) / (float)_lastGlobalMem;
        var hashDelta = (hashCount - _lastHashCount) / (float)_lastHashCount;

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

    // choose the hashtable implementation that works for the key type
    public static IWeakHashtable FromKeyType(Type tKey)
    {
        if (tKey == typeof(object) || tKey.IsValueType) return new WeakObjectHashtable();

        return new WeakHashtable();
    }

    private class WeakKeyComparer : IEqualityComparer
    {
        bool IEqualityComparer.Equals(object x, object y)
        {
            if (x == null) return y == null;

            if (y != null && x.GetHashCode() == y.GetHashCode())
            {
                var wX = x as EqualityWeakReference;
                var wY = y as EqualityWeakReference;

                //Both WeakReferences are gc'd and they both had the same hash
                //Since this is only used in Weak Hash table races are not really an issue.
                if (wX != null && wY != null && !wY.IsAlive && !wX.IsAlive) return true;

                if (wX != null) x = wX.Target;

                if (wY != null) y = wY.Target;

                return ReferenceEquals(x, y);
            }

            return false;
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