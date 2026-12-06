// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
[TypeConverter(typeof(StaticExtensionConverter))]
[MarkupExtensionReturnType(typeof(object))]
public class StaticExtension : MarkupExtension
{
    private string _member;
    private Type _memberType;

    public StaticExtension()
    {
    }

    public StaticExtension(string member)
    {
        _member = member ?? throw new ArgumentNullException(nameof(member));
    }

    [ConstructorArgument("member")]
    public string Member
    {
        get => _member;
        set => _member = value ?? throw new ArgumentNullException(nameof(value));
    }

    [DefaultValue(null)]
    public Type MemberType
    {
        get => _memberType;
        set => _memberType = value ?? throw new ArgumentNullException(nameof(value));
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (_member is null) throw new InvalidOperationException(SR.MarkupExtensionStaticMember);

        var type = MemberType;
        string fieldString;
        string typeNameForError = null;
        if (type is not null)
        {
            fieldString = _member;
            typeNameForError = type.FullName;
        }
        else
        {
            // Validate the _member
            var dotIndex = _member.IndexOf('.');
            if (dotIndex < 0) throw new ArgumentException(SR.Format(SR.MarkupExtensionBadStatic, _member));

            // Pull out the type substring (this will include any XML prefix, e.g. "av:Button")
            var typeString = _member[..dotIndex];
            if (string.IsNullOrEmpty(typeString))
                throw new ArgumentException(SR.Format(SR.MarkupExtensionBadStatic, _member));

            // Get the IXamlTypeResolver from the service provider

            ArgumentNullException.ThrowIfNull(serviceProvider);

            if (serviceProvider.GetService(typeof(IXamlTypeResolver)) is not IXamlTypeResolver xamlTypeResolver)
                throw new ArgumentException(SR.Format(SR.MarkupExtensionNoContext, GetType().Name,
                    nameof(IXamlTypeResolver)));

            // Use the type resolver to get a Type instance.
            type = xamlTypeResolver.Resolve(typeString);

            // Get the member name substring.
            fieldString = _member.Substring(dotIndex + 1, _member.Length - dotIndex - 1);
            if (string.IsNullOrEmpty(typeString))
                throw new ArgumentException(SR.Format(SR.MarkupExtensionBadStatic, _member));
        }

        // Use the built-in parser for enum types.
        if (type.IsEnum) return Enum.Parse(type, fieldString);

        // For other types, reflect.
        if (GetFieldOrPropertyValue(type, fieldString, out var value)) return value;

        throw new ArgumentException(SR.Format(SR.MarkupExtensionBadStatic,
            typeNameForError is not null ? $"{typeNameForError}.{_member}" : _member));
    }

    private bool GetFieldOrPropertyValue(Type type, string name, out object value)
    {
        var currentType = type;
        do
        {
            var field = currentType.GetField(name, BindingFlags.Public | BindingFlags.Static);
            if (field is not null)
            {
                value = field.GetValue(null);
                return true;
            }

            currentType = currentType.BaseType;
        } while (currentType is not null);

        currentType = type;
        do
        {
            var prop = currentType.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (prop is not null)
            {
                value = prop.GetValue(null, null);
                return true;
            }

            currentType = currentType.BaseType;
        } while (currentType is not null);

        value = null;
        return false;
    }
}