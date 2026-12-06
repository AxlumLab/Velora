// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The Freezable class (plus the FreezableHelper class)
//              encompasses all of the Freezable pattern.

using System.Collections;
using System.Globalization;
using MS.Internal;
using MS.Utility;

namespace System.Windows;

public abstract class Freezable : DependencyObject, ISealable
{
    // initial size to make the EventStorage cache
    private const int INITIAL_EVENTSTORAGE_SIZE = 4;

    //
    // _eventStorage is used as a performance/memory speedup when firing change handlers.
    // It exists once per thread for thread safety, and is used to store the list of change
    // handlers that are gathered by GetChangeHandlersAndInvalidateSubProperties.  Reusing the
    // same EventStorage gives gains because it doesn't need to be reallocated each time
    // FireChanged occurs.
    //
    [ThreadStatic] private static EventStorage _eventStorage;


    // For the common case of having only a single context, we use _property
    // to store the DependencyProperty that goes with the single context.
    private DependencyProperty _property;


    protected Freezable()
    {
        Debug.Assert(!Freezable_Frozen
                     && !Freezable_HasMultipleInheritanceContexts
                     && !(HasHandlers || HasContextInformation),
            "Initial state is incorrect");
    }

    public bool CanFreeze => IsFrozenInternal || FreezeCore(true);


    public bool IsFrozen
    {
        get
        {
            ReadPreamble();

            return IsFrozenInternal;
        }
    }

    internal bool IsFrozenInternal => Freezable_Frozen;

    private static EventStorage CachedEventStorage
    {
        get
        {
            _eventStorage ??= new EventStorage(INITIAL_EVENTSTORAGE_SIZE);

            return _eventStorage;
        }
    }


    //
    // The below properties help at getting the singleton/list for the context or change handlers.
    // In all cases, if the other object exists (i.e. we want context, and there are also stored handlers),
    // then _contextStorage is HandlerContextStorage, so we need to get the data we want from that class.
    //

    private FrugalObjectList<FreezableContextPair> ContextList
    {
        get
        {
            Debug.Assert(Freezable_UsingContextList && !Freezable_UsingSingletonContext,
                "Must call UsingContextList before use");

            if (HasHandlers)
            {
                var ptrStorage = (HandlerContextStorage)_contextStorage;

                return (FrugalObjectList<FreezableContextPair>)ptrStorage._contextStorage;
            }

            return (FrugalObjectList<FreezableContextPair>)_contextStorage;
        }

        set
        {
            Debug.Assert(Freezable_UsingContextList && !Freezable_UsingSingletonContext,
                "Must call UsingContextList before use");

            if (HasHandlers)
                ((HandlerContextStorage)_contextStorage)._contextStorage = value;
            else
                _contextStorage = value;
        }
    }

    private FrugalObjectList<EventHandler> HandlerList
    {
        get
        {
            Debug.Assert(Freezable_UsingHandlerList && !Freezable_UsingSingletonHandler,
                "Must call UsingHandlerList before use");

            if (HasContextInformation)
            {
                var ptrStorage = (HandlerContextStorage)_contextStorage;

                return (FrugalObjectList<EventHandler>)ptrStorage._handlerStorage;
            }

            return (FrugalObjectList<EventHandler>)_contextStorage;
        }
    }

    private EventHandler SingletonHandler
    {
        get
        {
            Debug.Assert(Freezable_UsingSingletonHandler && !Freezable_UsingHandlerList,
                "Must call UsingSingletonHandler before use");

            if (HasContextInformation)
            {
                var ptrStorage = (HandlerContextStorage)_contextStorage;

                return (EventHandler)ptrStorage._handlerStorage;
            }

            return (EventHandler)_contextStorage;
        }
    }

    private DependencyObject SingletonContext
    {
        get
        {
            Debug.Assert(Freezable_UsingSingletonContext && !Freezable_UsingContextList,
                "Must call UsingSingletonContext before use");

            if (HasHandlers)
            {
                var ptrStorage = (HandlerContextStorage)_contextStorage;

                return (DependencyObject)ptrStorage._contextStorage;
            }

            return (DependencyObject)_contextStorage;
        }
    }

    private DependencyProperty SingletonContextProperty
    {
        get
        {
            Debug.Assert(Freezable_UsingSingletonContext && !Freezable_UsingContextList,
                "Must call UsingSingletonContext before use");

            return _property;
        }
    }

    private bool HasHandlers => Freezable_UsingHandlerList || Freezable_UsingSingletonHandler;

    private bool HasContextInformation => Freezable_UsingContextList || Freezable_UsingSingletonContext;


    internal override DependencyObject InheritanceContext
    {
        get
        {
            if (!Freezable_HasMultipleInheritanceContexts)
            {
                if (Freezable_UsingSingletonContext) // We have exactly one Freezable context
                {
                    var singletonContext = SingletonContext;
                    if (singletonContext.CanBeInheritanceContext) return singletonContext;
                }
                else if (Freezable_UsingContextList)
                {
                    // We have multiple Freezable contexts, but at most one context is valid
                    var list = ContextList;
                    var count = list.Count;

                    for (var i = 0; i < count; i++)
                    {
                        var currentContext = (DependencyObject)list[i].Owner.Target;

                        if (currentContext != null && currentContext.CanBeInheritanceContext)
                            // This is the first and only valid inheritance context we should find
                            return currentContext;
                    }
                }
            }

            return null; // If we have gotten here, we have either multiple or no valid contexts
        }
    }

