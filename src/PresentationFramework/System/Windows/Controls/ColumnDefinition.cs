// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using MS.Internal.PresentationFramework;

//
//
//
// Description: ColumnDefinitionCollection implementation. ColumnDefinition implemenation.
//
// Specs:
//      Grid : http://avalon/layout/Specs/Grid.mht
//      Size Sharing: http://avalon/layout/Specs/Size%20Information%20Sharing.doc
//
// Note:        This source file is auto-generated from:
//                  \wcp\Framework\Ms\Utility\GridContentElementCollection.th
//                  \wcp\Framework\Ms\Utility\GridContentElementCollection.tb
//                  \wcp\Framework\Ms\Utility\ColumnDefinitionCollection.ti
//
//
//
//

//

namespace System.Windows.Controls;

public sealed class ColumnDefinitionCollection : IList<ColumnDefinition>, IList
{
    private const int c_defaultCapacity = 4; //  default capacity of the collection


    private Grid _owner; //  owner of the collection
    private int _version; //  version tracks updates in the collection


    internal ColumnDefinitionCollection(Grid owner = null)
    {
        _owner = owner;
        PrivateOnModified();
    }


    internal Grid Owner
    {
        get => _owner;
        set
        {
            if (_owner == value) return;

            if (_owner is null)
            {
                if (value.ColumnDefinitions.Count > 0)
                    throw new ArgumentException(SR.Format(SR.GridCollection_InOtherCollection, nameof(Grid),
                        nameof(ColumnDefinitionCollection)));
                _owner = value;
                PrivateOnModified();
                for (var i = 0; i < InternalCount; i++)
                {
                    var item = InternalItems[i];
                    _owner.AddLogicalChild(item);
                    item.OnEnterParentTree();
                }
            }
            else if (value is null)
            {
                PrivateOnModified();
                for (var i = 0; i < InternalCount; i++)
                {
                    var item = InternalItems[i];
                    item.OnExitParentTree();
                    _owner.RemoveLogicalChild(item);
                }

                _owner = null;
            }
            else
            {
                throw new ArgumentException(SR.Format(SR.GridCollection_InOtherCollection,
                    nameof(ColumnDefinitionCollection), nameof(Grid)));
            }
        }
    }

    internal int InternalCount { get; private set; }

    internal DefinitionBase[] InternalItems { get; private set; }


