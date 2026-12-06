// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Utility;

namespace System.Windows;

[Localizability(LocalizationCategory.Ignore)]
[DictionaryKeyProperty("TargetType")]
[ContentProperty("Setters")]
public class Style : DispatcherObject, INameScope, IAddChild, ISealable, IHaveResources, IQueryAmbient
{
    private const int TargetTypeID = 0x01;
    internal const int BasedOnID = 0x02;

    // Using the modified flags to note whether we have an EventSetter.
    private const int HasEventSetter = 0x10;

    internal static readonly Type DefaultTargetType = typeof(IFrameworkInputElement);

    // Unique index for every instance of Style
    // Synchronized: Covered by Style.Synchronized
    private static int StyleInstanceCount;

    // Global, cross-object synchronization
    internal static object Synchronized = new();

    private readonly NameScope _nameScope = new();

    // Style tables
    // Synchronized (write locks, lock-free reads): Covered by Style instance lock
    /* property */
    internal FrugalStructList<ChildRecord> ChildRecordFromChildIndex; // Indexed by Child.ChildIndex

    // Properties driven on the container (by the Style) that should be
    // invalidated when the style gets applied/unapplied. These properties
    // could have been set via Style.SetValue or TriggerBase.SetValue
    // Synchronized (write locks, lock-free reads): Covered by Style instance lock
    /* property */
    internal FrugalStructList<ContainerDependent> ContainerDependents;

    // An entry for each Binding that appears in a DataTrigger with EnterAction or ExitAction
    //  This overlaps but should not be the same as _dataTriggerRecordFromBinding above:
    //   A DataTrigger can have Setters but no EnterAction/ExitAction.  (The reverse can also be true.)
    internal HybridDictionary DataTriggersWithActions;

    // Events driven by a this style. An entry for every childIndex that has associated events.
    // childIndex '0' is used to represent events set on the style's TargetType. This data-structure
    // will be frequently looked up during event routing.
    // Synchronized (write locks, lock-free reads): Covered by Style instance lock
    /* property */
    internal ItemStructList<ChildEventDependent> EventDependents = new(1);

    /* property */
    internal int GlobalIndex;

    // Dictionary of property triggers that have TriggerActions, keyed via DP.GlobalIndex affecting those triggers.
    //  Each trigger can be listed multiple times, if they are dependent on multiple properties.
    internal FrugalMap PropertyTriggersWithActions;

    // Original Style data (not including based-on data)
    // Synchronized (write locks, lock-free reads): Covered by Style instance lock
    /* property */
    internal FrugalStructList<PropertyValue> PropertyValues;

    // Properties driven by a resource that should be invalidated
    // when a resource dictionary changes
    // Synchronized (write locks, lock-free reads): Covered by Style instance lock
    /* property */
    internal FrugalStructList<ChildPropertyDependent> ResourceDependents;
    // Synchronized (write locks, lock-free reads): Covered by Style instance lock

    //
    // Shared tables used during OnTriggerSourcePropertyInvalidated
    //
    internal FrugalStructList<ItemStructMap<TriggerSourceRecord>> TriggerSourceRecordFromChildIndex;
    private Style _basedOn;

    // Data trigger information.  An entry for each Binding that appears in a
    // condition of a data trigger.
    // Synchronized: Covered by Style instance
    internal HybridDictionary _dataTriggerRecordFromBinding;

    private EventHandlersStore _eventHandlersStore;
    private bool _hasInstanceValues;

    private bool _hasLoadedChangeHandler;

    private int _modified;

    // Holds resources that are applicable to the container
    // of this style and its sub-tree.
    internal ResourceDictionary _resources;

    private bool _sealed;

    private SetterBaseCollection _setters;

    private Type _targetType = DefaultTargetType;

    // Used by EventTrigger: Maps a RoutedEventID to a set of TriggerAction objects
    //  to be performed.
    internal HybridDictionary _triggerActions;

    private TriggerCollection _visualTriggers;

    static Style()
    {
        // Register for the "alternative Expression storage" feature, since
        // we store Expressions in per-instance StyleData.
        StyleHelper.RegisterAlternateExpressionStorage();
    }

    public Style()
    {
        GetUniqueGlobalIndex();
    }

    public Style(Type targetType)
    {
        TargetType = targetType;

        GetUniqueGlobalIndex();
    }

    public Style(Type targetType, Style basedOn)
    {
        TargetType = targetType;
        BasedOn = basedOn;

        GetUniqueGlobalIndex();
    }