    internal override bool HasMultipleInheritanceContexts => Freezable_HasMultipleInheritanceContexts;


    bool ISealable.CanSeal => CanFreeze;

    bool ISealable.IsSealed => IsFrozen;

    void ISealable.Seal()
    {
        Freeze();
    }


    public Freezable Clone()
    {
        ReadPreamble();

        var clone = CreateInstance();

        clone.CloneCore(this);
        Debug_VerifyCloneCommon(this, clone, true);

        return clone;
    }

    public Freezable CloneCurrentValue()
    {
        ReadPreamble();

        var clone = CreateInstance();

        clone.CloneCurrentValueCore(this);

        // Freezable implementers who override CloneCurrentValueCore must ensure that
        // on creation the copy is not frozen.  Debug_VerifyCloneCommon checks for this,
        // among other things.
        Debug_VerifyCloneCommon(this, clone, true);

        return clone;
    }

    public Freezable GetAsFrozen()
    {
        ReadPreamble();

        if (IsFrozenInternal) return this;

        var clone = CreateInstance();

        clone.GetAsFrozenCore(this);
        Debug_VerifyCloneCommon(this, clone, false);

        clone.Freeze();

        return clone;
    }


    public Freezable GetCurrentValueAsFrozen()
    {
        ReadPreamble();

        if (IsFrozenInternal) return this;

        var clone = CreateInstance();

        clone.GetCurrentValueAsFrozenCore(this);
        Debug_VerifyCloneCommon(this, clone, false);

        clone.Freeze();

        return clone;
    }

    public void Freeze()
    {
        // Check up front that the operation will succeed before we begin.
        if (!CanFreeze) throw new InvalidOperationException(SR.Freezable_CantFreeze);

        Freeze(false);
    }


    public event EventHandler Changed
    {
        add
        {
            WritePreamble();

            if (value != null) ChangedInternal += value;
        }
        remove
        {
            WritePreamble();

            if (value != null) ChangedInternal -= value;
        }
    }

    internal event EventHandler ChangedInternal
    {
        add => HandlerAdd(value);
        // Adding/Removing Changed handlers does not raise the Changed event.
        // Therefore we intentionally do not call WritePostscript().
        remove => HandlerRemove(value);
        // Adding/Removing Changed handlers does not raise the Changed event.
        // Therefore we intentionally do not call WritePostscript().
    }


    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // The property system will call us back when a SetValue is performed
        // on a Freezable.  The Freezable then walks it's contexts and causes
        // a subproperty invalidation on each context and fires any changed
        // handlers that have been registered.

        // When a default value is being promoted to a local value the sub property
        // change that caused the promotion is being merged with the value promotion
        // change. This fix was implemented for DevDivBug#108642. It is required to
        // detect this case specially and propagate subproperty invalidations for it.

        if (!e.IsASubPropertyChange || e.OperationType == OperationType.ChangeMutableDefaultValue) WritePostscript();