    void ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1) throw new ArgumentException(SR.GridCollection_DestArrayInvalidRank);
        if (index < 0)
            throw new ArgumentOutOfRangeException(SR.Format(SR.GridCollection_DestArrayInvalidLowerBound, "index"));
        if (array.Length - index < InternalCount)
            throw new ArgumentException(SR.Format(SR.GridCollection_DestArrayInvalidLength, "array"));

        if (InternalCount > 0)
        {
            Debug.Assert(InternalItems != null);
            Array.Copy(InternalItems, 0, array, index, InternalCount);
        }
    }

    int IList.Add(object value)
    {
        PrivateVerifyWriteAccess();
        PrivateValidateValueForAddition(value);
        PrivateInsert(InternalCount, value as ColumnDefinition);
        return InternalCount - 1;
    }

    bool IList.Contains(object value)
    {
        if (value is ColumnDefinition item
            && item.Parent == _owner)
        {
            Debug.Assert(InternalItems[item.Index] == item);
            return true;
        }

        return false;
    }

    int IList.IndexOf(object value)
    {
        return IndexOf(value as ColumnDefinition);
    }

    void IList.Insert(int index, object value)
    {
        PrivateVerifyWriteAccess();
        if (index < 0 || index > InternalCount) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        PrivateValidateValueForAddition(value);
        PrivateInsert(index, value as ColumnDefinition);
    }

    void IList.Remove(object value)
    {
        PrivateVerifyWriteAccess();
        var found = PrivateValidateValueForRemoval(value);
        if (found) PrivateRemove(value as ColumnDefinition);
    }

    bool IList.IsFixedSize =>
        _owner is not null && (_owner.MeasureOverrideInProgress || _owner.ArrangeOverrideInProgress);

    public bool IsSynchronized => false; //  bool IColleciton.IsSynchronized {get;};

    public object SyncRoot => this; //  object ICollection.SyncRoot {get;};

    object IList.this[int index]
    {
        get
        {
            if (index < 0 || index >= InternalCount)
                throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
            return InternalItems[index];
        }
        set
        {
            PrivateVerifyWriteAccess();
            PrivateValidateValueForAddition(value);
            if (index < 0 || index >= InternalCount)
                throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
            PrivateDisconnectChild(InternalItems[index]);
            PrivateConnectChild(index, value as ColumnDefinition);
        }
    }

    public void CopyTo(ColumnDefinition[] array, int index) //  void ICollection<T>.CopyTo(T[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (index < 0)
            throw new ArgumentOutOfRangeException(SR.Format(SR.GridCollection_DestArrayInvalidLowerBound, "index"));
        if (array.Length - index < InternalCount)
            throw new ArgumentException(SR.Format(SR.GridCollection_DestArrayInvalidLength, "array"));

        if (InternalCount > 0)
        {
            Debug.Assert(InternalItems != null);
            Array.Copy(InternalItems, 0, array, index, InternalCount);
        }
    }

    public void Add(ColumnDefinition value) //  void ICollection<T>.Add(T item)
    {
        PrivateVerifyWriteAccess();
        PrivateValidateValueForAddition(value);
        PrivateInsert(InternalCount, value);
    }

    public void Clear() //  void ICollection<T>.Clear();
    {
        PrivateVerifyWriteAccess();
        PrivateOnModified();

        for (var i = 0; i < InternalCount; ++i)
        {
            Debug.Assert(InternalItems[i] != null
                         && InternalItems[i].Parent == _owner);

            PrivateDisconnectChild(InternalItems[i]);
            InternalItems[i] = null;
        }

        InternalCount = 0;
    }

    public bool Contains(ColumnDefinition value) //  bool ICollection<T>.Contains(T item)
    {
        if (value != null
            && value.Parent == _owner)
        {
            Debug.Assert(InternalItems[value.Index] == value);
            return true;
        }

        return false;
    }

    public int IndexOf(ColumnDefinition value) //  int IList<T>.IndexOf(T item);
    {
        if (value == null
            || value.Parent != _owner)
            return -1;

        return value.Index;
    }

    public void Insert(int index, ColumnDefinition value) //  void IList<T>.Insert(int index, T item)
    {
        PrivateVerifyWriteAccess();
        if (index < 0 || index > InternalCount) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        PrivateValidateValueForAddition(value);
        PrivateInsert(index, value);
    }

    public bool Remove(ColumnDefinition value) //  bool ICollection<T>.Remove(T item)
    {
        var found = PrivateValidateValueForRemoval(value);
        if (found) PrivateRemove(value);
        return found;
    }

    public void RemoveAt(int index) //  void IList.RemoveAt(int index); void IList<T>.RemoveAt(int index)
    {
        PrivateVerifyWriteAccess();
        if (index < 0 || index >= InternalCount) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        PrivateRemove(InternalItems[index]);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return new Enumerator(this);
    }

    IEnumerator<ColumnDefinition> IEnumerable<ColumnDefinition>.GetEnumerator()
    {
        return new Enumerator(this);
    }


    public int Count => InternalCount; //  int ICollection.Count {get;}; int ICollection<T>.Count {get;}

    public bool IsReadOnly =>
        _owner is not null &&
        (_owner.MeasureOverrideInProgress ||
         _owner.ArrangeOverrideInProgress); //  bool IList.IsReadOnly {get;}; bool ICollection<T>.IsReadOnly {get;}

    public ColumnDefinition this[int index] //  T IList<T>.this[int index] {get; set;}
    {
        get
        {
            if (index < 0 || index >= InternalCount)
                throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
            return (ColumnDefinition)InternalItems[index];
        }
        set
        {
            PrivateVerifyWriteAccess();
            PrivateValidateValueForAddition(value);
            if (index < 0 || index >= InternalCount)
                throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
            PrivateDisconnectChild(InternalItems[index]);
            PrivateConnectChild(index, value);
        }
    }

    public void RemoveRange(int index, int count)
    {
        PrivateVerifyWriteAccess();
        if (index < 0 || index >= InternalCount) throw new ArgumentOutOfRangeException(SR.TableCollectionOutOfRange);
        if (count < 0) throw new ArgumentOutOfRangeException(SR.TableCollectionCountNeedNonNegNum);
        if (InternalCount - index < count) throw new ArgumentException(SR.TableCollectionRangeOutOfRange);

        PrivateOnModified();

        if (count > 0)
        {
            for (var i = index + count - 1; i >= index; --i)
            {
                Debug.Assert(InternalItems[i] != null
                             && InternalItems[i].Parent == _owner);

                PrivateDisconnectChild(InternalItems[i]);
            }

            InternalCount -= count;
            for (var i = index; i < InternalCount; ++i)
            {
                Debug.Assert(InternalItems[i + count] != null
                             && InternalItems[i + count].Parent == _owner);

                InternalItems[i] = InternalItems[i + count];
                InternalItems[i].Index = i;
                InternalItems[i + count] = null;
            }
        }
    }


    internal void InternalTrimToSize()
    {
        PrivateSetCapacity(InternalCount);
    }


    private void PrivateVerifyWriteAccess()
    {
        if (IsReadOnly)
            throw new InvalidOperationException(SR.Format(SR.GridCollection_CannotModifyReadOnly,
                "ColumnDefinitionCollection"));
    }

    private void PrivateValidateValueForAddition(object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not ColumnDefinition item)
            throw new ArgumentException(SR.Format(SR.GridCollection_MustBeCertainType, "ColumnDefinitionCollection",
                "ColumnDefinition"));

        if (item.Parent != null)
            throw new ArgumentException(SR.Format(SR.GridCollection_InOtherCollection, "value",
                "ColumnDefinitionCollection"));
    }

    private bool PrivateValidateValueForRemoval(object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not ColumnDefinition item)
            throw new ArgumentException(SR.Format(SR.GridCollection_MustBeCertainType, "ColumnDefinitionCollection",
                "ColumnDefinition"));

        return item.Parent == _owner;
    }

    private void PrivateConnectChild(int index, DefinitionBase value)
    {
        Debug.Assert(value != null && value.Index == -1);
        Debug.Assert(InternalItems[index] == null);

        // add the value into collection's array
        InternalItems[index] = value;
        value.Index = index;

        _owner?.AddLogicalChild(value);
        value.OnEnterParentTree();
    }

    private void PrivateDisconnectChild(DefinitionBase value)
    {
        Debug.Assert(value != null);

        value.OnExitParentTree();

        // remove the value from collection's array
        InternalItems[value.Index] = null;
        value.Index = -1;

        _owner?.RemoveLogicalChild(value);
    }

    private void PrivateInsert(int index, DefinitionBase value)
    {
        PrivateOnModified();

        if (InternalItems == null)
            PrivateSetCapacity(c_defaultCapacity);
        else if (InternalCount == InternalItems.Length)
            PrivateSetCapacity(Math.Max(InternalItems.Length * 2, c_defaultCapacity));

        for (var i = InternalCount - 1; i >= index; --i)
        {
            Debug.Assert(InternalItems[i] != null
                         && InternalItems[i].Parent == _owner);

            InternalItems[i + 1] = InternalItems[i];
            InternalItems[i].Index = i + 1;
        }

        InternalItems[index] = null;

        InternalCount++;
        PrivateConnectChild(index, value);
    }

    private void PrivateRemove(DefinitionBase value)
    {
        Debug.Assert(InternalItems[value.Index] == value
                     && value.Parent == _owner);

        PrivateOnModified();

        var index = value.Index;

        PrivateDisconnectChild(value);

        --InternalCount;

        for (var i = index; i < InternalCount; ++i)
        {
            Debug.Assert(InternalItems[i + 1] != null
                         && InternalItems[i + 1].Parent == _owner);

            InternalItems[i] = InternalItems[i + 1];
            InternalItems[i].Index = i;
        }

        InternalItems[InternalCount] = null;
    }

    private void PrivateOnModified()
    {
        _version++;
        if (_owner is not null)
        {
            _owner.ColumnDefinitionCollectionDirty = true;
            _owner.Invalidate();
        }
    }

    private void PrivateSetCapacity(int value)
    {
        Debug.Assert(value >= InternalCount);

        if (value <= 0)
        {
            InternalItems = null;
        }
        else if (InternalItems == null || value != InternalItems.Length)
        {
            var newItems = new ColumnDefinition[value];
            if (InternalCount > 0) Array.Copy(InternalItems, 0, newItems, 0, InternalCount);
            InternalItems = newItems;
        }
    }


    internal struct Enumerator : IEnumerator<ColumnDefinition>, IEnumerator
    {
        internal Enumerator(ColumnDefinitionCollection collection)
        {
            _collection = collection;
            _index = -1;
            _version = _collection != null ? _collection._version : -1;
            _currentElement = collection;
        }

        public bool MoveNext()
        {
            if (_collection == null)
                // empty enumerator case.
                return false;

            PrivateValidate();

            if (_index < _collection.InternalCount - 1)
            {
                _index++;
                _currentElement = _collection[_index];
                return true;
            }

            _currentElement = _collection;
            _index = _collection.InternalCount;
            return false;
        }


        object IEnumerator.Current
        {
            get
            {
                //  note: (_currentElement == _collection) works for empty enumerator too.
                //  if the case then EnumeratorNotStarted will be thrown.
                if (_currentElement == _collection)
                {
                    if (_index == -1)
                        // IEnumerator.Current is documented to throw this exception
                        throw new InvalidOperationException(SR.EnumeratorNotStarted);

                    // IEnumerator.Current is documented to throw this exception
                    throw new InvalidOperationException(SR.EnumeratorReachedEnd);
                }

                return _currentElement;
            }
        }

        public ColumnDefinition Current
        {
            get
            {
                //  note: (_currentElement == _collection) works for empty enumerator too.
                //  if the case then EnumeratorNotStarted will be thrown.
                if (_currentElement == _collection)
                {
                    if (_index == -1)
                        // IEnumerator.Current is documented to throw this exception
                        throw new InvalidOperationException(SR.EnumeratorNotStarted);

                    // IEnumerator.Current is documented to throw this exception
                    throw new InvalidOperationException(SR.EnumeratorReachedEnd);
                }

                return (ColumnDefinition)_currentElement;
            }
        }

        public void Reset()
        {
            if (_collection == null)
                //  empty enumerator case.
                //  it is Ok to just return here without checking if
                //  the enumerator is disposed as long as empty enumerator
                //  is internal only.
                return;

            PrivateValidate();
            _currentElement = _collection;
            _index = -1;
        }

        public void Dispose()
        {
            _currentElement = null;
        }

        private void PrivateValidate()
        {
            if (_currentElement == null) throw new InvalidOperationException(SR.EnumeratorCollectionDisposed);
            if (_version != _collection._version) throw new InvalidOperationException(SR.EnumeratorVersionChanged);
        }

        private readonly ColumnDefinitionCollection _collection; //  the collection to be enumerated
        private int _index; //  current element index
        private readonly int _version; //  the snapshot of collection's version at the time of creation

        private object _currentElement; //  multipurpose:
        //  points to the collection object when enumerator is either before start or after end
        //  points to the current element while in the process of enumeration
        //  is null if disposed
    }
}

