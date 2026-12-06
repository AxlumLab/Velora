// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines MultiBindingExpression object, uses a collection of BindingExpressions together.
//
// See spec at Data Binding.mht
//

using System.Collections.ObjectModel;
using System.Windows.Controls;
using MS.Internal;
using MS.Internal.Data;

// Invariant.Assert

namespace System.Windows.Data;

public sealed class MultiBindingExpression : BindingExpressionBase, IDataBindEngineClient
{
    private readonly Type[] _tempTypes;
    private readonly object[] _tempValues;

    private MultiBindingExpression(MultiBinding binding, BindingExpressionBase owner)
        : base(binding, owner)
    {
        var count = binding.Bindings.Count;

        // reduce repeated allocations
        _tempValues = new object[count];
        _tempTypes = new Type[count];
    }


    public MultiBinding ParentMultiBinding => (MultiBinding)ParentBindingBase;

    public ReadOnlyCollection<BindingExpressionBase> BindingExpressions => new(MutableBindingExpressions);


    internal override bool IsParentBindingUpdateTriggerDefault =>
        ParentMultiBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default;


    public override ValidationError ValidationError
    {
        get
        {
            var validationError = base.ValidationError;

            if (validationError == null)
                for (var i = 0; i < MutableBindingExpressions.Count; i++)
                {
                    validationError = MutableBindingExpressions[i].ValidationError;
                    if (validationError != null)
                        break;
                }

            return validationError;
        }
    }

    public override bool HasError
    {
        get
        {
            var hasError = base.HasError;

            if (!hasError)
                for (var i = 0; i < MutableBindingExpressions.Count; i++)
                    if (MutableBindingExpressions[i].HasError)
                        return true;

            return hasError;
        }
    }

    public override bool HasValidationError
    {
        get
        {
            var hasError = base.HasValidationError;

            if (!hasError)
                for (var i = 0; i < MutableBindingExpressions.Count; i++)
                    if (MutableBindingExpressions[i].HasValidationError)
                        return true;

            return hasError;
        }
    }


    private Collection<BindingExpressionBase> MutableBindingExpressions { get; } = new();

    private IMultiValueConverter Converter { get; set; }


    void IDataBindEngineClient.TransferValue()
    {
        TransferValue();
    }

    void IDataBindEngineClient.UpdateValue()
    {
        UpdateValue();
    }

    bool IDataBindEngineClient.AttachToContext(bool lastChance)
    {
        AttachToContext(lastChance);
        return !TransferIsDeferred;
    }

    void IDataBindEngineClient.VerifySourceReference(bool lastChance)
    {
    }

    void IDataBindEngineClient.OnTargetUpdated()
    {
        OnTargetUpdated();
    }

    DependencyObject IDataBindEngineClient.TargetElement =>
        !UsingMentor ? TargetElement : Helper.FindMentor(TargetElement);


    public override void UpdateSource()
    {
        // ultimately, what would be better would be to have a status flag that
        // indicates that this MultiBindingExpression has been Detached, as opposed to a
        // MultiBindingExpression that doesn't have anything in its BindingExpressions collection
        // in the first place.  Added to which, there should be distinct error
        // messages for both of these error conditions.
        if (MutableBindingExpressions.Count == 0)
            throw new InvalidOperationException(SR.BindingExpressionIsDetached);

        NeedsUpdate = true; // force update
        Update(); // update synchronously
    }

    public override void UpdateTarget()
    {
        // ultimately, what would be better would be to have a status flag that
        // indicates that this MultiBindingExpression has been Detached, as opposed to a
        // MultiBindingExpression that doesn't have anything in its BindingExpressions collection
        // in the first place.  Added to which, there should be distinct error
        // messages for both of these error conditions.
        if (MutableBindingExpressions.Count == 0)
            throw new InvalidOperationException(SR.BindingExpressionIsDetached);

        UpdateTarget(true);
    }


