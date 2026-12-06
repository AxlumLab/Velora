// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: ListItemParagraph represents a single list item.
//

using System.Windows;

namespace MS.Internal.PtsHost;

internal sealed class ListItemParagraph : ContainerParagraph
{
    internal ListItemParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
    }
}