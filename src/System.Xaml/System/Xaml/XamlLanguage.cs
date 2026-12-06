// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml.MS.Impl;
using System.Xaml.Schema;
using System.Xml.Serialization;

namespace System.Xaml;

public static class XamlLanguage
{
    public const string Xaml2006Namespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    public const string Xml1998Namespace = "http://www.w3.org/XML/1998/namespace";
    internal const string SWMNamespace = "System.Windows.Markup";

    internal const string PreferredPrefix = "x";

    private const string x_AsyncRecords = "AsyncRecords";
    private const string x_Arguments = "Arguments";
    private const string x_Class = "Class";
    private const string x_ClassModifier = "ClassModifier";
    private const string x_Code = "Code";
    private const string x_ConnectionId = "ConnectionId";
    private const string x_FactoryMethod = "FactoryMethod";
    private const string x_FieldModifier = "FieldModifier";
    private const string x_Initialization = "_Initialization";
    private const string x_Items = "_Items";
    private const string x_Key = "Key";
    private const string x_Members = "Members";
    private const string x_ClassAttributes = "ClassAttributes";
    private const string x_Name = "Name";
    private const string x_PositionalParameters = "_PositionalParameters";
    private const string x_Shared = "Shared";
    private const string x_Subclass = "Subclass";
    private const string x_SynchronousMode = "SynchronousMode";
    private const string x_TypeArguments = "TypeArguments";
    private const string x_Uid = "Uid";
    private const string x_UnknownContent = "_UnknownContent";

    private const string xml_Space = "space";
    private const string xml_Lang = "lang";
    private const string xml_Base = "base";

    private static readonly ReadOnlyCollection<string> s_xamlNamespaces =
        new(new[] { Xaml2006Namespace });

    private static readonly ReadOnlyCollection<string> s_xmlNamespaces =
        new(new[] { Xml1998Namespace });

    private static readonly Lazy<XamlSchemaContext> s_schemaContext =
        new(GetSchemaContext);

    private static readonly Lazy<XamlType> s_array =
        new(() => GetXamlType(typeof(ArrayExtension)));

    private static readonly Lazy<XamlType> s_null =
        new(() => GetXamlType(typeof(NullExtension)));

    private static readonly Lazy<XamlType> s_reference =
        new(() => GetXamlType(typeof(Reference)));

    private static readonly Lazy<XamlType> s_static =
        new(() => GetXamlType(typeof(StaticExtension)));

    private static readonly Lazy<XamlType> s_type =
        new(() => GetXamlType(typeof(TypeExtension)));

    private static readonly Lazy<XamlType> s_string =
        new(() => GetXamlType(typeof(string)));

    private static readonly Lazy<XamlType> s_double =
        new(() => GetXamlType(typeof(double)));

    private static readonly Lazy<XamlType> s_int32 =
        new(() => GetXamlType(typeof(int)));

    private static readonly Lazy<XamlType> s_boolean =
        new(() => GetXamlType(typeof(bool)));

    private static readonly Lazy<XamlType> s_member =
        new(() => GetXamlType(typeof(MemberDefinition)));

    private static readonly Lazy<XamlType> s_property =
        new(() => GetXamlType(typeof(PropertyDefinition)));

    private static readonly Lazy<XamlType> s_xDataHolder =
        new(() => GetXamlType(typeof(XData)));

    // These aren't language built-ins, but we need them because they're used as the type of directives
    private static readonly Lazy<XamlType> s_object =
        new(() => GetXamlType(typeof(object)));

    private static readonly Lazy<XamlType> s_listOfObject =
        new(() => GetXamlType(typeof(List<object>)));

    private static readonly Lazy<XamlType> s_listOfMembers =
        new(() => GetXamlType(typeof(List<MemberDefinition>)));

    private static readonly Lazy<XamlType> s_listOfAttributes =
        new(() => GetXamlType(typeof(List<Attribute>)));

    // These aren't language built-ins, but we use them in schema
    private static readonly Lazy<XamlType> s_markupExtension =
        new(() => GetXamlType(typeof(MarkupExtension)));

    private static readonly Lazy<XamlType> s_iNameScope =
        new(() => GetXamlType(typeof(INameScope)));

    private static readonly Lazy<XamlType> s_iXmlSerializable =
        new(() => GetXamlType(typeof(IXmlSerializable)), true);

