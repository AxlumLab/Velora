// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.ComponentModel;

namespace System.Windows.Controls.Primitives;

public abstract class MultiSelector : Selector
{
    protected bool CanSelectMultipleItems
    {
        get => CanSelectMultiple;
        set => CanSelectMultiple = value;
    }

    [Bindable(true)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList SelectedItems => SelectedItemsImpl;

    protected bool IsUpdatingSelectedItems => ((SelectedItemCollection)SelectedItems).IsUpdatingSelectedItems;


    protected void BeginUpdateSelectedItems()
    {
        ((SelectedItemCollection)SelectedItems).BeginUpdateSelectedItems();
    }

    protected void EndUpdateSelectedItems()
    {
        ((SelectedItemCollection)SelectedItems).EndUpdateSelectedItems();
    }

    public void SelectAll()
    {
        if (CanSelectMultipleItems)
            SelectAllImpl();
        else
            throw new NotSupportedException(SR.MultiSelectorSelectAll);
    }

    public void UnselectAll()
    {
        UnselectAllImpl();
    }
}