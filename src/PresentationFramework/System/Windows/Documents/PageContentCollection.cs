// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

//
// Description:
//      Implements the PageContentCollection element
//

namespace System.Windows.Documents;

public sealed class PageContentCollection : IEnumerable<PageContent>
{
    private readonly List<PageContent> _internalList;


    private readonly FixedDocument _logicalParent;

    internal PageContentCollection(FixedDocument logicalParent)
    {
        _logicalParent = logicalParent;
        _internalList = new List<PageContent>();
    }


    public PageContent this[int pageIndex] => InternalList[pageIndex];


    public int Count => InternalList.Count;


    // Aggregated IList
    private IList<PageContent> InternalList => _internalList;


    public IEnumerator<PageContent> GetEnumerator()
    {
        return InternalList.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }


    public int Add(PageContent newPageContent)
    {
        ArgumentNullException.ThrowIfNull(newPageContent);

        _logicalParent.AddLogicalChild(newPageContent);

        InternalList.Add(newPageContent);
        var index = InternalList.Count - 1;
        _logicalParent.OnPageContentAppended(index);
        return index;
    }


    internal int IndexOf(PageContent pc)
    {
        return InternalList.IndexOf(pc);
    }
}