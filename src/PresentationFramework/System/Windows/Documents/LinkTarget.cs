// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

//
// Description:
//      Implements the LinkTargetCollection as holder for a collection
//      of LinkTarget
//

namespace System.Windows.Documents;

public sealed class LinkTarget
{
    public string Name { get; set; }
}

public sealed class LinkTargetCollection : CollectionBase
{
    public LinkTarget this[int index]
    {
        get => (LinkTarget)((IList)this)[index];
        set => ((IList)this)[index] = value;
    }

    public int Add(LinkTarget value)
    {
        return ((IList)this).Add(value);
    }


    public void Remove(LinkTarget value)
    {
        ((IList)this).Remove(value);
    }

    public bool Contains(LinkTarget value)
    {
        return ((IList)this).Contains(value);
    }


    public void CopyTo(LinkTarget[] array, int index)
    {
        ((ICollection)this).CopyTo(array, index);
    }

    public int IndexOf(LinkTarget value)
    {
        return ((IList)this).IndexOf(value);
    }


    public void Insert(int index, LinkTarget value)
    {
        ((IList)this).Insert(index, value);
    }
}