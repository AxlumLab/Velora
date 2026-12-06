// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//      The VisualCollection implementation is based on the
//      CLR's Lightning ArrayList implementation.

using System.Collections;
using MS.Internal;

namespace System.Windows.Media;

public sealed class VisualCollection : ICollection
{
    private const int c_defaultCapacity = 4;
    private const float c_growFactor = 1.5f;
    private readonly Visual _owner;

    // We reserve bit 1 to keep track of readonly state.  Bits
    // 32..2 are used for our version counter.
    //
    //              Version                RO
    // +----------------------------------+---+
    // |        bit 32..2                 | 1 |
    // +----------------------------------+---+
    //
    private uint _data;

    public VisualCollection(Visual parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        _owner = parent;
    }

    internal int InternalCount { get; private set; }

    internal Visual[] InternalArray { get; private set; }

    public bool IsReadOnly
    {
        get
        {
            VerifyAPIReadOnly();

            return IsReadOnlyInternal;
        }
    }

    internal int InternalCapacity
    {
        get => InternalArray != null ? InternalArray.Length : 0;
        set
        {
            var currentCapacity = InternalArray != null ? InternalArray.Length : 0;
            if (value != currentCapacity)
            {
                if (value < InternalCount)
                    throw new ArgumentOutOfRangeException(nameof(value), SR.VisualCollection_NotEnoughCapacity);
                if (value > 0)
                {
                    var newItems = new Visual[value];
                    if (InternalCount > 0)
                    {
                        Debug.Assert(InternalArray != null);
                        Array.Copy(InternalArray, 0, newItems, 0, InternalCount);
                    }

                    InternalArray = newItems;
                }
                else
                {
                    Debug.Assert(value == 0, "There shouldn't be a case where value != 0.");
                    Debug.Assert(InternalCount == 0, "Size must be 0 here.");
                    InternalArray = null;
                }
            }
        }
    }

    public int Capacity
    {
        get
        {
            VerifyAPIReadOnly();

            return InternalCapacity;
        }
        set
        {
            VerifyAPIReadWrite();

            InternalCapacity = value;
        }
    }

    public Visual this[int index]
    {
        get
        {
            // We should likely skip the context checks here for performance reasons.
            // The guy who gets the Visual won't be able to access the Visual anyway if he is in the wrong context.
            // MediaSystem.VerifyContext(_owner);

            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, InternalCount);
            return InternalArray[index];
        }
        set
        {
            VerifyAPIReadWrite(value);

            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, InternalCount);

            var child = InternalArray[index];