        // OnPropertyChanged is called after the old inheritance context is
        // removed, but before the new one is added.
        Debug_DetectContextLeaks();
    }


    protected Freezable CreateInstance()
    {
        var newFreezable = CreateInstanceCore();

        Debug_VerifyInstance("CreateInstance", this, newFreezable);

        return newFreezable;
    }

    //
    protected abstract Freezable CreateInstanceCore();

    protected virtual void CloneCore(Freezable sourceFreezable)
    {
        CloneCoreCommon(sourceFreezable,
            false,
            true);
    }

    protected virtual void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        CloneCoreCommon(sourceFreezable,
            true,
            true);
    }

    protected virtual void GetAsFrozenCore(Freezable sourceFreezable)
    {
        CloneCoreCommon(sourceFreezable,
            false,
            false);
    }

    protected virtual void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        CloneCoreCommon(sourceFreezable,
            true,
            false);
    }

    protected virtual bool FreezeCore(bool isChecking)
    {
        var effectiveValues = EffectiveValues;
        var numEffectiveValues = EffectiveValuesCount;

        // Loop through all DPs and call their FreezeValueCallback.
        for (uint i = 0; i < numEffectiveValues; i++)
        {
            var dp =
                DependencyProperty.RegisteredPropertyList.List[effectiveValues[i].PropertyIndex];

            if (dp != null)
            {
                EntryIndex entryIndex = new(i);
                var metadata = dp.GetMetadata(DependencyObjectType);

                var freezeValueCallback = metadata.FreezeValueCallback;
                if (!freezeValueCallback(this, dp, entryIndex, metadata, isChecking)) return false;
            }
        }

        return true;
    }

    private EventStorage GetEventStorage()
    {
        var eventStorage = CachedEventStorage;

        // if we reach a case where EventStorage is being used - meaning FireChanged called
        // a handler that in turn called FireChanged which is probably a bad thing to have
        // happen - just allocate a new one that won't be cached.
        if (eventStorage.InUse)
        {
            // use the cached EventStorage's physical size as an estimate of how big we
            // need to be in order to avoid growing the newly created EventStorage
            var cachedPhysicalSize = eventStorage.PhysicalSize;
            eventStorage = new EventStorage(cachedPhysicalSize);
        }

        eventStorage.InUse = true;

        return eventStorage;
    }

    protected virtual void OnChanged()
    {
    }


    private void GetChangeHandlersAndInvalidateSubProperties(ref EventStorage calledHandlers)
    {
        OnChanged();

        Freezable contextAsFreezable;

        if (Freezable_UsingSingletonContext)
        {
            var context = SingletonContext;

            contextAsFreezable = context as Freezable;
            contextAsFreezable?.GetChangeHandlersAndInvalidateSubProperties(ref calledHandlers);

            if (SingletonContextProperty != null) context.InvalidateSubProperty(SingletonContextProperty);
        }
        else if (Freezable_UsingContextList)
        {
            var contextList = ContextList;

            DependencyObject lastDO = null;

            var deadRefs = 0;
            for (int i = 0, count = contextList.Count; i < count; i++)
            {
                var currentContext = contextList[i];

                var currentDO = (DependencyObject)currentContext.Owner.Target;
                if (currentDO != null)
                {
                    // we only want to grab change handlers once per context reference - so skip
                    // until we find a new one
                    if (currentDO != lastDO)
                    {
                        contextAsFreezable = currentDO as Freezable;
                        contextAsFreezable?.GetChangeHandlersAndInvalidateSubProperties(ref calledHandlers);

                        lastDO = currentDO;
                    }

                    if (currentContext.Property != null) currentDO.InvalidateSubProperty(currentContext.Property);
                }
                else
                {
                    ++deadRefs;
                }
            }

            PruneContexts(contextList, deadRefs);
        }


        GetHandlers(ref calledHandlers);
    }


    protected void ReadPreamble()
    {
        VerifyAccess();
    }

    protected void WritePreamble()
    {
        VerifyAccess();

        if (IsFrozenInternal)
            throw new InvalidOperationException(
                SR.Format(SR.Freezable_CantBeFrozen, GetType().FullName));
    }

    protected void WritePostscript()
    {
        FireChanged();
    }

    protected void OnFreezablePropertyChanged(
        DependencyObject oldValue,
        DependencyObject newValue
    )
    {
        OnFreezablePropertyChanged(oldValue, newValue, null);
    }

    protected void OnFreezablePropertyChanged(
        DependencyObject oldValue,
        DependencyObject newValue,
        DependencyProperty property
    )
    {
        //
        //    We should ensure dispatchers are consistent *before* modifying
        //    changed handlers, otherwise we will leave the freezable in an
        //    inconsistent state.
        //
        if (newValue != null) EnsureConsistentDispatchers(this, newValue);

        if (oldValue != null) RemoveSelfAsInheritanceContext(oldValue, property);

        if (newValue != null) ProvideSelfAsInheritanceContext(newValue, property);
    }

    //  Future Note: Consider removing if we move Freezables to DO's, and moving it into
    // SetFreezableContextCore directly.  What situations would remain for subclasses to need to call it?
    protected internal static bool Freeze(Freezable freezable, bool isChecking)
    {
        if (freezable != null) return freezable.Freeze(isChecking);

        // <mcalkins> I guess something that's null is always frozen.
        return true;
    }


    internal void ClearContextAndHandlers()
    {
        Freezable_UsingHandlerList = false;
        Freezable_UsingContextList = false;
        Freezable_UsingSingletonHandler = false;
        Freezable_UsingSingletonContext = false;
        _contextStorage = null;
        _property = null;
    }


    internal void FireChanged()
    {
        // to avoid access costs, we start with calledHandlers at null and then
        // set it the first time we encounter change handlers that need to be stored.
        EventStorage calledHandlers = null;

        GetChangeHandlersAndInvalidateSubProperties(ref calledHandlers);

        // Fire all of the change handlers
        if (calledHandlers != null)
        {
            for (int i = 0, count = calledHandlers.Count; i < count; i++)
            {
                // Note: there is a known issue here where if one of these handlers
                // throws an exception, then we effectively will no longer be able to
                // use the EventStorage cache since it will not be possible to set its InUse flag
                // to false, and we will also keep any memory it was pointing to alive.
                // Everything will continue to function normally, however, we will be allocating
                // a new EventStorage each time rather than using the one stored in the cache.
                // Catching the exception and clearing the flag (and nulling
                // out the contents) will solve it, but due to Task #45099 on the exception
                // strategy for the property engine, this has not yet been implemented.
                //
                // call the function and then set to null to avoid hanging on to any
                // references.
                calledHandlers[i](this, EventArgs.Empty);
                calledHandlers[i] = null;
            }

            // we no longer need the EventStorage object - clear its contents and set
            // it to not be in use.
            calledHandlers.Clear();
            calledHandlers.InUse = false;
        }
    }

    internal override void Seal()
    {
        Invariant.Assert(false);
    }


    internal bool Freeze(bool isChecking)
    {
        if (isChecking)
        {
            ReadPreamble();

            return FreezeCore(true);
        }

        if (!IsFrozenInternal)
        {
            WritePreamble();

            // Check with derived classes to see how they feel about this.
            // If our caller didn't check CanFreeze this may throw
            // an exception.
            FreezeCore(false);

            // Any cached default values created using the FreezableDefaultValueFactory
            // must be removed and frozen. Leaving them alone is not an option since they will
            // attempt to promote themselves to locally-set if the user modifies them -
            // at that point this object will be sealed and the SetValue call will throw an
            // exception. For Freezables we're required to freeze all DPs, so for performance
            // we simply toss out the cache and return the frozen default prototype, which has
            // exactly the same state as the cached default (see PropertyMetadata.GetDefaultValue()).
            PropertyMetadata.RemoveAllCachedDefaultValues(this);

            // Since this object no longer changes it won't be able to notify dependents
            DependentListMapField.ClearValue(this);

            // The heart of Freeze.  IsFrozen will now return
            // true, we keep the handler status bits since we haven't changed our
            // handler storage yet.
            Freezable_Frozen = true;

            DetachFromDispatcher();

            // We do notify now, since we're "changing" to frozen.  But not
            // until after everything below us is frozen.
            FireChanged();

            // Clear off event handler/context flags when becoming frozen.  We don't need to call
            // OnInheritanceContextChanged because a Frozen freezable has no one listening to its
            // InheritanceContextChanged event. Listeners are added when either a BindingExpression
            // or ResourceReferenceExpression is set into a DP. Both derive from Expression, and
            // calling Freeze on any Freezable with a DP set to an Expression will throw an exception.
            Debug_AssertNoInheritanceContextListeners();
            ClearContextAndHandlers();

            WritePostscript();
        }

        return true;
    }

    // Makes a deep clone of a Freezable.  Helper method for
    // CloneCore(), CloneCurrentValueCore() and GetAsFrozenCore()
    //
    // If useCurrentValue is true it calls GetValue on each of the sourceFreezable's DPs; if false
    // it uses ReadLocalValue.
    private void CloneCoreCommon(Freezable sourceFreezable, bool useCurrentValue, bool cloneFrozenValues)
    {
        var srcEffectiveValues = sourceFreezable.EffectiveValues;
        var srcEffectiveValueCount = sourceFreezable.EffectiveValuesCount;

        // Iterate through the effective values array.  Note that default values aren't
        // stored here so the only defaults we'll come across are modified defaults,
        // which useCurrentValue = true uses and useCurrentValue = false ignores.
        for (uint i = 0; i < srcEffectiveValueCount; i++)
        {
            var srcEntry = srcEffectiveValues[i];

            var dp = DependencyProperty.RegisteredPropertyList.List[srcEntry.PropertyIndex];

            // We need to skip ReadOnly properties otherwise SetValue will fail
            if (dp != null && !dp.ReadOnly)
            {
                object sourceValue;

                EntryIndex entryIndex = new(i);

                if (useCurrentValue)
                {
                    // Default values aren't in the EffectiveValues array
                    // so we won't see them as we iterate.  We do copy modified defaults.
                    Debug.Assert(srcEntry.BaseValueSourceInternal != BaseValueSourceInternal.Default ||
                                 srcEntry.HasModifiers);

                    sourceValue = sourceFreezable.GetValueEntry(
                        entryIndex,
                        dp,
                        null,
                        RequestFlags.FullyResolved).Value;

                    // GetValue should not have returned UnsetValue
                    Debug.Assert(sourceValue != DependencyProperty.UnsetValue);
                }
                else // use base values
                {
                    // If the local value has modifiers, ReadLocalValue will return the base
                    // value, which is what we want.  A modified default will return UnsetValue,
                    // which will be ignored at the call to SetValue
                    sourceValue = sourceFreezable.ReadLocalValueEntry(entryIndex, dp, true);

                    // For the useCurrentValue = false case we ignore any UnsetValues.
                    if (sourceValue == DependencyProperty.UnsetValue) continue;

                    // If the DP is an expression ReadLocalValue will return the actual expression.
                    // In this case we need to copy it.
                    if (srcEntry.IsExpression) sourceValue = ((Expression)sourceValue).Copy(this, dp);
                }

                //
                // If the value of the current DP is a Freezable
                // we need to recurse and call the appropriate Clone method in
                // order to do a deep copy.
                //

                Debug.Assert(!(sourceValue is Expression && sourceValue is Freezable),
                    "This logic assumes Expressions and Freezables don't co-derive");


                if (sourceValue is Freezable valueAsFreezable)
                {
                    Freezable valueAsFreezableClone;

                    //
                    // Choose between the four possible ways of
                    // cloning a Freezable
                    //
                    if (cloneFrozenValues) //CloneCore and CloneCurrentValueCore
                    {
                        valueAsFreezableClone = valueAsFreezable.CreateInstanceCore();

                        if (useCurrentValue)
                            // CloneCurrentValueCore implementation.  We clone even if the
                            // Freezable is frozen by recursing into CloneCurrentValueCore.
                            valueAsFreezableClone.CloneCurrentValueCore(valueAsFreezable);
                        else
                            // CloneCore implementation.  We clone even if the Freezable is
                            // frozen by recursing into CloneCore.
                            valueAsFreezableClone.CloneCore(valueAsFreezable);

                        sourceValue = valueAsFreezableClone;
                        Debug_VerifyCloneCommon(valueAsFreezable, valueAsFreezableClone, true);
                    }
                    else // skip cloning frozen values
                    {
                        if (!valueAsFreezable.IsFrozen)
                        {
                            valueAsFreezableClone = valueAsFreezable.CreateInstanceCore();

                            if (useCurrentValue)
                                // GetCurrentValueAsFrozenCore implementation.  Only clone if the
                                // Freezable is mutable by recursing into GetCurrentValueAsFrozenCore.
                                valueAsFreezableClone.GetCurrentValueAsFrozenCore(valueAsFreezable);
                            else
                                // GetAsFrozenCore implementation.  Only clone if the Freezable is
                                // mutable by recursing into GetAsFrozenCore.
                                valueAsFreezableClone.GetAsFrozenCore(valueAsFreezable);

                            sourceValue = valueAsFreezableClone;
                            Debug_VerifyCloneCommon(valueAsFreezable, valueAsFreezableClone, false);
                        }
                    }
                }

                SetValue(dp, sourceValue);
            }
        }
    }

    // Throws if owner/child are not context free and on different dispatchers.
    private static void EnsureConsistentDispatchers(DependencyObject owner, DependencyObject child)
    {
        Debug.Assert(owner != null && child != null,
            "Caller should guard against passing null owner/child.");

        // It is illegal to set a DependencyObject from one Dispatcher into a owner
        // being serviced by a different Dispatcher (i.e., they need to be on
        // the same thread or be context free (Dispatcher == null))
        if (owner.Dispatcher != null &&
            child.Dispatcher != null &&
            owner.Dispatcher != child.Dispatcher)
            throw new InvalidOperationException(
                SR.Freezable_AttemptToUseInnerValueWithDifferentThread);
    }

    // These methods provide an abstraction for managing Freezable context
    // information - the context information being DO/DP pairs that the Freezable maps to.
    //
    // The methods will attempt to use as little memory as possible to store this information.
    // When there is only one context it will store the information directly, otherwise it will
    // place it within a list.  When using a list, these methods place the DO/DP pairs so
    // that DOs are grouped together.  This is done so that when walking the graph, it
    // is easier to track which DO's change handlers have already been gathered.
    //

    private void RemoveContextInformation(DependencyObject context, DependencyProperty property)
    {
        Debug.Assert(context != null);

        var failed = true;

        if (Freezable_UsingSingletonContext)
        {
            if (SingletonContext == context && SingletonContextProperty == property)
            {
                RemoveSingletonContext();
                failed = false;
            }
        }
        else if (Freezable_UsingContextList)
        {
            var list = ContextList;

            var deadRefs = 0;
            var index = -1;
            var count = list.Count;

            for (var i = 0; i < count; i++)
            {
                var entry = list[i];

                var owner = entry.Owner.Target;
                if (owner != null)
                {
                    if (failed && entry.Property == property && owner == context)
                    {
                        index = i;
                        failed = false;
                    }
                }
                else
                {
                    ++deadRefs;
                }
            }

            if (index != -1)
            {
                Debug.Assert(!failed);

                list.RemoveAt(index);
            }

            PruneContexts(list, deadRefs);
        }

        // Make sure we actually removed something - if not throw an exception
        if (failed) throw new ArgumentException(SR.Freezable_NotAContext, nameof(context));
    }

    private void RemoveSingletonContext()
    {
        Debug.Assert(Freezable_UsingSingletonContext);
        Debug.Assert(SingletonContext != null);

        if (HasHandlers)
            _contextStorage = ((HandlerContextStorage)_contextStorage)._handlerStorage;
        else
            _contextStorage = null;

        Freezable_UsingSingletonContext = false;
    }

    private void RemoveContextList()
    {
        Debug.Assert(Freezable_UsingContextList);

        if (HasHandlers)
            _contextStorage = ((HandlerContextStorage)_contextStorage)._handlerStorage;
        else
            _contextStorage = null;

        Freezable_UsingContextList = false;
    }


    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        Debug.Assert(context != null);

        // Debug_VerifyContextIsValid(context, property);

        if (!IsFrozenInternal)
        {
            var oldInheritanceContext = InheritanceContext;

            AddContextInformation(context, property);

            // Check if the context has changed
            // If we are frozen, or we already had multiple contexts, the context has not changed
            if (oldInheritanceContext != InheritanceContext) OnInheritanceContextChanged(EventArgs.Empty);
        }
    }

    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        Debug.Assert(context != null);

        if (!IsFrozenInternal)
        {
            var oldInheritanceContext = InheritanceContext;

            RemoveContextInformation(context, property);

            // Check if the context has changed
            // If we are frozen, or we already had multiple contexts, the context has not changed
            if (oldInheritanceContext != InheritanceContext) OnInheritanceContextChanged(EventArgs.Empty);
        }
    }

    internal void AddContextInformation(DependencyObject context, DependencyProperty property)
    {
        Debug.Assert(context != null);

        if (Freezable_UsingSingletonContext) ConvertToContextList();

        if (Freezable_UsingContextList)
            AddContextToList(context, property);
        else
            AddSingletonContext(context, property);
    }

    private void ConvertToContextList()
    {
        Debug.Assert(Freezable_UsingSingletonContext);

        // The list is initialized with capacity for 2 entries since we
        // know we have a 2nd context to insert, hence the conversion
        // from the singleton context state.
        FrugalObjectList<FreezableContextPair> list = new(2);

        // Note: This converts the SingletonContext from a strong reference to a WeakReference
        list.Add(new FreezableContextPair(SingletonContext, SingletonContextProperty));

        if (HasHandlers)
            ((HandlerContextStorage)_contextStorage)._contextStorage = list;
        else
            _contextStorage = list;

        Freezable_UsingContextList = true;
        Freezable_UsingSingletonContext = false;

        // clear the singleton context property
        _property = null;
    }

    private void AddSingletonContext(DependencyObject context, DependencyProperty property)
    {
        Debug.Assert(!Freezable_UsingSingletonContext && !Freezable_UsingContextList);
        Debug.Assert(context != null);

        if (HasHandlers)
        {
            HandlerContextStorage hps = new()
            {
                _handlerStorage = _contextStorage,
                _contextStorage = context
            };

            _contextStorage = hps;
        }
        else
        {
            _contextStorage = context;
        }

        // set the singleton context property
        _property = property;

        Freezable_UsingSingletonContext = true;
    }

    private void AddContextToList(DependencyObject context, DependencyProperty property)
    {
        Debug.Assert(context != null);

        var list = ContextList;
        var count = list.Count;
        var insertIndx = count; // insert at the end by default
        var deadRefs = 0;

        DependencyObject lastContext = null;
        var multipleInheritanceContextsFound =
            HasMultipleInheritanceContexts; // We can never leave this state once there

        // Note: This method should really never be called if 'context' is not supposed
        // to act as the InheritanceContext for 'this'.  The checks in the next line
        // are bypassed in central method DO.ProvideSelfAsInheritanceContext in the
        // Freezable case, because Freezable relies on side-effects (adding 'context'
        // to the list, even if it's not the InheritanceContext).  Instead, we do
        // the checks here.
        var newInheritanceContext =
            context.CanBeInheritanceContext &&
            !IsInheritanceContextSealed; // becomes false if we find context on the list

        for (var i = 0; i < count; i++)
        {
            var currentContext = (DependencyObject)list[i].Owner.Target;
            if (currentContext != null)
            {
                if (currentContext == context)
                {
                    // insert after the last matching context
                    insertIndx = i + 1;
                    newInheritanceContext = false;
                }

                if (newInheritanceContext && !multipleInheritanceContextsFound)
                {
                    if (currentContext != lastContext &&
                        currentContext.CanBeInheritanceContext) // Count remaining inheritance contexts
                    {
                        // We already found a previous inheritance context, so we have multiple ones
                        multipleInheritanceContextsFound = true;
                        Freezable_HasMultipleInheritanceContexts = true;
                    }

                    lastContext = currentContext;
                }
            }
            else
            {
                ++deadRefs;
            }
        }

        list.Insert(insertIndx, new FreezableContextPair(context, property));

        PruneContexts(list, deadRefs);
    }


    private void PruneContexts(FrugalObjectList<FreezableContextPair> oldList, int numDead)
    {
        var count = oldList.Count;

        if (count - numDead == 0)
        {
            RemoveContextList();
        }
        else if (numDead > 0)
        {
            FrugalObjectList<FreezableContextPair> newList =
                new(count - numDead);

            for (var i = 0; i < count; i++)
                if (oldList[i].Owner.IsAlive)
                    newList.Add(oldList[i]);

            ContextList = newList;
        }
    }

    private void GetHandlers(ref EventStorage calledHandlers)
    {
        if (Freezable_UsingSingletonHandler)
        {
            calledHandlers ??= GetEventStorage();

            calledHandlers.Add(SingletonHandler);
        }
        else if (Freezable_UsingHandlerList)
        {
            calledHandlers ??= GetEventStorage();

            var handlers = HandlerList;

            for (int i = 0, count = handlers.Count; i < count; i++) calledHandlers.Add(handlers[i]);
        }
    }

    private void HandlerAdd(EventHandler handler)
    {
        Debug.Assert(handler != null);

        if (Freezable_UsingSingletonHandler) ConvertToHandlerList();

        if (Freezable_UsingHandlerList)
            HandlerList.Add(handler);
        else
            AddSingletonHandler(handler);
    }

    private void HandlerRemove(EventHandler handler)
    {
        var failed = true;

        Debug.Assert(handler != null);

        if (Freezable_UsingSingletonHandler)
        {
            if (SingletonHandler == handler)
            {
                RemoveSingletonHandler();
                failed = false;
            }
        }
        else if (Freezable_UsingHandlerList)
        {
            var handlers = HandlerList;
            var index = handlers.IndexOf(handler);

            if (index >= 0)
            {
                handlers.RemoveAt(index);
                failed = false;
            }

            if (handlers.Count == 0) RemoveHandlerList();
        }

        if (failed) throw new ArgumentException(SR.Freezable_UnregisteredHandler, nameof(handler));
    }

    //
    //  Removes the singleton handler the Freezable is storing and resets
    //  any state indicating this.
    //
    private void RemoveSingletonHandler()
    {
        Debug.Assert(Freezable_UsingSingletonHandler);

        if (HasContextInformation)
            _contextStorage = ((HandlerContextStorage)_contextStorage)._contextStorage;
        else
            _contextStorage = null;

        Freezable_UsingSingletonHandler = false;
    }

    //
    //  Removes the handler list the Freezable is storing and resets
    //  any state indicating this.
    //
    private void RemoveHandlerList()
    {
        Debug.Assert(Freezable_UsingHandlerList && HandlerList.Count == 0);

        if (HasContextInformation)
            _contextStorage = ((HandlerContextStorage)_contextStorage)._contextStorage;
        else
            _contextStorage = null;

        Freezable_UsingHandlerList = false;
    }

    private void ConvertToHandlerList()
    {
        Debug.Assert(Freezable_UsingSingletonHandler);

        var singletonHandler = SingletonHandler;

        // The list is initialized with capacity for 2 entries since we
        // know we have a 2nd handler to insert, hence the conversion
        // from the singleton handler state.
        FrugalObjectList<EventHandler> list = new(2);

        list.Add(singletonHandler);

        if (HasContextInformation)
            ((HandlerContextStorage)_contextStorage)._handlerStorage = list;
        else
            _contextStorage = list;

        Freezable_UsingHandlerList = true;
        Freezable_UsingSingletonHandler = false;
    }

    //
    // helper function to add a singleton handler.  The passed in handler parameter
    // will be stored as the singleton handler.
    //
    private void AddSingletonHandler(EventHandler handler)
    {
        Debug.Assert(!Freezable_UsingHandlerList && !Freezable_UsingSingletonHandler);
        Debug.Assert(handler != null);

        if (HasContextInformation)
        {
            HandlerContextStorage hps = new()
            {
                _contextStorage = _contextStorage,
                _handlerStorage = handler
            };

            _contextStorage = hps;
        }
        else
        {
            _contextStorage = handler;
        }

        Freezable_UsingSingletonHandler = true;
    }


    // Verify a clone.  If isDeepClone is true we make sure that the cloned object is not the same as the
    // original. GetAsFrozen and GetCurrentValueAsFrozen do not do deep clones since they will immediately
    // return any frozen originals rather than cloning them.
    private static void Debug_VerifyCloneCommon(Freezable original, object clone, bool isDeepClone)
    {
        if (Invariant.Strict)
        {
            var cloneAsFreezable = (Freezable)clone;

            Debug_VerifyInstance("CloneCore", original, cloneAsFreezable);

            // Extra CloneCommon checks
            if (isDeepClone)
                Invariant.Assert(clone != original, "CloneCore should not return the same instance as the original.");

            Invariant.Assert(!cloneAsFreezable.HasHandlers,
                "CloneCore should not have handlers attached on construction.");

            if (original is IList originalAsIList)
            {
                // we've already checked that original and clone are the same type
                var cloneAsIList = clone as IList;

                Invariant.Assert(originalAsIList.Count == cloneAsIList.Count,
                    "CloneCore didn't clone all of the elements in the list.");

                for (var i = 0; i < cloneAsIList.Count; i++)
                {
                    var originalItemAsFreezable = originalAsIList[i] as Freezable;
                    if (isDeepClone && cloneAsIList[i] is Freezable cloneItemAsFreezable)
                        Invariant.Assert(originalItemAsFreezable != cloneItemAsFreezable,
                            "CloneCore didn't clone the elements in the list correctly.");
                }
            }
        }
    }

    private static void Debug_VerifyInstance(string methodName, Freezable original, Freezable newInstance)
    {
        if (Invariant.Strict)
        {
            Invariant.Assert(newInstance != null, "{0} should not return null.", methodName);
            Invariant.Assert(newInstance.GetType() == original.GetType(),
                string.Format(CultureInfo.InvariantCulture,
                    "{0} should return instance of same type. (Expected= '{1}', Actual='{2}')",
                    methodName, original.GetType(), newInstance.GetType()));
            Invariant.Assert(!newInstance.IsFrozen, "{0} should return a mutable instance. Recieved a frozen instance.",
                methodName);
        }
    }

    // Enumerates our FreezableContextPairs and (when we have full DP information)
    // verifies that the context is still valid.
    private void Debug_DetectContextLeaks()
    {
        if (Invariant.Strict)
        {
            if (Freezable_UsingSingletonContext)
            {
                Debug_VerifyContextIsValid(SingletonContext, SingletonContextProperty);
            }
            else if (Freezable_UsingContextList)
            {
                var contextList = ContextList;

                for (int i = 0, count = ContextList.Count; i < count; i++)
                {
                    var context = ContextList[i];
                    var owner = (DependencyObject)context.Owner.Target;

                    if (!context.Owner.IsAlive)
                        // If the WeakReference is no longer alive the owner which
                        // was "using" this Freezable has been GC'ed.
                        //
                        // There is no way to verify that this object was pointing
                        // to us pre-collection, but in theory it was and we are
                        // just waiting for compaction.
                        continue;

                    Debug_VerifyContextIsValid(owner, context.Property);
                }
            }
        }
    }

    // Verifies that the given owner/property pair constitutes a valid
    // inheritance context for this Freezable.  This is a no-op if the
    // property is null.
    private void Debug_VerifyContextIsValid(DependencyObject owner, DependencyProperty property)
    {
        if (Invariant.Strict)
        {
            Invariant.Assert(owner != null,
                "We should not have null owners in the ContextList/SingletonContext.");

            if (property == null)
                // This context was not made through a DependencyProperty.  There is
                // nothing we can verify.
                return;

            // If we have DP information for the context, we can verify that
            // the property on the owner is still referencing us.  Example:
            //
            //            (Pen.Brush)
            //
            //              .-----.
            //             '       v
            //           Pen      Brush
            //             ^       .
            //              '-----'
            //
            //              Context
            //
            // If the owner's DP value does not point to us than we've leaked
            // a context.

            var ownerAsDO = owner;
            var effectiveValue = ownerAsDO.GetValue(property);

            // There is a notable exception to the rule above, which is that
            // ResourceDictionaries create a context between the resource and
            // the FE which owns the resource.
            //
            // In this case, the connection will be made via the pragmatic,
            // but somewhat arbitrarily chosen VisualBrush.Visual DP.
            //
            // See comments in ResourceDictionary.AddInheritanceContext.  Note
            // that the owner will be the FE which owns the ResourceDictionary,
            // not the ResourceDictionary itself.

            var mayBeResourceDictionary =
                property.Name == "Visual"
                && property.OwnerType.FullName == "System.Windows.Media.VisualBrush"
                && owner.GetType().FullName !=
                "System.Windows.Media.VisualBrush"; // ResourceDictionaries may not be owned by a VisualBrush.

            // Find a way to bring back context verification.
            //
            //                Invariant.Assert(effectiveValue == this || mayBeResourceDictionary,
            //                    String.Format(System.Globalization.CultureInfo.InvariantCulture,
            //                        "Detected context leak: Property '{0}.{1}' on {2}.  Expected '{3}', Actual '{4}'",
            //                        property.OwnerType.Name,
            //                        property.Name,
            //                        owner.GetType().FullName,
            //                        this,
            //                        effectiveValue));
        }
    }


    //
    // A simple class that is used when the Freezable needs to store both handlers and context info.
    // The _handlerStorage and _contextStorage fields can store either a list or a direct
    // reference to the object - Freezable's Freezable_* flags (actually added to DependencyObject.cs)
    // can be used to test for which one to use.
    //
    private class HandlerContextStorage
    {
        public object _contextStorage;
        public object _handlerStorage;
    }

    //
    // A simple struct that stores a weak ref to a dependency object and a corresponding property
    // of that object.
    //
    private struct FreezableContextPair
    {
        public FreezableContextPair(DependencyObject dependObject, DependencyProperty dependProperty)
        {
            Owner = new WeakReference(dependObject);
            Property = dependProperty;
        }

        public readonly WeakReference Owner;
        public readonly DependencyProperty Property;
    }

    //
    // A simple class that is used to cache the event handlers that are gathered during a call
    // to FireChanged.  Using this cache cuts down on the amount of managed allocations, which
    // improves the performance of Freezables.
    //
    private class EventStorage
    {
        private EventHandler[] _events; // list of events

        public EventStorage(int initialSize)
        {
            // check just in case
            if (initialSize <= 0) initialSize = 1;

            _events = new EventHandler[initialSize];
            Count = 0;
            PhysicalSize = initialSize;
            InUse = false;
        }

        public int Count { get; private set; }

        public int PhysicalSize { get; private set; }

        public EventHandler this[int idx]
        {
            get => _events[idx];

            set => _events[idx] = value;
        }

        //
        //  So that it's possible to reuse EventStorage classes, and so that if one is being used, another
        //  person does not overwrite the contents (i.e. FireChanged causes someone else call their FireChanged),
        //  an InUse flag is set to indicate whether someone is currently using this class.
        //
        public bool InUse { get; set; }

        //
        //  Adds a new EventHandler to the storage.  In the case that more memory is needed, the cache
        //  size is doubled.
        //
        public void Add(EventHandler e)
        {
            if (Count == PhysicalSize)
            {
                PhysicalSize *= 2;
                var temp = new EventHandler[PhysicalSize];

                for (var i = 0; i < Count; i++) temp[i] = _events[i];

                _events = temp;
            }

            _events[Count] = e;
            Count++;
        }

        //
        // Clears the list but does not free the memory so that future uses of the
        // class can reuse the space and not take an allocation performance hit.
        //
        public void Clear()
        {
            Count = 0;
        }
    }
#if DEBUG

    private static int _nextID = 1;

    private readonly int DebugID = _nextID++;

#endif
}