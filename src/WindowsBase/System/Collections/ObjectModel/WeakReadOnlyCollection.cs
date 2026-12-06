// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


// This is basically copied from ReadOnlyCollection<T>, with just enough modification
// to support storage of items as WeakReferences.  Use of internal BCL features
// is commented out.

// Most of the O(N) operations - Contains, IndexOf, etc. -
// are implemented by simply exploding the base list into a List<T>.  This isn't
// particularly efficient, but we don't expect to use these methods very often.

// The important scenario is one where we need WR not because we expect the targets
// to die (we don't), but because we need to avoid creating cycles containing the
// WeakReadOnlyCollection.  Thus we don't check for WR.Target==null.

using System.Runtime.InteropServices;
using System.Threading;

namespace System.Collections.ObjectModel;

[Serializable]
[ComVisible(false)]
//[DebuggerTypeProxy(typeof(Mscorlib_CollectionDebugView<>))]
[DebuggerDisplay("Count = {Count}")]
internal class WeakReadOnlyCollection<T> : IList<T>, IList
{
    [NonSerialized] private object _syncRoot;

    //IList<T> list;
    private IList<WeakReference> list;

    public WeakReadOnlyCollection(IList<WeakReference> list)
    {
        // assumption: the WRs in list refer to T's
        ArgumentNullException.ThrowIfNull(list);
        this.list = list;
    }

    public T this[int index] =>
        //get { return list[index]; }
        (T)list[index].Target;

    bool ICollection.IsSynchronized => false;

    object ICollection.SyncRoot
    {
        get
        {
            if (_syncRoot == null)
            {
                if (list is ICollection c)
                    _syncRoot = c.SyncRoot;
                else
                    Interlocked.CompareExchange<object>(ref _syncRoot, new object(), null);
            }

            return _syncRoot;
        }
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1)
            //ThrowHelper.ThrowArgumentException(ExceptionResource.Arg_RankMultiDimNotSupported);
            throw new ArgumentException(SR.Arg_RankMultiDimNotSupported);

        if (array.GetLowerBound(0) != 0)
            //ThrowHelper.ThrowArgumentException(ExceptionResource.Arg_NonZeroLowerBound);
            throw new ArgumentException(SR.Arg_NonZeroLowerBound);

        if (index < 0)
            //ThrowHelper.ThrowArgumentOutOfRangeException(ExceptionArgument.arrayIndex, ExceptionResource.ArgumentOutOfRange_NeedNonNegNum);
            throw new ArgumentOutOfRangeException(nameof(index), SR.ArgumentOutOfRange_NeedNonNegNum);

        if (array.Length - index < Count)
            //ThrowHelper.ThrowArgumentException(ExceptionResource.Arg_ArrayPlusOffTooSmall);
            throw new ArgumentException(SR.Arg_ArrayPlusOffTooSmall);

        var dlist = CreateDereferencedList();
        if (array is T[] items)
        {
            dlist.CopyTo(items, index);
        }
        else
        {
            //
            // Catch the obvious case assignment will fail.
            // We can found all possible problems by doing the check though.
            // For example, if the element type of the Array is derived from T,
            // we can't figure out if we can successfully copy the element beforehand.
            //
            var targetType = array.GetType().GetElementType();
            var sourceType = typeof(T);
            if (!(targetType.IsAssignableFrom(sourceType) || sourceType.IsAssignableFrom(targetType)))
                //ThrowHelper.ThrowArgumentException(ExceptionResource.Argument_InvalidArrayType);
                throw new ArgumentException(SR.Argument_InvalidArrayType);

            //
            // We can't cast array of value type to object[], so we don't support
            // widening of primitive types here.
            //
            if (array is not object[] objects)
                //ThrowHelper.ThrowArgumentException(ExceptionResource.Argument_InvalidArrayType);
                throw new ArgumentException(SR.Argument_InvalidArrayType);

            var count = dlist.Count;
            try
            {
                for (var i = 0; i < count; i++) objects[index++] = dlist[i];
            }
            catch (ArrayTypeMismatchException)
            {
                //ThrowHelper.ThrowArgumentException(ExceptionResource.Argument_InvalidArrayType);
                throw new ArgumentException(SR.Argument_InvalidArrayType);
            }
        }
    }

    bool IList.IsFixedSize => true;

    bool IList.IsReadOnly => true;

    object IList.this[int index]
    {
        //get { return list[index]; }
        get => (T)list[index].Target;
        set => throw
            //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
            new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    int IList.Add(object value)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
        //return -1;
    }

    void IList.Clear()
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    bool IList.Contains(object value)
    {
        if (IsCompatibleObject(value)) return Contains((T)value);
        return false;
    }

    int IList.IndexOf(object value)
    {
        if (IsCompatibleObject(value)) return IndexOf((T)value);
        return -1;
    }

    void IList.Insert(int index, object value)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    void IList.Remove(object value)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    void IList.RemoveAt(int index)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    public int Count => list.Count;

    public bool Contains(T value)
    {
        //return list.Contains(value);
        return CreateDereferencedList().Contains(value);
    }

    public void CopyTo(T[] array, int index)
    {
        //list.CopyTo(array, index);
        CreateDereferencedList().CopyTo(array, index);
    }

    public IEnumerator<T> GetEnumerator()
    {
        //return list.GetEnumerator();
        return new WeakEnumerator(list.GetEnumerator());
    }

    public int IndexOf(T value)
    {
        //return list.IndexOf(value);
        return CreateDereferencedList().IndexOf(value);
    }

    /*
    protected IList<T> Items {
        get {
            return list;
        }
    }
    */

    bool ICollection<T>.IsReadOnly => true;

    T IList<T>.this[int index]
    {
        //get { return list[index]; }
        get => (T)list[index].Target;
        set => throw
            //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
            new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    void ICollection<T>.Add(T value)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    void ICollection<T>.Clear()
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    void IList<T>.Insert(int index, T value)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    bool ICollection<T>.Remove(T value)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
        //return false;
    }

    void IList<T>.RemoveAt(int index)
    {
        //ThrowHelper.ThrowNotSupportedException(ExceptionResource.NotSupported_ReadOnlyCollection);
        throw new NotSupportedException(SR.NotSupported_ReadOnlyCollection);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        //return ((IEnumerable)list).GetEnumerator();
        return new WeakEnumerator(((IEnumerable)list).GetEnumerator());
    }

    private static bool IsCompatibleObject(object value)
    {
        // Non-null values are fine.  Only accept nulls if T is a class or Nullable<U>.
        // Note that default(T) is not equal to null for value types except when T is Nullable<U>.
        return value is T || (value == null && default(T) == null);
    }

    private IList<T> CreateDereferencedList()
    {
        var n = list.Count;
        List<T> newList = new(n);
        for (var i = 0; i < n; ++i) newList.Add((T)list[i].Target);
        return newList;
    }

    private class WeakEnumerator : IEnumerator<T>, IEnumerator
    {
        private readonly IEnumerator ie;

        public WeakEnumerator(IEnumerator ie)
        {
            this.ie = ie;
        }

        public void Dispose()
        {
        }

        public bool MoveNext()
        {
            return ie.MoveNext();
        }

        public T Current
        {
            get
            {
                if (ie.Current is WeakReference wr)
                    return (T)wr.Target;
                return default;
            }
        }

        object IEnumerator.Current => Current;

        void IEnumerator.Reset()
        {
            ie.Reset();
        }
    }
}