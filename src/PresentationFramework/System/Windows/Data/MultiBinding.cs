// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines MultiBinding object, uses a collection of bindings together.
//
// Specs:       UIBinding.mht
//

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Markup;
using MS.Internal.Controls;
using MS.Internal.Data;
// Validation
// Validation

namespace System.Windows.Data;

[ContentProperty("Bindings")]
public class MultiBinding : BindingBase, IAddChild
{
    private readonly BindingCollection _bindingCollection;

    public MultiBinding()
    {
        _bindingCollection = new BindingCollection(this, OnBindingCollectionChanged);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<BindingBase> Bindings => _bindingCollection;

    [DefaultValue(BindingMode.Default)]
    public BindingMode Mode
    {
        get
        {
            switch (GetFlagsWithinMask(BindingFlags.PropagationMask))
            {
                case BindingFlags.OneWay: return BindingMode.OneWay;
                case BindingFlags.TwoWay: return BindingMode.TwoWay;
                case BindingFlags.OneWayToSource: return BindingMode.OneWayToSource;
                case BindingFlags.OneTime: return BindingMode.OneTime;
                case BindingFlags.PropDefault: return BindingMode.Default;
            }

            Debug.Fail("Unexpected BindingMode value");
            return 0;
        }
        set
        {
            CheckSealed();
            ChangeFlagsWithinMask(BindingFlags.PropagationMask, FlagsFrom(value));
        }
    }

    [DefaultValue(UpdateSourceTrigger.PropertyChanged)]
    public UpdateSourceTrigger UpdateSourceTrigger
    {
        get
        {
            switch (GetFlagsWithinMask(BindingFlags.UpdateMask))
            {
                case BindingFlags.UpdateOnPropertyChanged: return UpdateSourceTrigger.PropertyChanged;
                case BindingFlags.UpdateOnLostFocus: return UpdateSourceTrigger.LostFocus;
                case BindingFlags.UpdateExplicitly: return UpdateSourceTrigger.Explicit;
                case BindingFlags.UpdateDefault: return UpdateSourceTrigger.Default;
            }

            Debug.Fail("Unexpected UpdateSourceTrigger value");
            return 0;
        }
        set
        {
            CheckSealed();
            ChangeFlagsWithinMask(BindingFlags.UpdateMask, FlagsFrom(value));
        }
    }


    [DefaultValue(false)]
    public bool NotifyOnSourceUpdated
    {
        get => TestFlag(BindingFlags.NotifyOnSourceUpdated);
        set
        {
            var currentValue = TestFlag(BindingFlags.NotifyOnSourceUpdated);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.NotifyOnSourceUpdated, value);
            }
        }
    }


    [DefaultValue(false)]
    public bool NotifyOnTargetUpdated
    {
        get => TestFlag(BindingFlags.NotifyOnTargetUpdated);
        set
        {
            var currentValue = TestFlag(BindingFlags.NotifyOnTargetUpdated);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.NotifyOnTargetUpdated, value);
            }
        }
    }

    [DefaultValue(false)]
    public bool NotifyOnValidationError
    {
        get => TestFlag(BindingFlags.NotifyOnValidationError);
        set
        {
            var currentValue = TestFlag(BindingFlags.NotifyOnValidationError);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.NotifyOnValidationError, value);
            }
        }
    }

    [DefaultValue(null)]
    public IMultiValueConverter Converter
    {
        get => (IMultiValueConverter)GetValue(Feature.Converter, null);
        set
        {
            CheckSealed();
            SetValue(Feature.Converter, value, null);
        }
    }

    [DefaultValue(null)]
    public object ConverterParameter
    {
        get => GetValue(Feature.ConverterParameter, null);
        set
        {
            CheckSealed();
            SetValue(Feature.ConverterParameter, value, null);
        }
    }

    [DefaultValue(null)]
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo ConverterCulture
    {
        get => (CultureInfo)GetValue(Feature.Culture, null);
        set
        {
            CheckSealed();
            SetValue(Feature.Culture, value, null);
        }
    }

    public Collection<ValidationRule> ValidationRules
    {
        get
        {
            if (!HasValue(Feature.ValidationRules))
                SetValue(Feature.ValidationRules, new ValidationRuleCollection());

            return (ValidationRuleCollection)GetValue(Feature.ValidationRules, null);
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UpdateSourceExceptionFilterCallback UpdateSourceExceptionFilter
    {
        get => (UpdateSourceExceptionFilterCallback)GetValue(Feature.ExceptionFilterCallback, null);
        set => SetValue(Feature.ExceptionFilterCallback, value, null);
    }

    [DefaultValue(false)]
    public bool ValidatesOnExceptions
    {
        get => TestFlag(BindingFlags.ValidatesOnExceptions);
        set
        {
            var currentValue = TestFlag(BindingFlags.ValidatesOnExceptions);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.ValidatesOnExceptions, value);
            }
        }
    }

    [DefaultValue(false)]
    public bool ValidatesOnDataErrors
    {
        get => TestFlag(BindingFlags.ValidatesOnDataErrors);
        set
        {
            var currentValue = TestFlag(BindingFlags.ValidatesOnDataErrors);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.ValidatesOnDataErrors, value);
            }
        }
    }

    [DefaultValue(true)]
    public bool ValidatesOnNotifyDataErrors
    {
        get => TestFlag(BindingFlags.ValidatesOnNotifyDataErrors);
        set
        {
            var currentValue = TestFlag(BindingFlags.ValidatesOnNotifyDataErrors);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.ValidatesOnNotifyDataErrors, value);
            }
        }
    }


    // same as the public ValidationRules property, but
    // doesn't try to create an instance if there isn't one there
    internal override Collection<ValidationRule> ValidationRulesInternal =>
        (ValidationRuleCollection)GetValue(Feature.ValidationRules, null);

    internal override CultureInfo ConverterCultureInternal => ConverterCulture;

    internal override bool ValidatesOnNotifyDataErrorsInternal => ValidatesOnNotifyDataErrors;


    void IAddChild.AddChild(object value)
    {
        if (value is BindingBase binding)
            Bindings.Add(binding);
        else
            throw new ArgumentException(
                SR.Format(SR.ChildHasWrongType, GetType().Name, "BindingBase", value.GetType().FullName),
                nameof(value));
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBindings()
    {
        return Bindings != null && Bindings.Count > 0;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeValidationRules()
    {
        return HasValue(Feature.ValidationRules) && ValidationRules.Count > 0;
    }


    internal override BindingExpressionBase CreateBindingExpressionOverride(DependencyObject target,
        DependencyProperty dp, BindingExpressionBase owner)
    {
        if (Converter == null && string.IsNullOrEmpty(StringFormat))
            throw new InvalidOperationException(SR.MultiBindingHasNoConverter);

        for (var i = 0; i < Bindings.Count; ++i) CheckTrigger(Bindings[i]);

        return MultiBindingExpression.CreateBindingExpression(target, dp, this, owner);
    }

    internal override ValidationRule LookupValidationRule(Type type)
    {
        return LookupValidationRule(type, ValidationRulesInternal);
    }


    internal object DoFilterException(object bindExpr, Exception exception)
    {
        var callback = (UpdateSourceExceptionFilterCallback)GetValue(Feature.ExceptionFilterCallback, null);
        if (callback != null)
            return callback(bindExpr, exception);

        return exception;
    }

    internal static void CheckTrigger(BindingBase bb)
    {
        if (bb is Binding binding)
            if (binding.UpdateSourceTrigger is not UpdateSourceTrigger.PropertyChanged and
                not UpdateSourceTrigger.Default)
                throw new InvalidOperationException(SR.NoUpdateSourceTriggerForInnerBindingOfMultiBinding);
    }

    internal override BindingBase CreateClone()
    {
        return new MultiBinding();
    }

    internal override void InitializeClone(BindingBase baseClone, BindingMode mode)
    {
        var clone = (MultiBinding)baseClone;

        CopyValue(Feature.Converter, clone);
        CopyValue(Feature.ConverterParameter, clone);
        CopyValue(Feature.Culture, clone);
        CopyValue(Feature.ValidationRules, clone);
        CopyValue(Feature.ExceptionFilterCallback, clone);

        for (var i = 0; i < _bindingCollection.Count; ++i)
            clone._bindingCollection.Add(_bindingCollection[i].Clone(mode));

        base.InitializeClone(baseClone, mode);
    }


    private void OnBindingCollectionChanged()
    {
        CheckSealed();
    }
}