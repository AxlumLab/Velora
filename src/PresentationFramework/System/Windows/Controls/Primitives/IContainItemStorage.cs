// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IContainItemStorage interface
//

namespace System.Windows.Controls.Primitives;

public interface IContainItemStorage
{
    void StoreItemValue(object item, DependencyProperty dp, object value);

    object ReadItemValue(object item, DependencyProperty dp);

    void ClearItemValue(object item, DependencyProperty dp);

    void ClearValue(DependencyProperty dp);

    void Clear();
}