public class ColumnDefinition : DefinitionBase
{
    [MS.Internal.PresentationFramework.CommonDependencyProperty]
    public static readonly DependencyProperty WidthProperty =
        DependencyProperty.Register(
            "Width",
            typeof(GridLength),
            typeof(ColumnDefinition),
            new FrameworkPropertyMetadata(
                new GridLength(1.0, GridUnitType.Star),
                OnUserSizePropertyChanged),
            IsUserSizePropertyValueValid);

    [MS.Internal.PresentationFramework.CommonDependencyProperty]
    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    public static readonly DependencyProperty MinWidthProperty =
        DependencyProperty.Register(
            "MinWidth",
            typeof(double),
            typeof(ColumnDefinition),
            new FrameworkPropertyMetadata(
                0d,
                OnUserMinSizePropertyChanged),
            IsUserMinSizePropertyValueValid);

    [MS.Internal.PresentationFramework.CommonDependencyProperty]
    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    public static readonly DependencyProperty MaxWidthProperty =
        DependencyProperty.Register(
            "MaxWidth",
            typeof(double),
            typeof(ColumnDefinition),
            new FrameworkPropertyMetadata(
                double.PositiveInfinity,
                OnUserMaxSizePropertyChanged),
            IsUserMaxSizePropertyValueValid);


    public ColumnDefinition()
        : base(ThisIsColumnDefinition)
    {
    }


    public GridLength Width
    {
        get => UserSizeValueCache;
        set => SetValue(WidthProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MinWidth
    {
        get => UserMinSizeValueCache;
        set => SetValue(MinWidthProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MaxWidth
    {
        get => UserMaxSizeValueCache;
        set => SetValue(MaxWidthProperty, value);
    }

    public double ActualWidth
    {
        get
        {
            var value = 0.0;

            if (InParentLogicalTree) value = ((Grid)Parent).GetFinalColumnDefinitionWidth(Index);

            return value;
        }
    }

    public double Offset
    {
        get
        {
            var value = 0.0;

            if (Index != 0) value = FinalOffset;

            return value;
        }
    }
}