    // Create a new BindingExpression from the given Binding description
    internal static MultiBindingExpression CreateBindingExpression(DependencyObject d, DependencyProperty dp,
        MultiBinding binding, BindingExpressionBase owner)
    {
        var fwMetaData = dp.GetMetadata(d.DependencyObjectType) as FrameworkPropertyMetadata;

        if ((fwMetaData != null && !fwMetaData.IsDataBindingAllowed) || dp.ReadOnly)
            throw new ArgumentException(SR.Format(SR.PropertyNotBindable, dp.Name), nameof(dp));

        // create the BindingExpression
        MultiBindingExpression bindExpr = new(binding, owner);

        bindExpr.ResolvePropertyDefaultSettings(binding.Mode, binding.UpdateSourceTrigger, fwMetaData);

        return bindExpr;
    }

    // Attach to things that may require tree context (parent, root, etc.)
    private void AttachToContext(bool lastChance)
    {
        var target = TargetElement;
        if (target == null)
            return;

        Debug.Assert(ParentMultiBinding.Converter != null || !string.IsNullOrEmpty(EffectiveStringFormat),
            "MultiBindingExpression should not exist if its bind does not have a valid converter.");

        var isExtendedTraceEnabled = TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.AttachToContext);

        Converter = ParentMultiBinding.Converter;
        if (Converter == null && string.IsNullOrEmpty(EffectiveStringFormat) && TraceData.IsEnabled)
            TraceData.TraceAndNotify(TraceEventType.Error, TraceData.MultiBindingHasNoConverter, this,
                [ParentMultiBinding]);

