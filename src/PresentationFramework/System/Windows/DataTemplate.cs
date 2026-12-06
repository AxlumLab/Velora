// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: DataTemplate describes how to display a single data item.
//
// Specs:       http://avalon/coreui/Specs%20%20Property%20Engine/Styling%20Revisited.doc
//

using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Markup;

namespace System.Windows;

[DictionaryKeyProperty("DataTemplateKey")]
public class DataTemplate : FrameworkTemplate
{
    private object _dataType;
    private TriggerCollection _triggers;


    public DataTemplate()
    {
    }

    public DataTemplate(object dataType)
    {
        var ex = TemplateKey.ValidateDataType(dataType, "dataType");
        if (ex != null)
            throw ex;

        _dataType = dataType;
    }


    [DefaultValue(null)]
    [Ambient]
    public object DataType
    {
        get => _dataType;
        set
        {
            var ex = TemplateKey.ValidateDataType(value, "value");
            if (ex != null)
                throw ex;

            CheckSealed();
            _dataType = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [DependsOn("VisualTree")]
    [DependsOn("Template")]
    public TriggerCollection Triggers
    {
        get
        {
            if (_triggers == null)
            {
                _triggers = new TriggerCollection();

                // If the template has been sealed prior to this the newly
                // created TriggerCollection also needs to be sealed
                if (IsSealed) _triggers.Seal();
            }

            return _triggers;
        }
    }

    public object DataTemplateKey => DataType != null ? new DataTemplateKey(DataType) : null;


    //
    //  TargetType for DataTemplate. This is override is
    //  so FrameworkTemplate can see this property.
    //
    internal override Type TargetTypeInternal => DefaultTargetType;

    //
    //  DataType for DataTemplate. This is override is
    //  so FrameworkTemplate can see this property.
    //
    internal override object DataTypeInternal => DataType;

    //
    //  Collection of Triggers for a DataTemplate. This is
    //  override is so FrameworkTemplate can see this property.
    //
    internal override TriggerCollection TriggersInternal => Triggers;

    // Target type of DataTrigger is ContentPresenter
    internal static Type DefaultTargetType => typeof(ContentPresenter);

    // Subclasses must provide a way for the parser to directly set the
    // target type.  For DataTemplate, this is not allowed.
    internal override void SetTargetTypeInternal(Type targetType)
    {
        throw new InvalidOperationException(SR.TemplateNotTargetType);
    }


    protected override void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
        // Must have a non-null feTemplatedParent
        ArgumentNullException.ThrowIfNull(templatedParent);

        // A DataTemplate must be applied to a ContentPresenter
        if (templatedParent is not ContentPresenter)
            throw new ArgumentException(SR.Format(SR.TemplateTargetTypeMismatch, "ContentPresenter",
                templatedParent.GetType().Name));
    }
}