    public bool IsSealed
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _sealed;
        }
    }


    [Ambient]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public Type TargetType
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _targetType;
        }

        set
        {
            // Verify Context Access
            VerifyAccess();

            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Style"));

            ArgumentNullException.ThrowIfNull(value);

            if (!typeof(FrameworkElement).IsAssignableFrom(value) &&
                !typeof(FrameworkContentElement).IsAssignableFrom(value) &&
                !(DefaultTargetType == value))
                throw new ArgumentException(SR.Format(SR.MustBeFrameworkDerived, value.Name));

            _targetType = value;

            SetModified(TargetTypeID);
        }
    }

    [DefaultValue(null)]
    [Ambient]
    public Style BasedOn
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _basedOn;
        }
        set
        {
            // Verify Context Access
            VerifyAccess();

            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Style"));

            if (value == this)
                // Basing on self is not allowed.  This is a degenerate case
                //  of circular reference chain, the full check for circular
                //  reference is done in Seal().
                throw new ArgumentException(SR.StyleCannotBeBasedOnSelf);

            _basedOn = value;

            SetModified(BasedOnID);
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerCollection Triggers
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            if (_visualTriggers == null)
            {
                _visualTriggers = new TriggerCollection();

                // If the style has been sealed prior to this the newly
                // created TriggerCollection also needs to be sealed
                if (_sealed) _visualTriggers.Seal();
            }

            return _visualTriggers;
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public SetterBaseCollection Setters
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            if (_setters == null)
            {
                _setters = new SetterBaseCollection();

                // If the style has been sealed prior to this the newly
                // created SetterBaseCollection also needs to be sealed
                if (_sealed) _setters.Seal();
            }

            return _setters;
        }
    }

    [Ambient]
    public ResourceDictionary Resources
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            if (_resources == null)
            {
                _resources = new ResourceDictionary
                {
                    // A Style ResourceDictionary can be accessed across threads
                    CanBeAccessedAcrossThreads = true
                };

                // If the style has been sealed prior to this the newly
                // created ResourceDictionary also needs to be sealed
                if (_sealed) _resources.IsReadOnly = true;
            }

            return _resources;
        }
        set
        {
            // Verify Context Access
            VerifyAccess();

            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Style"));

            _resources = value;

            // A Style ResourceDictionary can be accessed across threads
            _resources?.CanBeAccessedAcrossThreads = true;
        }
    }


    internal bool HasResourceReferences => ResourceDependents.Count > 0;

    internal EventHandlersStore EventHandlersStore => _eventHandlersStore;

    internal bool HasEventDependents => EventDependents.Count > 0;

    internal bool HasEventSetters => IsModified(HasEventSetter);

    //
    //  Says if this style contains any per-instance values
    //
    internal bool HasInstanceValues => _hasInstanceValues;

    //
    // Says if we have anything listening for the Loaded or Unloaded
    // event (used for an optimization in FrameworkElement).
    //

    internal bool HasLoadedChangeHandler
    {
        get => _hasLoadedChangeHandler;
        set => _hasLoadedChangeHandler = value;
    }

    internal bool IsBasedOnModified => IsModified(BasedOnID);

    void IAddChild.AddChild(object value)
    {
        // Verify Context Access
        VerifyAccess();

        ArgumentNullException.ThrowIfNull(value);


        if (value is not SetterBase sb)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(SetterBase)),
                nameof(value));

        Setters.Add(sb);
    }

    void IAddChild.AddText(string text)
    {
        // Verify Context Access
        VerifyAccess();

        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    ResourceDictionary IHaveResources.Resources
    {
        get => Resources;
        set => Resources = value;
    }

    public void RegisterName(string name, object scopedElement)
    {
        // Verify Context Access
        VerifyAccess();

        _nameScope.RegisterName(name, scopedElement);
    }

    public void UnregisterName(string name)
    {
        // Verify Context Access
        VerifyAccess();

        _nameScope.UnregisterName(name);
    }

    object INameScope.FindName(string name)
    {
        // Verify Context Access
        VerifyAccess();

        return _nameScope.FindName(name);
    }

    bool IQueryAmbient.IsAmbientPropertyAvailable(string propertyName)
    {
        // We want to make sure that StaticResource resolution checks the .Resources
        // Ie.  The Ambient search should look at Resources if it is set.
        // Even if it wasn't set from XAML (eg. the Ctor (or derived Ctor) added stuff)
        switch (propertyName)
        {
            case "Resources":
                if (_resources == null) return false;
                break;
            case "BasedOn":
                if (_basedOn == null) return false;
                break;
        }

        return true;
    }


    bool ISealable.CanSeal => true;

    bool ISealable.IsSealed => IsSealed;

    void ISealable.Seal()
    {
        Seal();
    }

    private void GetUniqueGlobalIndex()
    {
        lock (Synchronized)
        {
            // Setup unqiue global index
            StyleInstanceCount++;
            GlobalIndex = StyleInstanceCount;
        }
    }

    internal object FindResource(object resourceKey, bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference)
    {
        if (_resources != null && _resources.Contains(resourceKey))
            return _resources.FetchResource(resourceKey, allowDeferredResourceReference,
                mustReturnDeferredResourceReference, out var canCache);
        if (_basedOn != null)
            return _basedOn.FindResource(resourceKey, allowDeferredResourceReference,
                mustReturnDeferredResourceReference);
        return DependencyProperty.UnsetValue;
    }

    internal ResourceDictionary FindResourceDictionary(object resourceKey)
    {
        Debug.Assert(resourceKey != null, "Argument cannot be null");
        if (_resources != null && _resources.Contains(resourceKey)) return _resources;
        if (_basedOn != null) return _basedOn.FindResourceDictionary(resourceKey);
        return null;
    }

    private void UpdatePropertyValueList(
        DependencyProperty dp,
        PropertyValueType valueType,
        object value)
    {
        // Check for existing value on dp
        var existingIndex = -1;
        for (var i = 0; i < PropertyValues.Count; i++)
            if (PropertyValues[i].Property == dp)
            {
                existingIndex = i;
                break;
            }

        if (existingIndex >= 0)
        {
            // Overwrite existing value for dp
            var propertyValue = PropertyValues[existingIndex];
            propertyValue.ValueType = valueType;
            propertyValue.ValueInternal = value;
            // Put back modified struct
            PropertyValues[existingIndex] = propertyValue;
        }
        else
        {
            // Store original data
            PropertyValue propertyValue = new()
            {
                ValueType = valueType,
                ChildName = StyleHelper.SelfName,
                Property = dp,
                ValueInternal = value
            };

            PropertyValues.Add(propertyValue);
        }
    }

    internal void CheckTargetType(object element)
    {
        // In the most common case TargetType is Default
        // and we can avoid a call to IsAssignableFrom() who's performance is unknown.
        if (DefaultTargetType == TargetType)
            return;

        var elementType = element.GetType();
        if (!TargetType.IsAssignableFrom(elementType))
            throw new InvalidOperationException(SR.Format(SR.StyleTargetTypeMismatchWithElement,
                TargetType.Name,
                elementType.Name));
    }

    public void Seal()
    {
        // Verify Context Access
        VerifyAccess();

        // 99% case - Style is already sealed.
        if (_sealed) return;

        // Most parameter checking is done as "upstream" as possible, but some
        //  can't be checked until Style is sealed.
        if (_targetType == null) throw new InvalidOperationException(SR.Format(SR.NullPropertyIllegal, "TargetType"));

        if (_basedOn != null)
            if (DefaultTargetType != _basedOn.TargetType &&
                !_basedOn.TargetType.IsAssignableFrom(_targetType))
                throw new InvalidOperationException(SR.Format(SR.MustBaseOnStyleOfABaseType, _targetType.Name));

        // Seal setters
        _setters?.Seal();

        // Seal triggers
        _visualTriggers?.Seal();

        // Will throw InvalidOperationException if we find a loop of
        //  BasedOn references.  (A.BasedOn = B, B.BasedOn = C, C.BasedOn = A)
        CheckForCircularBasedOnReferences();

        // Seal BasedOn Style chain
        _basedOn?.Seal();

        // Seal the ResourceDictionary
        _resources?.IsReadOnly = true;

        //
        // Build shared tables
        //

        // Process all Setters set on the selfStyle. This stores all the property
        // setters on the current styles into PropertyValues list, so it can be used
        // by ProcessSelfStyle in the next step. The EventSetters for the current
        // and all the basedOn styles are merged into the EventHandlersStore on the
        // current style.
        ProcessSetters(this);

        // Add an entry in the EventDependents list for
        // the TargetType's EventHandlersStore. Notice
        // that the childIndex is 0.
        StyleHelper.AddEventDependent(0, EventHandlersStore, ref EventDependents);

        // Process all PropertyValues (all are "Self") in the Style
        // chain (base added first)
        ProcessSelfStyles(this);

        // Process all TriggerBase PropertyValues ("Self" triggers
        // and child triggers) in the Style chain last (highest priority)
        ProcessVisualTriggers(this);

        // Sort the ResourceDependents, to help avoid duplicate invalidations
        StyleHelper.SortResourceDependents(ref ResourceDependents);

        // All done, seal self and call it a day.
        _sealed = true;

        // Remove thread affinity so it can be accessed across threads
        DetachFromDispatcher();
    }

    private void CheckForCircularBasedOnReferences()
    {
        Stack
            basedOnHierarchy =
                new(10); // 10 because that's the default value (see MSDN) and the perf team wants us to specify something.
        var latestBasedOn = this;

        while (latestBasedOn != null)
        {
            if (basedOnHierarchy.Contains(latestBasedOn))
                // Uh-oh.  We've seen this Style before.  This means
                //  the BasedOn hierarchy contains a loop.
                throw new InvalidOperationException(SR.Format(
                    SR.StyleBasedOnHasLoop));
            // Debugging note: If we stop here, the basedOnHierarchy
            //  object is still alive and we can browse through it to
            //  see what we've explored.  (This does not apply if
            //  somebody catches this exception and re-throws.)
            // Haven't seen it, push on stack and go to next level.
            basedOnHierarchy.Push(latestBasedOn);
            latestBasedOn = latestBasedOn.BasedOn;
        }
    }

    // Iterates through the setters collection and adds the EventSetter information into
    // an EventHandlersStore for easy and fast retrieval during event routing. Also adds
    // an entry in the EventDependents list for EventhandlersStore holding the TargetType's
    // events.
    private void ProcessSetters(Style style)
    {
        // Walk down to bottom of based-on chain
        if (style == null) return;

        style.Setters.Seal(); // Does not mark individual setters as sealed, that's up to the loop below.


        // On-demand create the PropertyValues list, so that we can specify the right size.

        if (PropertyValues.Count == 0) PropertyValues = new FrugalStructList<PropertyValue>(style.Setters.Count);

        // Add EventSetters to local EventHandlersStore
        for (var i = 0; i < style.Setters.Count; i++)
        {
            var setterBase = style.Setters[i];
            Debug.Assert(setterBase != null, "Setter collection must contain non-null instances of SetterBase");

            // Setters are folded into the PropertyValues table only for the current style. The
            // processing of BasedOn Style properties will occur in subsequent call to ProcessSelfStyle
            if (setterBase is Setter setter)
            {
                // Style Setters are not allowed to have a child target name - since there are no child nodes in a Style.
                if (setter.TargetName != null)
                    throw new InvalidOperationException(SR.Format(SR.SetterOnStyleNotAllowedToHaveTarget,
                        setter.TargetName));

                if (style == this)
                {
                    if (setter.ValueInternal is not DynamicResourceExtension dynamicResource)
                        UpdatePropertyValueList(setter.Property, PropertyValueType.Set, setter.ValueInternal);
                    else
                        UpdatePropertyValueList(setter.Property, PropertyValueType.Resource,
                            dynamicResource.ResourceKey);
                }
            }
            else
            {
                Debug.Assert(setterBase is EventSetter,
                    "Unsupported SetterBase subclass in style triggers ({0})", setterBase.GetType().ToString());

                // Add this to the _eventHandlersStore

                var eventSetter = (EventSetter)setterBase;
                _eventHandlersStore ??= new EventHandlersStore();
                _eventHandlersStore.AddRoutedEventHandler(eventSetter.Event, eventSetter.Handler,
                    eventSetter.HandledEventsToo);

                SetModified(HasEventSetter);

                // If this event setter watches the loaded/unloaded events, set the optimization
                // flag.

                if (eventSetter.Event == FrameworkElement.LoadedEvent ||
                    eventSetter.Event == FrameworkElement.UnloadedEvent) _hasLoadedChangeHandler = true;
            }
        }

        // Process EventSetters on based on style so they get merged
        // into the EventHandlersStore for the current style.
        ProcessSetters(style._basedOn);
    }

    private void ProcessSelfStyles(Style style)
    {
        // Walk down to bottom of based-on chain
        if (style == null) return;

        ProcessSelfStyles(style._basedOn);

        // Merge in "self" PropertyValues while walking back up the tree
        // "Based-on" style "self" rules are always added first (lower priority)
        for (var i = 0; i < style.PropertyValues.Count; i++)
        {
            var propertyValue = style.PropertyValues[i];

            StyleHelper.UpdateTables(ref propertyValue, ref ChildRecordFromChildIndex,
                ref TriggerSourceRecordFromChildIndex, ref ResourceDependents, ref _dataTriggerRecordFromBinding,
                null /*_childIndexFromChildID*/, ref _hasInstanceValues);

            // Track properties on the container that are being driven by
            // the Style so that they can be invalidated during style changes
            StyleHelper.AddContainerDependent(propertyValue.Property, false /*fromVisualTrigger*/,
                ref ContainerDependents);
        }
    }

    private void ProcessVisualTriggers(Style style)
    {
        // Walk down to bottom of based-on chain
        if (style == null) return;

        ProcessVisualTriggers(style._basedOn);

        if (style._visualTriggers != null)
        {
            // Merge in "self" and child TriggerBase PropertyValues while walking
            // back up the tree. "Based-on" style rules are always added first
            // (lower priority)
            var triggerCount = style._visualTriggers.Count;
            for (var i = 0; i < triggerCount; i++)
            {
                var trigger = style._visualTriggers[i];

                // Set things up to handle Setter values
                for (var j = 0; j < trigger.PropertyValues.Count; j++)
                {
                    var propertyValue = trigger.PropertyValues[j];

                    // Check for trigger rules that act on container
                    if (propertyValue.ChildName != StyleHelper.SelfName)
                        throw new InvalidOperationException(SR.StyleTriggersCannotTargetTheTemplate);

                    var conditions = propertyValue.Conditions;
                    for (var k = 0; k < conditions.Length; k++)
                        if (conditions[k].SourceName != StyleHelper.SelfName)
                            throw new InvalidOperationException(SR.Format(SR.TriggerOnStyleNotAllowedToHaveSource,
                                conditions[k].SourceName));

                    // Track properties on the container that are being driven by
                    // the Style so that they can be invalidated during style changes
                    StyleHelper.AddContainerDependent(propertyValue.Property, true /*fromVisualTrigger*/,
                        ref ContainerDependents);

                    StyleHelper.UpdateTables(ref propertyValue, ref ChildRecordFromChildIndex,
                        ref TriggerSourceRecordFromChildIndex, ref ResourceDependents,
                        ref _dataTriggerRecordFromBinding,
                        null /*_childIndexFromChildID*/, ref _hasInstanceValues);
                }

                // Set things up to handle TriggerActions
                if (trigger.HasEnterActions || trigger.HasExitActions)
                {
                    if (trigger is Trigger)
                        StyleHelper.AddPropertyTriggerWithAction(trigger, ((Trigger)trigger).Property,
                            ref PropertyTriggersWithActions);
                    else if (trigger is MultiTrigger multiTrigger)
                        for (var k = 0; k < multiTrigger.Conditions.Count; k++)
                        {
                            var triggerCondition = multiTrigger.Conditions[k];

                            StyleHelper.AddPropertyTriggerWithAction(trigger, triggerCondition.Property,
                                ref PropertyTriggersWithActions);
                        }
                    else if (trigger is DataTrigger)
                        StyleHelper.AddDataTriggerWithAction(trigger, ((DataTrigger)trigger).Binding,
                            ref DataTriggersWithActions);
                    else if (trigger is MultiDataTrigger multiDataTrigger)
                        for (var k = 0; k < multiDataTrigger.Conditions.Count; k++)
                        {
                            var dataCondition = multiDataTrigger.Conditions[k];

                            StyleHelper.AddDataTriggerWithAction(trigger, dataCondition.Binding,
                                ref DataTriggersWithActions);
                        }
                    else
                        throw new InvalidOperationException(SR.Format(SR.UnsupportedTriggerInStyle,
                            trigger.GetType().Name));
                }

                // Set things up to handle EventTrigger
                if (trigger is EventTrigger eventTrigger)
                {
                    if (eventTrigger.SourceName != null && eventTrigger.SourceName.Length > 0)
                        throw new InvalidOperationException(SR.Format(SR.EventTriggerOnStyleNotAllowedToHaveTarget,
                            eventTrigger.SourceName));

                    StyleHelper.ProcessEventTrigger(eventTrigger,
                        null /*_childIndexFromChildID*/,
                        ref _triggerActions,
                        ref EventDependents,
                        null /*_templateFactoryRoot*/,
                        null,
                        ref _eventHandlersStore,
                        ref _hasLoadedChangeHandler);
                }
            }
        }
    }

    public override int GetHashCode()
    {
        // Verify Context Access
        VerifyAccess();

        return GlobalIndex;
    }

    // Special equality check that takes into account 'null'
    private static bool IsEqual(object a, object b)
    {
        return a != null ? a.Equals(b) : b == null;
    }

    private void SetModified(int id)
    {
        _modified |= id;
    }

    internal bool IsModified(int id)
    {
        return (id & _modified) != 0;
    }
}