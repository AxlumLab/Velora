// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Media.Animation;
using MS.Internal;
using MS.Utility;

// DesignerSerializationVisibilityAttribute & DefaultValue

namespace System.Windows;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract class TriggerBase : DependencyObject
{
    // Global, cross-object synchronization
    private static readonly object Synchronized = new();
    private static long _nextGlobalLayerRank = Storyboard.Layers.PropertyTriggerStartLayer;

    // Synchronized (write locks, lock-free reads): Covered by the TriggerBase instance
    /* property */
    internal FrugalStructList<PropertyValue> PropertyValues;

    // Fields to handle enter/exit actions.
    private TriggerActionCollection _enterActions;
    private TriggerActionCollection _exitActions;

    //      On hold - is this a new public API we want to do?
    //        private bool _executeEnterActionsOnApply = false;
    //        private bool _executeExitActionsOnApply = false;

    private bool _hasMultipleInheritanceContexts;

    // Fields to implement DO's inheritance context
    private DependencyObject _inheritanceContext;

    // Conditions

    internal TriggerBase()
    {
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerActionCollection EnterActions
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            if (_enterActions == null)
            {
                _enterActions = new TriggerActionCollection();
                if (IsSealed)
                    // This collection might receive its first query after
                    //  the containing trigger had already been sealed
                    _enterActions.Seal(this);
            }

            return _enterActions;
        }
    }

    // Internal way to check without triggering a pointless allocation
    internal bool HasEnterActions => _enterActions != null && _enterActions.Count > 0;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerActionCollection ExitActions
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            if (_exitActions == null)
            {
                _exitActions = new TriggerActionCollection();
                if (IsSealed)
                    // This collection might receive its first query after
                    //  the containing trigger had already been sealed
                    _exitActions.Seal(this);
            }

            return _exitActions;
        }
    }

    // Internal way to check without triggering a pointless allocation
    internal bool HasExitActions => _exitActions != null && _exitActions.Count > 0;

    //  Here's the internal version that does what Robby thinks it should do.
    internal bool ExecuteEnterActionsOnApply => true;

    internal bool ExecuteExitActionsOnApply => false;

    // Define the DO's inheritance context

    internal override DependencyObject InheritanceContext => _inheritanceContext;

    // Says if the current instance has multiple InheritanceContexts

    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    // This ranking is used when trigger needs to be sorted relative to
    //  the ordering, as when determining precedence for enter/exit
    //  animation composition.  Otherwise, it stays at default value of zero.
    internal long Layer { get; private set; }

    // Collection of TriggerConditions
    internal TriggerCondition[] TriggerConditions { get; set; }

    /*  Here's the version that looks like a public API.  (Needs Style/Template parser changes before these will actually parse.)

            // These fields determine what we do about any existing Enter/ExitActions
            //  when the Trigger is first applied.


            // This is on the assumption that the "enter" change has occurred already.
            //  For example: <CheckBox IsChecked="true" /> the IsChecked property
            //  change occurred before the CheckBox Style/Template is applied.
            [DefaultValue(false)]
            public bool ExecuteEnterActionsOnApply
            {
                get
                {
                    return _executeEnterActionsOnApply;
                }
                set
                {
                    if (IsSealed)
                    {
                        throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "trigger"));
                    }

                    _executeEnterActionsOnApply = value;
                }
            }

            [DefaultValue(false)]
            public bool ExecuteExitActionsOnApply
            {
                get
                {
                    return _executeExitActionsOnApply;
                }
                set
                {
                    if (IsSealed)
                    {
                        throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "trigger"));
                    }

                    _executeExitActionsOnApply = value;
                }
            }

    */
    internal void ProcessParametersContainer(DependencyProperty dp)
    {
        // Not allowed to use Style to affect the StyleProperty.
        if (dp == FrameworkElement.StyleProperty) throw new ArgumentException(SR.StylePropertyInStyleNotAllowed);
    }

    internal string ProcessParametersVisualTreeChild(DependencyProperty dp, string target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (target.Length == 0) throw new ArgumentException(SR.ChildNameMustBeNonEmpty);

        return string.Intern(target);
    }

    internal void AddToPropertyValues(string childName, DependencyProperty dp, object value,
        PropertyValueType valueType)
    {
        // Store original data
        PropertyValue propertyValue = new()
        {
            ValueType = valueType,
            Conditions = null, // Delayed - derived class is responsible for this item.
            ChildName = childName,
            Property = dp,
            ValueInternal = value
        };

        PropertyValues.Add(propertyValue);
    }

    internal override void Seal()
    {
        // Verify Context Access
        VerifyAccess();

        base.Seal();

        // Super classes have added all delayed conditions

        // Track Dependent/Source relationship for prediction
        for (var i = 0; i < PropertyValues.Count; i++)
        {
            var propertyValue = PropertyValues[i];

            var dependent = propertyValue.Property;

            for (var j = 0; j < propertyValue.Conditions.Length; j++)
            {
                var source = propertyValue.Conditions[j].Property;

                // Check for obvious cycles.  Don't test for cycles if we have
                // something other than self as the target, since this means that
                // the templatedParent is presumably not the target.  See windows bug
                // 984916 for details.
                if (source == dependent && propertyValue.ChildName == StyleHelper.SelfName)
                    throw new InvalidOperationException(SR.Format(SR.PropertyTriggerCycleDetected, source.Name));
            }
        }

        _enterActions?.Seal(this);
        _exitActions?.Seal(this);

        // Remove thread affinity so it can be accessed across threads
        DetachFromDispatcher();
    }

    // This will transfer information in the _setters collection to PropertyValues array.
    internal void ProcessSettersCollection(SetterBaseCollection setters)
    {
        // Add information in Setters collection to PropertyValues array.
        if (setters != null)
        {
            // Seal Setters
            setters.Seal();

            for (var i = 0; i < setters.Count; i++)
                if (setters[i] is Setter setter)
                {
                    var dp = setter.Property;
                    var value = setter.ValueInternal;
                    var target = setter.TargetName;

                    if (target == null)
                    {
                        ProcessParametersContainer(dp);

                        target = StyleHelper.SelfName;
                    }
                    else
                    {
                        target = ProcessParametersVisualTreeChild(dp, target); // name string will get interned
                    }

                    if (value is not DynamicResourceExtension dynamicResource)
                        AddToPropertyValues(target, dp, value, PropertyValueType.Trigger);
                    else
                        AddToPropertyValues(target, dp, dynamicResource.ResourceKey,
                            PropertyValueType.PropertyTriggerResource);
                }
                else
                {
                    throw new InvalidOperationException(SR.Format(SR.VisualTriggerSettersIncludeUnsupportedSetterType,
                        setters[i].GetType().Name));
                }
        }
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

    // Set self rank to current number, increment global static.
    internal void EstablishLayer()
    {
        if (Layer == 0)
        {
            lock (Synchronized)
            {
                Layer = _nextGlobalLayerRank++;
            }

            if (_nextGlobalLayerRank == long.MaxValue)
                throw new InvalidOperationException(SR.PropertyTriggerLayerLimitExceeded);
        }
    }

    // evaluate the current state of the trigger
    internal virtual bool GetCurrentState(DependencyObject container, UncommonField<HybridDictionary[]> dataField)
    {
        Debug.Assert(false,
            "This method was written to handle Trigger, MultiTrigger, DataTrigger, and MultiDataTrigger.  It looks like a new trigger type was added - please add support as appropriate.");

        return false;
    }
}