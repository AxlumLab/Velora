// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using XamlReader = System.Windows.Markup.XamlReader;

namespace System.Windows.Baml2006;

internal static class Baml6KnownTypes
{
    public const short BooleanConverter = 46;
    public const short DependencyPropertyConverter = 137;
    public const short EnumConverter = 195;

    public const short XamlBrushSerializer = 744;
    public const short XamlInt32CollectionSerializer = 745;
    public const short XamlPathDataSerializer = 746;
    public const short XamlPoint3DCollectionSerializer = 747;
    public const short XamlPointCollectionSerializer = 748;
    public const short XamlVector3DCollectionSerializer = 752;
}

internal partial class WpfSharedBamlSchemaContext : XamlSchemaContext
{
    private static readonly Lazy<XamlMember> _xStaticMemberProperty
        = new(() => XamlLanguage.Static.GetMember("MemberType"));

    private static readonly Lazy<XamlMember> _xTypeTypeProperty
        = new(() => XamlLanguage.Static.GetMember("Type"));

    private static readonly Lazy<XamlMember> _resourceDictionaryDefContentProperty
        = new(() => _resourceDictionaryType.Value.GetMember("DeferrableContent"));

    private static readonly Lazy<XamlType> _resourceDictionaryType
        = new(() => XamlReader.BamlSharedSchemaContext.GetXamlType(typeof(ResourceDictionary)));

    private static readonly Lazy<XamlType> _eventSetterType
        = new(() => XamlReader.BamlSharedSchemaContext.GetXamlType(typeof(EventSetter)));

    private static readonly Lazy<XamlMember> _eventSetterEventProperty
        = new(() => _eventSetterType.Value.GetMember("Event"));

    private static readonly Lazy<XamlMember> _eventSetterHandlerProperty
        = new(() => _eventSetterType.Value.GetMember("Handler"));

    private static readonly Lazy<XamlMember> _frameworkTemplateTemplateProperty
        = new(() => XamlReader.BamlSharedSchemaContext.GetXamlType(typeof(FrameworkTemplate)).GetMember("Template"));

    private static readonly Lazy<XamlType> _staticResourceExtensionType
        = new(() => XamlReader.BamlSharedSchemaContext.GetXamlType(typeof(StaticResourceExtension)));

    // Data structures for KNOWN types/members.
    private Baml6Assembly[] _knownBamlAssemblies;
    private WpfKnownMember[] _knownBamlMembers;
    private WpfKnownType[] _knownBamlTypes;
    private Dictionary<Type, XamlType> _masterTypeTable;
    private object _syncObject;
    private List<ThemeKnownTypeHelper> _themeHelpers;
    private XmlnsDictionary _wpfDefaultNamespace;

    public WpfSharedBamlSchemaContext()
    {
        Initialize();
    }

    public WpfSharedBamlSchemaContext(XamlSchemaContextSettings settings)
        : base(settings)
    {
        Initialize();
    }

    internal XamlMember StaticExtensionMemberTypeProperty => _xStaticMemberProperty.Value;

    internal XamlMember TypeExtensionTypeProperty => _xTypeTypeProperty.Value;

    internal XamlMember ResourceDictionaryDeferredContentProperty => _resourceDictionaryDefContentProperty.Value;

    internal XamlType ResourceDictionaryType => _resourceDictionaryType.Value;

    internal XamlType EventSetterType => _eventSetterType.Value;

    internal XamlMember EventSetterEventProperty => _eventSetterEventProperty.Value;

    internal XamlMember EventSetterHandlerProperty => _eventSetterHandlerProperty.Value;

    internal XamlMember FrameworkTemplateTemplateProperty => _frameworkTemplateTemplateProperty.Value;

    internal XamlType StaticResourceExtensionType => _staticResourceExtensionType.Value;

    internal Baml2006ReaderSettings Settings { get; set; }