        if (isExtendedTraceEnabled)
            TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                TraceData.AttachToContext(
                    TraceData.Identify(this),
                    lastChance ? " (last chance)" : string.Empty),
                this);

        TransferIsDeferred = true;
        var attached = true; // true if all child bindings have attached
        var count = MutableBindingExpressions.Count;
        for (var i = 0; i < count; ++i)
            if (MutableBindingExpressions[i].StatusInternal == BindingStatusInternal.Unattached)
                attached = false;

        // if the child bindings aren't ready yet, try again later.  Leave
        // TransferIsDeferred set, to indicate we're not ready yet.
        if (!attached && !lastChance)
        {
            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.ChildNotAttached(
                        TraceData.Identify(this)),
                    this);

            return;
        }

        // listen to the Language property, if needed
        if (UsesLanguage)
        {
            WeakDependencySource[] commonSources = [new(TargetElement, FrameworkElement.LanguageProperty)];
            var newSources = CombineSources(-1, MutableBindingExpressions, MutableBindingExpressions.Count, null,
                commonSources);
            ChangeSources(newSources);
        }

        // initial transfer
        var initialTransferIsUpdate = IsOneWayToSource;
        if (ShouldUpdateWithCurrentValue(target, out var currentValue))
        {
            initialTransferIsUpdate = true;
            ChangeValue(currentValue, /*notify*/false);
            NeedsUpdate = true;
        }

        SetStatus(BindingStatusInternal.Active);

        if (!initialTransferIsUpdate)
            UpdateTarget(false);
        else
            UpdateValue();
    }


    internal override bool AttachOverride(DependencyObject d, DependencyProperty dp)
    {
        if (!base.AttachOverride(d, dp))
            return false;

        var target = TargetElement;
        if (target == null)
            return false;

        // listen for lost focus
        if (IsUpdateOnLostFocus) LostFocusEventManager.AddHandler(target, OnLostFocus);

        TransferIsDeferred = true; // Defer data transfer until after we activate all the BindingExpressions
        var count = ParentMultiBinding.Bindings.Count;
        for (var i = 0; i < count; ++i)
            // ISSUE: It may be possible to have _attachedBindingExpressions be non-zero
            // at the end of Detach if the conditions for the increment on Attach
            // and the decrement on Detach are not precisely the same.
            AttachBindingExpression(i, false); // create new binding and have it added to end

        // attach to things that need tree context.  Do it synchronously
        // if possible, otherwise post a task.  This gives the parser et al.
        // a chance to assemble the tree before we start walking it.
        AttachToContext(false /* lastChance */);
        if (TransferIsDeferred)
        {
            Engine.AddTask(this, TaskOps.AttachToContext);

            if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.AttachToContext))
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.DeferAttachToContext(
                        TraceData.Identify(this)),
                    this);
        }

        return true;
    }

    internal override void DetachOverride()
    {
        var target = TargetElement;
        if (target != null && IsUpdateOnLostFocus) LostFocusEventManager.RemoveHandler(target, OnLostFocus);

        // Theoretically, we only need to detach number of AttentiveBindingExpressions,
        // but we'll traverse the whole list anyway and do aggressive clean-up.
        var count = MutableBindingExpressions.Count;

        for (var i = count - 1; i >= 0; i--)
        {
            var b = MutableBindingExpressions[i];

            if (b != null)
            {
                b.Detach();
                MutableBindingExpressions.RemoveAt(i);
            }
        }

        ChangeSources(null);

        base.DetachOverride();
    }

    internal override void InvalidateChild(BindingExpressionBase bindingExpression)
    {
        var index = MutableBindingExpressions.IndexOf(bindingExpression);

        // do a sanity check that we care about this BindingExpression
        if (0 <= index && IsDynamic)
        {
            NeedsDataTransfer = true;
            Transfer(); // this will Invalidate target property.
        }
    }

    internal override void ChangeSourcesForChild(BindingExpressionBase bindingExpression,
        WeakDependencySource[] newSources)
    {
        var index = MutableBindingExpressions.IndexOf(bindingExpression);

        if (index >= 0)
        {
            WeakDependencySource[] commonSources = null;
            if (UsesLanguage)
                commonSources = [new WeakDependencySource(TargetElement, FrameworkElement.LanguageProperty)];

            var combinedSources = CombineSources(index, MutableBindingExpressions, MutableBindingExpressions.Count,
                newSources, commonSources);
            ChangeSources(combinedSources);
        }
    }

    internal override void ReplaceChild(BindingExpressionBase bindingExpression)
    {
        var index = MutableBindingExpressions.IndexOf(bindingExpression);
        var target = TargetElement;

        if (index >= 0 && target != null)
        {
            // detach and clean up the old binding
            bindingExpression.Detach();

            // replace BindingExpression
            AttachBindingExpression(index, true);
        }
    }

    // register the leaf bindings with the binding group
    internal override void UpdateBindingGroup(BindingGroup bg)
    {
        for (int i = 0, n = MutableBindingExpressions.Count - 1; i < n; ++i)
            MutableBindingExpressions[i].UpdateBindingGroup(bg);
    }

    internal override object ConvertProposedValue(object value)
    {
        var success = ConvertProposedValueImpl(value, out var result);

        // if the conversion failed, signal a validation error
        if (!success)
        {
            result = DependencyProperty.UnsetValue;
            ValidationError validationError = new(ConversionValidationRule.Instance, this,
                SR.Format(SR.Validation_ConversionFailed, value), null);
            UpdateValidationError(validationError);
        }

        return result;
    }

    private bool ConvertProposedValueImpl(object value, out object result)
    {
        var target = TargetElement;
        if (target == null)
        {
            result = DependencyProperty.UnsetValue;
            return false;
        }

        result = GetValuesForChildBindings(value);

        if (IsDetached) return false; // user code detached the binding.  give up.

        if (result == DependencyProperty.UnsetValue)
        {
            SetStatus(BindingStatusInternal.UpdateSourceError);

            return false;
        }

        var values = (object[])result;
        if (values == null)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error,
                    TraceData.BadMultiConverterForUpdate(
                        Converter.GetType().Name,
                        AvTrace.ToStringHelper(value),
                        AvTrace.TypeName(value)),
                    this);

            result = DependencyProperty.UnsetValue;
            return false;
        }

        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.Update))
            for (var i = 0; i < values.Length; ++i)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.UserConvertBackMulti(
                        TraceData.Identify(this),
                        i,
                        TraceData.Identify(values[i])),
                    this);

        // if lengths are mismatched, show warning
        var count = MutableBindingExpressions.Count;
        if (values.Length != count && TraceData.IsEnabled)
            TraceData.TraceAndNotify(TraceEventType.Information, TraceData.MultiValueConverterMismatch, this,
                [Converter.GetType().Name, count, values.Length, TraceData.DescribeTarget(target, TargetProperty)]);

        // use the smaller count
        if (values.Length < count)
            count = values.Length;

        // using the result of ConvertBack as the raw value, run each child binding
        // through the first two steps of the update/validate process
        var success = true;
        for (var i = 0; i < count; ++i)
        {
            value = values[i];

            if (value != Binding.DoNothing && value != DependencyProperty.UnsetValue)
            {
                var bindExpr = MutableBindingExpressions[i];

                bindExpr.SetValue(target, TargetProperty, value); // could pass (null, null, values[i])

                value = bindExpr.GetRawProposedValue();
                if (!bindExpr.Validate(value, ValidationStep.RawProposedValue))
                    value = DependencyProperty.UnsetValue;

                value = bindExpr.ConvertProposedValue(value);
            }
            else if (value == DependencyProperty.UnsetValue && TraceData.IsEnabled)
            {
                TraceData.TraceAndNotify(TraceEventType.Information,
                    TraceData.UnsetValueInMultiBindingExpressionUpdate(
                        Converter.GetType().Name,
                        AvTrace.ToStringHelper(value),
                        i,
                        _tempTypes[i]
                    ),
                    this);
            }

            if (value == DependencyProperty.UnsetValue) success = false;

            values[i] = value;
        }

        Array.Clear(_tempTypes, 0, _tempTypes.Length);
        result = values;
        return success;
    }

    private object GetValuesForChildBindings(object rawValue)
    {
        if (Converter == null)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.MultiValueConverterMissingForUpdate, this);

            return DependencyProperty.UnsetValue;
        }

        var culture = GetCulture();
        var count = MutableBindingExpressions.Count;

        for (var i = 0; i < count; ++i)
        {
            var bindExpr = MutableBindingExpressions[i];

            if (bindExpr is BindingExpression be && be.UseDefaultValueConverter)
                _tempTypes[i] = be.ConverterSourceType;
            else
                _tempTypes[i] = TargetProperty.PropertyType;
        }

        // MultiValueConverters are always user-defined, so don't catch exceptions (bug 992237)
        return Converter.ConvertBack(rawValue, _tempTypes, ParentMultiBinding.ConverterParameter, culture);
    }

    internal override bool ObtainConvertedProposedValue(BindingGroup bindingGroup)
    {
        var result = true;
        if (NeedsUpdate)
        {
            var value = bindingGroup.GetValue(this);
            if (value != DependencyProperty.UnsetValue)
            {
                object[] values;
                value = ConvertProposedValue(value);

                if (value == DependencyProperty.UnsetValue)
                    result = false;
                else if ((values = value as object[]) != null)
                    for (var i = 0; i < values.Length; ++i)
                        if (values[i] == DependencyProperty.UnsetValue)
                            result = false;
            }

            StoreValueInBindingGroup(value, bindingGroup);
        }
        else
        {
            bindingGroup.UseSourceValue(this);
        }

        return result;
    }

    internal override object UpdateSource(object convertedValue)
    {
        if (convertedValue == DependencyProperty.UnsetValue)
        {
            SetStatus(BindingStatusInternal.UpdateSourceError);
            return convertedValue;
        }

        var values = convertedValue as object[];
        var count = MutableBindingExpressions.Count;
        if (values.Length < count)
            count = values.Length;

        BeginSourceUpdate();
        var updateActuallyHappened = false;
        for (var i = 0; i < count; ++i)
        {
            var value = values[i];

            if (value != Binding.DoNothing)
            {
                var bindExpr = MutableBindingExpressions[i];

                bindExpr.UpdateSource(value);

                if (bindExpr.StatusInternal == BindingStatusInternal.UpdateSourceError)
                    SetStatus(BindingStatusInternal.UpdateSourceError);

                updateActuallyHappened = true;
            }
        }

        if (!updateActuallyHappened) IsInUpdate = false; // inhibit the "$10 bug" re-fetch if nothing actually updated

        EndSourceUpdate();

        OnSourceUpdated();

        return convertedValue;
    }

    internal override bool UpdateSource(BindingGroup bindingGroup)
    {
        var result = true;
        if (NeedsUpdate)
        {
            var value = bindingGroup.GetValue(this);
            UpdateSource(value);
            if (value == DependencyProperty.UnsetValue) result = false;
        }

        return result;
    }

    internal override void StoreValueInBindingGroup(object value, BindingGroup bindingGroup)
    {
        bindingGroup.SetValue(this, value);

        if (value is object[] values)
        {
            var count = MutableBindingExpressions.Count;
            if (values.Length < count)
                count = values.Length;

            for (var i = 0; i < count; ++i)
                MutableBindingExpressions[i].StoreValueInBindingGroup(values[i], bindingGroup);
        }
        else
        {
            for (var i = MutableBindingExpressions.Count - 1; i >= 0; --i)
                MutableBindingExpressions[i].StoreValueInBindingGroup(DependencyProperty.UnsetValue, bindingGroup);
        }
    }

    internal override bool Validate(object value, ValidationStep validationStep)
    {
        if (value == Binding.DoNothing)
            return true;

        if (value == DependencyProperty.UnsetValue)
        {
            SetStatus(BindingStatusInternal.UpdateSourceError);
            return false;
        }

        // run rules attached to this multibinding
        var result = base.Validate(value, validationStep);

        // run rules attached to the child bindings
        switch (validationStep)
        {
            case ValidationStep.RawProposedValue:
                // the child bindings don't get raw values until the Convert step
                break;

            default:
                var values = value as object[];
                var count = MutableBindingExpressions.Count;
                if (values.Length < count)
                    count = values.Length;

                for (var i = 0; i < count; ++i)
                {
                    value = values[i];
                    if (value == DependencyProperty.UnsetValue)
                    {
                        // an unset value means the binding failed validation at an earlier step,
                        // typically at Raw step, evaluated during the MultiBinding's ConvertValue

                        //result = false;
                        // COMPAT: This should mean the MultiBinding as a whole fails validation, but
                        // in 3.5 this didn't happen.  Instead the process continued, writing back
                        // values to child bindings that succeeded, and simply not writing back
                        // to child bindings that didn't.
                    }
                    else if (value != Binding.DoNothing)
                    {
                        if (!MutableBindingExpressions[i].Validate(value, validationStep))
                            values[i] = DependencyProperty.UnsetValue; // prevent writing an invalid value
                        //result = false;
                        // COMPAT: as above, preserve v3.5 behavior by not failing when a
                        // child binding fails to validate
                    }
                }

                break;
        }

        return result;
    }

    internal override bool CheckValidationRules(BindingGroup bindingGroup, ValidationStep validationStep)
    {
        if (!NeedsValidation)
            return true;
        var value = validationStep switch
        {
            ValidationStep.RawProposedValue or ValidationStep.ConvertedProposedValue or ValidationStep.UpdatedValue
                or ValidationStep.CommittedValue => bindingGroup.GetValue(this),
            _ => throw new InvalidOperationException(SR.Format(SR.ValidationRule_UnknownStep, validationStep,
                bindingGroup))
        };
        var result = Validate(value, validationStep);

        if (result && validationStep == ValidationStep.CommittedValue) NeedsValidation = false;

        return result;
    }

    internal override bool ValidateAndConvertProposedValue(out Collection<ProposedValue> values)
    {
        Debug.Assert(NeedsValidation, "check NeedsValidation before calling this");
        values = null;

        // validate raw proposed value
        var rawValue = GetRawProposedValue();
        var isValid = Validate(rawValue, ValidationStep.RawProposedValue);
        if (!isValid) return false;

        // apply conversion
        var conversionResult = GetValuesForChildBindings(rawValue);
        if (IsDetached || conversionResult == DependencyProperty.UnsetValue || conversionResult == null) return false;

        var count = MutableBindingExpressions.Count;
        var convertedValues = (object[])conversionResult;
        if (convertedValues.Length < count)
            count = convertedValues.Length;

        values = new Collection<ProposedValue>();
        var result = true;

        // validate child bindings
        for (var i = 0; i < count; ++i)
        {
            var value = convertedValues[i];
            if (value == Binding.DoNothing)
            {
            }
            else if (value == DependencyProperty.UnsetValue)
            {
                // conversion failure
                result = false;
            }
            else
            {
                // send converted value to child binding
                var bindExpr = MutableBindingExpressions[i];
                bindExpr.Value = value;

                // validate child binding
                if (bindExpr.NeedsValidation)
                {
                    var childResult = bindExpr.ValidateAndConvertProposedValue(out var childValues);

                    // append child's values to our values
                    if (childValues != null)
                        for (int k = 0, n = childValues.Count; k < n; ++k)
                            values.Add(childValues[k]);

                    // merge child's result
                    result = result && childResult;
                }
            }
        }

        return result;
    }


    // Return the object from which the given value was obtained, if possible
    internal override object GetSourceItem(object newValue)
    {
        if (newValue == null)
            return null; // this avoids false positive results

        // It's impossible to find the source item in the general case - the value
        // may have been produced by the multi-converter, combining inputs from
        // several different sources.   But we can do it in the special case where
        // one of the child bindings actually produced the final value, and the
        // converter merely selected it (or did other extraneous work).
        var count = MutableBindingExpressions.Count;
        for (var i = 0; i < count; ++i)
        {
            var value = MutableBindingExpressions[i].GetValue(null, null); // could pass (null, null)
            if (ItemsControl.EqualsEx(value, newValue))
                return MutableBindingExpressions[i].GetSourceItem(newValue);
        }

        return null;
    }


    // Create a BindingExpression for position i
    private BindingExpressionBase AttachBindingExpression(int i, bool replaceExisting)
    {
        var target = TargetElement;
        if (target == null)
            return null;

        var binding = ParentMultiBinding.Bindings[i];

        // Check if replacement bindings have the correct UpdateSourceTrigger
        MultiBinding.CheckTrigger(binding);

        var bindExpr = binding.CreateBindingExpression(target, TargetProperty, this);
        if (replaceExisting) // replace exisiting or add as new binding?
            MutableBindingExpressions[i] = bindExpr;
        else
            MutableBindingExpressions.Add(bindExpr);

        bindExpr.Attach(target, TargetProperty);
        return bindExpr;
    }

    internal override void HandlePropertyInvalidation(DependencyObject d, DependencyPropertyChangedEventArgs args)
    {
        var dp = args.Property;

        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.Events))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.GotPropertyChanged(
                    TraceData.Identify(this),
                    TraceData.Identify(d),
                    dp.Name));

        var isConnected = true;
        TransferIsDeferred = true;

        if (UsesLanguage && d == TargetElement && dp == FrameworkElement.LanguageProperty)
        {
            InvalidateCulture();
            NeedsDataTransfer = true; // force a transfer - it will honor the new culture
        }

        // if the binding has been detached (by the reference to TargetElement), quit now
        if (IsDetached)
            return;

        var n = MutableBindingExpressions.Count;
        for (var i = 0; i < n; ++i)
        {
            var bindExpr = MutableBindingExpressions[i];
            if (bindExpr != null)
            {
                var sources = bindExpr.GetSources();

                if (sources != null)
                    for (var j = 0; j < sources.Length; ++j)
                    {
                        var source = sources[j];

                        if (source.DependencyObject == d && source.DependencyProperty == dp)
                        {
                            bindExpr.OnPropertyInvalidation(d, args);
                            break;
                        }
                    }

                if (bindExpr.IsDisconnected) isConnected = false;
            }
        }

        TransferIsDeferred = false;

        if (isConnected)
            Transfer(); // Transfer if inner BindingExpressions have called Invalidate(binding)
        else
            Disconnect();
    }

    internal override bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return false; // this method is no longer used (but must remain, for compat)
    }

    internal override void OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.Events))
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.GotEvent(
                    TraceData.Identify(this),
                    "LostFocus",
                    TraceData.Identify(sender)));

        Update();
    }


    private void UpdateTarget(bool includeInnerBindings)
    {
        TransferIsDeferred = true;

        if (includeInnerBindings)
            foreach (var b in MutableBindingExpressions)
                b.UpdateTarget();

        TransferIsDeferred = false;
        NeedsDataTransfer = true; // force data transfer
        Transfer();

        NeedsUpdate = false;
    }

    // transfer a value from the source to the target
    private void Transfer()
    {
        // required state for transfer
        if (NeedsDataTransfer // Transfer is needed
            && StatusInternal != BindingStatusInternal.Unattached // All bindings are attached
            && !TransferIsDeferred) // Not aggregating transfers
            TransferValue();
    }

    // transfer a value from the source to the target
    private void TransferValue()
    {
        IsInTransfer = true;
        NeedsDataTransfer = false;

        var target = TargetElement;
        if (target == null)
            goto Done;

        var isExtendedTraceEnabled = TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.Transfer);

        var value = DependencyProperty.UnsetValue;
        object preFormattedValue = _tempValues;
        var culture = GetCulture();

        // gather values from inner BindingExpressions
        var count = MutableBindingExpressions.Count;
        for (var i = 0; i < count; ++i)
        {
            _tempValues[i] = MutableBindingExpressions[i].GetValue(target, TargetProperty); // could pass (null, null)

            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.GetRawValueMulti(
                        TraceData.Identify(this),
                        i,
                        TraceData.Identify(_tempValues[i])),
                    this);
        }

        // apply the converter
        if (Converter != null)
        {
            // MultiValueConverters are always user-defined, so don't catch exceptions (bug 992237)
            preFormattedValue = Converter.Convert(_tempValues, TargetProperty.PropertyType,
                ParentMultiBinding.ConverterParameter, culture);

            if (IsDetached)
                // user code detached the binding.  Give up.
                return;

            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.UserConverter(
                        TraceData.Identify(this),
                        TraceData.Identify(preFormattedValue)),
                    this);
        }
        else if (EffectiveStringFormat != null)
        {
            // preFormattedValue = _tempValues;
            // But check for child binding conversion errors
            for (var i = 0; i < _tempValues.Length; ++i)
                if (_tempValues[i] == DependencyProperty.UnsetValue)
                {
                    preFormattedValue = DependencyProperty.UnsetValue;
                    break;
                }
        }
        else // no converter (perhaps user specified it in error)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.MultiValueConverterMissingForTransfer, this);

            goto Done;
        }

        // apply string formatting
        if (EffectiveStringFormat == null || preFormattedValue == Binding.DoNothing ||
            preFormattedValue == DependencyProperty.UnsetValue)
            value = preFormattedValue;
        else
            try
            {
                // we call String.Format either with multiple values (obtained from
                // the child bindings) or a single value (as produced by the converter).
                // The if-test is needed to avoid wrapping _tempValues inside another object[].
                if (preFormattedValue == _tempValues)
                    value = string.Format(culture, EffectiveStringFormat, _tempValues);
                else
                    value = string.Format(culture, EffectiveStringFormat, preFormattedValue);

                if (isExtendedTraceEnabled)
                    TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                        TraceData.FormattedValue(
                            TraceData.Identify(this),
                            TraceData.Identify(value)),
                        this);
            }
            catch (FormatException)
            {
                // formatting didn't work
                value = DependencyProperty.UnsetValue;

                if (isExtendedTraceEnabled)
                    TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                        TraceData.FormattingFailed(
                            TraceData.Identify(this),
                            EffectiveStringFormat),
                        this);
            }

        Array.Clear(_tempValues, 0, _tempValues.Length);

        // the special value DoNothing means no error, but no data transfer
        if (value == Binding.DoNothing)
            goto Done;

        // ultimately, TargetNullValue should get assigned implicitly,
        // even if the user doesn't declare it.  We can't do this yet because
        // of back-compat.  I wrote it both ways, and #if'd out the breaking
        // change.
