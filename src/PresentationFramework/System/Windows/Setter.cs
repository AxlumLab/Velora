// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

[XamlSetMarkupExtensionAttribute("ReceiveMarkupExtension")]
[XamlSetTypeConverterAttribute("ReceiveTypeConverter")]
public class Setter : SetterBase, ISupportInitialize
{
    private CultureInfo _cultureInfoForTypeConverter;


    private DependencyProperty _property;
    private ITypeDescriptorContext _serviceProvider;
    private string _target;
    private object _unresolvedProperty;
    private object _unresolvedValue;

    public Setter()
    {
    }

    public Setter(DependencyProperty property, object value)
    {
        Initialize(property, value, null);
    }

    public Setter(DependencyProperty property, object value, string targetName)
    {
        Initialize(property, value, targetName);
    }

    [Ambient]
    [DefaultValue(null)]
    [Localizability(LocalizationCategory.None, Modifiability = Modifiability.Unmodifiable,
        Readability = Readability.Unreadable)] // Not localizable by-default
    public DependencyProperty Property
    {
        get => _property;
        set
        {
            CheckValidProperty(value);
            CheckSealed();
            _property = value;
        }
    }

    [DependsOn("Property")]
    [DependsOn("TargetName")]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)] // Not localizable by-default
    [TypeConverter(typeof(SetterTriggerConditionValueConverter))]
    public object Value
    {
        get
        {
            // Inflate the deferred reference if the _value is one of those.
            if (ValueInternal is DeferredReference deferredReference)
                ValueInternal = deferredReference.GetValue(BaseValueSourceInternal.Unknown);

            return ValueInternal;
        }

        set
        {
            if (value == DependencyProperty.UnsetValue) throw new ArgumentException(SR.SetterValueCannotBeUnset);

            CheckSealed();

            // No Expression support
            if (value is Expression) throw new ArgumentException(SR.StyleValueOfExpressionNotSupported);


            ValueInternal = value;
        }
    }

    internal object ValueInternal { get; private set; } = DependencyProperty.UnsetValue;

    [DefaultValue(null)]
    [Ambient]
    public string TargetName
    {
        get => _target;
        set
        {
            // Setting to null is allowed, to clear out value.
            CheckSealed();
            _target = value;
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
                    TargetName, _unresolvedProperty);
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

    private void Initialize(DependencyProperty property, object value, string target)
    {
        if (value == DependencyProperty.UnsetValue) throw new ArgumentException(SR.SetterValueCannotBeUnset);

        CheckValidProperty(property);

        // No null check for target since null is a valid value.

        _property = property;
        ValueInternal = value;
        _target = target;
    }

    private void CheckValidProperty(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (property.ReadOnly)
            // Read-only properties will not be consulting Style/Template/Trigger Setter for value.
            //  Rather than silently do nothing, throw error.
            throw new ArgumentException(SR.Format(SR.ReadOnlyPropertyNotAllowed, property.Name, GetType().Name));
        if (property == FrameworkElement.NameProperty)
            throw new InvalidOperationException(SR.Format(SR.CannotHavePropertyInStyle,
                FrameworkElement.NameProperty.Name));
    }

    internal override void Seal()
    {
        // Do the validation that can't be done until we know all of the property
        // values.

        var dp = Property;
        var value = ValueInternal;

        if (dp == null) throw new ArgumentException(SR.Format(SR.NullPropertyIllegal, "Setter.Property"));

        if (string.IsNullOrEmpty(TargetName))
            // Setter on container is not allowed to affect the StyleProperty.
            if (dp == FrameworkElement.StyleProperty)
                throw new ArgumentException(SR.StylePropertyInStyleNotAllowed);

        // Value needs to be valid for the DP, or a deferred reference, or one of the supported
        // markup extensions.

        if (!dp.IsValidValue(value))
        {
            // The only markup extensions supported by styles is resources and bindings.
            if (value is MarkupExtension)
            {
                if (value is not DynamicResourceExtension and not BindingBase)
                    throw new ArgumentException(SR.Format(SR.SetterValueOfMarkupExtensionNotSupported,
                        value.GetType().Name));
            }

            else if (value is not DeferredReference)
            {
                throw new ArgumentException(SR.Format(SR.InvalidSetterValue, value, dp.OwnerType, dp.Name));
            }
        }

        // Freeze the value for the setter
        StyleHelper.SealIfSealable(ValueInternal);

        base.Seal();
    }

    public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetObject);
        ArgumentNullException.ThrowIfNull(eventArgs);


        if (targetObject is not Setter setter || eventArgs.Member.Name != "Value") return;

        var me = eventArgs.MarkupExtension;

        if (me is StaticResourceExtension)
        {
            var sr = me as StaticResourceExtension;
            setter.Value = sr.ProvideValueInternal(eventArgs.ServiceProvider, true /*allowDeferedReference*/);
            eventArgs.Handled = true;
        }
        else if (me is DynamicResourceExtension or BindingBase)
        {
            setter.Value = me;
            eventArgs.Handled = true;
        }
    }

    public static void ReceiveTypeConverter(object targetObject, XamlSetTypeConverterEventArgs eventArgs)
    {
        if (targetObject is not Setter setter) throw new ArgumentNullException(nameof(targetObject));
        ArgumentNullException.ThrowIfNull(eventArgs);

        if (eventArgs.Member.Name == "Property")
        {
            setter._unresolvedProperty = eventArgs.Value;
            setter._serviceProvider = eventArgs.ServiceProvider;
            setter._cultureInfoForTypeConverter = eventArgs.CultureInfo;

            eventArgs.Handled = true;
        }
        else if (eventArgs.Member.Name == "Value")
        {
            setter._unresolvedValue = eventArgs.Value;
            setter._serviceProvider = eventArgs.ServiceProvider;
            setter._cultureInfoForTypeConverter = eventArgs.CultureInfo;

            eventArgs.Handled = true;
        }
    }
}