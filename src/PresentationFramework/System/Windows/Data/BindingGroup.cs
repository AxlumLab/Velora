// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines BindingGroup object, manages a collection of bindings.
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Data;
// IList
// Collection<T>
// INotifyCollectionChanged
// IEditableObject
// CultureInfo
// Thread
// ValidationRule
// ValidationRuleCollection
// InheritanceContextHelper

// DataBindEngine

namespace System.Windows.Data;

public class BindingGroup : DependencyObject
{
    internal static readonly object DeferredTargetValue = new NamedObject("DeferredTargetValue");
    internal static readonly object DeferredSourceValue = new NamedObject("DeferredSourceValue");

    // Fields to implement DO's inheritance context
    private static readonly WeakReference<DependencyObject> NullInheritanceContext = new(null);
    private readonly GetValueTable _getValueTable = new();
    private readonly Dictionary<WeakReference, List<ValidationError>> _notifyDataErrors = new();
    private readonly ProposedValueTable _proposedValueTable = new();


    private readonly ValidationRuleCollection _validationRules;
    private BindingExpressionCollection _bindingExpressions;
    private CultureInfo _culture;

    private bool _hasMultipleInheritanceContexts;
    private WeakReference<DependencyObject> _inheritanceContext = NullInheritanceContext;
    private bool _isItemsValid;
    private WeakReadOnlyCollection<object> _items;
    private Collection<WeakReference> _itemsRW;
    private BindingExpression[] _proposedValueBindingExpressions;
    private bool _sharesProposedValues;
    private ValidationStep _validationStep = (ValidationStep)(-1);


    public BindingGroup()
    {
        _validationRules = new ValidationRuleCollection();
        Initialize();
    }

    // clone the binding group.  Called when setting a binding group on a
    // container, from the ItemControl's ItemBindingGroup.
    internal BindingGroup(BindingGroup master)
    {
        _validationRules = master._validationRules;
        Name = master.Name;
        NotifyOnValidationError = master.NotifyOnValidationError;
        _sharesProposedValues = master._sharesProposedValues;
        ValidatesOnNotifyDataError = master.ValidatesOnNotifyDataError;
        Initialize();
    }


    public DependencyObject Owner => InheritanceContext;

    public Collection<ValidationRule> ValidationRules => _validationRules;

    public Collection<BindingExpressionBase> BindingExpressions => _bindingExpressions;

    public string Name { get; set; }

    public bool NotifyOnValidationError { get; set; }

    public bool ValidatesOnNotifyDataError { get; set; } = true;

    public bool SharesProposedValues
    {
        get => _sharesProposedValues;
        set
        {
            if (_sharesProposedValues != value)
            {
                _proposedValueTable.Clear();
                _sharesProposedValues = value;
            }
        }
    }

    public bool CanRestoreValues
    {
        get
        {
            var items = Items;
            for (var i = items.Count - 1; i >= 0; --i)
                if (items[i] is not IEditableObject)
                    return false;

            return true;
        }
    }

    public IList Items
    {
        get
        {
            EnsureItems();
            return _items;
        }
    }

    public bool IsDirty
    {
        get
        {
            if (_proposedValueTable.Count > 0)
                return true;

            foreach (var bb in _bindingExpressions)
                if (bb.IsDirty)
                    return true;

            return false;
        }
    }

    public bool HasValidationError => GetValidationErrors(out var superset, out var isPure);

    public ReadOnlyCollection<ValidationError> ValidationErrors
    {
        get
        {
            if (GetValidationErrors(out var superset, out var isPure))
            {
                if (isPure)
                    return new ReadOnlyCollection<ValidationError>(superset);

                // 1% case - the validation errors attached to the mentor include
                // some that don't belong to this binding group.   Filter them out.
                List<ValidationError> errors = new();
                foreach (var error in superset)
                    if (Belongs(error))
                        errors.Add(error);

                return new ReadOnlyCollection<ValidationError>(errors);
            }

            return null;
        }
    }

    private DataBindEngine Engine { get; set; }


    // Define the DO's inheritance context
    internal override DependencyObject InheritanceContext
    {
        get
        {
            if (!_inheritanceContext.TryGetTarget(out var inheritanceContext)) CheckDetach(inheritanceContext);
            return inheritanceContext;
        }
    }

    // Says if the current instance has multiple InheritanceContexts
    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    private bool IsEditing { get; set; }

    private bool IsItemsValid
    {
        get => _isItemsValid;
        set
        {
            _isItemsValid = value;
            if (!value && (IsEditing || ValidatesOnNotifyDataError))
                // re-evaluate items, in case new items need BeginEdit or INDEI listener
                EnsureItems();
        }
    }

    // true if there is a validation rule that runs on data transfer
    private bool ValidatesOnDataTransfer
    {
        get
        {
            if (ValidationRules != null)
                for (var i = ValidationRules.Count - 1; i >= 0; --i)
                    if (ValidationRules[i].ValidatesOnTargetUpdated)
                        return true;

            return false;
        }
    }

    private void Initialize()
    {
        Engine = DataBindEngine.CurrentDataBindEngine;
        _bindingExpressions = new BindingExpressionCollection();
        ((INotifyCollectionChanged)_bindingExpressions).CollectionChanged += OnBindingsChanged;

        _itemsRW = new Collection<WeakReference>();
        _items = new WeakReadOnlyCollection<object>(_itemsRW);
    }

