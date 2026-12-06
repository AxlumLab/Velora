// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Defines DataTrigger object, akin to Trigger except it
//              gets values from data.
//

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

[ContentProperty("Setters")]
[XamlSetMarkupExtensionAttribute("ReceiveMarkupExtension")]
public class DataTrigger : TriggerBase, IAddChild
{
    private BindingBase _binding;
    private SetterBaseCollection _setters;
    private object _value = DependencyProperty.UnsetValue;

    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)] // Not localizable by-default
    public BindingBase Binding
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _binding;
        }
        set
        {
            // Verify Context Access
            VerifyAccess();

            if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "DataTrigger"));

            _binding = value;
        }
    }

    [DependsOn("Binding")]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)] // Not localizable by-default
    public object Value
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _value;
        }
        set
        {
            // Verify Context Access
            VerifyAccess();

            if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "DataTrigger"));

            if (value is MarkupExtension)
                throw new ArgumentException(SR.Format(SR.ConditionValueOfMarkupExtensionNotSupported,
                    value.GetType().Name));

            if (value is Expression) throw new ArgumentException(SR.ConditionValueOfExpressionNotSupported);

            _value = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public SetterBaseCollection Setters
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            _setters ??= new SetterBaseCollection();
            return _setters;
        }
    }

    void IAddChild.AddChild(object value)
    {
        // Verify Context Access
        VerifyAccess();

        Setters.Add(Trigger.CheckChildIsSetter(value));
    }

    void IAddChild.AddText(string text)
    {
        // Verify Context Access
        VerifyAccess();

        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    internal sealed override void Seal()
    {
        if (IsSealed) return;

        // Process the _setters collection: Copy values into PropertyValueList and seal the Setter objects.
        ProcessSettersCollection(_setters);

        // Freeze the value for the trigger
        StyleHelper.SealIfSealable(_value);

        // Build conditions array from collection
        TriggerConditions =
        [
            new TriggerCondition(
                _binding,
                LogicalOp.Equals,
                _value)
        ];

        // Set Condition for all data triggers
        for (var i = 0; i < PropertyValues.Count; i++)
        {
            var propertyValue = PropertyValues[i];

            propertyValue.Conditions = TriggerConditions;
            propertyValue.ValueType = propertyValue.ValueType switch
            {
                PropertyValueType.Trigger => PropertyValueType.DataTrigger,
                PropertyValueType.PropertyTriggerResource => PropertyValueType.DataTriggerResource,
                _ => throw new InvalidOperationException(SR.Format(SR.UnexpectedValueTypeForDataTrigger,
                    propertyValue.ValueType))
            };

            // Put back modified struct
            PropertyValues[i] = propertyValue;
        }

        base.Seal();
    }

    // evaluate the current state of the trigger
    internal override bool GetCurrentState(DependencyObject container, UncommonField<HybridDictionary[]> dataField)
    {
        Debug.Assert(TriggerConditions != null && TriggerConditions.Length == 1,
            "This method assumes there is exactly one TriggerCondition.");

        return TriggerConditions[0]
            .ConvertAndMatch(StyleHelper.GetDataTriggerValue(dataField, container, TriggerConditions[0].Binding));
    }

    public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetObject);
        ArgumentNullException.ThrowIfNull(eventArgs);

        if (targetObject is DataTrigger trigger && eventArgs.Member.Name == "Binding" &&
            eventArgs.MarkupExtension is BindingBase)
        {
            trigger.Binding = eventArgs.MarkupExtension as BindingBase;

            eventArgs.Handled = true;
        }
        else
        {
            eventArgs.CallBase();
        }
    }
}