            if (value == null && child != null)
            {
                DisconnectChild(index);
            }
            else if (value != null)
            {
                if (child != null) throw new ArgumentException(SR.VisualCollection_EntryInUse);
                if (value._parent != null // Only a visual that isn't a visual parent or
                    || value.IsRootElement) // are a root node of a visual target can be set into the collection.
                    throw new ArgumentException(SR.VisualCollection_VisualHasParent);

                ConnectChild(index, value);
            }
        }
    }

    private uint Version =>
        // >> 1 because bit 1 is our read-only flag.  See comments
        // on the _data field.
        _data >> 1;

    private bool IsReadOnlyInternal =>
        // Bit 1 is our read-only flag.  See comments on the _data field.
        (_data & 0x01) == 0x01;

    public int Count
    {
        get
        {
            VerifyAPIReadOnly();

            return InternalCount;
        }
    }

    public bool IsSynchronized
    {
        get
        {
            VerifyAPIReadOnly();

            return false;
        }
    }


    public object SyncRoot
    {
        get
        {
            VerifyAPIReadOnly();

            return this;
        }
    }

    public void CopyTo(Array array, int index)
    {
        VerifyAPIReadOnly();

        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1) throw new ArgumentException(SR.Collection_BadRank);

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - InternalCount);

        // System.Array does not have a CopyTo method that takes a count. Therefore
        // the loop is programmed here out.
        for (var i = 0; i < InternalCount; i++) array.SetValue(InternalArray[i], i + index);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    internal void VerifyAPIReadOnly()
    {
        Debug.Assert(_owner != null);
        _owner.VerifyAPIReadOnly();
    }

    internal void VerifyAPIReadOnly(Visual other)
    {
        Debug.Assert(_owner != null);
        _owner.VerifyAPIReadOnly(other);
    }

    internal void VerifyAPIReadWrite()
    {
        Debug.Assert(_owner != null);
        _owner.VerifyAPIReadWrite();
        VerifyNotReadOnly();
    }

    internal void VerifyAPIReadWrite(Visual other)
    {
        Debug.Assert(_owner != null);
        _owner.VerifyAPIReadWrite(other);
        VerifyNotReadOnly();
    }

    internal void VerifyNotReadOnly()
    {
        if (IsReadOnlyInternal) throw new InvalidOperationException(SR.VisualCollection_ReadOnly);
    }

    public void CopyTo(Visual[] array, int index)
    {
        // Remark: This is the strongly typed version of the ICollection.CopyTo method.
        // FXCop requires us to implement this method.

        VerifyAPIReadOnly();

        ArgumentNullException.ThrowIfNull(array);

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, array.Length - InternalCount);

        // System.Array does not have a CopyTo method that takes a count. Therefore
        // the loop is programmed here out.
        for (var i = 0; i < InternalCount; i++) array[i + index] = InternalArray[i];
    }


    private void EnsureCapacity(int min)
    {
        if (InternalCapacity < min) InternalCapacity = Math.Max(min, (int)(InternalCapacity * c_growFactor));
    }

    private void ConnectChild(int index, Visual value)
    {
        //
        // -- Approved By The Core Team --
        //
        // Do not allow foreign threads to change the tree.
        // (This is a noop if this object is not assigned to a Dispatcher.)
        //
        // We also need to ensure that the tree is homogenous with respect
        // to the dispatchers that the elements belong to.
        //
        _owner.VerifyAccess();
        value.VerifyAccess();

        // It is invalid to modify the children collection that we 
        // might be iterating during a property invalidation tree walk.
        if (_owner.IsVisualChildrenIterationInProgress)
            throw new InvalidOperationException(SR.CannotModifyVisualChildrenDuringTreeWalk);

        Debug.Assert(value != null);
        Debug.Assert(InternalArray[index] == null);
        Debug.Assert(value._parent == null);
        Debug.Assert(!value.IsRootElement);

        value._parentIndex = index;
        InternalArray[index] = value;
        IncrementVersion();

        // Notify the Visual tree about the children changes. 
        _owner.InternalAddVisualChild(value);
    }

    private void DisconnectChild(int index)
    {
        Debug.Assert(InternalArray[index] != null);

        var child = InternalArray[index];

        //
        // -- Approved By The Core Team --
        //
        // Do not allow foreign threads to change the tree.
        // (This is a noop if this object is not assigned to a Dispatcher.)
        //
        child.VerifyAccess();

        var oldParent = VisualTreeHelper.GetContainingVisual2D(child._parent);
        var oldParentIndex = child._parentIndex;

        // It is invalid to modify the children collection that we 
        // might be iterating during a property invalidation tree walk.
        if (oldParent.IsVisualChildrenIterationInProgress)
            throw new InvalidOperationException(SR.CannotModifyVisualChildrenDuringTreeWalk);

        InternalArray[index] = null;

#if DEBUG
        child._parentIndex = -1;
#endif
        IncrementVersion();

        _owner.InternalRemoveVisualChild(child);
    }

    public int Add(Visual visual)
    {
        VerifyAPIReadWrite(visual);

        if (visual != null &&
            (visual._parent != null // Only visuals that are not connected to another tree
             || visual.IsRootElement)) // or a visual target can be added.
            throw new ArgumentException(SR.VisualCollection_VisualHasParent);


        if (InternalArray == null || InternalCount == InternalArray.Length) EnsureCapacity(InternalCount + 1);
        var addedPosition = InternalCount++;
        Debug.Assert(InternalArray[addedPosition] == null);
        if (visual != null) ConnectChild(addedPosition, visual);
        IncrementVersion();
        return addedPosition;
    }

    public int IndexOf(Visual visual)
    {
        VerifyAPIReadOnly();

        if (visual == null)
        {
            // If the passed in argument is null, we find the first index with a null
            // entry and return it.
            for (var i = 0; i < InternalCount; i++)
                if (InternalArray[i] == null)
                    return i;

            // No null entry found, return -1.
            return -1;
        }

        if (visual._parent != _owner) return -1;

        return visual._parentIndex;
    }

    public void Remove(Visual visual)
    {
        VerifyAPIReadWrite(visual);

        InternalRemove(visual);
    }

    private void InternalRemove(Visual visual)
    {
        var indexToRemove = -1;

        if (visual != null)
        {
            if (visual._parent != _owner)
                // If the Visual is not in this collection we silently return without
                // failing. This is the same behavior that ArrayList implements. See
                // also Windows OS 
                return;

            Debug.Assert(visual._parent != null);

            indexToRemove = visual._parentIndex;
            DisconnectChild(indexToRemove);
        }
        else
        {
            // This is the case where visual == null. We then remove the first null
            // entry.
            for (var i = 0; i < InternalCount; i++)
                if (InternalArray[i] == null)
                {
                    indexToRemove = i;
                    break;
                }
        }

        if (indexToRemove != -1)
        {
            --InternalCount;

            for (var i = indexToRemove; i < InternalCount; i++)
            {
                var child = InternalArray[i + 1];
                child?._parentIndex = i;
                InternalArray[i] = child;
            }

            InternalArray[InternalCount] = null;
        }
    }

    private void IncrementVersion()
    {
        // += 2 because bit 1 is our read-only flag.  Explicitly unchecked
        // because we expect this number to "roll over" after 2 billion calls.
        // See comments on _data field.
        unchecked
        {
            _data += 2;
        }
    }

    // Puts the collection into a ReadOnly state.  Viewport3DVisual does this
    // on construction to prevent the addition of 2D children.
    internal void SetReadOnly()
    {
        // Bit 1 is our read-only flag.  See comments on the _data field.
        _data |= 0x01;
    }

    public bool Contains(Visual visual)
    {
        VerifyAPIReadOnly(visual);

        if (visual == null)
        {
            for (var i = 0; i < InternalCount; i++)
                if (InternalArray[i] == null)
                    return true;

            return false;
        }

        return visual._parent == _owner;
    }

    public void Clear()
    {
        VerifyAPIReadWrite();

        for (var i = 0; i < InternalCount; i++)
        {
            if (InternalArray[i] != null)
            {
                Debug.Assert(InternalArray[i]._parent == _owner);
                DisconnectChild(i);
            }

            InternalArray[i] = null;
        }

        InternalCount = 0;
        IncrementVersion();
    }

    public void Insert(int index, Visual visual)
    {
        VerifyAPIReadWrite(visual);

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, InternalCount);

        if (visual != null &&
            (visual._parent != null // Only visuals that are not connected to another tree
             || visual.IsRootElement)) // or a visual target can be added.
            throw new ArgumentException(SR.VisualCollection_VisualHasParent);

        if (InternalArray == null || InternalCount == InternalArray.Length) EnsureCapacity(InternalCount + 1);

        for (var i = InternalCount - 1; i >= index; i--)
        {
            var child = InternalArray[i];
            child?._parentIndex = i + 1;
            InternalArray[i + 1] = child;
        }

        InternalArray[index] = null;

        InternalCount++;
        if (visual != null) ConnectChild(index, visual);
        // Note SetVisual that increments the version to ensure proper enumerator
        // functionality.
    }

    public void RemoveAt(int index)
    {
        VerifyAPIReadWrite();

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, InternalCount);

        InternalRemove(InternalArray[index]);
    }


    public void RemoveRange(int index, int count)
    {
        VerifyAPIReadWrite();

        // Do we really need this extra check index >= _size.
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, InternalCount - index);

        if (count > 0)
        {
            for (var i = index; i < index + count; i++)
                if (InternalArray[i] != null)
                {
                    DisconnectChild(i);
                    InternalArray[i] = null;
                }

            InternalCount -= count;
            for (var i = index; i < InternalCount; i++)
            {
                var child = InternalArray[i + count];
                child?._parentIndex = i;
                InternalArray[i] = child;
                InternalArray[i + count] = null;
            }

            IncrementVersion(); // Incrementing version number here to be consistent with the ArrayList
            // implementation.
        }
    }

    internal void Move(Visual visual, Visual destination)
    {
        int newIndex;
        int oldIndex;

        Invariant.Assert(visual != null, "we don't support moving a null visual");

        if (visual._parent == _owner)
        {
            oldIndex = visual._parentIndex;
            newIndex = destination != null ? destination._parentIndex : InternalCount;

            Debug.Assert(visual._parent != null);
            Debug.Assert(destination == null || destination._parent == visual._parent);
            Debug.Assert(newIndex >= 0 && newIndex <= InternalCount, "New index is invalid");

            if (oldIndex != newIndex)
            {
                if (oldIndex < newIndex)
                {
                    // move items left to right
                    // source Visual will get the index of one before the destination Visual
                    newIndex--;

                    for (var i = oldIndex; i < newIndex; i++)
                    {
                        var child = InternalArray[i + 1];
                        child?._parentIndex = i;
                        InternalArray[i] = child;
                    }
                }
                else
                {
                    // move items right to left
                    // source visual will get the index of the destination Visual, which will in turn
                    // be pushed to the right.

                    for (var i = oldIndex; i > newIndex; i--)
                    {
                        var child = InternalArray[i - 1];
                        child?._parentIndex = i;
                        InternalArray[i] = child;
                    }
                }

                visual._parentIndex = newIndex;
                InternalArray[newIndex] = visual;
            }
        }
    }

    public Enumerator GetEnumerator()
    {
        VerifyAPIReadOnly();

        return new Enumerator(this);
    }

    public struct Enumerator : IEnumerator
    {
        private readonly VisualCollection _collection;
        private int _index; // -1 means not started. -2 means that it reached the end.
        private readonly uint _version;
        private Visual _currentElement;

        internal Enumerator(VisualCollection collection)
        {
            _collection = collection;
            _index = -1; // not started.
            _version = _collection.Version;
            _currentElement = null;
        }

        public bool MoveNext()
        {
            _collection.VerifyAPIReadOnly();

            if (_version == _collection.Version)
            {
                if (_index > -2 && _index < _collection.InternalCount - 1)
                {
                    _index++;
                    _currentElement = _collection[_index];
                    return true;
                }

                _currentElement = null;
                _index = -2; // -2 <=> reached the end.
                return false;
            }

            throw new InvalidOperationException(SR.Enumerator_CollectionChanged);
        }

        object IEnumerator.Current => Current;

        public Visual Current
        {
            get
            {
                if (_index < 0)
                {
                    if (_index == -1)
                        // Not started.
                        throw new InvalidOperationException(SR.Enumerator_NotStarted);

                    // Reached the end.
                    Debug.Assert(_index == -2);
                    throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
                }

                return _currentElement;
            }
        }


        public void Reset()
        {
            _collection.VerifyAPIReadOnly();

            if (_version != _collection.Version)
                throw new InvalidOperationException(SR.Enumerator_CollectionChanged);
            _index = -1; // not started.
        }
    }
}