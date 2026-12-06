// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Xaml.Replacements;
using MS.Internal.Serialization;
using TypeConverterHelper = System.Xaml.TypeConverterHelper;

namespace System.Windows.Markup;

[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public abstract class ValueSerializer
{
    private static readonly object s_valueSerializersLock = new();
    private static Hashtable s_valueSerializers = new();

    static ValueSerializer()
    {
        TypeDescriptor.Refreshed += TypeDescriptorRefreshed;
    }

    public virtual bool CanConvertToString(object? value, IValueSerializerContext? context)
    {
        return false;
    }

    public virtual bool CanConvertFromString(string? value, IValueSerializerContext? context)
    {
        return false;
    }

    public virtual string? ConvertToString(object? value, IValueSerializerContext? context)
    {
        throw GetConvertToException(value, typeof(string));
    }

    public virtual object? ConvertFromString(string value, IValueSerializerContext? context)
    {
        throw GetConvertFromException(value);
    }

    public virtual IEnumerable<Type> TypeReferences(object? value, IValueSerializerContext? context)
    {
        return Array.Empty<Type>();
    }

    public static ValueSerializer? GetSerializerFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        var value = s_valueSerializers[type];
        if (value is not null)
            // This uses s_valueSerializersLock's instance as a sentinal for null  (as opposed to not attempted yet).
            return value == s_valueSerializersLock ? null : value as ValueSerializer;

        var attributes = TypeDescriptor.GetAttributes(type);
        ValueSerializer? result = null;

        if (attributes[typeof(ValueSerializerAttribute)] is ValueSerializerAttribute attribute)
            result = (ValueSerializer?)Activator.CreateInstance(attribute.ValueSerializerType);

        if (result is null)
        {
            if (type == typeof(string))
            {
                result = new StringValueSerializer();
            }
            else
            {
                // Try to use the type converter
                var converter = TypeConverterHelper.GetTypeConverter(type);

                // DateTime is a special-case. We can't use the DateTimeConverter, because it doesn't
                // support anything other than user culture and invariant culture, and we need to specify
                // en-us culture.
                if (converter.GetType() == typeof(DateTimeConverter2))
                    result = new DateTimeValueSerializer();
                else if (converter.CanConvertTo(typeof(string)) && converter.CanConvertFrom(typeof(string)) &&
                         converter is not ReferenceConverter)
                    result = new TypeConverterValueSerializer(converter);
            }
        }

        lock (s_valueSerializersLock)
        {
            // This uses s_valueSerializersLock's instance as a sentinal for null (as opposed to not attempted yet).
            s_valueSerializers[type] = result ?? s_valueSerializersLock;
        }

        return result;
    }

    public static ValueSerializer? GetSerializerFor(PropertyDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        if (descriptor.Attributes[typeof(ValueSerializerAttribute)] is ValueSerializerAttribute serializerAttribute)
            return (ValueSerializer?)Activator.CreateInstance(serializerAttribute.ValueSerializerType);

        var result = GetSerializerFor(descriptor.PropertyType);
        if (result is null or TypeConverterValueSerializer)
        {
            var converter = descriptor.Converter;
            if (converter is not null && converter.CanConvertTo(typeof(string)) &&
                converter.CanConvertFrom(typeof(string)) &&
                converter is not ReferenceConverter)
                result = new TypeConverterValueSerializer(converter);
        }

        return result;
    }

    public static ValueSerializer? GetSerializerFor(Type type, IValueSerializerContext? context)
    {
        if (context is not null)
        {
            var result = context.GetValueSerializerFor(type);
            if (result is not null) return result;
        }

        return GetSerializerFor(type);
    }

    public static ValueSerializer? GetSerializerFor(PropertyDescriptor descriptor, IValueSerializerContext? context)
    {
        if (context is not null)
        {
            var result = context.GetValueSerializerFor(descriptor);
            if (result is not null) return result;
        }

        return GetSerializerFor(descriptor);
    }

    protected Exception GetConvertToException(object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        string? text;
        if (value is null)
            text = SR.ToStringNull;
        else
            text = value.GetType().FullName;

        return new NotSupportedException(SR.Format(SR.ConvertToException, GetType().Name, text,
            destinationType.FullName));
    }

    protected Exception GetConvertFromException(object? value)
    {
        string? text;
        if (value is null)
            text = SR.ToStringNull;
        else
            text = value.GetType().FullName;

        return new NotSupportedException(SR.Format(SR.ConvertFromException, GetType().Name, text));
    }

    private static void TypeDescriptorRefreshed(RefreshEventArgs args)
    {
        s_valueSerializers = new Hashtable();
    }
}