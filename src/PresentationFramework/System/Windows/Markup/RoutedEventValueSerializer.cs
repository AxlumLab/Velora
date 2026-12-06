// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Contents:  Value serializer for the RoutedEvent class
//

using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

internal class RoutedEventValueSerializer : ValueSerializer
{
    private static readonly Dictionary<Type, Type> initializedTypes = new();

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
        if (value is RoutedEvent routedEvent)
        {
            var typeSerializer = GetSerializerFor(typeof(Type), context);
            if (typeSerializer != null)
                return $"{typeSerializer.ConvertToString(routedEvent.OwnerType, context)}.{routedEvent.Name}";
        }

        return base.ConvertToString(value, context);
    }

    private static void ForceTypeConstructors(Type currentType)
    {
        // Force load the Statics by walking up the hierarchy and running class constructors
        while (currentType != null && !initializedTypes.ContainsKey(currentType))
        {
            RuntimeHelpers.RunClassConstructor(currentType.TypeHandle);
            initializedTypes[currentType] = currentType;
            currentType = currentType.BaseType;
        }
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        var typeSerializer = GetSerializerFor(typeof(Type), context);
        if (typeSerializer != null)
        {
            var index = value.IndexOf('.');
            if (index > 0)
            {
                var type = typeSerializer.ConvertFromString(value[..index], context) as Type;
                var name = value[(index + 1)..].Trim();
                ForceTypeConstructors(type);
                return EventManager.GetRoutedEventFromName(name, type);
            }
        }

        return base.ConvertFromString(value, context);
    }
}