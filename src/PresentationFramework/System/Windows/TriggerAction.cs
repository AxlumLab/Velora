// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* A TriggerAction is stored within a Trigger object as one of the actions to
*  be performed by that trigger.  A Trigger object is similar to an if/then
*  statement, and by that analogy a TriggerActionCollection is the entire
*  "then" block of the Trigger, and a TriggerAction is a single line within
*  the "then" block.
*
*
\***************************************************************************/

using MS.Internal;

namespace System.Windows;

public abstract class TriggerAction : DependencyObject
{
    private bool _hasMultipleInheritanceContexts;

    // Fields to implement DO's inheritance context
    private DependencyObject _inheritanceContext;

    internal TriggerAction()
    {
    }

    internal TriggerBase ContainingTrigger { get; private set; }

    // Define the DO's inheritance context

    internal override DependencyObject InheritanceContext => _inheritanceContext;

    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    internal abstract void Invoke(FrameworkElement fe,
        FrameworkContentElement fce,
        Style targetStyle,
        FrameworkTemplate targetTemplate,
        long layer);

    internal abstract void Invoke(FrameworkElement fe);

    internal void Seal(TriggerBase containingTrigger)
    {
        if (IsSealed && containingTrigger != ContainingTrigger)
            throw new InvalidOperationException(SR.TriggerActionMustBelongToASingleTrigger);
        ContainingTrigger = containingTrigger;
        Seal();
    }

    internal override void Seal()
    {
        if (IsSealed) throw new InvalidOperationException(SR.TriggerActionAlreadySealed);
        base.Seal();
    }

    internal void CheckSealed()
    {
        if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "TriggerAction"));
    }

    // Receive a new inheritance context (this will be a FE/FCE)
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        InheritanceContextHelper.AddInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref _inheritanceContext);
    }

    // Remove an inheritance context (this will be a FE/FCE)
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        InheritanceContextHelper.RemoveInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref _inheritanceContext);
    }
}