// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows;

[ContentProperty("Setters")]
public sealed class MultiTrigger : TriggerBase, IAddChild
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
            _conditions.Seal(ValueLookupType.Trigger);

        // Build conditions array from collection
        TriggerConditions = new TriggerCondition[_conditions.Count];

        for (var i = 0; i < TriggerConditions.Length; i++)
            TriggerConditions[i] = new TriggerCondition(
                _conditions[i].Property,
                LogicalOp.Equals,
                _conditions[i].Value,
                _conditions[i].SourceName ?? StyleHelper.SelfName);

        // Set conditions array for all property triggers
        for (var i = 0; i < PropertyValues.Count; i++)
        {
            var propertyValue = PropertyValues[i];
            propertyValue.Conditions = TriggerConditions;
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
        {
            Debug.Assert(TriggerConditions[i].SourceChildIndex == 0,
                "This method was created to handle properties on the containing object, more work is needed to handle templated children too.");

            retVal = TriggerConditions[i].Match(container.GetValue(TriggerConditions[i].Property));
        }

        return retVal;
    }
}