    internal List<ThemeKnownTypeHelper> ThemeKnownTypeHelpers
    {
        get
        {
            _themeHelpers ??= new List<ThemeKnownTypeHelper>();
            return _themeHelpers;
        }
    }

    private void Initialize()
    {
        _syncObject = new object();

        _knownBamlAssemblies = new Baml6Assembly[5];
        // Add 1 to the KnownTypeCount & KnownPropertyCount since we go from -1 - -KnownTypeCount. 
        // 0 is a placeholder
        _knownBamlTypes = new WpfKnownType[KnownTypeCount + 1];
        _masterTypeTable = new Dictionary<Type, XamlType>(256);
        _knownBamlMembers = new WpfKnownMember[KnownPropertyCount + 1];
    }

    internal string GetKnownBamlString(short stringId)
    {
        var result = stringId switch
        {
            -1 => "Name",
            -2 => "Uid",
            _ => null
        };
        return result;
    }

    internal Baml6Assembly GetKnownBamlAssembly(short assemblyId)
    {
        if (assemblyId > 0) throw new ArgumentException(SR.AssemblyIdNegative);
        assemblyId = (short)-assemblyId;

        var assembly = _knownBamlAssemblies[assemblyId];
        if (assembly == null)
        {
            assembly = CreateKnownBamlAssembly(assemblyId);
            _knownBamlAssemblies[assemblyId] = assembly;
        }

        return assembly;
    }

    internal Baml6Assembly CreateKnownBamlAssembly(short assemblyId)
    {
        var assembly = assemblyId switch
        {
            0 => new Baml6Assembly(typeof(double).Assembly),
            1 => new Baml6Assembly(typeof(Uri).Assembly),
            2 => new Baml6Assembly(typeof(DependencyObject).Assembly),
            3 => new Baml6Assembly(typeof(UIElement).Assembly),
            4 => new Baml6Assembly(typeof(FrameworkElement).Assembly),
            _ => null
        };
        return assembly;
    }

    // Get Known TypesId
    // TypeId's defined in the stream are resolved by the Stream Schema Context
    //
    internal WpfKnownType GetKnownBamlType(short typeId)
    {
        WpfKnownType bamlType;

        if (typeId >= 0) throw new ArgumentException(SR.KnownTypeIdNegative);

        typeId = (short)-typeId;

        lock (_syncObject)
        {
            bamlType = _knownBamlTypes[typeId];
            if (bamlType == null)
            {
                bamlType = CreateKnownBamlType(typeId, true, true);
                Debug.Assert(bamlType != null);
                _knownBamlTypes[typeId] = bamlType;

                _masterTypeTable.Add(bamlType.UnderlyingType, bamlType);
            }
        }

        return bamlType;
    }

    // Get Known PropertiesId
    // PropertyId's defined in the stream are resolved by the Stream Schema Context
    //
    internal WpfKnownMember GetKnownBamlMember(short memberId)
    {
        WpfKnownMember bamlMember;

        if (memberId >= 0) throw new ArgumentException(SR.KnownTypeIdNegative);

        memberId = (short)-memberId;

        lock (_syncObject)
        {
            bamlMember = _knownBamlMembers[memberId];

            if (bamlMember == null)
            {
                bamlMember = CreateKnownMember(memberId);
                Debug.Assert(bamlMember != null);
                _knownBamlMembers[memberId] = bamlMember;

                //_masterTypeTable.Add(bamlType.UnderlyingType, bamlType);
            }
        }

        return bamlMember;
    }

