// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Collection of ListItem elements
//

namespace System.Windows.Documents;

public class ListItemCollection : TextElementCollection<ListItem>
{
    // This kind of collection is suposed to be created by owning List elements only.
    // Note that when a SiblingListItems collection is created for a ListItem, the owner of collection is that member ListItem object.
    // Flag isOwnerParent indicates whether owner is a parent or a member of the collection.
    internal ListItemCollection(DependencyObject owner, bool isOwnerParent)
        : base(owner, isOwnerParent)
    {
    }


    public ListItem FirstListItem => FirstChild;

    public ListItem LastListItem => LastChild;
}