#if TargetNullValueBC //BreakingChange
    if (IsNullValue(value))
#else
        if (EffectiveTargetNullValue != DependencyProperty.UnsetValue &&
            IsNullValue(value))
#endif
        {
            value = EffectiveTargetNullValue;

            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.NullConverter(
                        TraceData.Identify(this),
                        TraceData.Identify(value)),
                    this);
        }

        // if the value isn't acceptable to the target property, don't use it
        if (value != DependencyProperty.UnsetValue && !TargetProperty.IsValidValue(value))
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceLevel, TraceData.BadValueAtTransfer, this,
                    [value, this]);

            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.BadValueAtTransferExtended(
                        TraceData.Identify(this),
                        TraceData.Identify(value)),
                    this);

            value = DependencyProperty.UnsetValue;
        }

        // if we can't obtain a value, try the fallback value.
        if (value == DependencyProperty.UnsetValue)
        {
            value = UseFallbackValue();

            if (isExtendedTraceEnabled)
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.UseFallback(
                        TraceData.Identify(this),
                        TraceData.Identify(value)),
                    this);
        }

        if (isExtendedTraceEnabled)
            TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                TraceData.TransferValue(
                    TraceData.Identify(this),
                    TraceData.Identify(value)),
                this);

        // if this is a re-transfer after a source update and the value
        // hasn't changed, don't do any more work.
        var realTransfer = !(IsInUpdate && ItemsControl.EqualsEx(value, Value));

        if (realTransfer)
        {
            // update the cached value
            ChangeValue(value, true);

            // push the new value through the property engine
            Invalidate(false);

            Validation.ClearInvalid(this);
        }

        // after updating all the state (value, validation), mark the binding clean
        Clean();

        if (realTransfer) OnTargetUpdated();

        Done:
        IsInTransfer = false;
    }

    private void OnTargetUpdated()
    {
        if (NotifyOnTargetUpdated)
        {
            var target = TargetElement;
            if (target != null)
            {
                // while attaching a normal (not style-defined) BindingExpression,
                // we must defer raising the event until after the
                // property has been invalidated, so that the event handler
                // gets the right value if it asks (bug 1036862)
                if (IsAttaching && this == target.ReadLocalValue(TargetProperty))
                    Engine.AddTask(this, TaskOps.RaiseTargetUpdatedEvent);
                else
                    BindingExpression.OnTargetUpdated(target, TargetProperty);
            }
        }
    }

    private void OnSourceUpdated()
    {
        if (NotifyOnSourceUpdated)
        {
            var target = TargetElement;
            if (target != null) BindingExpression.OnSourceUpdated(target, TargetProperty);
        }
    }

    internal override bool ShouldReactToDirtyOverride()
    {
        // react only if all the child bindings should react
        foreach (var beb in MutableBindingExpressions)
            if (!beb.ShouldReactToDirtyOverride())
                return false;

        return true;
    }

    // transfer a value from the target to the source
    internal override bool UpdateOverride()
    {
        // various reasons not to update:
        if (!NeedsUpdate // nothing to do
            || !IsReflective // no update desired
            || IsInTransfer // in a transfer
            || StatusInternal == BindingStatusInternal.Unattached // not ready yet
           )
            return true;

        return UpdateValue();
    }
}