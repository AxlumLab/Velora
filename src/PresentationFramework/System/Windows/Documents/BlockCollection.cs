// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Collection of Block elements
//    Collection of Block elements - elements allowed as children
//    of FlowDocument, Section, ListItem, TableCell, Floater and Figure.
//

namespace System.Windows.Documents;

public class BlockCollection : TextElementCollection<Block>
{
    // Constructor is internal. We allow BlockCollection creation only from inside owning elements such as FlowDocument or TextElement.
    // Note that when a SiblingBlocks collection is created for a Block, the owner of collection is that member Block object.
    // Flag isOwnerParent indicates whether owner is a parent or a member of the collection.
    internal BlockCollection(DependencyObject owner, bool isOwnerParent)
        : base(owner, isOwnerParent)
    {
    }


    public Block FirstBlock => FirstChild;

    public Block LastBlock => LastChild;
}