    // This isn't a language built-in, but we use it in ObjectWriter
    private static readonly Lazy<XamlType> s_positionalParameterDescriptor =
        new(() => GetXamlType(typeof(PositionalParameterDescriptor)), true);

    private static readonly Lazy<XamlType> s_char =
        new(() => GetXamlType(typeof(char)), true);

    private static readonly Lazy<XamlType> s_single =
        new(() => GetXamlType(typeof(float)), true);

    private static readonly Lazy<XamlType> s_byte =
        new(() => GetXamlType(typeof(byte)), true);

    private static readonly Lazy<XamlType> s_int16 =
        new(() => GetXamlType(typeof(short)), true);

    private static readonly Lazy<XamlType> s_int64 =
        new(() => GetXamlType(typeof(long)), true);

    private static readonly Lazy<XamlType> s_decimal =
        new(() => GetXamlType(typeof(decimal)), true);

    private static readonly Lazy<XamlType> s_uri =
        new(() => GetXamlType(typeof(Uri)), true);

    private static readonly Lazy<XamlType> s_timespan =
        new(() => GetXamlType(typeof(TimeSpan)), true);

    private static readonly Lazy<ReadOnlyCollection<XamlType>> s_allTypes =
        new(GetAllTypes);

    private static readonly Lazy<XamlDirective> s_asyncRecords =
        new(() => GetXamlDirective(x_AsyncRecords,
            String, BuiltInValueConverter.Int32, AllowedMemberLocations.Attribute), true);

