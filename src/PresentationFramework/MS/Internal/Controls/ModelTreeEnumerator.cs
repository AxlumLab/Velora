// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Windows.Controls;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Controls;

internal abstract class ModelTreeEnumerator : IEnumerator
{
    internal ModelTreeEnumerator(object content)
    {
        Content = content;
    }


    protected object Content { get; }

    protected int Index { get; set; } = -1;

    protected virtual object Current
    {
        get
        {
            // Don't VerifyUnchanged(); According to MSDN:
            //     If the collection is modified between MoveNext and Current,
            //     Current will return the element that it is set to, even if
            //     the enumerator is already invalidated.

            if (Index == 0) return Content;
            // Exception is part of the IEnumerator.Current contract when moving beyond begin/end
            throw new InvalidOperationException(SR.EnumeratorInvalidOperation);
        }
    }

    protected abstract bool IsUnchanged { get; }


    object IEnumerator.Current => Current;

    bool IEnumerator.MoveNext()
    {
        return MoveNext();
    }

    void IEnumerator.Reset()
    {
        Reset();
    }

    protected virtual bool MoveNext()
    {
        if (Index < 1)
        {
            // Singular content, can move next to 0 and that's it.
            Index++;

            if (Index == 0)
            {
                // don't call VerifyUnchanged if we're returning false anyway.
                // This permits users to change the Content after enumerating
                // the content (e.g. in the invalidation callback of an inherited
                // property).  See bug 955389.

                VerifyUnchanged();
                return true;
            }
        }

        return false;
    }

    protected virtual void Reset()
    {
        VerifyUnchanged();
        Index = -1;
    }

    protected void VerifyUnchanged()
    {
        // If the content has changed, then throw an exception
        if (!IsUnchanged) throw new InvalidOperationException(SR.EnumeratorVersionChanged);
    }
}

internal class ContentModelTreeEnumerator : ModelTreeEnumerator
{
    private readonly ContentControl _owner;

    internal ContentModelTreeEnumerator(ContentControl contentControl, object content) : base(content)
    {
        Debug.Assert(contentControl != null, "contentControl should be non-null.");

        _owner = contentControl;
    }

    protected override bool IsUnchanged => ReferenceEquals(Content, _owner.Content);
}

internal class HeaderedContentModelTreeEnumerator : ModelTreeEnumerator
{
    private readonly object _content;

    private readonly HeaderedContentControl _owner;

    internal HeaderedContentModelTreeEnumerator(HeaderedContentControl headeredContentControl, object content,
        object header) : base(header)
    {
        Debug.Assert(headeredContentControl != null, "headeredContentControl should be non-null.");
        Debug.Assert(header != null,
            "Header should be non-null. If Header was null, the base ContentControl enumerator should have been used.");

        _owner = headeredContentControl;
        _content = content;
    }

    protected override object Current
    {
        get
        {
            if (Index == 1 && _content != null) return _content;

            return base.Current;
        }
    }

    protected override bool IsUnchanged
    {
        get
        {
            var header = Content; // Header was passed to the base so that it would appear in index 0
            return ReferenceEquals(header, _owner.Header) &&
                   ReferenceEquals(_content, _owner.Content);
        }
    }

    protected override bool MoveNext()
    {
        if (_content != null)
        {
            if (Index == 0)
            {
                // Moving from the header to content
                Index++;
                VerifyUnchanged();
                return true;
            }

            if (Index == 1)
            {
                // Going from content to the end
                Index++;
                return false;
            }
        }

        return base.MoveNext();
    }
}

internal class HeaderedItemsModelTreeEnumerator : ModelTreeEnumerator
{
    private readonly IEnumerator _items;

    private readonly HeaderedItemsControl _owner;

    internal HeaderedItemsModelTreeEnumerator(HeaderedItemsControl headeredItemsControl, IEnumerator items,
        object header) : base(header)
    {
        Debug.Assert(headeredItemsControl != null, "headeredItemsControl should be non-null.");
        Debug.Assert(items != null, "items should be non-null.");
        Debug.Assert(header != null,
            "header should be non-null. If Header was null, the base ItemsControl enumerator should have been used.");

        _owner = headeredItemsControl;
        _items = items;
    }

    protected override object Current
    {
        get
        {
            if (Index > 0) return _items.Current;

            return base.Current;
        }
    }

    protected override bool IsUnchanged
    {
        get
        {
            var header = Content; // Header was passed to the base so that it would appear in index 0
            return ReferenceEquals(header, _owner.Header);
        }
    }

    protected override bool MoveNext()
    {
        if (Index >= 0)
        {
            Index++;
            return _items.MoveNext();
        }

        return base.MoveNext();
    }

    protected override void Reset()
    {
        base.Reset();
        _items.Reset();
    }
}