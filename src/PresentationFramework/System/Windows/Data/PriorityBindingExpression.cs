// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines PriorityBindingExpression object, which chooses a BindingExpression out
//              of a list of BindingExpressions in order of "priority" (and falls back
//              to the next BindingExpression as each BindingExpression fails)
//
// See spec at Data Binding.mht
//

using System.Collections.ObjectModel;
using System.Windows.Controls;
using MS.Internal;
using MS.Internal.Data;
// Collection<T>
// ValidationStep

namespace System.Windows.Data;

public sealed class PriorityBindingExpression : BindingExpressionBase
{
    private const int NoActiveBindingExpressions = -1; // no BindingExpressions work, all are attentive
    private const int UnknownActiveBindingExpression = -2; // need to determine active BindingExpression

    private int _activeIndex = UnknownActiveBindingExpression;
    private bool _isInInvalidateBinding;

    private PriorityBindingExpression(PriorityBinding binding, BindingExpressionBase owner)
        : base(binding, owner)
    {
    }


    public PriorityBinding ParentPriorityBinding => (PriorityBinding)ParentBindingBase;

    public ReadOnlyCollection<BindingExpressionBase> BindingExpressions => new(MutableBindingExpressions);

    public BindingExpressionBase ActiveBindingExpression =>
        _activeIndex < 0 ? null : MutableBindingExpressions[_activeIndex];

    public override bool HasValidationError =>
        _activeIndex < 0 ? false : MutableBindingExpressions[_activeIndex].HasValidationError;


    internal int AttentiveBindingExpressions => _activeIndex == NoActiveBindingExpressions
        ? MutableBindingExpressions.Count
        : _activeIndex + 1;


    private Collection<BindingExpressionBase> MutableBindingExpressions { get; } = new();


    public override void UpdateTarget()
    {
        var bindExpr = ActiveBindingExpression;
        bindExpr?.UpdateTarget();
    }

    public override void UpdateSource()
    {
        var bindExpr = ActiveBindingExpression;
        bindExpr?.UpdateSource();
    }


    internal override bool SetValue(DependencyObject d, DependencyProperty dp, object value)
    {
        bool result;
        var bindExpr = ActiveBindingExpression;

        if (bindExpr != null)
        {
            result = bindExpr.SetValue(d, dp, value);
            if (result)
            {
                // the active binding's value becomes the value of the priority binding
                Value = bindExpr.Value;

                AdoptProperties(bindExpr);
                NotifyCommitManager();
            }
        }
        else
        {
            // If we couldn't find the active binding, just return true to keep the property
            // engine from removing the PriorityBinding.
            result = true;
        }

        return result;
    }


    // Create a new BindingExpression from the given Binding description
    internal static PriorityBindingExpression CreateBindingExpression(DependencyObject d, DependencyProperty dp,
        PriorityBinding binding, BindingExpressionBase owner)
    {
        var fwMetaData = dp.GetMetadata(d.DependencyObjectType) as FrameworkPropertyMetadata;

        if ((fwMetaData != null && !fwMetaData.IsDataBindingAllowed) || dp.ReadOnly)
            throw new ArgumentException(SR.Format(SR.PropertyNotBindable, dp.Name), nameof(dp));

        // create the BindingExpression
        PriorityBindingExpression bindExpr = new(binding, owner);

        return bindExpr;
    }


    internal override bool AttachOverride(DependencyObject d, DependencyProperty dp)
    {
        if (!base.AttachOverride(d, dp))
            return false;

        var target = TargetElement;
        if (target == null)
            return false;

        SetStatus(BindingStatusInternal.Active);

        var count = ParentPriorityBinding.Bindings.Count;
        _activeIndex = NoActiveBindingExpressions;
        Debug.Assert(MutableBindingExpressions.Count == 0,
            "expect to encounter empty BindingExpression collection when attaching MultiBinding");
        for (var i = 0; i < count; ++i)
            AttachBindingExpression(i, false); // create new binding and have it added to end

        return true;
    }

    internal override void DetachOverride()
    {
        // Theoretically, we only need to detach number of AttentiveBindings,
        // but we'll traverse the whole list anyway and do aggressive clean-up.
        var count = MutableBindingExpressions.Count;
        for (var i = 0; i < count; ++i)
        {
            var b = MutableBindingExpressions[i];
            b?.Detach();
        }

        ChangeSources(null);

        base.DetachOverride();
    }

