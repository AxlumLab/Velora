// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Class for Xaml markup extension for TemplateBinds that
*  can be set on the nodes of the Template VisualTree.
*
*
\***************************************************************************/

using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

[TypeConverter(typeof(TemplateBindingExtensionConverter))]
[MarkupExtensionReturnType(typeof(object))]
public class TemplateBindingExtension : MarkupExtension
{
    private IValueConverter _converter;

    private DependencyProperty _property;

    public TemplateBindingExtension()
    {
    }

    public TemplateBindingExtension(
        DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        _property = property;
    }

    [ConstructorArgument("property")]
    public DependencyProperty Property
    {
        get => _property;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _property = value;
        }
    }

    [DefaultValue(null)]
    public IValueConverter Converter
    {
        get => _converter;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _converter = value;
        }
    }

    [DefaultValue(null)] public object ConverterParameter { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (Property == null) throw new InvalidOperationException(SR.MarkupExtensionProperty);

        return new TemplateBindingExpression(this);
    }
}