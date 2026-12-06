// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
[TypeConverter(typeof(TypeExtensionConverter))]
[MarkupExtensionReturnType(typeof(Type))]
public class TypeExtension : MarkupExtension
{
    private Type _type;
    private string _typeName;

    public TypeExtension()
    {
    }

    public TypeExtension(string typeName)
    {
        _typeName = typeName ?? throw new ArgumentNullException(nameof(typeName));
    }

    public TypeExtension(Type type)
    {
        _type = type ?? throw new ArgumentNullException(nameof(type));
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TypeName
    {
        get => _typeName;
        set
        {
            // Reset the type so ProvideValue does not use the existing type.
            _typeName = value ?? throw new ArgumentNullException(nameof(value));
            _type = null;
        }
    }

    [DefaultValue(null)]
    [ConstructorArgument("type")]
    public Type Type
    {
        get => _type;
        set
        {
            // Reset the type name so ProvideValue does not use the existing type name.
            _type = value ?? throw new ArgumentNullException(nameof(value));
            _typeName = null;
        }
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        // If a type was supplied, no context nor type name are needed
        if (_type is not null) return _type;

        // Validate the initialization.
        if (_typeName is null) throw new InvalidOperationException(SR.MarkupExtensionTypeName);

        // Get the IXamlTypeResolver from the service provider
        ArgumentNullException.ThrowIfNull(serviceProvider);

        if (serviceProvider.GetService(typeof(IXamlTypeResolver)) is not IXamlTypeResolver xamlTypeResolver)
            throw new InvalidOperationException(SR.Format(SR.MarkupExtensionNoContext, GetType().Name,
                nameof(IXamlTypeResolver)));

        // Get the type
        _type = xamlTypeResolver.Resolve(_typeName);
        if (_type is null) throw new InvalidOperationException(SR.Format(SR.MarkupExtensionTypeNameBad, _typeName));

        return _type;
    }
}