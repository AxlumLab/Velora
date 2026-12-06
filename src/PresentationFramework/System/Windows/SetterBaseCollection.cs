// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* A collection of SetterBase-derived classes. See use in Style.cs and other
* places.
*
*
\***************************************************************************/

using System.Collections.ObjectModel;

// Collection<T>

namespace System.Windows;

public sealed class SetterBaseCollection : Collection<SetterBase>
{
    public bool IsSealed { get; private set; }

    protected override void ClearItems()
    {
        CheckSealed();
        base.ClearItems();
    }

    protected override void InsertItem(int index, SetterBase item)
    {
        CheckSealed();
        SetterBaseValidation(item);
        base.InsertItem(index, item);
    }

    protected override void RemoveItem(int index)
    {
        CheckSealed();
        base.RemoveItem(index);
    }

    protected override void SetItem(int index, SetterBase item)
    {
        CheckSealed();
        SetterBaseValidation(item);
        base.SetItem(index, item);
    }


    internal void Seal()
    {
        IsSealed = true;

        // Seal all the setters
        for (var i = 0; i < Count; i++) this[i].Seal();
    }


    private void CheckSealed()
    {
        if (IsSealed)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SetterBaseCollection"));
    }

    private void SetterBaseValidation(SetterBase setterBase)
    {
        ArgumentNullException.ThrowIfNull(setterBase);
    }
}