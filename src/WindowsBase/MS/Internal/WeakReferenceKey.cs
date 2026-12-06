// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Utility;

internal class WeakReferenceKey<T>
{
    private readonly int _hashCode;

    private readonly WeakReference _item;

    public WeakReferenceKey(T item)
    {
        Invariant.Assert(item != null);

        _item = new WeakReference(item);
        _hashCode = item.GetHashCode();
    }

    public T Item => (T)_item.Target;

    public override bool Equals(object o)
    {
        if (o == this)
            return true;

        if (o is WeakReferenceKey<T> key)
        {
            var item = Item;

            if (item == null)
                return false; // a stale key matches nothing (except itself)

            return _hashCode == key._hashCode &&
                   Equals(item, key.Item);
        }

        return false;
    }

    public override int GetHashCode()
    {
        return _hashCode;
    }
}