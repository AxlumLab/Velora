// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines BindingBase object, common base class for Binding,
//              PriorityBinding, MultiBinding.
//
// See spec at Data Binding.mht
//

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Markup;
using MS.Internal;
// Collection<T>
// [DefaultValue]
// CultureInfo
// MarkupExtension
// ValidationRule

// Helper


namespace System.Windows.Data;

public enum BindingMode
{
    TwoWay,
    OneWay,
    OneTime,
    OneWayToSource,
    Default
}

public enum UpdateSourceTrigger
{
    Default,
    PropertyChanged,
    LostFocus,
    Explicit
}

[MarkupExtensionReturnType(typeof(object))]
[Localizability(LocalizationCategory.None, Modifiability = Modifiability.Unmodifiable,
    Readability = Readability.Unreadable)] // Not localizable by-default
public abstract class BindingBase : MarkupExtension
{
    private bool _isSealed;

    private UncommonValueTable _values;


    static BindingBase()
    {
        Debug.Assert((int)Feature.LastFeatureId <= 32, "UncommonValueTable supports only 32 Ids");
    }

    internal BindingBase()
    {
    }


    public object FallbackValue
    {
        get => GetValue(Feature.FallbackValue, DependencyProperty.UnsetValue);
        set
        {
            CheckSealed();
            SetValue(Feature.FallbackValue, value);
        }
    }

    [DefaultValue(null)]
    public string StringFormat
    {
        get => (string)GetValue(Feature.StringFormat, null);
        set
        {
            CheckSealed();
            SetValue(Feature.StringFormat, value, null);
        }
    }

    public object TargetNullValue
    {
        get => GetValue(Feature.TargetNullValue, DependencyProperty.UnsetValue);
        set
        {
            CheckSealed();
            SetValue(Feature.TargetNullValue, value);
        }
    }

    [DefaultValue("")]
    public string BindingGroupName
    {
        get => (string)GetValue(Feature.BindingGroupName, string.Empty);
        set
        {
            CheckSealed();
            SetValue(Feature.BindingGroupName, value, string.Empty);
        }
    }

    [DefaultValue(0)]
    public int Delay
    {
        get => (int)GetValue(Feature.Delay, 0);
        set
        {
            CheckSealed();
            SetValue(Feature.Delay, value, 0);
        }
    }


    internal BindingFlags Flags { get; private set; } = BindingFlags.Default;

    internal virtual CultureInfo ConverterCultureInternal => null;

    internal virtual Collection<ValidationRule> ValidationRulesInternal => null;

