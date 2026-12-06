// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
    Description:
       Abstract class that provides a common base class for all containers directly accessible from the page level
--*/

namespace System.Windows.Documents;

internal abstract class FixedSOMPageElement : FixedSOMContainer
{
    protected FixedSOMPage _page;

    public FixedSOMPageElement(FixedSOMPage page)
    {
        _page = page;
    }


    public FixedSOMPage FixedSOMPage => _page;

    public abstract bool IsRTL { get; }
}