    private static readonly Lazy<XamlDirective> s_arguments =
        new(() => GetXamlDirective(x_Arguments,
            s_listOfObject.Value, null, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_class =
        new(() => GetXamlDirective(x_Class));

    private static readonly Lazy<XamlDirective> s_classModifier =
        new(() => GetXamlDirective(x_ClassModifier));

    private static readonly Lazy<XamlDirective> s_code =
        new(() => GetXamlDirective(x_Code));

    private static readonly Lazy<XamlDirective> s_connectionId =
        new(() => GetXamlDirective(x_ConnectionId,
            s_string.Value, BuiltInValueConverter.Int32, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_factoryMethod =
        new(() => GetXamlDirective(x_FactoryMethod,
            s_string.Value, BuiltInValueConverter.String, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_fieldModifier =
        new(() => GetXamlDirective(x_FieldModifier));

    private static readonly Lazy<XamlDirective> s_items =
        new(() => GetXamlDirective(x_Items,
            s_listOfObject.Value, null, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_initialization =
        new(() => GetXamlDirective(x_Initialization,
            s_object.Value, null, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_key =
        new(() => GetXamlDirective(x_Key,
            s_object.Value, BuiltInValueConverter.String, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_members =
        new(() => GetXamlDirective(x_Members,
            s_listOfMembers.Value, null, AllowedMemberLocations.MemberElement), true);

    private static readonly Lazy<XamlDirective> s_classAttributes =
        new(() => GetXamlDirective(x_ClassAttributes,
            s_listOfAttributes.Value, null, AllowedMemberLocations.MemberElement), true);

    private static readonly Lazy<XamlDirective> s_name =
        new(() => GetXamlDirective(x_Name));

    private static readonly Lazy<XamlDirective> s_positionalParameters =
        new(() => GetXamlDirective(x_PositionalParameters,
            s_listOfObject.Value, null, AllowedMemberLocations.Any), true);

    private static readonly Lazy<XamlDirective> s_shared =
        new(() => GetXamlDirective(x_Shared), true);

    private static readonly Lazy<XamlDirective> s_subclass =
        new(() => GetXamlDirective(x_Subclass), true);

    private static readonly Lazy<XamlDirective> s_synchronousMode =
        new(() => GetXamlDirective(x_SynchronousMode));

    private static readonly Lazy<XamlDirective> s_typeArguments =
        new(() => GetXamlDirective(x_TypeArguments));

    private static readonly Lazy<XamlDirective> s_uid =
        new(() => GetXamlDirective(x_Uid));

    private static readonly Lazy<XamlDirective> s_unknownContent =
        new(
            () => GetXamlDirective(x_UnknownContent, AllowedMemberLocations.MemberElement,
                MemberReflector.UnknownReflector), true);

    private static readonly Lazy<XamlDirective> s_base =
        new(() => GetXmlDirective(xml_Base));

    private static readonly Lazy<XamlDirective> s_lang =
        new(() => GetXmlDirective(xml_Lang));

    private static readonly Lazy<XamlDirective> s_space =
        new(() => GetXmlDirective(xml_Space));

    private static readonly Lazy<ReadOnlyCollection<XamlDirective>> s_allDirectives =
        new(GetAllDirectives);

    public static IList<string> XamlNamespaces => s_xamlNamespaces;
    public static IList<string> XmlNamespaces => s_xmlNamespaces;

    public static XamlType Array => s_array.Value;
    public static XamlType Member => s_member.Value;
    public static XamlType Null => s_null.Value;
    public static XamlType Property => s_property.Value;
    public static XamlType Reference => s_reference.Value;
    public static XamlType Static => s_static.Value;
    public static XamlType Type => s_type.Value;
    public static XamlType String => s_string.Value;
    public static XamlType Double => s_double.Value;
    public static XamlType Int32 => s_int32.Value;
    public static XamlType Boolean => s_boolean.Value;
    public static XamlType XData => s_xDataHolder.Value;

    public static XamlType Object => s_object.Value;
    public static XamlType Char => s_char.Value;
    public static XamlType Single => s_single.Value;
    public static XamlType Byte => s_byte.Value;
    public static XamlType Int16 => s_int16.Value;
    public static XamlType Int64 => s_int64.Value;
    public static XamlType Decimal => s_decimal.Value;
    public static XamlType Uri => s_uri.Value;
    public static XamlType TimeSpan => s_timespan.Value;

    public static ReadOnlyCollection<XamlType> AllTypes => s_allTypes.Value;

    public static XamlDirective Arguments => s_arguments.Value;
    public static XamlDirective AsyncRecords => s_asyncRecords.Value;
    public static XamlDirective Class => s_class.Value;
    public static XamlDirective ClassModifier => s_classModifier.Value;
    public static XamlDirective Code => s_code.Value;
    public static XamlDirective ConnectionId => s_connectionId.Value;
    public static XamlDirective FactoryMethod => s_factoryMethod.Value;
    public static XamlDirective FieldModifier => s_fieldModifier.Value;
    public static XamlDirective Items => s_items.Value;
    public static XamlDirective Initialization => s_initialization.Value;
    public static XamlDirective Key => s_key.Value;
    public static XamlDirective Members => s_members.Value;
    public static XamlDirective ClassAttributes => s_classAttributes.Value;
    public static XamlDirective Name => s_name.Value;
    public static XamlDirective PositionalParameters => s_positionalParameters.Value;
    public static XamlDirective Shared => s_shared.Value;
    public static XamlDirective Subclass => s_subclass.Value;
    public static XamlDirective SynchronousMode => s_synchronousMode.Value;
    public static XamlDirective TypeArguments => s_typeArguments.Value;
    public static XamlDirective Uid => s_uid.Value;
    public static XamlDirective UnknownContent => s_unknownContent.Value;

    public static XamlDirective Base => s_base.Value;

    public static XamlDirective Lang => s_lang.Value;

    // This isn't a node stream directive, we should get rid of it
    public static XamlDirective Space => s_space.Value;

    public static ReadOnlyCollection<XamlDirective> AllDirectives => s_allDirectives.Value;

    internal static XamlType MarkupExtension => s_markupExtension.Value;
    internal static XamlType INameScope => s_iNameScope.Value;

    internal static XamlType PositionalParameterDescriptor => s_positionalParameterDescriptor.Value;

    // Careful: accessing this faults in System.Xml
    internal static XamlType IXmlSerializable => s_iXmlSerializable.Value;

    internal static string TypeAlias(Type type)
    {
        if (type.Equals(typeof(MemberDefinition))) return KnownStrings.Member;

        if (type.Equals(typeof(PropertyDefinition))) return KnownStrings.Property;

        return null;
    }

    internal static XamlDirective LookupXamlDirective(string name)
    {
        return name switch
        {
            x_AsyncRecords => AsyncRecords,
            x_Arguments => Arguments,
            x_Class => Class,
            x_ClassModifier => ClassModifier,
            x_Code => Code,
            x_ConnectionId => ConnectionId,
            x_FactoryMethod => FactoryMethod,
            x_FieldModifier => FieldModifier,
            x_Initialization => Initialization,
            x_Items => Items,
            x_Key => Key,
            x_Members => Members,
            x_ClassAttributes => ClassAttributes,
            x_Name => Name,
            x_PositionalParameters => PositionalParameters,
            x_Shared => Shared,
            x_Subclass => Subclass,
            x_SynchronousMode => SynchronousMode,
            x_TypeArguments => TypeArguments,
            x_Uid => Uid,
            x_UnknownContent => UnknownContent,
            _ => null
        };
    }

    internal static XamlType LookupXamlType(string typeNamespace, string typeName)
    {
        if (XamlNamespaces.Contains(typeNamespace))
            return typeName switch
            {
                "Array" or "ArrayExtension" => Array,
                "Member" => Member,
                "Null" or "NullExtension" => Null,
                "Property" => Property,
                "Reference" or "ReferenceExtension" => Reference,
                "Static" or "StaticExtension" => Static,
                "Type" or "TypeExtension" => Type,
                "String" => String,
                "Double" => Double,
                "Int16" => Int16,
                "Int32" => Int32,
                "Int64" => Int64,
                "Boolean" => Boolean,
                "XData" => XData,
                "Object" => Object,
                "Char" => Char,
                "Single" => Single,
                "Byte" => Byte,
                "Decimal" => Decimal,
                "Uri" => Uri,
                "TimeSpan" => TimeSpan,
                _ => null
            };

        return null;
    }

    // The XAML names of MemberDefinition and PropertyDefinition don't match their CLR type names.
    // LookupXamlType will still find them in the XAML namespace, but they won't be found through
    // clr-namespace lookup. This method handles that special case.
    internal static Type LookupClrNamespaceType(AssemblyNamespacePair nsPair, string typeName)
    {
        if (nsPair.ClrNamespace == SWMNamespace && nsPair.Assembly == typeof(XamlLanguage).Assembly)
            return typeName switch
            {
                "Member" => typeof(MemberDefinition),
                "Property" => typeof(PropertyDefinition),
                _ => null
            };

        return null;
    }

    internal static XamlDirective LookupXmlDirective(string name)
    {
        return name switch
        {
            xml_Base => Base,
            xml_Lang => Lang,
            xml_Space => Space,
            _ => null
        };
    }

    private static ReadOnlyCollection<XamlType> GetAllTypes()
    {
        XamlType[] result =
        [
            Array, Member, Null, Property, Reference, Static, Type, String, Double, Int16, Int32, Int64, Boolean, XData,
            Object, Char, Single, Byte, Decimal, Uri, TimeSpan
        ];
        return new ReadOnlyCollection<XamlType>(result);
    }

    private static ReadOnlyCollection<XamlDirective> GetAllDirectives()
    {
        XamlDirective[] result =
        [
            Arguments, AsyncRecords, Class, Code, ClassModifier, ConnectionId, FactoryMethod, FieldModifier,
            Key, Initialization, Items, Members, ClassAttributes, Name, PositionalParameters, Shared, Subclass,
            SynchronousMode, TypeArguments, Uid, UnknownContent, Base, Lang, Space
        ];
        return new ReadOnlyCollection<XamlDirective>(result);
    }

    private static XamlSchemaContext GetSchemaContext()
    {
        // System.Xaml and WindowsBase
        Assembly[] assemblies =
        [
            typeof(XamlLanguage).Assembly, typeof(MarkupExtension).Assembly
        ];
        XamlSchemaContextSettings settings =
            new()
                { SupportMarkupExtensionsWithDuplicateArity = true };
        XamlSchemaContext result = new(assemblies, settings);
        return result;
    }

    private static XamlDirective GetXamlDirective(string name)
    {
        return GetXamlDirective(name, String, BuiltInValueConverter.String, AllowedMemberLocations.Attribute);
    }

    private static XamlDirective GetXamlDirective(string name, AllowedMemberLocations allowedLocation,
        MemberReflector reflector)
    {
        XamlDirective result = new(s_xamlNamespaces, name, allowedLocation, reflector);
        return result;
    }

    private static XamlDirective GetXamlDirective(string name, XamlType xamlType,
        XamlValueConverter<TypeConverter> typeConverter, AllowedMemberLocations allowedLocation)
    {
        XamlDirective result = new(s_xamlNamespaces, name, allowedLocation,
            new MemberReflector(xamlType, typeConverter));
        return result;
    }

    private static XamlDirective GetXmlDirective(string name)
    {
        XamlDirective result = new(s_xmlNamespaces, name, AllowedMemberLocations.Attribute,
            new MemberReflector(String, BuiltInValueConverter.String));
        return result;
    }

    private static XamlType GetXamlType(Type type)
    {
        var result = s_schemaContext.Value.GetXamlType(type);
        return result;
    }
}