// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Windows.Markup;

//
//  Contents:  ValueSerializer for the ICommand interface
//

namespace System.Windows.Input;

internal class CommandValueSerializer : ValueSerializer
{
    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        if (context == null || context.GetValueSerializerFor(typeof(Type)) == null)
            return false;

        // Can only convert routed commands

        if (value is not RoutedCommand command || command.OwnerType == null) return false;

        if (CommandConverter.IsKnownType(command.OwnerType)) return true;

        var localName = $"{command.Name}Command";
        var ownerType = command.OwnerType;
        var typeName = ownerType.Name;

        // Get them from Properties
        var propertyInfo = ownerType.GetProperty(localName, BindingFlags.Public | BindingFlags.Static);
        if (propertyInfo != null)
            return true;

        // Get them from Fields (ScrollViewer.PageDownCommand is a static readonly field
        var fieldInfo = ownerType.GetField(localName, BindingFlags.Static | BindingFlags.Public);
        if (fieldInfo != null)
            return true;

        return false;
    }

    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value != null)
        {
            if (value is RoutedCommand command && null != command.OwnerType)
            {
                // Known Commands, so write shorter version
                if (CommandConverter.IsKnownType(command.OwnerType)) return command.Name;

                ValueSerializer typeSerializer = null;

                if (context == null)
                    throw new InvalidOperationException(SR.Format(SR.ValueSerializerContextUnavailable,
                        GetType().Name));

                // Get the ValueSerializer for the System.Type type
                typeSerializer = context.GetValueSerializerFor(typeof(Type));
                if (typeSerializer == null)
                    throw new InvalidOperationException(SR.Format(SR.TypeValueSerializerUnavailable, GetType().Name));

                return $"{typeSerializer.ConvertToString(command.OwnerType, context)}.{command.Name}Command";
            }
        }
        else
        {
            return string.Empty;
        }

        throw GetConvertToException(value, typeof(string));
    }

    public override IEnumerable<Type> TypeReferences(object value, IValueSerializerContext context)
    {
        if (value != null)
            if (value is RoutedCommand command)
                if (command.OwnerType != null && !CommandConverter.IsKnownType(command.OwnerType))
                    return new[] { command.OwnerType };

        return base.TypeReferences(value, context);
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (value != null)
        {
            if (value.Length != 0)
            {
                Type declaringType = null;
                string commandName;

                // Check for "ns:Class.Command" syntax.

                var dotIndex = value.IndexOf('.');
                if (dotIndex >= 0)
                {
                    // We have "ns:Class.Command" syntax.

                    // Find the type name in the form of "ns:Class".
                    var typeName = value[..dotIndex];

                    if (context == null)
                        throw new InvalidOperationException(SR.Format(SR.ValueSerializerContextUnavailable,
                            GetType().Name));

                    // Get the ValueSerializer for the System.Type type
                    var typeSerializer = context.GetValueSerializerFor(typeof(Type));
                    if (typeSerializer == null)
                        throw new InvalidOperationException(
                            SR.Format(SR.TypeValueSerializerUnavailable, GetType().Name));


                    // Use the TypeValueSerializer to parse the "ns:Class" into a System.Type.
                    declaringType = typeSerializer.ConvertFromString(typeName, context) as Type;

                    // Strip out the "Command" part of "ns:Class.Command".
                    commandName = value[(dotIndex + 1)..].Trim();
                }
                else
                {
                    // Assume the known commands
                    commandName = value.Trim();
                }

                // Find the command given the declaring type & name (this is shared with CommandConverter)
                var command = CommandConverter.ConvertFromHelper(declaringType, commandName);

                if (command != null) return command;
            }
            else
            {
                return null; // String.Empty <==> null , (for roundtrip cases where Command property values are null)
            }
        }

        return base.ConvertFromString(value, context);
    }
}