// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   This data-structure is used
//   1. As the data that is passed around by the DescendentsWalker
//      during an inheritable property change tree-walk.
//
//

namespace System.Windows;

internal struct InheritablePropertyChangeInfo
{
    internal InheritablePropertyChangeInfo(
        DependencyObject rootElement,
        DependencyProperty property,
        EffectiveValueEntry oldEntry,
        EffectiveValueEntry newEntry)
    {
        RootElement = rootElement;
        Property = property;
        OldEntry = oldEntry;
        NewEntry = newEntry;
    }


    internal DependencyObject RootElement { get; }

    internal DependencyProperty Property { get; }

    internal EffectiveValueEntry OldEntry { get; }

    internal EffectiveValueEntry NewEntry { get; }
}