    // get the validation errors associated with this BindingGroup.
    // If there are none, return false.    Otherwise return a superset of the
    // errors, and set isPure to true if the superset contains no errors from
    // any other source.  (This avoids allocations in the 90% case.)
    private bool GetValidationErrors(out ValidationErrorCollection superset, out bool isPure)
    {
        superset = null;
        isPure = true;

        var mentor = Helper.FindMentor(this);
        if (mentor == null)
            return false;

        superset = Validation.GetErrorsInternal(mentor);
        if (superset == null || superset.Count == 0)
            return false;

        for (var i = superset.Count - 1; i >= 0; --i)
        {
            var validationError = superset[i];
            if (!Belongs(validationError))
            {
                isPure = false;
                break;
            }
        }

        return true;
    }

    private bool Belongs(ValidationError error)
    {
        BindingExpressionBase bb;
        return error.BindingInError == this ||
               _proposedValueTable.HasValidationError(error) ||
               ((bb = error.BindingInError as BindingExpressionBase) != null &&
                bb.BindingGroup == this);
    }


    public void BeginEdit()
    {
        if (!IsEditing)
        {
            var items = Items;
            for (var i = items.Count - 1; i >= 0; --i)
            {
                var ieo = items[i] as IEditableObject;
                ieo?.BeginEdit();
            }

            IsEditing = true;
        }
    }

    public bool CommitEdit()
    {
        var result = UpdateAndValidate(ValidationStep.CommittedValue);
        IsEditing = IsEditing && !result;
        return result;
    }

    public void CancelEdit()
    {
        // remove validation errors affiliated with the group (errors for
        // individual bindings will be removed during UpdateTarget)
        ClearValidationErrors();

        // restore values
        var items = Items;
        for (var i = items.Count - 1; i >= 0; --i)
        {
            var ieo = items[i] as IEditableObject;
            ieo?.CancelEdit();
        }

        // update targets
        for (var i = _bindingExpressions.Count - 1; i >= 0; --i) _bindingExpressions[i].UpdateTarget();

        // also update dependent targets.  These are one-way bindings that
        // were initialized with a proposed value, and now need to re-fetch
        // the data from their sources
        _proposedValueTable.UpdateDependents();

        // remove proposed values
        _proposedValueTable.Clear();

        IsEditing = false;
    }

    public bool ValidateWithoutUpdate()
    {
        return UpdateAndValidate(ValidationStep.ConvertedProposedValue);
    }

    public bool UpdateSources()
    {
        return UpdateAndValidate(ValidationStep.UpdatedValue);
    }

    public object GetValue(object item, string propertyName)
    {
        if (TryGetValueImpl(item, propertyName, out var value)) return value;

        if (value == Binding.DoNothing)
            throw new ValueUnavailableException(SR.Format(SR.BindingGroup_NoEntry, item, propertyName));
        throw new ValueUnavailableException(SR.Format(SR.BindingGroup_ValueUnavailable, item, propertyName));
    }

    public bool TryGetValue(object item, string propertyName, out object value)
    {
        var result = TryGetValueImpl(item, propertyName, out value);

        // TryGetValueImpl sets value to DoNothing to signal "no entry".
        // TryGetValue should treat this as just another unavailable value.
        if (value == Binding.DoNothing) value = DependencyProperty.UnsetValue;

        return result;
    }

    private bool TryGetValueImpl(object item, string propertyName, out object value)
    {
        var entry = _getValueTable[item, propertyName];
        if (entry == null)
        {
            var proposedValueEntry = _proposedValueTable[item, propertyName];
            if (proposedValueEntry != null)
                // return the proposed value (raw or converted, depending on step)
                switch (_validationStep)
                {
                    case ValidationStep.RawProposedValue:
                        value = proposedValueEntry.RawValue;
                        return true;
                    case ValidationStep.ConvertedProposedValue:
                    case ValidationStep.UpdatedValue:
                    case ValidationStep.CommittedValue:
                        value = proposedValueEntry.ConvertedValue;
                        return value != DependencyProperty.UnsetValue;
                }

            value = Binding.DoNothing; // signal "no entry"
            return false;
        }

        value = _validationStep switch
        {
            ValidationStep.RawProposedValue or ValidationStep.ConvertedProposedValue or ValidationStep.UpdatedValue
                or ValidationStep.CommittedValue => entry.Value,
            // outside of validation process, use the raw value
            _ => entry.BindingExpressionBase.RootBindingExpression.GetRawProposedValue()
        };
        if (value == Binding.DoNothing)
        {
            // a converter has indicated that no value should be written to the source object.
            // Therefore the source's value is the one to return to the validation rule.
            var bindingExpression = (BindingExpression)entry.BindingExpressionBase;
            value = bindingExpression.SourceValue;
        }

        return value != DependencyProperty.UnsetValue;
    }