    // Maintain our own cache of type -> xamltype so that known types will
    // be found when we lookup XamlType by their underlying Type.
    //
    public override XamlType GetXamlType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        var xamlType = GetKnownXamlType(type);
        if (xamlType == null) xamlType = GetUnknownXamlType(type);
        return xamlType;
    }

    // Assumes that GetKnownXamlType was called first
    private XamlType GetUnknownXamlType(Type type)
    {
        XamlType xamlType;

        lock (_syncObject)
        {
            if (!_masterTypeTable.TryGetValue(type, out xamlType))
            {
                WpfSharedXamlSchemaContext.RequireRuntimeType(type);
                xamlType = new WpfXamlType(type, this, true, true);
                _masterTypeTable.Add(type, xamlType);
            }
        }

        return xamlType;
    }

    internal XamlType GetKnownXamlType(Type type)
    {
        XamlType xamlType;

        lock (_syncObject)
        {
            // First;  look for the type in our Main cache.
            if (!_masterTypeTable.TryGetValue(type, out xamlType))
            {
                // Then check if it is one of the Known Types.
                // KnowTypes created by name need to be checked for an exact match.
                xamlType = CreateKnownBamlType(type.Name, true, true);
                if (xamlType == null && _themeHelpers != null)
                    foreach (var helper in _themeHelpers)
                    {
                        xamlType = helper.GetKnownXamlType(type.Name);
                        if (xamlType != null && xamlType.UnderlyingType == type) break;
                    }

                if (xamlType != null && xamlType.UnderlyingType == type)
                {
                    var bamlType = xamlType as WpfKnownType;
                    if (bamlType != null) _knownBamlTypes[bamlType.BamlNumber] = bamlType;
                    _masterTypeTable.Add(type, xamlType);
                }
                else
                {
                    // If we get a known type but the type doesn't match, set xamlType to null
                    xamlType = null;
                }
            }
        }

        return xamlType;
    }

    internal XamlValueConverter<XamlDeferringLoader> GetDeferringLoader(Type loaderType)
    {
        return GetValueConverter<XamlDeferringLoader>(loaderType, null);
    }

    internal XamlValueConverter<TypeConverter> GetTypeConverter(Type converterType)
    {
        if (converterType.IsEnum)
            return GetValueConverter<TypeConverter>(typeof(EnumConverter), GetXamlType(converterType));

        return GetValueConverter<TypeConverter>(converterType, null);
    }

    protected override XamlType GetXamlType(string xamlNamespace, string name, params XamlType[] typeArguments)
    {
        return base.GetXamlType(xamlNamespace, name, typeArguments);
    }

    public XamlType GetXamlTypeExposed(string xamlNamespace, string name, params XamlType[] typeArguments)
    {
        return base.GetXamlType(xamlNamespace, name, typeArguments);
    }

    internal Type ResolvePrefixedNameWithAdditionalWpfSemantics(string prefixedName, DependencyObject element)
    {
        // First, get the xmlns dictionary off of the provided Tree Element.
        var dictObject = element.GetValue(XmlAttributeProperties.XmlnsDictionaryProperty);
        var mapsObject = element.GetValue(XmlAttributeProperties.XmlNamespaceMapsProperty);

        // If there was no xmlns map on the given Tree Element.
        // Then, as a last resort, if the prefix was "" use the Wpf Element URI.
        if (dictObject is not XmlnsDictionary prefixDictionary)
        {
            if (_wpfDefaultNamespace == null)
            {
                var wpfDefaultNamespace = new XmlnsDictionary();
                wpfDefaultNamespace.Add(string.Empty, Baml2006SchemaContext.WpfNamespace);
                _wpfDefaultNamespace = wpfDefaultNamespace;
            }

            prefixDictionary = _wpfDefaultNamespace;
        }
        else
        {
            if (mapsObject is Hashtable namespaceMaps && namespaceMaps.Count > 0)
            {
                // This DO was loaded with a custom XamlTypeMapper. Try the custom mappings first.
                var result = XamlTypeMapper.GetTypeFromName(prefixedName, element);
                if (result != null) return result;
            }
        }

        if (XamlTypeName.TryParse(prefixedName, prefixDictionary, out var xamlTypeName))
        {
            var xamlType = GetXamlType(xamlTypeName);
            if (xamlType != null) return xamlType.UnderlyingType;
        }

        return null;
    }
}