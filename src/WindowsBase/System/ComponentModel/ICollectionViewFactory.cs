// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Factory interface to create views on collections.
//
// See spec at http://avalon/connecteddata/Specs/CollectionView.mht

namespace System.ComponentModel;

public interface ICollectionViewFactory
{
    ICollectionView CreateView();
}