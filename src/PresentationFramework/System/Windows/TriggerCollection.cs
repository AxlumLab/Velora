// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* A collection of TriggerBase-derived classes. See use in Style.cs and other
* places.
*
*
\***************************************************************************/

using System.Collections.ObjectModel;
using MS.Internal;
// Collection<T>

namespace System.Windows;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class TriggerCollection : Collection<TriggerBase>
{
    internal TriggerCollection() : this(null)
    {
    }

    internal TriggerCollection(FrameworkElement owner)
    {
        IsSealed = false;
        Owner = owner;
    }


    public bool IsSealed { get; private set; }

    // This may be null (i.e. when used in a style or template)
    internal FrameworkElement Owner { get; }


    protected override void ClearItems()
    {
        CheckSealed();
        OnClear();
        base.ClearItems();
    }

    protected override void InsertItem(int index, TriggerBase item)
    {
        CheckSealed();
        TriggerBaseValidation(item);
        OnAdd(item);
        base.InsertItem(index, item);
    }

    protected override void RemoveItem(int index)
    {
        CheckSealed();
        var triggerBase = this[index];
        OnRemove(triggerBase);
        base.RemoveItem(index);
    }

    protected override void SetItem(int index, TriggerBase item)
    {
        CheckSealed();
        TriggerBaseValidation(item);
        OnAdd(item);
        base.SetItem(index, item);
    }


    internal void Seal()
    {
        Debug.Assert(Owner == null);

        IsSealed = true;

        // Seal all the setters
        for (var i = 0; i < Count; i++) this[i].Seal();
    }


    private void CheckSealed()
    {
        if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "TriggerCollection"));
    }

    private void TriggerBaseValidation(TriggerBase triggerBase)
    {
        ArgumentNullException.ThrowIfNull(triggerBase);
    }

    // Called by GenericCollection.tb when a trigger is added to the collection.
    // We use this opportunity to hook it into the tree.
    private void OnAdd(TriggerBase triggerBase)
    {
        // If we don't have an Owner (the Style/Template case), or the
        // element isn't initialized yet, we don't need to do anything
        if (Owner != null && Owner.IsInitialized) EventTrigger.ProcessOneTrigger(Owner, triggerBase);

        InheritanceContextHelper.ProvideContextForObject(Owner, triggerBase);
    }

    // Called by GenericCollection.tb when a trigger is removed from the collection.
    // We use this opportunity to pull its hooks out of the tree.
    private void OnRemove(TriggerBase triggerBase)
    {
        // If we don't have an Owner (the Style/Template case), 
        // we don't need to do anything
        if (Owner != null)
        {
            // If the owner is initialized, we need to disconnect the trigger.
            if (Owner.IsInitialized) EventTrigger.DisconnectOneTrigger(Owner, triggerBase);

            // We always need to update the inheritance context

            InheritanceContextHelper.RemoveContextFromObject(Owner, triggerBase);
        }
    }

    // Called by GenericCollection.tb when the collection is cleared.
    // We use this opportunity to pull all the hooks out of the tree.
    private void OnClear()
    {
        // If we don't have an Owner (the Style/Template case), 
        // we don't need to do anything
        if (Owner != null)
        {
            // If the owner is initialized, we need to disconnect all the trigger.
            if (Owner.IsInitialized) EventTrigger.DisconnectAllTriggers(Owner);

            // We always need to update the inheritance context
            for (var i = Count - 1; i >= 0; i--) InheritanceContextHelper.RemoveContextFromObject(Owner, this[i]);
        }
    }
}