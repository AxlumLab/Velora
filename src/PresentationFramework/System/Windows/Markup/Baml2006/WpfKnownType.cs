// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using XamlReader = System.Windows.Markup.XamlReader;

namespace System.Windows.Baml2006;

// XamlType for WPF Known BAML types.
//
internal class WpfKnownType : WpfXamlType, ICustomAttributeProvider
{
    private static Attribute[] s_EmptyAttributes;
    private readonly Type _underlyingType;
    private XamlCollectionKind _collectionKind;

    private Dictionary<int, Baml6ConstructorInfo> _constructors;
    private string _contentPropertyName;
    private Func<object> _defaultConstructor;
    private Type _deferringLoader;
    private string _dictionaryKeyPropertyName;
    private string _name;
    private string _runtimeNamePropertyName;
    private Type _typeConverterType;
    private string _uidPropertyName;
    private string _xmlLangPropertyName;

    public WpfKnownType(XamlSchemaContext schema,
        int bamlNumber,
        string name,
        Type underlyingType)
        : this(schema, bamlNumber, name, underlyingType, true, true)
    {
    }

    public WpfKnownType(XamlSchemaContext schema,
        int bamlNumber,
        string name,
        Type underlyingType,
        bool isBamlType,
        bool useV3Rules)
        : base(underlyingType, schema, isBamlType, useV3Rules)
    {
        BamlNumber = (short)bamlNumber;
        _name = name;
        _underlyingType = underlyingType;
    }

    private bool Frozen
    {
        get => GetFlag(ref _bitField, (byte)BoolTypeBits.Frozen);
        set => SetFlag(ref _bitField, (byte)BoolTypeBits.Frozen, value);
    }

    public bool WhitespaceSignificantCollection
    {
        get => GetFlag(ref _bitField, (byte)BoolTypeBits.WhitespaceSignificantCollection);
        set
        {
            CheckFrozen();
            SetFlag(ref _bitField, (byte)BoolTypeBits.WhitespaceSignificantCollection, value);
        }
    }

    public bool IsUsableDuringInit
    {
        get => GetFlag(ref _bitField, (byte)BoolTypeBits.UsableDurintInit);
        set
        {
            CheckFrozen();
            SetFlag(ref _bitField, (byte)BoolTypeBits.UsableDurintInit, value);
        }
    }

    public bool HasSpecialValueConverter
    {
        get => GetFlag(ref _bitField, (byte)BoolTypeBits.HasSpecialValueConverter);
        set
        {
            CheckFrozen();
            SetFlag(ref _bitField, (byte)BoolTypeBits.HasSpecialValueConverter, value);
        }
    }

    public short BamlNumber { get; }

    public string ContentPropertyName
    {
        get => _contentPropertyName;
        set
        {
            CheckFrozen();
            _contentPropertyName = value;
        }
    }

    public string RuntimeNamePropertyName
    {
        get => _runtimeNamePropertyName;
        set
        {
            CheckFrozen();
            _runtimeNamePropertyName = value;
        }
    }

    public string XmlLangPropertyName
    {
        get => _xmlLangPropertyName;
        set
        {
            CheckFrozen();
            _xmlLangPropertyName = value;
        }
    }

    public string UidPropertyName
    {
        get => _uidPropertyName;
        set
        {
            CheckFrozen();
            _uidPropertyName = value;
        }
    }

    public string DictionaryKeyPropertyName
    {
        get => _dictionaryKeyPropertyName;
        set
        {
            CheckFrozen();
            _dictionaryKeyPropertyName = value;
        }
    }

    public XamlCollectionKind CollectionKind
    {
        get => _collectionKind;
        set
        {
            CheckFrozen();
            _collectionKind = value;
        }
    }

    public Func<object> DefaultConstructor
    {
        get => _defaultConstructor;
        set
        {
            CheckFrozen();
            _defaultConstructor = value;
        }
    }

    public Type TypeConverterType
    {
        get => _typeConverterType;
        set
        {
            CheckFrozen();
            _typeConverterType = value;
        }
    }

    public Type DeferringLoaderType
    {
        get => _deferringLoader;
        set
        {
            CheckFrozen();
            _deferringLoader = value;
        }
    }

    public Dictionary<int, Baml6ConstructorInfo> Constructors
    {
        get
        {
            _constructors ??= new Dictionary<int, Baml6ConstructorInfo>();
            return _constructors;
        }
    }


    object[] ICustomAttributeProvider.GetCustomAttributes(bool inherit)
    {
        return UnderlyingType.GetCustomAttributes(inherit);
    }

    object[] ICustomAttributeProvider.GetCustomAttributes(Type attributeType, bool inherit)
    {
        if (TryGetCustomAttribute(attributeType, out var result))
        {
            if (result != null) return new[] { result };
            s_EmptyAttributes ??= [];
            return s_EmptyAttributes;
        }

        return UnderlyingType.GetCustomAttributes(attributeType, inherit);
    }

    bool ICustomAttributeProvider.IsDefined(Type attributeType, bool inherit)
    {
        return UnderlyingType.IsDefined(attributeType, inherit);
    }

    public void Freeze()
    {
        Frozen = true;
    }

