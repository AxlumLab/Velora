// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

[XamlSetMarkupExtensionAttribute("ReceiveMarkupExtension")]
[XamlSetTypeConverterAttribute("ReceiveTypeConverter")]
public sealed class Condition : ISupportInitialize
{
    private BindingBase _binding;
    private CultureInfo _cultureInfoForTypeConverter;

    private DependencyProperty _property;


    private bool _sealed;
    private ITypeDescriptorContext _serviceProvider;
    private string _sourceName;
    private object _unresolvedProperty;
    private object _unresolvedValue;
    private object _value = DependencyProperty.UnsetValue;

    public Condition()
    {
        _property = null;
        _binding = null;
    }

    public Condition(DependencyProperty conditionProperty, object conditionValue) :
        this(conditionProperty, conditionValue, null)
    {
        // Call Forwarded
    }

    public Condition(DependencyProperty conditionProperty, object conditionValue, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(conditionProperty);

        if (!conditionProperty.IsValidValue(conditionValue))
            throw new ArgumentException(SR.Format(SR.InvalidPropertyValue, conditionValue, conditionProperty.Name));

        _property = conditionProperty;
        Value = conditionValue;
        _sourceName = sourceName;
    }

    public Condition(BindingBase binding, object conditionValue)
    {
        ArgumentNullException.ThrowIfNull(binding);

        Binding = binding;
        Value = conditionValue;
    }

    [Ambient]
    [DefaultValue(null)]
    public DependencyProperty Property
    {
        get => _property;
        set
        {
            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Condition"));

            if (_binding != null) throw new InvalidOperationException(SR.ConditionCannotUseBothPropertyAndBinding);

            _property = value;
        }
    }

    [DefaultValue(null)]
    public BindingBase Binding
    {
        get => _binding;
        set
        {
            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Condition"));

            if (_property != null) throw new InvalidOperationException(SR.ConditionCannotUseBothPropertyAndBinding);

            _binding = value;
        }
    }

    [TypeConverter(typeof(SetterTriggerConditionValueConverter))]
    public object Value
    {
        get => _value;
        set
        {
            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Condition"));

            if (value is MarkupExtension)
                throw new ArgumentException(SR.Format(SR.ConditionValueOfMarkupExtensionNotSupported,
                    value.GetType().Name));

            if (value is Expression) throw new ArgumentException(SR.ConditionValueOfExpressionNotSupported);

            _value = value;
        }
    }

    [DefaultValue(null)]
    public string SourceName
    {
        get => _sourceName;
        set
        {
            if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Condition"));

            _sourceName = value;
        }
    }


    void ISupportInitialize.BeginInit()
    {
    }

    void ISupportInitialize.EndInit()
    {
        // Resolve all properties here
        if (_unresolvedProperty != null)
            try
            {
                Property = DependencyPropertyConverter.ResolveProperty(_serviceProvider,
                    SourceName, _unresolvedProperty);
            }
            finally
            {
                _unresolvedProperty = null;
            }

        if (_unresolvedValue != null)
            try
            {
                Value = SetterTriggerConditionValueConverter.ResolveValue(_serviceProvider,
                    Property, _cultureInfoForTypeConverter, _unresolvedValue);
            }
            finally
            {
                _unresolvedValue = null;
            }

        _serviceProvider = null;
        _cultureInfoForTypeConverter = null;
    }

    internal void Seal(ValueLookupType type)
    {
        if (_sealed) return;

        _sealed = true;

        // Ensure valid condition
        if (_property != null && _binding != null)
            throw new InvalidOperationException(SR.ConditionCannotUseBothPropertyAndBinding);

        switch (type)
        {
            case ValueLookupType.Trigger:
            case ValueLookupType.PropertyTriggerResource:
                if (_property == null)
                    throw new InvalidOperationException(SR.Format(SR.NullPropertyIllegal, "Property"));

                if (!_property.IsValidValue(_value))
                    throw new InvalidOperationException(SR.Format(SR.InvalidPropertyValue, _value, _property.Name));
                break;

            case ValueLookupType.DataTrigger:
            case ValueLookupType.DataTriggerResource:
                if (_binding == null) throw new InvalidOperationException(SR.Format(SR.NullPropertyIllegal, "Binding"));
                break;

            default:
                throw new InvalidOperationException(SR.Format(SR.UnexpectedValueTypeForCondition, type));
        }

        // Freeze the condition value
        StyleHelper.SealIfSealable(_value);
    }


    public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetObject);
        ArgumentNullException.ThrowIfNull(eventArgs);

        if (targetObject is Condition condition && eventArgs.Member.Name == "Binding" &&
            eventArgs.MarkupExtension is BindingBase)
        {
            condition.Binding = eventArgs.MarkupExtension as BindingBase;

            eventArgs.Handled = true;
        }
    }

    public static void ReceiveTypeConverter(object targetObject, XamlSetTypeConverterEventArgs eventArgs)
    {
        if (targetObject is not Condition condition) throw new ArgumentNullException(nameof(targetObject));
        ArgumentNullException.ThrowIfNull(eventArgs);

        if (eventArgs.Member.Name == "Property")
        {
            condition._unresolvedProperty = eventArgs.Value;
            condition._serviceProvider = eventArgs.ServiceProvider;
            condition._cultureInfoForTypeConverter = eventArgs.CultureInfo;

            eventArgs.Handled = true;
        }
        else if (eventArgs.Member.Name == "Value")
        {
            condition._unresolvedValue = eventArgs.Value;
            condition._serviceProvider = eventArgs.ServiceProvider;
            condition._cultureInfoForTypeConverter = eventArgs.CultureInfo;

            eventArgs.Handled = true;
        }
    }
}