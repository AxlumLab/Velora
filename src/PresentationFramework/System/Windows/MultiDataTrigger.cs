// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Defines MultiDataTrigger object, akin to MultiTrigger except it
//              gets values from data.
//

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows;

[ContentProperty("Setters")]
public sealed class MultiDataTrigger : TriggerBase, IAddChild
{
    private readonly ConditionCollection _conditions = new();
    private SetterBaseCollection _setters;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ConditionCollection Conditions
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _conditions;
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

    internal override void Seal()
    {
        if (IsSealed) return;

        // Process the _setters collection: Copy values into PropertyValueList and seal the Setter objects.
        ProcessSettersCollection(_setters);

        if (_conditions.Count > 0)
            // Seal conditions
            _conditions.Seal(ValueLookupType.DataTrigger);

        // Build conditions array from collection
        TriggerConditions = new TriggerCondition[_conditions.Count];

        for (var i = 0; i < TriggerConditions.Length; ++i)
        {
            if (_conditions[i].SourceName != null && _conditions[i].SourceName.Length > 0)
                throw new InvalidOperationException(SR.SourceNameNotSupportedForDataTriggers);

            TriggerConditions[i] = new TriggerCondition(
                _conditions[i].Binding,
                LogicalOp.Equals,
                _conditions[i].Value);
        }

        // Set conditions array for all property triggers
        for (var i = 0; i < PropertyValues.Count; ++i)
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
        var retVal = TriggerConditions.Length > 0;

        for (var i = 0; retVal && i < TriggerConditions.Length; i++)
            retVal = TriggerConditions[i]
                .ConvertAndMatch(StyleHelper.GetDataTriggerValue(dataField, container, TriggerConditions[i].Binding));

        return retVal;
    }
}