    private void CheckFrozen()
    {
        if (Frozen) throw new InvalidOperationException("Can't Assign to Known Type attributes");
    }

    protected override XamlMember LookupContentProperty()
    {
        return CallGetMember(_contentPropertyName);
    }

    protected override XamlMember LookupAliasedProperty(XamlDirective directive)
    {
        if (directive == XamlLanguage.Name) return CallGetMember(_runtimeNamePropertyName);

        if (directive == XamlLanguage.Key && _dictionaryKeyPropertyName != null)
            return LookupMember(_dictionaryKeyPropertyName, true);

        if (directive == XamlLanguage.Lang) return CallGetMember(_xmlLangPropertyName);

        if (directive == XamlLanguage.Uid) return CallGetMember(_uidPropertyName);

        return null;
    }

    protected override XamlCollectionKind LookupCollectionKind()
    {
        return _collectionKind;
    }

    protected override bool LookupIsWhitespaceSignificantCollection()
    {
        return WhitespaceSignificantCollection;
    }

    protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        var schema = XamlReader.BamlSharedSchemaContext;

        if (_typeConverterType != null) return schema.GetTypeConverter(_typeConverterType);

        if (HasSpecialValueConverter)
            // This is for "object/string" syntax.
            // "Should" not cause reflection.
            return base.LookupTypeConverter();

        return null;
    }

    protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
    {
        if (_deferringLoader != null)
        {
            var schema = XamlReader.BamlSharedSchemaContext;
            return schema.GetDeferringLoader(_deferringLoader);
        }

        return null;
    }

    protected override EventHandler<XamlSetMarkupExtensionEventArgs> LookupSetMarkupExtensionHandler()
    {
        if (typeof(Setter).IsAssignableFrom(_underlyingType)) return Setter.ReceiveMarkupExtension;

        if (typeof(DataTrigger).IsAssignableFrom(_underlyingType)) return DataTrigger.ReceiveMarkupExtension;

        if (typeof(Condition).IsAssignableFrom(_underlyingType)) return Condition.ReceiveMarkupExtension;
        return null;
    }

    protected override EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler()
    {
        if (typeof(Setter).IsAssignableFrom(_underlyingType)) return Setter.ReceiveTypeConverter;

        if (typeof(Trigger).IsAssignableFrom(_underlyingType)) return Trigger.ReceiveTypeConverter;

        if (typeof(Condition).IsAssignableFrom(_underlyingType)) return Condition.ReceiveTypeConverter;
        return null;
    }

    protected override bool LookupUsableDuringInitialization()
    {
        return IsUsableDuringInit;
    }

    protected override XamlTypeInvoker LookupInvoker()
    {
        return new WpfKnownTypeInvoker(this);
    }

    private XamlMember CallGetMember(string name)
    {
        if (name != null) return GetMember(name);
        return null;
    }

    protected override IList<XamlType> LookupPositionalParameters(int paramCount)
    {
        if (IsMarkupExtension)
        {
            List<XamlType> xTypes = null;
            var info = Constructors[paramCount];
            if (Constructors.TryGetValue(paramCount, out info))
            {
                xTypes = new List<XamlType>();
                foreach (var type in info.Types) xTypes.Add(SchemaContext.GetXamlType(type));
            }

            return xTypes;
        }

        return base.LookupPositionalParameters(paramCount);
    }

    protected override ICustomAttributeProvider LookupCustomAttributeProvider()
    {
        return this;
    }

    // Perf - Typically attributes shouldn't be looked up on known types, because we override 
    // the Lookup* methods. However, for content property, aliased properties, and XamlSet handlers, 
    // XamlType will look up inherited attributes for types that derive from the known types. 
    // So for just these attributes, we short-circuit reflection and return the known values.
    private bool TryGetCustomAttribute(Type attributeType, out Attribute result)
    {
        var known = true;
        if (attributeType == typeof(ContentPropertyAttribute))
        {
            result = _contentPropertyName == null ? null : new ContentPropertyAttribute(_contentPropertyName);
        }
        else if (attributeType == typeof(RuntimeNamePropertyAttribute))
        {
            result = _runtimeNamePropertyName == null
                ? null
                : new RuntimeNamePropertyAttribute(_runtimeNamePropertyName);
        }
        else if (attributeType == typeof(DictionaryKeyPropertyAttribute))
        {
            result = _dictionaryKeyPropertyName == null
                ? null
                : new DictionaryKeyPropertyAttribute(_dictionaryKeyPropertyName);
        }
        else if (attributeType == typeof(XmlLangPropertyAttribute))
        {
            result = _xmlLangPropertyName == null ? null : new XmlLangPropertyAttribute(_xmlLangPropertyName);
        }
        else if (attributeType == typeof(UidPropertyAttribute))
        {
            result = _uidPropertyName == null ? null : new UidPropertyAttribute(_uidPropertyName);
        }
        else
        {
            result = null;
            known = false;
        }

        return known;
    }

    // We use the same bitField as in WpfXamlType.  If we change WpfXamlType, we need to update the enum here
    [Flags]
    private enum BoolTypeBits
    {
        Frozen = 0x0004,
        WhitespaceSignificantCollection = 0x0008,
        UsableDurintInit = 0x0010,
        HasSpecialValueConverter = 0x0020
    }
}