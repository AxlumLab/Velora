// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls;
using MS.Internal;
// IList
// TextBlock, ContentControl and AccessText

// Invariant

// 
// Description: Generic type for TextElement collections
//

namespace System.Windows.Documents;

public class TextElementCollection<TextElementType> : IList, ICollection<TextElementType>
    where TextElementType : TextElement
{
    // Flag indicating if owner is a parent of objects in this collection or is a sibling object.
    private readonly bool _isOwnerParent;


    // Object associated with this collection -- its children or siblings are the collection members.

    // Cached element/index pair used to speed up IList calls.
    private ElementIndexCache _indexCache;


    internal TextElementCollection(DependencyObject owner, bool isOwnerParent)
    {
        if (isOwnerParent)
            Invariant.Assert(owner is TextElement or FlowDocument or TextBlock);
        else
            Invariant.Assert(owner is TextElement);

        Owner = owner;
        _isOwnerParent = isOwnerParent;

        _indexCache = new ElementIndexCache(-1, null);
    }


    // Owner of this TextElementCollection. 
    // In case when a collection is created for children of a parent, owner is the parent object.
    // In case when a collection is created as a sibling collection of a TextElement, owner is that TextElement object. 
    // This distinction is very important, so that a collection belongs semantically to the owner it was created for.
    internal DependencyObject Owner { get; }

    // Parent of all TextElementType objects in this collection. 
    // Note that a parent may or may not be the owner of the collection.
    internal DependencyObject Parent => _isOwnerParent ? Owner : ((TextElement)Owner).Parent;

    // The TextContainer associated with this collection's parent.
    internal TextContainer TextContainer
    {
        get
        {
            TextContainer textContainer;

            if (Owner is TextBlock)
                textContainer = (TextContainer)((TextBlock)Owner).TextContainer;
            else if (Owner is FlowDocument)
                textContainer = ((FlowDocument)Owner).TextContainer;
            else
                textContainer = ((TextElement)Owner).TextContainer;
            return textContainer;
        }
    }

    internal TextElementType FirstChild
    {
        get
        {
            TextElementType firstChild;

            if (Parent is TextElement)
            {
                firstChild = (TextElementType)((TextElement)Parent).FirstChildElement;
            }
            else
            {
                var node = TextContainer.FirstContainedNode as TextTreeTextElementNode;
                firstChild = (TextElementType)node?.TextElement;
            }

            return firstChild;
        }
    }

    internal TextElementType LastChild
    {
        get
        {
            TextElementType lastChild;

            if (Parent is TextElement)
            {
                lastChild = (TextElementType)((TextElement)Parent).LastChildElement;
            }
            else
            {
                var node = TextContainer.LastContainedNode as TextTreeTextElementNode;
                lastChild = (TextElementType)node?.TextElement;
            }

            return lastChild;
        }
    }


    private TextPointer ContentStart =>
        Parent is TextElement ? ((TextElement)Parent).ContentStart : TextContainer.Start;

    private TextPointer ContentEnd => Parent is TextElement ? ((TextElement)Parent).ContentEnd : TextContainer.End;


    //...................................................................
    //
    //  ICollection<TextElementType> Members
    //
    //...................................................................


    public void Add(TextElementType item)
    {
        ArgumentNullException.ThrowIfNull(item);

        ValidateChild(item);

        TextContainer.BeginChange();
        try
        {
            item.RepositionWithContent(ContentEnd);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    public void Clear()
    {
        // Note: We need to remember the textcontainer for any delete operations in this collection.
        // This is important for the case when the owner of the collection is a sibling member.
        // In a scenario where you remove the owner itself from the collection, 
        // the owner belongs to another tree after the reposition.

        var textContainer = TextContainer;
        textContainer.BeginChange();
        try
        {
            textContainer.DeleteContentInternal(ContentStart, ContentEnd);
        }
        finally
        {
            textContainer.EndChange();
        }
    }

    public bool Contains(TextElementType item)
    {
        if (item == null) return false;

        TextElementType element;

        for (element = FirstChild; element != null; element = (TextElementType)element.NextElement)
            if (element == item)
                break;

        return element == item;
    }

    public void CopyTo(TextElementType[] array, int arrayIndex)
    {
        ((ICollection)this).CopyTo(array, arrayIndex);
    }

    public int Count
    {
        get
        {
            var count = 0;

            TextElement element;

            if (_indexCache.IsValid(this))
            {
                element = _indexCache.Element;
                count += _indexCache.Index;
            }
            else
            {
                element = FirstChild;
            }

            while (element != null)
            {
                count++;
                element = element.NextElement;
            }

            return count;
        }
    }

    public bool IsReadOnly => false;

    public bool Remove(TextElementType item)
    {
        if (item == null) return false;

        if (item.Parent != Parent) return false;

        // Note: We need to remember the textcontainer for any delete operations in this collection.
        // This is important for the case when the owner of the collection is a sibling member.
        // In a scenario where you remove the owner itself from the collection, 
        // the owner belongs to another tree after the reposition.

        var textContainer = TextContainer;
        textContainer.BeginChange();
        try
        {
            item.RepositionWithContent(null);
        }
        finally
        {
            textContainer.EndChange();
        }

        return true;
    }

    //...................................................................
    //
    //  IEnumerable<TextElementType> Members
    //
    //...................................................................


    public IEnumerator<TextElementType> GetEnumerator()
    {
        return new TextElementEnumerator<TextElementType>(ContentStart, ContentEnd);
    }


    //...................................................................
    //
    //  IEnumerable Members
    //
    //...................................................................


    IEnumerator IEnumerable.GetEnumerator()
    {
        return new RangeContentEnumerator(ContentStart, ContentEnd);
    }

    int IList.Add(object value)
    {
        return OnAdd(value);
    }

    void IList.Clear()
    {
        Clear();
    }

    bool IList.Contains(object value)
    {
        if (value is not TextElementType item) return false;

        return Contains(item);
    }

    int IList.IndexOf(object value)
    {
        return IndexOfInternal(value, false /* isCacheSafePreviousIndex */);
    }

    void IList.Insert(int index, object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not TextElementType newItem)
            throw new ArgumentException(
                SR.Format(SR.TextElementCollection_TextElementTypeExpected, typeof(TextElementType).Name),
                nameof(value));

        if (index < 0) throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);

        if (newItem.Parent != null)
            throw new ArgumentException(SR.Format(SR.TextSchema_TheChildElementBelongsToAnotherTreeAlready,
                GetType().Name));

        ValidateChild(newItem);

        TextContainer.BeginChange();
        try
        {
            TextPointer position;

            if (FirstChild == null)
            {
                if (index != 0) throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);
                position = ContentStart;
            }
            else
            {
                var element = GetElementAtIndex(index, out var atCollectionEnd);

                if (!atCollectionEnd && element == null)
                    throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);

                position = atCollectionEnd ? ContentEnd : element.ElementStart;
            }

            position.InsertTextElement(newItem);

            SetCache(index, newItem);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    bool IList.IsFixedSize => false;

    bool IList.IsReadOnly => IsReadOnly;

    void IList.Remove(object value)
    {
        if (value is not TextElementType item) return;

        Remove(item);
    }

    void IList.RemoveAt(int index)
    {
        RemoveAtInternal(index);
    }

    object IList.this[int index]
    {
        get
        {
            if (index < 0) throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);

            var element = GetElementAtIndex(index);

            if (element == null) throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);

            SetCache(index, element);

            return element;
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (value is not TextElementType)
                throw new ArgumentException(
                    SR.Format(SR.TextElementCollection_TextElementTypeExpected, typeof(TextElementType).Name),
                    nameof(value));

            ValidateChild((TextElementType)value);

            TextContainer.BeginChange();
            try
            {
                // Remove old element.
                var nextElement = RemoveAtInternal(index);

                // Insert new element.
                var position = nextElement == null ? ContentEnd : nextElement.ElementStart;
                position.InsertTextElement((TextElementType)value);

                // Reset the cache.
                SetCache(index, (TextElementType)value);
            }
            finally
            {
                TextContainer.EndChange();
            }
        }
    }


    void ICollection.CopyTo(Array array, int arrayIndex)
    {
        var count = Count;

        ArgumentNullException.ThrowIfNull(array);

        var elementType = array.GetType().GetElementType();
        if (elementType == null || !elementType.IsAssignableFrom(typeof(TextElementType)))
            throw new ArgumentException("array");

        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (arrayIndex > array.Length) throw new ArgumentException("arrayIndex");

        if (array.Length < arrayIndex + count)
            throw new ArgumentException(SR.Format(SR.TextElementCollection_CannotCopyToArrayNotSufficientMemory, count,
                arrayIndex, array.Length));

        for (var element = FirstChild; element != null; element = (TextElementType)element.NextElement)
            array.SetValue(element, arrayIndex++);
    }

    int ICollection.Count => Count;

    bool ICollection.IsSynchronized =>
        //  Provide correct implementation for this member
        true;

    object ICollection.SyncRoot =>
        //  Provide correct implementation for this member
        TextContainer;


    public void InsertAfter(TextElementType previousSibling, TextElementType newItem)
    {
        ArgumentNullException.ThrowIfNull(previousSibling);

        ArgumentNullException.ThrowIfNull(newItem);

        if (previousSibling.Parent != Parent)
            throw new InvalidOperationException(SR.Format(
                SR.TextElementCollection_PreviousSiblingDoesNotBelongToThisCollection, previousSibling.GetType().Name));

        if (newItem.Parent != null)
            throw new ArgumentException(SR.Format(SR.TextSchema_TheChildElementBelongsToAnotherTreeAlready,
                GetType().Name));

        ValidateChild(newItem);

        TextContainer.BeginChange();
        try
        {
            newItem.RepositionWithContent(previousSibling.ElementEnd);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    public void InsertBefore(TextElementType nextSibling, TextElementType newItem)
    {
        ArgumentNullException.ThrowIfNull(nextSibling);

        ArgumentNullException.ThrowIfNull(newItem);

        if (nextSibling.Parent != Parent)
            throw new InvalidOperationException(SR.Format(
                SR.TextElementCollection_NextSiblingDoesNotBelongToThisCollection, nextSibling.GetType().Name));

        if (newItem.Parent != null)
            throw new ArgumentException(SR.Format(SR.TextSchema_TheChildElementBelongsToAnotherTreeAlready,
                GetType().Name));

        ValidateChild(newItem);

        TextContainer.BeginChange();
        try
        {
            newItem.RepositionWithContent(nextSibling.ElementStart);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    public void AddRange(IEnumerable range)
    {
        ArgumentNullException.ThrowIfNull(range);

        var enumerator = range.GetEnumerator();
        if (enumerator == null) throw new ArgumentException(SR.TextElementCollection_NoEnumerator, nameof(range));

        TextContainer.BeginChange();
        try
        {
            while (enumerator.MoveNext())
            {
                if (enumerator.Current is not TextElementType element)
                    // REVIEW: It would be better design if we reviewed all elements in the range before starting an insert.
                    // Otherwise, we might insert half the elements and then throw.
                    throw new ArgumentException(
                        SR.Format(SR.TextElementCollection_ItemHasUnexpectedType, "range", typeof(TextElementType).Name,
                            typeof(TextElementType).Name), "value");

                Add(element);
            }
        }
        finally
        {
            TextContainer.EndChange();
        }
    }


    //...................................................................
    //
    //  IList Members
    //
    //...................................................................


    internal virtual int OnAdd(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not TextElementType)
            throw new ArgumentException(
                SR.Format(SR.TextElementCollection_TextElementTypeExpected, typeof(TextElementType).Name),
                nameof(value));

        ValidateChild((TextElementType)value);

        TextContainer.BeginChange();
        try
        {
            var isCacheSafePreviousIndex = _indexCache.IsValid(this);

            Add((TextElementType)value);

            return IndexOfInternal(value, isCacheSafePreviousIndex);
        }
        finally
        {
            TextContainer.EndChange();
        }
    }


    // Worker for IList.RemoveAt and IList.set_Item.
    // Returns the element following the element removed.
    private TextElementType RemoveAtInternal(int index)
    {
        if (index < 0) throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);

        var element = GetElementAtIndex(index);

        if (element == null) throw new IndexOutOfRangeException(SR.TextElementCollection_IndexOutOfRange);

        var nextElement = (TextElementType)element.NextElement;

        // Note: We need to remember the textcontainer for any delete operations in this collection.
        // This is important for the case when the owner of the collection is a sibling member.
        // In a scenario where you remove the owner itself from the collection, 
        // the owner belongs to another tree after the reposition.

        var textContainer = TextContainer;
        textContainer.BeginChange();
        try
        {
            // Prepare to reset the cache.
            // We're about to remove the current cache, so we need to find a neighbor.
            var newElementCache = nextElement;
            if (newElementCache == null)
            {
                newElementCache = (TextElementType)element.PreviousElement;
                index--;
            }

            // Remove the element.
            element.RepositionWithContent(null);

            // Reset the cache.
            if (newElementCache != null) SetCache(index, newElementCache);
        }
        finally
        {
            textContainer.EndChange();
        }

        return nextElement;
    }

    // Returns an element at a given index, or null if the index is out of range.
    private TextElementType GetElementAtIndex(int index)
    {
        return GetElementAtIndex(index, out var atCollectionEnd);
    }

    // Returns an element at a given index, or null if the index is out of range.
    // If the index exactly equals the collection count (and hence the return value
    // is null), atCollectionEnd is set true.
    private TextElementType GetElementAtIndex(int index, out bool atCollectionEnd)
    {
        TextElementType element;
        var forward = true;

        if (_indexCache.IsValid(this))
        {
            if (_indexCache.Index == index)
            {
                element = _indexCache.Element;
                index = 0;
            }
            else if (_indexCache.Index < index)
            {
                element = _indexCache.Element;
                index -= _indexCache.Index;
            }
            else // _indexCache.Index > index
            {
                element = _indexCache.Element;
                index = _indexCache.Index - index;
                forward = false;
            }
        }
        else
        {
            element = FirstChild;
        }

        while (index > 0 && element != null)
        {
            element = (TextElementType)(forward ? element.NextElement : element.PreviousElement);
            index--;
        }

        atCollectionEnd = index == 0 && element == null;
        return element;
    }

    // Sets the element/index cache.
    private void SetCache(int index, TextElementType item)
    {
        _indexCache = new ElementIndexCache(index, item);
        TextElementCollectionHelper.MarkClean(Parent, this);
    }

    // Returns the index of an object in the collection, or -1 if the
    // object is not a member.
    //
    // If isCacheSafePreviousIndex is true, the cache is guaranteed to be
    // a valid index/element pair of a preceding element, regardless of
    // whether or not _idexCache.IsValid is true.
    private int IndexOfInternal(object value, bool isCacheSafePreviousIndex)
    {
        var item = value as TextElementType;

        if (value == null) return -1;

        // Early out on a cache hit.
        if (_indexCache.IsValid(this))
            if (item == (object)_indexCache.Element)
                return _indexCache.Index;

        int index;
        TextElementType element;

        if (isCacheSafePreviousIndex)
        {
            index = _indexCache.Index;
            element = _indexCache.Element;
        }
        else
        {
            index = 0;
            element = FirstChild;
        }

        while (element != null)
        {
            if (element == item)
            {
                SetCache(index, item);
                return index;
            }

            element = (TextElementType)element.NextElement;
            index++;
        }

        return -1;
    }


    internal virtual void ValidateChild(TextElementType child)
    {
    }


    // A cached TextElementType/index pair.
    // Used to speed up IList calls with locality.
    private struct ElementIndexCache
    {
        internal ElementIndexCache(int index, TextElementType element)
        {
            // index == -1/element == null means "empty".
            Invariant.Assert(index == -1 || element != null);

            Index = index;
            Element = element;
        }

        // True if the cache is reliable.  Otherwise, the tree has been
        // modified and it is not possible to guarantee a valid cache.
        internal bool IsValid(TextElementCollection<TextElementType> collection)
        {
            return Index >= 0 && TextElementCollectionHelper.IsCleanParent(Element.Parent, collection);
        }

        // Cached element index in this collection.
        internal int Index { get; }

        // Cached element in this collection.
        internal TextElementType Element { get; }

        // Cached element index in this collection.

        // Cached element in this collection.
    }
}