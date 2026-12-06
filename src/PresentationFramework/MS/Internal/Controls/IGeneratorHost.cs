// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IGeneratorHost interface
//
// Specs:       Data Styling.mht
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace MS.Internal.Controls;

internal interface IGeneratorHost
{
    ItemCollection View { get; }

    int AlternationCount { get; }

    bool IsItemItsOwnContainer(object item);

    DependencyObject GetContainerForItem(object item);

    void PrepareItemContainer(DependencyObject container, object item);

    void ClearContainerForItem(DependencyObject container, object item);

    bool IsHostForItemContainer(DependencyObject container);

    GroupStyle GetGroupStyle(CollectionViewGroup group, int level);

    void SetIsGrouping(bool isGrouping);
}