    // Receive a new inheritance context (this will be a FE/FCE)
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (property != null && property.PropertyType != typeof(BindingGroup) &&
            TraceData.IsEnabled)
        {
            var name = property != null ? property.Name : "(null)";
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.BindingGroupWrongProperty(name, context.GetType().FullName));
        }

        _inheritanceContext.TryGetTarget(out var inheritanceContext);
        InheritanceContextHelper.AddInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref inheritanceContext);
        CheckDetach(inheritanceContext);
        _inheritanceContext = inheritanceContext == null
            ? NullInheritanceContext
            : new WeakReference<DependencyObject>(inheritanceContext);

        // if there's a validation rule that should run on data transfer, schedule it to run
        if (property == FrameworkElement.BindingGroupProperty &&
            !_hasMultipleInheritanceContexts &&
            (ValidatesOnDataTransfer || ValidatesOnNotifyDataError))
        {
            var layoutElement = Helper.FindMentor(this) as UIElement;
            // do the validation at the end of the current layout pass, to allow
            // bindings to join the group
            layoutElement?.LayoutUpdated += OnLayoutUpdated;
        }

        // sharing a BindingGroup among multiple hosts is bad - we wouldn't know which host
        // to send the errors to (just for starters).  But sharing an ItemBindingGroup is
        // expected - this is what happens normally in a hierarchical control like TreeView.
        // The following code tries to detect the bad case and warn the user that something
        // is amiss.
        if (_hasMultipleInheritanceContexts && property != ItemsControl.ItemBindingGroupProperty && TraceData.IsEnabled)
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.BindingGroupMultipleInheritance);
    }

    // Remove an inheritance context (this will be a FE/FCE)
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        _inheritanceContext.TryGetTarget(out var inheritanceContext);
        InheritanceContextHelper.RemoveInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref inheritanceContext);
        CheckDetach(inheritanceContext);
        _inheritanceContext = inheritanceContext == null
            ? NullInheritanceContext
            : new WeakReference<DependencyObject>(inheritanceContext);
    }

    // check whether we've been detached from the owner
    private void CheckDetach(DependencyObject newOwner)
    {
        if (newOwner != null || _inheritanceContext == NullInheritanceContext)
            return;

        // if so, remove references to this binding group from global tables
        Engine.CommitManager.RemoveBindingGroup(this);
    }


    // called when a leaf binding changes its source item
    internal void UpdateTable(BindingExpression bindingExpression)
    {
        var newEntry = _getValueTable.Update(bindingExpression);

        if (newEntry)
            // once we get an active binding, we no longer need a proposed
            // value for its source property.
            _proposedValueTable.Remove(bindingExpression);

        IsItemsValid = false;
    }

    // add an entry to the value table for the given binding
    internal void AddToValueTable(BindingExpressionBase bindingExpressionBase)
    {
        _getValueTable.EnsureEntry(bindingExpressionBase);
    }

    // get the value for the given binding
    internal object GetValue(BindingExpressionBase bindingExpressionBase)
    {
        return _getValueTable.GetValue(bindingExpressionBase);
    }

    // set the value for the given binding
    internal void SetValue(BindingExpressionBase bindingExpressionBase, object value)
    {
        _getValueTable.SetValue(bindingExpressionBase, value);
    }

    // set values to "source" for all bindings under the given root
    internal void UseSourceValue(BindingExpressionBase bindingExpressionBase)
    {
        _getValueTable.UseSourceValue(bindingExpressionBase);
    }

    // get the proposed value for the given <item, propertyName>
    internal ProposedValueEntry GetProposedValueEntry(object item, string propertyName)
    {
        return _proposedValueTable[item, propertyName];
    }

    // remove a proposed value entry
    internal void RemoveProposedValueEntry(ProposedValueEntry entry)
    {
        _proposedValueTable.Remove(entry);
    }

    // add a dependent on a proposed value
    internal void AddBindingForProposedValue(BindingExpressionBase dependent, object item, string propertyName)
    {
        var entry = _proposedValueTable[item, propertyName];
        entry?.AddDependent(dependent);
    }

    // add a validation error to the mentor's list
    internal void AddValidationError(ValidationError validationError)
    {
        var mentor = Helper.FindMentor(this);
        if (mentor == null)
            return;

        Validation.AddValidationError(validationError, mentor, NotifyOnValidationError);
    }

    // remove a validation error from the mentor's list
    internal void RemoveValidationError(ValidationError validationError)
    {
        var mentor = Helper.FindMentor(this);
        if (mentor == null)
            return;

        Validation.RemoveValidationError(validationError, mentor, NotifyOnValidationError);
    }

    // remove all errors raised at the given step, in preparation for running
    // the rules at that step
    private void ClearValidationErrors(ValidationStep validationStep)
    {
        ClearValidationErrorsImpl(validationStep, false);
    }

    // remove all errors affiliated with the BindingGroup
    private void ClearValidationErrors()
    {
        ClearValidationErrorsImpl(ValidationStep.RawProposedValue, true);
    }

    // remove validation errors - the real work
    private void ClearValidationErrorsImpl(ValidationStep validationStep, bool allSteps)
    {
        var mentor = Helper.FindMentor(this);
        if (mentor == null)
            return;

        var validationErrors = Validation.GetErrorsInternal(mentor);
        if (validationErrors == null)
            return;

        for (var i = validationErrors.Count - 1; i >= 0; --i)
        {
            var validationError = validationErrors[i];
            if (allSteps || validationError.RuleInError.ValidationStep == validationStep)
                if (validationError.BindingInError == this ||
                    _proposedValueTable.HasValidationError(validationError))
                    RemoveValidationError(validationError);
        }
    }


    // rebuild the Items collection, if necessary
    private void EnsureItems()
    {
        if (IsItemsValid)
            return;

        // find the new set of items
        IList<WeakReference> newItems = new Collection<WeakReference>();

        // always include the DataContext item.  This is necessary for
        // scenarios when there is an item-level validation rule (e.g. DataError)
        // but no edits pending on the item and no two-way bindings.  This
        // arises in DataGrid.
        var mentor = Helper.FindMentor(this);
        if (mentor != null)
        {
            var dataContextItem = mentor.GetValue(FrameworkElement.DataContextProperty);
            if (dataContextItem != null &&
                dataContextItem != CollectionView.NewItemPlaceholder &&
                dataContextItem != BindingExpressionBase.DisconnectedItem)
            {
                var itemReference = _itemsRW.Count > 0 ? _itemsRW[0] : null;
                // 90% case:  the first entry in _itemsRW already points to the item,
                // so just re-use it.  Otherwise create a new reference.
                if (itemReference == null ||
                    !ItemsControl.EqualsEx(dataContextItem, itemReference.Target))
                    itemReference = new WeakReference(dataContextItem);

                newItems.Add(itemReference);
            }
        }

        // include items from active two-way bindings and from proposed values
        _getValueTable.AddUniqueItems(newItems);
        _proposedValueTable.AddUniqueItems(newItems);

        // modify the Items collection to match the new set
        // First, remove items that no longer appear
        INotifyDataErrorInfo indei;
        for (var i = _itemsRW.Count - 1; i >= 0; --i)
        {
            var index = FindIndexOf(_itemsRW[i], newItems);
            if (index >= 0)
            {
                // common item, don't add it later
                newItems.RemoveAt(index);
            }
            else
            {
                // item no longer appears, remove it now
                if (ValidatesOnNotifyDataError)
                {
                    indei = _itemsRW[i].Target as INotifyDataErrorInfo;
                    if (indei != null)
                        ErrorsChangedEventManager.RemoveHandler(indei, OnErrorsChanged);
                }

                _itemsRW.RemoveAt(i);
            }
        }

        // then add items that are really new
        for (var i = newItems.Count - 1; i >= 0; --i)
        {
            _itemsRW.Add(newItems[i]);

            // the new item may need BeginEdit
            if (IsEditing)
            {
                var ieo = newItems[i].Target as IEditableObject;
                ieo?.BeginEdit();
            }

            // the item may implement INotifyDataErrorInfo
            if (ValidatesOnNotifyDataError)
            {
                indei = newItems[i].Target as INotifyDataErrorInfo;
                if (indei != null)
                {
                    ErrorsChangedEventManager.AddHandler(indei, OnErrorsChanged);
                    UpdateNotifyDataErrors(indei, newItems[i]);
                }
            }
        }

        IsItemsValid = true;
    }

    // at the first LayoutUpdated event, set up the data-transfer validation process
    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        var mentor = Helper.FindMentor(this);

        // only do this once
        var layoutElement = mentor as UIElement;
        layoutElement?.LayoutUpdated -= OnLayoutUpdated;

        // do the validation every time the DataContext changes
        Helper.DowncastToFEorFCE(mentor, out var fe, out var fce, false);
        if (fe != null)
            fe.DataContextChanged += OnDataContextChanged;
        else
            fce?.DataContextChanged += OnDataContextChanged;

        // do the initial validation
        ValidateOnDataTransfer();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue == BindingExpressionBase.DisconnectedItem)
            return;

        IsItemsValid = false;
        ValidateOnDataTransfer();
    }

    // run the data-transfer validation rules
    private void ValidateOnDataTransfer()
    {
        if (!ValidatesOnDataTransfer)
            return;
        var mentor = Helper.FindMentor(this);
        if (mentor == null || ValidationRules.Count == 0)
            return;

        // get the current validation errors associated with the rules to be run.
        // Eventually we will remove these.
        Collection<ValidationError> oldErrors;
        if (!Validation.GetHasError(mentor))
        {
            // usually there aren't any errors at all
            oldErrors = null;
        }
        else
        {
            // pick out the errors that come from data-transfer rules associated with this BindingGroup
            oldErrors = new Collection<ValidationError>();
            ReadOnlyCollection<ValidationError> errors = Validation.GetErrors(mentor);
            for (int i = 0, n = errors.Count; i < n; ++i)
            {
                var error = errors[i];
                if (error.RuleInError.ValidatesOnTargetUpdated && error.BindingInError == this) oldErrors.Add(error);
            }
        }

        // run the data-transfer rules, accumulate new errors
        var culture = GetCulture();
        for (int i = 0, n = ValidationRules.Count; i < n; ++i)
        {
            var rule = ValidationRules[i];
            if (rule.ValidatesOnTargetUpdated)
                try
                {
                    var validationResult = rule.Validate(DependencyProperty.UnsetValue, culture, this);
                    if (!validationResult.IsValid)
                        AddValidationError(new ValidationError(rule, this, validationResult.ErrorContent, null));
                }
                catch (ValueUnavailableException vue)
                {
                    AddValidationError(new ValidationError(rule, this, vue.Message, vue));
                }
        }

        // remove the old errors (do this last to avoid passing through a transient
        // "no error" state)
        if (oldErrors != null)
            for (int i = 0, n = oldErrors.Count; i < n; ++i)
                RemoveValidationError(oldErrors[i]);
    }

    // run the validation process up to the indicated step
    private bool UpdateAndValidate(ValidationStep validationStep)
    {
        // if the group is attached to a container tied to the
        // NewItemPlaceholder, don't do anything.  Bindings and validation
        // rules aren't usually relevant in this case.
        var mentor = Helper.FindMentor(this);
        if (mentor != null &&
            mentor.GetValue(FrameworkElement.DataContextProperty) == CollectionView.NewItemPlaceholder)
            return true;

        PrepareProposedValuesForUpdate(mentor, validationStep >= ValidationStep.UpdatedValue);

        var result = true;

        for (_validationStep = ValidationStep.RawProposedValue;
             _validationStep <= validationStep && result;
             ++_validationStep)
        {
            switch (_validationStep)
            {
                case ValidationStep.RawProposedValue:
                    _getValueTable.ResetValues();
                    break;
                case ValidationStep.ConvertedProposedValue:
                    result = ObtainConvertedProposedValues();
                    break;
                case ValidationStep.UpdatedValue:
                    result = UpdateValues();
                    break;
                case ValidationStep.CommittedValue:
                    result = CommitValues();
                    break;
            }

            if (!CheckValidationRules()) result = false;
        }

        ResetProposedValuesAfterUpdate(mentor, result && validationStep == ValidationStep.CommittedValue);

        _validationStep = (ValidationStep)(-1);
        _getValueTable.ResetValues();

        NotifyCommitManager();

        return result;
    }

    // update the item-level validation errors arising from INotifyDataErrorInfo items
    private void UpdateNotifyDataErrors(INotifyDataErrorInfo indei, WeakReference itemWR)
    {
        // get the key for the item (its WeakReference from _itemsRW)
        if (itemWR == null)
        {
            var index = FindIndexOf(indei, _itemsRW);
            if (index < 0)
                return; // ignore events from items we no longer own
            itemWR = _itemsRW[index];
        }

        // fetch the errors from the item
        List<object> errors;
        try
        {
            errors = BindingExpression.GetDataErrors(indei, string.Empty);
        }
        catch (Exception ex)
        {
            // if there are non-critical exceptions, leave the previous errors intact
            if (CriticalExceptions.IsCriticalApplicationException(ex))
                throw;
            return;
        }

        UpdateNotifyDataErrorValidationErrors(itemWR, errors);
    }

    // replace the validation errors for the given item with a set that matches the errors list
    private void UpdateNotifyDataErrorValidationErrors(WeakReference itemWR, List<object> errors)
    {
        // get the previous errors for this item
        if (!_notifyDataErrors.TryGetValue(itemWR, out var itemErrors))
            itemErrors = null;


        BindingExpressionBase.GetValidationDelta(itemErrors, errors, out var toAdd, out var toRemove);

        // add the new errors, then remove the old ones - this avoid a transient
        // "no error" state
        if (toAdd != null && toAdd.Count > 0)
        {
            ValidationRule rule = NotifyDataErrorValidationRule.Instance;

            itemErrors ??= new List<ValidationError>();

            foreach (var o in toAdd)
            {
                ValidationError veAdd = new(rule, this, o, null);
                itemErrors.Add(veAdd);
                AddValidationError(veAdd);
            }
        }

        if (toRemove != null && toRemove.Count > 0)
        {
            foreach (var veRemove in toRemove)
            {
                itemErrors.Remove(veRemove);
                RemoveValidationError(veRemove);
            }

            if (itemErrors.Count == 0)
                itemErrors = null;
        }

        // update the cached list of errors for this item
        if (itemErrors == null)
            _notifyDataErrors.Remove(itemWR);
        else
            _notifyDataErrors[itemWR] = itemErrors;
    }

    // apply conversions to each binding in the group
    private bool ObtainConvertedProposedValues()
    {
        var result = true;
        for (var i = _bindingExpressions.Count - 1; i >= 0; --i)
            result = _bindingExpressions[i].ObtainConvertedProposedValue(this) && result;

        return result;
    }

    // update the source value of each binding in the group
    private bool UpdateValues()
    {
        var result = true;

        for (var i = _bindingExpressions.Count - 1; i >= 0; --i)
            result = _bindingExpressions[i].UpdateSource(this) && result;

        if (_proposedValueBindingExpressions != null)
            for (var i = _proposedValueBindingExpressions.Length - 1; i >= 0; --i)
            {
                var bindExpr = _proposedValueBindingExpressions[i];
                var proposedValueEntry = _proposedValueTable[bindExpr];
                result = bindExpr.UpdateSource(proposedValueEntry.ConvertedValue) != DependencyProperty.UnsetValue
                         && result;
            }

        return result;
    }

    // check the validation rules for the current step
    private bool CheckValidationRules()
    {
        var result = true;

        // clear old errors arising from this step
        ClearValidationErrors(_validationStep);

        // check rules attached to the bindings
        for (var i = _bindingExpressions.Count - 1; i >= 0; --i)
            if (!_bindingExpressions[i].CheckValidationRules(this, _validationStep))
                result = false;

        // include the bindings for proposed values, for the last two steps
        if (_validationStep >= ValidationStep.UpdatedValue &&
            _proposedValueBindingExpressions != null)
            for (var i = _proposedValueBindingExpressions.Length - 1; i >= 0; --i)
                if (!_proposedValueBindingExpressions[i].CheckValidationRules(this, _validationStep))
                    result = false;

        // check rules attached to the binding group
        var culture = GetCulture();
        for (int i = 0, n = _validationRules.Count; i < n; ++i)
        {
            var rule = _validationRules[i];
            if (rule.ValidationStep == _validationStep)
                try
                {
                    var validationResult = rule.Validate(DependencyProperty.UnsetValue, culture, this);
                    if (!validationResult.IsValid)
                    {
                        AddValidationError(new ValidationError(rule, this, validationResult.ErrorContent, null));
                        result = false;
                    }
                }
                catch (ValueUnavailableException vue)
                {
                    AddValidationError(new ValidationError(rule, this, vue.Message, vue));
                    result = false;
                }
        }

        return result;
    }

    // commit all the source values
    private bool CommitValues()
    {
        var result = true;
        var items = Items;
        for (var i = items.Count - 1; i >= 0; --i)
            if (items[i] is IEditableObject ieo)
                try
                {
                    ieo.EndEdit();
                }
                catch (Exception ex)
                {
                    if (CriticalExceptions.IsCriticalApplicationException(ex))
                        throw;

                    ValidationError error = new(ExceptionValidationRule.Instance, this, ex.Message, ex);
                    AddValidationError(error);
                    result = false;
                }

        return result;
    }

    // find the index of an item in a list, where both the item and
    // the list use WeakReferences
    private static int FindIndexOf(WeakReference wr, IList<WeakReference> list)
    {
        var item = wr.Target;
        if (item == null)
            return -1;
        return FindIndexOf(item, list);
    }

    private static int FindIndexOf(object item, IList<WeakReference> list)
    {
        for (int i = 0, n = list.Count; i < n; ++i)
            if (ItemsControl.EqualsEx(item, list[i].Target))
                return i;

        return -1;
    }

    // get the culture of the binding group's mentor
    private CultureInfo GetCulture()
    {
        if (_culture == null)
        {
            var mentor = Helper.FindMentor(this);
            if (mentor != null)
                _culture = ((XmlLanguage)mentor.GetValue(FrameworkElement.LanguageProperty)).GetSpecificCulture();
        }

        return _culture;
    }

    // handle changes to the collection of binding expressions
    private void OnBindingsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        BindingExpressionBase bindingExpr;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                bindingExpr = e.NewItems[0] as BindingExpressionBase;
                bindingExpr.JoinBindingGroup(this, /*explicit*/ true);
                break;
            case NotifyCollectionChangedAction.Remove:
                bindingExpr = e.OldItems[0] as BindingExpressionBase;
                RemoveBindingExpression(bindingExpr);
                break;
            case NotifyCollectionChangedAction.Move:
                break; // nothing to do - order within the collection doesn't matter
            case NotifyCollectionChangedAction.Replace:
                bindingExpr = e.OldItems[0] as BindingExpressionBase;
                RemoveBindingExpression(bindingExpr);
                bindingExpr = e.NewItems[0] as BindingExpressionBase;
                bindingExpr.JoinBindingGroup(this, /*explicit*/ true);
                break;
            case NotifyCollectionChangedAction.Reset:
                // the only way this collection can raise Reset is due to Clear()
                Debug.Assert(_bindingExpressions.Count == 0, "Unexpected Reset event");
                RemoveAllBindingExpressions();
                break; // nothing to do - order within the collection doesn't matter
            default:
                Debug.Fail("Unexpected change event");
                break;
        }

        IsItemsValid = false; // all changes potentially affect Items
    }

    // explicitly remove a binding expression from the group
    private void RemoveBindingExpression(BindingExpressionBase exprBase)
    {
        // we actually remove all expressions belonging to the same root
        var root = exprBase.RootBindingExpression;

        // preserve proposed values
        if (SharesProposedValues && root.NeedsValidation)
        {
            root.ValidateAndConvertProposedValue(out var proposedValues);
            PreserveProposedValues(proposedValues);
        }

        // remove the binding expressions from the value table
        var list = _getValueTable.RemoveRootBinding(root);

        // tell each expression it is leaving the group
        foreach (var expr in list)
        {
            expr.OnBindingGroupChanged( /*joining*/ false);

            // also remove the expression from our collection.  Normally this is
            // a no-op, as we only get here after the expression has been removed,
            // and implicit membership only adds root expressions to the collection.
            // But an app (through confusion or malice) could explicitly add two
            // or more expressions with the same root.  We handle that case here.
            _bindingExpressions.Remove(expr);
        }

        // cut the root's link to the group
        root.LeaveBindingGroup();
    }

    // remove all binding expressions from the group
    private void RemoveAllBindingExpressions()
    {
        // we can't use the BindingExpressions collection - it has already
        // been cleared.  Instead, find the expressions that need work by
        // looking in the GetValue table.
        GetValueTableEntry entry;
        while ((entry = _getValueTable.GetFirstEntry()) != null) RemoveBindingExpression(entry.BindingExpressionBase);
    }

    // preserve proposed values
    private void PreserveProposedValues(Collection<BindingExpressionBase.ProposedValue> proposedValues)
    {
        if (proposedValues == null)
            return;

        for (int i = 0, n = proposedValues.Count; i < n; ++i) _proposedValueTable.Add(proposedValues[i]);
    }

    // before beginning a validate/update pass, enable the proposed values
    // to participate
    private void PrepareProposedValuesForUpdate(DependencyObject mentor, bool isUpdating)
    {
        var count = _proposedValueTable.Count;
        if (count == 0)
            return;

        if (isUpdating)
        {
            // create a shadow binding for each proposed value
            _proposedValueBindingExpressions = new BindingExpression[count];
            for (var i = 0; i < count; ++i)
            {
                var entry = _proposedValueTable[i];
                var originalBinding = entry.Binding;

                Binding binding = new()
                {
                    Source = entry.Item,
                    Mode = BindingMode.TwoWay,
                    Path = new PropertyPath(entry.PropertyName, originalBinding.Path.PathParameters),

                    ValidatesOnDataErrors = originalBinding.ValidatesOnDataErrors,
                    ValidatesOnNotifyDataErrors = originalBinding.ValidatesOnNotifyDataErrors,
                    ValidatesOnExceptions = originalBinding.ValidatesOnExceptions
                };

                var rules = originalBinding.ValidationRulesInternal;
                if (rules != null)
                    for (int j = 0, n = rules.Count; j < n; ++j)
                        binding.ValidationRules.Add(rules[j]);

                var bindExpr = (BindingExpression)BindingExpression.CreateUntargetedBindingExpression(mentor, binding);
                bindExpr.Attach(mentor);
                bindExpr.NeedsUpdate = true;

                _proposedValueBindingExpressions[i] = bindExpr;
            }
        }
    }

    // after a validate/update pass, reset the proposed values and related state
    private void ResetProposedValuesAfterUpdate(DependencyObject mentor, bool isFullUpdate)
    {
        if (_proposedValueBindingExpressions != null)
        {
            for (int i = 0, n = _proposedValueBindingExpressions.Length; i < n; ++i)
            {
                var bindExpr = _proposedValueBindingExpressions[i];
                var validationError = bindExpr.ValidationError;

                bindExpr.Detach();

                // reattach the validation error (Detach removes it)
                if (validationError != null)
                {
                    // reassign error's owner to this BindingGroup
                    ValidationError newError = new(
                        validationError.RuleInError,
                        this, /* bindingInError */
                        validationError.ErrorContent,
                        validationError.Exception);
                    AddValidationError(newError);
                }
            }

            _proposedValueBindingExpressions = null;
        }

        if (isFullUpdate)
        {
            // one-way bindings initialized from proposed values should now
            // re-fetch values from the source.  This handles cases where
            // the source normalizes the proposed value. 
            _proposedValueTable.UpdateDependents();
            _proposedValueTable.Clear();
        }
    }

    private void NotifyCommitManager()
    {
        if (Engine.IsShutDown)
            return;

        var shouldStore = Owner != null && (IsDirty || HasValidationError);

        if (shouldStore)
            Engine.CommitManager.AddBindingGroup(this);
        else
            Engine.CommitManager.RemoveBindingGroup(this);
    }


    private void OnErrorsChanged(object sender, DataErrorsChangedEventArgs e)
    {
        // if notification was on the right thread, just do the work (normal case)
        if (Dispatcher.Thread == Thread.CurrentThread)
            UpdateNotifyDataErrors((INotifyDataErrorInfo)sender, null);
        else
            // otherwise invoke an operation to do the work on the right context
            Engine.Marshal(
                arg =>
                {
                    UpdateNotifyDataErrors((INotifyDataErrorInfo)arg, null);
                    return null;
                }, sender);
    }


    // to support GetValue, we maintain an associative array of all the bindings,
    // items, and property names that affect a binding group.
    private class GetValueTable
    {
        private readonly Collection<GetValueTableEntry> _table = new();

        // lookup by item and propertyName
        public GetValueTableEntry this[object item, string propertyName]
        {
            get
            {
                for (var i = _table.Count - 1; i >= 0; --i)
                {
                    var entry = _table[i];
                    if (propertyName == entry.PropertyName &&
                        ItemsControl.EqualsEx(item, entry.Item))
                        return entry;
                }

                return null;
            }
        }

        // lookup by binding
        public GetValueTableEntry this[BindingExpressionBase bindingExpressionBase]
        {
            get
            {
                for (var i = _table.Count - 1; i >= 0; --i)
                {
                    var entry = _table[i];
                    if (bindingExpressionBase == entry.BindingExpressionBase) return entry;
                }

                return null;
            }
        }

        // ensure an entry for the given binding
        public void EnsureEntry(BindingExpressionBase bindingExpressionBase)
        {
            var entry = this[bindingExpressionBase];
            if (entry == null) _table.Add(new GetValueTableEntry(bindingExpressionBase));
        }

        // update (or add) the entry for the given leaf binding
        public bool Update(BindingExpression bindingExpression)
        {
            var entry = this[bindingExpression];
            var newEntry = entry == null;

            if (newEntry)
                _table.Add(new GetValueTableEntry(bindingExpression));
            else
                entry.Update(bindingExpression);

            return newEntry;
        }

        // remove all the entries for the given root binding.  Return the list of expressions.
        public List<BindingExpressionBase> RemoveRootBinding(BindingExpressionBase rootBindingExpression)
        {
            List<BindingExpressionBase> result = new();

            for (var i = _table.Count - 1; i >= 0; --i)
            {
                var expr = _table[i].BindingExpressionBase;
                if (expr.RootBindingExpression == rootBindingExpression)
                {
                    result.Add(expr);
                    _table.RemoveAt(i);
                }
            }

            return result;
        }

        // append to a list of the unique items (wrapped in WeakReferences)
        public void AddUniqueItems(IList<WeakReference> list)
        {
            for (var i = _table.Count - 1; i >= 0; --i)
            {
                // don't include bindings that couldn't resolve
                if (_table[i].BindingExpressionBase.StatusInternal == BindingStatusInternal.PathError)
                    continue;

                var itemWR = _table[i].ItemReference;
                if (itemWR != null && FindIndexOf(itemWR, list) < 0) list.Add(itemWR);
            }
        }

        // get the value for a binding expression
        public object GetValue(BindingExpressionBase bindingExpressionBase)
        {
            var entry = this[bindingExpressionBase];
            return entry != null ? entry.Value : DependencyProperty.UnsetValue;
        }

        // set the value for a binding expression
        public void SetValue(BindingExpressionBase bindingExpressionBase, object value)
        {
            var entry = this[bindingExpressionBase];
            entry?.Value = value;
        }

        // reset values to "raw"
        public void ResetValues()
        {
            for (var i = _table.Count - 1; i >= 0; --i) _table[i].Value = DeferredTargetValue;
        }

        // set values to "source" for all bindings under the given root
        public void UseSourceValue(BindingExpressionBase rootBindingExpression)
        {
            for (var i = _table.Count - 1; i >= 0; --i)
                if (_table[i].BindingExpressionBase.RootBindingExpression == rootBindingExpression)
                    _table[i].Value = DeferredSourceValue;
        }

        // return the first entry in the table (or null)
        public GetValueTableEntry GetFirstEntry()
        {
            return _table.Count > 0 ? _table[0] : null;
        }
    }

    // a single entry in the GetValueTable
    private class GetValueTableEntry
    {
        private object _value = DeferredTargetValue;

        public GetValueTableEntry(BindingExpressionBase bindingExpressionBase)
        {
            BindingExpressionBase = bindingExpressionBase;
        }

        public object Item => ItemReference.Target;

        public WeakReference ItemReference { get; private set; }

        public string PropertyName { get; private set; }

        public BindingExpressionBase BindingExpressionBase { get; }

        public object Value
        {
            get
            {
                if (_value == DeferredTargetValue)
                {
                    _value = BindingExpressionBase.RootBindingExpression.GetRawProposedValue();
                }
                else if (_value == DeferredSourceValue)
                {
                    var bindingExpression = BindingExpressionBase as BindingExpression;
                    Debug.Assert(bindingExpression != null,
                        "do not ask for source value from a [Multi,Priority]Binding");
                    _value = bindingExpression != null ? bindingExpression.SourceValue : DependencyProperty.UnsetValue;
                }

                return _value;
            }
            set => _value = value;
        }

        public void Update(BindingExpression bindingExpression)
        {
            var item = bindingExpression.SourceItem;
            if (item == null)
                ItemReference = null;
            else if (ItemReference == null)
                ItemReference = new WeakReference(item); // WR to avoid leaks
            else
                ItemReference.Target = bindingExpression.SourceItem;

            PropertyName = bindingExpression.SourcePropertyName;
        }
    }


    // to support sharing of proposed values, we maintain an associative array
    // of <item, propertyName, rawProposedValue, convertedProposedValue, validation rules>
    private class ProposedValueTable
    {
        private readonly Collection<ProposedValueEntry> _table = new();

        public int Count => _table.Count;

        // lookup by item and propertyName
        public ProposedValueEntry this[object item, string propertyName]
        {
            get
            {
                var index = IndexOf(item, propertyName);
                return index < 0 ? null : _table[index];
            }
        }

        // lookup by index
        public ProposedValueEntry this[int index] => _table[index];

        // lookup by BindingExpression
        public ProposedValueEntry this[BindingExpression bindExpr] =>
            this[bindExpr.SourceItem, bindExpr.SourcePropertyName];

        // add an entry, based on the ProposedValue structure returned by validation
        public void Add(BindingExpressionBase.ProposedValue proposedValue)
        {
            var bindExpr = proposedValue.BindingExpression;
            var item = bindExpr.SourceItem;
            var propertyName = bindExpr.SourcePropertyName;
            var rawValue = proposedValue.RawValue;
            var convertedValue = proposedValue.ConvertedValue;

            // at most one proposed value per <item, propertyName>
            Remove(item, propertyName);

            // add the new entry
            _table.Add(new ProposedValueEntry(item, propertyName, rawValue, convertedValue, bindExpr));
        }

        // remove an entry
        public void Remove(object item, string propertyName)
        {
            var index = IndexOf(item, propertyName);
            if (index >= 0) _table.RemoveAt(index);
        }

        // remove an entry corresponding to a binding
        public void Remove(BindingExpression bindExpr)
        {
            if (_table.Count > 0) Remove(bindExpr.SourceItem, bindExpr.SourcePropertyName);
        }

        // remove an entry
        public void Remove(ProposedValueEntry entry)
        {
            _table.Remove(entry);
        }

        // remove all entries
        public void Clear()
        {
            _table.Clear();
        }

        // append to a list of unique items
        public void AddUniqueItems(IList<WeakReference> list)
        {
            for (var i = _table.Count - 1; i >= 0; --i)
            {
                var itemWR = _table[i].ItemReference;
                if (itemWR != null && FindIndexOf(itemWR, list) < 0) list.Add(itemWR);
            }
        }

        // call UpdateTarget on all dependents
        public void UpdateDependents()
        {
            for (var i = _table.Count - 1; i >= 0; --i)
            {
                var dependents = _table[i].Dependents;
                if (dependents != null)
                    for (var j = dependents.Count - 1; j >= 0; --j)
                    {
                        var beb = dependents[j];
                        if (!beb.IsDetached) dependents[j].UpdateTarget();
                    }
            }
        }

        public bool HasValidationError(ValidationError validationError)
        {
            for (var i = _table.Count - 1; i >= 0; --i)
                if (validationError == _table[i].ValidationError)
                    return true;
            return false;
        }

        // return the index of the entry with given key (or -1)
        private int IndexOf(object item, string propertyName)
        {
            for (var i = _table.Count - 1; i >= 0; --i)
            {
                var entry = _table[i];
                if (propertyName == entry.PropertyName &&
                    ItemsControl.EqualsEx(item, entry.Item))
                    return i;
            }

            return -1;
        }
    }

    // a single entry in the ProposedValueTable
    internal class ProposedValueEntry
    {
        public ProposedValueEntry(object item,
            string propertyName,
            object rawValue,
            object convertedValue,
            BindingExpression bindExpr)
        {
            ItemReference = new WeakReference(item);
            PropertyName = propertyName;
            RawValue = rawValue;
            ConvertedValue = convertedValue;
            ValidationError = bindExpr.ValidationError;
            Binding = bindExpr.ParentBinding;
        }

        public object Item => ItemReference.Target;
        public string PropertyName { get; }

        public object RawValue { get; }

        public object ConvertedValue { get; }

        public ValidationError ValidationError { get; }

        public Binding Binding { get; }

        public WeakReference ItemReference { get; }

        public Collection<BindingExpressionBase> Dependents { get; private set; }

        public void AddDependent(BindingExpressionBase dependent)
        {
            Dependents ??= new Collection<BindingExpressionBase>();
            Dependents.Add(dependent);
        }
    }

    // add some error-checking to ObservableCollection
    private class BindingExpressionCollection : ObservableCollection<BindingExpressionBase>
    {
        protected override void InsertItem(int index, BindingExpressionBase item)
        {
            ArgumentNullException.ThrowIfNull(item);

            base.InsertItem(index, item);
        }

        protected override void SetItem(int index, BindingExpressionBase item)
        {
            ArgumentNullException.ThrowIfNull(item);

            base.SetItem(index, item);
        }
    }
}