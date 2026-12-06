// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Baml2006;

internal class TypeConverterMarkupExtension : MarkupExtension
{
    private readonly TypeConverter _converter;
    private readonly object _value;

    public TypeConverterMarkupExtension(TypeConverter converter, object value)
    {
        _converter = converter;
        _value = value;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return _converter.ConvertFrom(new TypeConverterContext(serviceProvider), CultureInfo.InvariantCulture, _value);
    }

    private class TypeConverterContext : ITypeDescriptorContext
    {
        private readonly IServiceProvider _serviceProvider;

        public TypeConverterContext(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        object IServiceProvider.GetService(Type serviceType)
        {
            return _serviceProvider.GetService(serviceType);
        }

        // ITypeDescriptorContext derives from IServiceProvider.
        void ITypeDescriptorContext.OnComponentChanged()
        {
        }

        bool ITypeDescriptorContext.OnComponentChanging()
        {
            return false;
        }

        IContainer ITypeDescriptorContext.Container => null;

        object ITypeDescriptorContext.Instance => null;

        PropertyDescriptor ITypeDescriptorContext.PropertyDescriptor => null;
    }
}