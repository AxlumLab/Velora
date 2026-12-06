// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* A collection of Condition-derived classes. See use in Style.cs and other
* places.
*
*
\***************************************************************************/

using System.Collections.ObjectModel;

// Collection<T>

namespace System.Windows;

public sealed class ConditionCollection : Collection<Condition>
{
    public bool IsSealed { get; private set; }

    protected override void ClearItems()
    {
        CheckSealed();
        base.ClearItems();
    }

    protected override void InsertItem(int index, Condition item)
    {
        CheckSealed();
        ConditionValidation(item);
        base.InsertItem(index, item);
    }

    protected override void RemoveItem(int index)
    {
        CheckSealed();
        base.RemoveItem(index);
    }

    protected override void SetItem(int index, Condition item)
    {
        CheckSealed();
        ConditionValidation(item);
        base.SetItem(index, item);
    }


    internal void Seal(ValueLookupType type)
    {
        IsSealed = true;

        // Seal all the conditions
        for (var i = 0; i < Count; i++) this[i].Seal(type);
    }


    private void CheckSealed()
    {
        if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "ConditionCollection"));
    }

    private void ConditionValidation(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not Condition condition) throw new ArgumentException(SR.MustBeCondition);
    }
}