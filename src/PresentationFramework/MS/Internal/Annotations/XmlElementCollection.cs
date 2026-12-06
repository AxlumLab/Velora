// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Subclass of ObservableCollection<T> which also registers for 
//              change notifications from the XmlElements it contains.  It fires
//              CollectionChanged event with action==Reset for any item that
//              changed.  This is sufficient to let owner objects know an item
//              has changed.  
//
//

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Xml;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Annotations;

internal sealed class XmlElementCollection : ObservableCollection<XmlElement>
{
    private readonly Dictionary<XmlDocument, int> _xmlDocsRefCounts;


    public XmlElementCollection()
    {
        _xmlDocsRefCounts = new Dictionary<XmlDocument, int>();
    }


    protected override void ClearItems()
    {
        foreach (var item in this) UnregisterForElement(item);

        base.ClearItems();
    }

    protected override void RemoveItem(int index)
    {
        var removedItem = this[index];

        UnregisterForElement(removedItem);

        base.RemoveItem(index);
    }

    protected override void InsertItem(int index, XmlElement item)
    {
        if (item != null && Contains(item))
            throw new ArgumentException(SR.Format(SR.XmlNodeAlreadyOwned, "change", "change"), nameof(item));

        base.InsertItem(index, item);

        RegisterForElement(item);
    }

    protected override void SetItem(int index, XmlElement item)
    {
        if (item != null && Contains(item))
            throw new ArgumentException(SR.Format(SR.XmlNodeAlreadyOwned, "change", "change"), nameof(item));

        var originalItem = this[index];

        UnregisterForElement(originalItem);

        Items[index] = item; // directly set Collection<T> inner Items collection
        OnCollectionReset();

        RegisterForElement(item);
    }


    private void UnregisterForElement(XmlElement element)
    {
        // Nulls may exist in the collection in which case we don't need to unregister
        if (element == null)
            return;

        Invariant.Assert(_xmlDocsRefCounts.ContainsKey(element.OwnerDocument), "Not registered on XmlElement");

        // Decrease the reference count
        _xmlDocsRefCounts[element.OwnerDocument]--;

        // If the reference count is at zero, we can unregister for notifications
        // from the document and clear out its entry in the hashtable.
        if (_xmlDocsRefCounts[element.OwnerDocument] == 0)
        {
            element.OwnerDocument.NodeChanged -= OnNodeChanged;
            element.OwnerDocument.NodeInserted -= OnNodeChanged;
            element.OwnerDocument.NodeRemoved -= OnNodeChanged;
            _xmlDocsRefCounts.Remove(element.OwnerDocument);
        }
    }

    private void RegisterForElement(XmlElement element)
    {
        // Nulls may exist in the collection in which case we don't need to register
        if (element == null)
            return;

        if (!_xmlDocsRefCounts.ContainsKey(element.OwnerDocument))
        {
            // If we aren't register on this document yet, register
            // and initialize the reference count to 1.
            _xmlDocsRefCounts[element.OwnerDocument] = 1;
            XmlNodeChangedEventHandler handler = OnNodeChanged;
            element.OwnerDocument.NodeChanged += handler;
            element.OwnerDocument.NodeInserted += handler;
            element.OwnerDocument.NodeRemoved += handler;
        }
        else
        {
            // Increase the reference count
            _xmlDocsRefCounts[element.OwnerDocument]++;
        }
    }

    private void OnNodeChanged(object sender, XmlNodeChangedEventArgs args)
    {
        XmlAttribute attr = null;
        XmlElement element = null;

        // We should only be getting notifications from documents we have registered on
        Invariant.Assert(_xmlDocsRefCounts.ContainsKey(sender as XmlDocument),
            "Not expecting a notification from this sender");

        // The node that changed may not be a content but could be a part of a content
        // (such as an attribute node).  Therefore we must walk up from the node until
        // we either a) get to the root or b) find a content we contain.  In the case of 
        // (a) we do nothing.  In the case of (b) we must fire a change notification
        // for this Resource.
        var current = args.Node;
        while (current != null)
        {
            element = current as XmlElement;
            if (element != null && Contains(element))
            {
                OnCollectionReset();
                break;
            }

            // Get the parent of the current node
            attr = current as XmlAttribute;
            if (attr != null)
                // ParentNode isn't implemented for XmlAttributes, we must
                // use its OwnerElement to continue our walk up the node tree.
                current = attr.OwnerElement;
            else
                current = current.ParentNode;
        }
    }

    private void OnCollectionReset()
    {
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}