    internal virtual bool ValidatesOnNotifyDataErrorsInternal => false;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeFallbackValue()
    {
        return HasValue(Feature.FallbackValue);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeTargetNullValue()
    {
        return HasValue(Feature.TargetNullValue);
    }


    public sealed override object ProvideValue(IServiceProvider serviceProvider)
    {
        // Binding a property value only works on DependencyObject and DependencyProperties.
        // For all other cases, just return this Binding object as the value.

        if (serviceProvider == null) return this;

        // Bindings are not allowed On CLR props except for Setter,Trigger,Condition (bugs 1183373,1572537)

        Helper.CheckCanReceiveMarkupExtension(this, serviceProvider, out var targetDependencyObject,
            out var targetDependencyProperty);

        if (targetDependencyObject == null || targetDependencyProperty == null) return this;

        // delegate real work to subclass
        return CreateBindingExpression(targetDependencyObject, targetDependencyProperty);
    }


    internal abstract BindingExpressionBase CreateBindingExpressionOverride(DependencyObject targetObject,
        DependencyProperty targetProperty, BindingExpressionBase owner);

    internal bool TestFlag(BindingFlags flag)
    {
        return (Flags & flag) != 0;
    }

    internal void SetFlag(BindingFlags flag)
    {
        Flags |= flag;
    }

    internal void ClearFlag(BindingFlags flag)
    {
        Flags &= ~flag;
    }

    internal void ChangeFlag(BindingFlags flag, bool value)
    {
        if (value)
            Flags |= flag;
        else
            Flags &= ~flag;
    }

    internal BindingFlags GetFlagsWithinMask(BindingFlags mask)
    {
        return Flags & mask;
    }

    internal void ChangeFlagsWithinMask(BindingFlags mask, BindingFlags flags)
    {
        Flags = (Flags & ~mask) | (flags & mask);
    }

    internal static BindingFlags FlagsFrom(BindingMode bindingMode)
    {
        return bindingMode switch
        {
            BindingMode.OneWay => BindingFlags.OneWay,
            BindingMode.TwoWay => BindingFlags.TwoWay,
            BindingMode.OneWayToSource => BindingFlags.OneWayToSource,
            BindingMode.OneTime => BindingFlags.OneTime,
            BindingMode.Default => BindingFlags.PropDefault,
            _ => BindingFlags.IllegalInput
        };
    }

    internal static BindingFlags FlagsFrom(UpdateSourceTrigger updateSourceTrigger)
    {
        return updateSourceTrigger switch
        {
            UpdateSourceTrigger.Default => BindingFlags.UpdateDefault,
            UpdateSourceTrigger.PropertyChanged => BindingFlags.UpdateOnPropertyChanged,
            UpdateSourceTrigger.LostFocus => BindingFlags.UpdateOnLostFocus,
            UpdateSourceTrigger.Explicit => BindingFlags.UpdateExplicitly,
            _ => BindingFlags.IllegalInput
        };
    }


    internal BindingExpressionBase CreateBindingExpression(DependencyObject targetObject,
        DependencyProperty targetProperty)
    {
        _isSealed = true;
        return CreateBindingExpressionOverride(targetObject, targetProperty, null);
    }

    internal BindingExpressionBase CreateBindingExpression(DependencyObject targetObject,
        DependencyProperty targetProperty, BindingExpressionBase owner)
    {
        _isSealed = true;
        return CreateBindingExpressionOverride(targetObject, targetProperty, owner);
    }

    // Throw if the binding is sealed.
    internal void CheckSealed()
    {
        if (_isSealed)
            throw new InvalidOperationException(SR.ChangeSealedBinding);
    }

    // Return one of the special ValidationRules
    internal ValidationRule GetValidationRule(Type type)
    {
        if (TestFlag(BindingFlags.ValidatesOnExceptions) && type == typeof(ExceptionValidationRule))
            return ExceptionValidationRule.Instance;

        if (TestFlag(BindingFlags.ValidatesOnDataErrors) && type == typeof(DataErrorValidationRule))
            return DataErrorValidationRule.Instance;

        if (TestFlag(BindingFlags.ValidatesOnNotifyDataErrors) && type == typeof(NotifyDataErrorValidationRule))
            return NotifyDataErrorValidationRule.Instance;

        return LookupValidationRule(type);
    }

    internal virtual ValidationRule LookupValidationRule(Type type)
    {
        return null;
    }

    internal static ValidationRule LookupValidationRule(Type type, Collection<ValidationRule> collection)
    {
        if (collection == null)
            return null;

        for (var i = 0; i < collection.Count; ++i)
            if (type.IsInstanceOfType(collection[i]))
                return collection[i];

        return null;
    }

    // return a copy of the current binding, but with the given mode
    internal BindingBase Clone(BindingMode mode)
    {
        var clone = CreateClone();
        InitializeClone(clone, mode);
        return clone;
    }

    // initialize a clone
    internal virtual void InitializeClone(BindingBase clone, BindingMode mode)
    {
        clone.Flags = Flags;
        CopyValue(Feature.FallbackValue, clone);
        clone._isSealed = _isSealed;
        CopyValue(Feature.StringFormat, clone);
        CopyValue(Feature.TargetNullValue, clone);
        CopyValue(Feature.BindingGroupName, clone);

        clone.ChangeFlagsWithinMask(BindingFlags.PropagationMask, FlagsFrom(mode));
    }

    internal abstract BindingBase CreateClone();

    internal bool HasValue(Feature id)
    {
        return _values.HasValue((int)id);
    }

    internal object GetValue(Feature id, object defaultValue)
    {
        return _values.GetValue((int)id, defaultValue);
    }

    internal void SetValue(Feature id, object value)
    {
        _values.SetValue((int)id, value);
    }

    internal void SetValue(Feature id, object value, object defaultValue)
    {
        if (Equals(value, defaultValue)) _values.ClearValue((int)id);
        else _values.SetValue((int)id, value);
    }

    internal void ClearValue(Feature id)
    {
        _values.ClearValue((int)id);
    }

    internal void CopyValue(Feature id, BindingBase clone)
    {
        if (HasValue(id)) clone.SetValue(id, GetValue(id, null));
    }


    [Flags]
    internal enum BindingFlags : uint
    {
        OneWay = BindingExpressionBase.BindingFlags.OneWay,
        TwoWay = BindingExpressionBase.BindingFlags.TwoWay,
        OneWayToSource = BindingExpressionBase.BindingFlags.OneWayToSource,
        OneTime = BindingExpressionBase.BindingFlags.OneTime,
        PropDefault = BindingExpressionBase.BindingFlags.PropDefault,

        NotifyOnTargetUpdated = BindingExpressionBase.BindingFlags.NotifyOnTargetUpdated,
        NotifyOnSourceUpdated = BindingExpressionBase.BindingFlags.NotifyOnSourceUpdated,
        NotifyOnValidationError = BindingExpressionBase.BindingFlags.NotifyOnValidationError,

        UpdateDefault = BindingExpressionBase.BindingFlags.UpdateDefault,
        UpdateOnPropertyChanged = BindingExpressionBase.BindingFlags.UpdateOnPropertyChanged,
        UpdateOnLostFocus = BindingExpressionBase.BindingFlags.UpdateOnLostFocus,
        UpdateExplicitly = BindingExpressionBase.BindingFlags.UpdateExplicitly,

        PathGeneratedInternally = BindingExpressionBase.BindingFlags.PathGeneratedInternally,

        ValidatesOnExceptions = BindingExpressionBase.BindingFlags.ValidatesOnExceptions,
        ValidatesOnDataErrors = BindingExpressionBase.BindingFlags.ValidatesOnDataErrors,
        ValidatesOnNotifyDataErrors = BindingExpressionBase.BindingFlags.ValidatesOnNotifyDataErrors,

        PropagationMask = OneWay | TwoWay | OneWayToSource | OneTime | PropDefault,

        UpdateMask = UpdateDefault | UpdateOnPropertyChanged | UpdateOnLostFocus | UpdateExplicitly,

        Default = BindingExpressionBase.BindingFlags.Default | ValidatesOnNotifyDataErrors,

        IllegalInput = BindingExpressionBase.BindingFlags.IllegalInput
    }


    internal enum Feature
    {
        // BindingBase
        FallbackValue,
        StringFormat,
        TargetNullValue,
        BindingGroupName,
        Delay,

        // Binding
        XPath,
        Culture,
        AsyncState,
        ObjectSource,
        RelativeSource,
        ElementSource,
        Converter,
        ConverterParameter,
        ValidationRules,
        ExceptionFilterCallback,
        AttachedPropertiesInPath,

        // MultiBinding

        // PriorityBinding

        // Sentinel, for error checking.   Must be last.
        LastFeatureId
    }
}