    internal override void InvalidateChild(BindingExpressionBase bindingExpression)
    {
        // Prevent re-entrancy, because ChooseActiveBindingExpression() may
        // activate/deactivate a BindingExpression that indirectly calls this again.
        if (_isInInvalidateBinding)
            return;
        _isInInvalidateBinding = true;

        var index = MutableBindingExpressions.IndexOf(bindingExpression);
        var target = TargetElement;

        if (target != null && 0 <= index && index < AttentiveBindingExpressions)
        {
            // Optimization: only look for new ActiveBindingExpression when necessary:
            // 1. it is a higher priority BindingExpression (or there's no ActiveBindingExpression), or
            // 2. the existing ActiveBindingExpression is broken
            if (index != _activeIndex
                || (bindingExpression.StatusInternal != BindingStatusInternal.Active &&
                    !bindingExpression.UsingFallbackValue))
                ChooseActiveBindingExpression(target);

            // update the value
            UsingFallbackValue = false;
            var bindExpr = ActiveBindingExpression;
            var newValue = bindExpr != null ? bindExpr.GetValue(target, TargetProperty) : UseFallbackValue();
            ChangeValue(newValue, true);

            if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.Transfer))
                TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                    TraceData.PriorityTransfer(
                        TraceData.Identify(this),
                        TraceData.Identify(newValue),
                        _activeIndex,
                        TraceData.Identify(bindExpr)),
                    this);

            // don't invalidate during Attach.  The property engine does it
            // already, and it would interfere with the on-demand activation
            // of style-defined BindingExpressions.
            if (!IsAttaching)
                // recompute expression
                target.InvalidateProperty(TargetProperty);
        }

        _isInInvalidateBinding = false;
    }

    internal override void ChangeSourcesForChild(BindingExpressionBase bindingExpression,
        WeakDependencySource[] newSources)
    {
        var index = MutableBindingExpressions.IndexOf(bindingExpression);

        if (index >= 0)
        {
            var combinedSources =
                CombineSources(index, MutableBindingExpressions, AttentiveBindingExpressions, newSources);
            ChangeSources(combinedSources);
        }
    }

    internal override void ReplaceChild(BindingExpressionBase bindingExpression)
    {
        var index = MutableBindingExpressions.IndexOf(bindingExpression);
        var target = TargetElement;

        if (index >= 0 && target != null)
        {
            // clean up the old BindingExpression
            bindingExpression.Detach();

            // create a replacement BindingExpression and put it in the collection
            bindingExpression = AttachBindingExpression(index, true);
        }
    }

    // register the leaf bindings with the binding group
    internal override void UpdateBindingGroup(BindingGroup bg)
    {
        for (int i = 0, n = MutableBindingExpressions.Count - 1; i < n; ++i)
            MutableBindingExpressions[i].UpdateBindingGroup(bg);
    }

    internal override bool ShouldReactToDirtyOverride()
    {
        // react only if the active binding should react
        var active = ActiveBindingExpression;
        return active != null && active.ShouldReactToDirtyOverride();
    }

    internal override object GetRawProposedValue()
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.GetRawProposedValue();
        return DependencyProperty.UnsetValue;
    }

    internal override object ConvertProposedValue(object rawValue)
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.ConvertProposedValue(rawValue);
        return DependencyProperty.UnsetValue;
    }

    internal override bool ObtainConvertedProposedValue(BindingGroup bindingGroup)
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.ObtainConvertedProposedValue(bindingGroup);

        return true;
    }

    internal override object UpdateSource(object convertedValue)
    {
        object result;
        var bindExpr = ActiveBindingExpression;

        if (bindExpr != null)
        {
            result = bindExpr.UpdateSource(convertedValue);

            if (bindExpr.StatusInternal == BindingStatusInternal.UpdateSourceError)
                SetStatus(BindingStatusInternal.UpdateSourceError);
        }
        else
        {
            result = DependencyProperty.UnsetValue;
        }

        return result;
    }

    internal override bool UpdateSource(BindingGroup bindingGroup)
    {
        var result = true;
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null)
        {
            result = bindExpr.UpdateSource(bindingGroup);

            if (bindExpr.StatusInternal == BindingStatusInternal.UpdateSourceError)
                SetStatus(BindingStatusInternal.UpdateSourceError);
        }

        return result;
    }

    internal override void StoreValueInBindingGroup(object value, BindingGroup bindingGroup)
    {
        var bindExpr = ActiveBindingExpression;
        bindExpr?.StoreValueInBindingGroup(value, bindingGroup);
    }

    internal override bool Validate(object value, ValidationStep validationStep)
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.Validate(value, validationStep);
        return true;
    }

    internal override bool CheckValidationRules(BindingGroup bindingGroup, ValidationStep validationStep)
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.CheckValidationRules(bindingGroup, validationStep);
        return true;
    }

    internal override bool ValidateAndConvertProposedValue(out Collection<ProposedValue> values)
    {
        Debug.Assert(NeedsValidation, "check NeedsValidation before calling this");

        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.ValidateAndConvertProposedValue(out values);

        values = null;
        return true;
    }

    // Return the object from which the given value was obtained, if possible
    internal override object GetSourceItem(object newValue)
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) return bindExpr.GetSourceItem(newValue);
        return true;
    }

    internal override void UpdateCommitState()
    {
        var bindExpr = ActiveBindingExpression;
        if (bindExpr != null) AdoptProperties(bindExpr);
    }


    // Create a BindingExpression for position i
    private BindingExpressionBase AttachBindingExpression(int i, bool replaceExisting)
    {
        var target = TargetElement;
        if (target == null)
            return null;

        var binding = ParentPriorityBinding.Bindings[i];

        var bindExpr = binding.CreateBindingExpression(target, TargetProperty, this);
        if (replaceExisting) // replace exisiting or add as new binding?
            MutableBindingExpressions[i] = bindExpr;
        else
            MutableBindingExpressions.Add(bindExpr);

        bindExpr.Attach(target, TargetProperty);
        return bindExpr;
    }

    // Re-evaluate the choice of active BindingExpression
    private void ChooseActiveBindingExpression(DependencyObject target)
    {
        int i, count = MutableBindingExpressions.Count;
        for (i = 0; i < count; ++i)
        {
            var bindExpr = MutableBindingExpressions[i];

            // Try to activate the BindingExpression if it isn't already activate
            if (bindExpr.StatusInternal == BindingStatusInternal.Inactive)
                bindExpr.Activate();

            if (bindExpr.StatusInternal == BindingStatusInternal.Active || bindExpr.UsingFallbackValue)
                break;
        }

        var newActiveIndex = i < count ? i : NoActiveBindingExpressions;

        // if active changes, adjust state
        if (newActiveIndex != _activeIndex)
        {
            var oldActiveIndex = _activeIndex;
            _activeIndex = newActiveIndex;

            // adopt the properties of the active binding
            AdoptProperties(ActiveBindingExpression);

            // tell the property engine the new list of sources
            var newSources = CombineSources(-1, MutableBindingExpressions, AttentiveBindingExpressions, null);
            ChangeSources(newSources);

            // deactivate BindingExpressions that don't need to be attentive
            // BUG: only those with (StatusInternal == BindingStatusInternal.Active) will be deactivated
            if (newActiveIndex != NoActiveBindingExpressions)
                for (i = oldActiveIndex; i > newActiveIndex; --i)
                    MutableBindingExpressions[i].Deactivate();
        }
    }

    private void ChangeValue()
    {
    }

    internal override void HandlePropertyInvalidation(DependencyObject d, DependencyPropertyChangedEventArgs args)
    {
        var dp = args.Property;

        if (TraceData.IsExtendedTraceEnabled(this, TraceDataLevel.Events))
            TraceData.TraceAndNotifyWithNoParameters(TraceEventType.Warning,
                TraceData.GotPropertyChanged(
                    TraceData.Identify(this),
                    TraceData.Identify(d),
                    dp.Name),
                this);

        for (var i = 0; i < AttentiveBindingExpressions; ++i)
        {
            var bindExpr = MutableBindingExpressions[i];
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
        }
    }
}