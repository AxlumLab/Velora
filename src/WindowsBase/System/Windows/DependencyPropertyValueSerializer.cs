// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Contents:  ValueSerializer for DependencyProperty

using System.Windows.Markup;

namespace System.Windows;

internal class DependencyPropertyValueSerializer : ValueSerializer
{
    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        return GetSerializerFor(typeof(Type), context) != null;
    }

    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return GetSerializerFor(typeof(Type), context) != null;
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is DependencyProperty property)
        {
            var typeSerializer = GetSerializerFor(typeof(Type), context);
            if (typeSerializer != null)
                return typeSerializer.ConvertToString(property.OwnerType, context) + "." + property.Name;
        }

        throw GetConvertToException(value, typeof(string));
    }

    public override IEnumerable<Type> TypeReferences(object value, IValueSerializerContext context)
    {
        if (value is DependencyProperty property) return new[] { property.OwnerType };

        return base.TypeReferences(value, context);
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        var typeSerializer = GetSerializerFor(typeof(Type), context);
        if (typeSerializer != null)
        {
            var dotIndex = value.IndexOf('.');
            if (dotIndex >= 0)
            {
                var typeName = value[..(dotIndex - 1)];
                var ownerType = typeSerializer.ConvertFromString(typeName, context) as Type;
                if (ownerType != null) return DependencyProperty.FromName(typeName, ownerType);
            }
        }

        throw GetConvertFromException(value);
    }
}