// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Data collection produced by an XmlDataProvider
//
// Specs:       IDataCollection.mht
//

using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Xml;

namespace MS.Internal.Data;

internal class XmlDataCollection : ReadOnlyObservableCollection<XmlNode>
{
    private XmlNamespaceManager _nsMgr;

    internal XmlDataCollection(XmlDataProvider xmlDataProvider) : base(new ObservableCollection<XmlNode>())
    {
        ParentXmlDataProvider = xmlDataProvider;
    }


    internal XmlNamespaceManager XmlNamespaceManager
    {
        get
        {
            if (_nsMgr == null && ParentXmlDataProvider != null)
                _nsMgr = ParentXmlDataProvider.XmlNamespaceManager;
            return _nsMgr;
        }
        set => _nsMgr = value;
    }

    internal XmlDataProvider ParentXmlDataProvider { get; }


    // return true if the counts are different or the identity of the nodes have changed
    internal bool CollectionHasChanged(XmlNodeList nodes)
    {
        var count = Count;
        if (count != nodes.Count)
            return true;
        for (var i = 0; i < count; ++i)
            if (this[i] != nodes[i])
                return true;
        return false;
    }

    // Update the collection using new query results
    internal void SynchronizeCollection(XmlNodeList nodes)
    {
        if (nodes == null)
        {
            Items.Clear();
            return;
        }

        int i = 0, j;
        while (i < Count && i < nodes.Count)
            if (this[i] != nodes[i])
            {
                // starting after current node, see if the old node is still in the new list.
                for (j = i + 1; j < nodes.Count; ++j)
                    if (this[i] == nodes[j])
                        break;

                if (j < nodes.Count)
                {
                    // the node from existing collection is found at [j] in the new collection;
                    // this means the node(s) [i ~ j-1] in new collection should be inserted.
                    while (i < j)
                    {
                        Items.Insert(i, nodes[i]);
                        ++i;
                    }

                    ++i; // advance to next node
                }
                else
                {
                    // the node from existing collection is no longer in
                    // the new collection, delete it.
                    Items.RemoveAt(i);
                    // do not advance to the next node
                }
            }
            else
            {
                // nodes are the same; advance to the next node.
                ++i;
            }

        // Remove any extra nodes left over in the old collection
        while (i < Count) Items.RemoveAt(i);
        // Add any extra new nodes from the new collection
        while (i < nodes.Count)
        {
            Items.Insert(i, nodes[i]);
            ++i;
        }
    }
}