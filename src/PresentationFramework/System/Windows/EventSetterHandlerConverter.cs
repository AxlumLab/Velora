// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Globalization;
using System.Xaml;

namespace System.Windows.Markup;

public sealed class EventSetterHandlerConverter : TypeConverter
{
    private static Type s_ServiceProviderContextType;

    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        // We can only convert from a string and that too only if we have all the contextual information
        // Note: Sometimes even the serializer calls CanConvertFrom in order
        // to determine if it is a valid converter to use for serialization.
        if (sourceType == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        ArgumentNullException.ThrowIfNull(typeDescriptorContext);
        ArgumentNullException.ThrowIfNull(source);
        if (s_ServiceProviderContextType == null)
        {
            // get typeof(MS.Internal.Xaml.ServiceProviderContext) via reflection
            var a = typeof(IRootObjectProvider).Assembly;
            s_ServiceProviderContextType = a.GetType("MS.Internal.Xaml.ServiceProviderContext");
        }

        if (typeDescriptorContext.GetType() != s_ServiceProviderContextType)
            // if the caller is not the XAML parser, don't answer.   This avoids
            // returning an arbitrary delegate to a (possibly malicious) caller.
            throw new ArgumentException(SR.TextRange_InvalidParameterValue, nameof(typeDescriptorContext));
        if (typeDescriptorContext.GetService(typeof(IRootObjectProvider)) is IRootObjectProvider rootProvider &&
            source is string)
            if (typeDescriptorContext.GetService(typeof(IProvideValueTarget)) is IProvideValueTarget ipvt)
                if (ipvt.TargetObject is EventSetter setter && source is string handlerName)
                {
                    handlerName = handlerName.Trim();
                    return Delegate.CreateDelegate(setter.Event.HandlerType, rootProvider.RootObject, handlerName);
                }

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        throw GetConvertToException(value, destinationType);
    }
}