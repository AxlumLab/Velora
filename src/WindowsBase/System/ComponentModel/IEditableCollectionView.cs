// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Editing functionality for collection views.
//
// See spec at http://sharepoint/sites/wpftsv/Documents/DataGrid/DataGrid_CollectionView.mht

namespace System.ComponentModel;

public enum NewItemPlaceholderPosition
{
    None,
    AtBeginning,
    AtEnd
}

public interface IEditableCollectionView
{
    NewItemPlaceholderPosition NewItemPlaceholderPosition { get; set; }

    bool CanAddNew { get; }

    bool IsAddingNew { get; }

    object CurrentAddItem { get; }


    bool CanRemove { get; }

    bool CanCancelEdit { get; }

    bool IsEditingItem { get; }

    object CurrentEditItem { get; }

    object AddNew();

    void CommitNew();

    void CancelNew();

    void RemoveAt(int index);

    void Remove(object item);


    void EditItem(object item);

    void CommitEdit();

    void CancelEdit();
}