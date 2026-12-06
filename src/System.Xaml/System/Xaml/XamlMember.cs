// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Threading;
using System.Windows.Markup;
using System.Xaml.Schema;
using MS.Internal.Xaml.Parser;

namespace System.Xaml;

public class XamlMember : IEquatable<XamlMember>
{
    private readonly MemberType _memberType;

    // Initialized in constructor

    // Idempotent
    private ThreeValuedBool _isNameValid;

    // Thread safety: if setting outside ctor, do an interlocked compare against null
    private MemberReflector _reflector;

    private NullableReference<MemberInfo> _underlyingMember;

    public XamlMember(string name, XamlType declaringType, bool isAttachable)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        DeclaringType = declaringType ?? throw new ArgumentNullException(nameof(declaringType));
        _memberType = isAttachable ? MemberType.Attachable : MemberType.Instance;
    }

    // Known property
    public XamlMember(PropertyInfo propertyInfo, XamlSchemaContext schemaContext)
        : this(propertyInfo, schemaContext, null)
    {
    }

    public XamlMember(PropertyInfo propertyInfo, XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
        : this(propertyInfo, schemaContext, invoker, new MemberReflector(false))
    {
    }

    internal XamlMember(PropertyInfo propertyInfo, XamlSchemaContext schemaContext, XamlMemberInvoker invoker,
        MemberReflector reflector)
    {
        ArgumentNullException.ThrowIfNull(propertyInfo);
        ArgumentNullException.ThrowIfNull(schemaContext);
        Name = propertyInfo.Name;
        DeclaringType = schemaContext.GetXamlType(propertyInfo.DeclaringType);
        _memberType = MemberType.Instance;
        _reflector = reflector;
        _reflector.Invoker = invoker;
        _underlyingMember.Value = propertyInfo;
    }

    // Known event
    public XamlMember(EventInfo eventInfo, XamlSchemaContext schemaContext)
        : this(eventInfo, schemaContext, null)
    {
    }

    public XamlMember(EventInfo eventInfo, XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
        : this(eventInfo, schemaContext, invoker, new MemberReflector(true))
    {
    }

    internal XamlMember(EventInfo eventInfo, XamlSchemaContext schemaContext, XamlMemberInvoker invoker,
        MemberReflector reflector)
    {
        ArgumentNullException.ThrowIfNull(eventInfo);
        ArgumentNullException.ThrowIfNull(schemaContext);
        Name = eventInfo.Name;
        DeclaringType = schemaContext.GetXamlType(eventInfo.DeclaringType);
        _memberType = MemberType.Instance;
        _reflector = reflector;
        _reflector.Invoker = invoker;
        _underlyingMember.Value = eventInfo;
    }

    // Known attachable property
    public XamlMember(string attachablePropertyName, MethodInfo getter, MethodInfo setter,
        XamlSchemaContext schemaContext)
        : this(attachablePropertyName, getter, setter, schemaContext, null)
    {
    }

    public XamlMember(string attachablePropertyName, MethodInfo getter, MethodInfo setter,
        XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
        : this(attachablePropertyName, getter, setter, schemaContext, invoker,
            new MemberReflector(getter, setter, false))
    {
    }

    internal XamlMember(string attachablePropertyName, MethodInfo getter, MethodInfo setter,
        XamlSchemaContext schemaContext, XamlMemberInvoker invoker, MemberReflector reflector)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);
        var accessor = getter ?? setter;
        if (accessor is null) throw new ArgumentNullException(SR.GetterOrSetterRequired, (Exception)null);

        Name = attachablePropertyName ?? throw new ArgumentNullException(nameof(attachablePropertyName));

        ValidateGetter(getter, nameof(getter));
        ValidateSetter(setter, nameof(setter));

        DeclaringType = schemaContext.GetXamlType(accessor.DeclaringType);
        _reflector = reflector;
        _memberType = MemberType.Attachable;
        _reflector.Invoker = invoker;
        _underlyingMember.Value = getter ?? setter;
    }

    // Known attachable event
    public XamlMember(string attachableEventName, MethodInfo adder, XamlSchemaContext schemaContext)
        : this(attachableEventName, adder, schemaContext, null)
    {
    }

    public XamlMember(string attachableEventName, MethodInfo adder, XamlSchemaContext schemaContext,
        XamlMemberInvoker invoker)
        : this(attachableEventName, adder, schemaContext, invoker, new MemberReflector(null, adder, true))
    {
    }

    internal XamlMember(string attachableEventName, MethodInfo adder, XamlSchemaContext schemaContext,
        XamlMemberInvoker invoker, MemberReflector reflector)
    {
        ArgumentNullException.ThrowIfNull(adder);
        ArgumentNullException.ThrowIfNull(schemaContext);
        ValidateSetter(adder, "adder");

        Name = attachableEventName ?? throw new ArgumentNullException(nameof(attachableEventName));
        DeclaringType = schemaContext.GetXamlType(adder.DeclaringType);
        _reflector = reflector;
        _memberType = MemberType.Attachable;
        _reflector.Invoker = invoker;
        _underlyingMember.Value = adder;
    }

    // Directive, only called from XamlDirective
    internal XamlMember(string name, MemberReflector reflector)
    {
        Name = name;
        DeclaringType = null;
        _reflector = reflector ?? MemberReflector.UnknownReflector;
        _memberType = MemberType.Directive;
    }

    public XamlType DeclaringType { get; }

    public XamlMemberInvoker Invoker
    {
        get
        {
            EnsureReflector();
            _reflector.Invoker ??= LookupInvoker() ?? XamlMemberInvoker.UnknownInvoker;

            return _reflector.Invoker;
        }
    }

    public bool IsUnknown
    {
        get
        {
            EnsureReflector();
            return _reflector.IsUnknown;
        }
    }

    public bool IsReadPublic => IsReadPublicIgnoringType && (DeclaringType is null || DeclaringType.IsPublic);

    public bool IsWritePublic => IsWritePublicIgnoringType && (DeclaringType is null || DeclaringType.IsPublic);

    public string Name { get; }

    public bool IsNameValid
    {
        get
        {
            if (_isNameValid == ThreeValuedBool.NotSet)
                _isNameValid = XamlName.IsValidXamlName(Name) ? ThreeValuedBool.True : ThreeValuedBool.False;

            return _isNameValid == ThreeValuedBool.True;
        }
    }

    public string PreferredXamlNamespace
    {
        get
        {
            var namespaces = GetXamlNamespaces();
            if (namespaces.Count > 0) return namespaces[0];

            return null;
        }
    }

    public XamlType TargetType
    {
        get
        {
            if (!IsAttachable) return DeclaringType;

            EnsureReflector();
            if (_reflector.TargetType is null)
            {
                if (_reflector.IsUnknown) return XamlLanguage.Object;

                _reflector.TargetType = LookupTargetType() ?? XamlLanguage.Object;
            }

            return _reflector.TargetType;
        }
    }

    public XamlType Type
    {
        get
        {
            EnsureReflector();
            _reflector.Type ??= LookupType() ?? XamlLanguage.Object;

            return _reflector.Type;
        }
    }

    public XamlValueConverter<TypeConverter> TypeConverter
    {
        get
        {
            EnsureReflector();
            if (!_reflector.TypeConverterIsSet) _reflector.TypeConverter = LookupTypeConverter();

            return _reflector.TypeConverter;
        }
    }

    public XamlValueConverter<ValueSerializer> ValueSerializer
    {
        get
        {
            EnsureReflector();
            if (!_reflector.ValueSerializerIsSet) _reflector.ValueSerializer = LookupValueSerializer();

            return _reflector.ValueSerializer;
        }
    }

    public XamlValueConverter<XamlDeferringLoader> DeferringLoader
    {
        get
        {
            EnsureReflector();
            if (!_reflector.DeferringLoaderIsSet) _reflector.DeferringLoader = LookupDeferringLoader();

            return _reflector.DeferringLoader;
        }
    }

    public MemberInfo UnderlyingMember
    {
        get
        {
            if (!_underlyingMember.IsSet) _underlyingMember.SetIfNull(LookupUnderlyingMember());

            return _underlyingMember.Value;
        }
    }

    internal NullableReference<MemberInfo> UnderlyingMemberInternal => _underlyingMember;

    public bool IsReadOnly => GetFlag(BoolMemberBits.ReadOnly);

    public bool IsWriteOnly => GetFlag(BoolMemberBits.WriteOnly);

    public bool IsAttachable => _memberType == MemberType.Attachable;

    public bool IsEvent => GetFlag(BoolMemberBits.Event);

    public bool IsDirective => _memberType == MemberType.Directive;

    public IList<XamlMember> DependsOn
    {
        get
        {
            EnsureReflector();
            _reflector.DependsOn ??= LookupDependsOn() ?? ReadOnlyCollection<XamlMember>.Empty;

            return _reflector.DependsOn;
        }
    }

    public bool IsAmbient => GetFlag(BoolMemberBits.Ambient);

    public DesignerSerializationVisibility SerializationVisibility
    {
        get
        {
            EnsureReflector();
            if (!_reflector.DesignerSerializationVisibilityIsSet)
                _reflector.SerializationVisibility = LookupSerializationVisibility();

            return _reflector.SerializationVisibility ?? DesignerSerializationVisibility.Visible;
        }
    }

    public IReadOnlyDictionary<char, char> MarkupExtensionBracketCharacters
    {
        get
        {
            EnsureReflector();
            if (!_reflector.MarkupExtensionBracketCharactersArgumentIsSet)
            {
                _reflector.MarkupExtensionBracketCharactersArgument = LookupMarkupExtensionBracketCharacters();
                _reflector.MarkupExtensionBracketCharactersArgumentIsSet = true;
            }

            return _reflector.MarkupExtensionBracketCharactersArgument;
        }
    }

    // Note: distinguishes between null (unset) and string.Empty (explicitly set to empty or null)
    internal string ConstructorArgument
    {
        get
        {
            EnsureReflector();
            if (!_reflector.ConstructorArgumentIsSet) _reflector.ConstructorArgument = LookupConstructorArgument();

            return _reflector.ConstructorArgument;
        }
    }

    // Requires live reflection - only use from XOW/XOR
    internal object DefaultValue
    {
        get
        {
            EnsureDefaultValue();
            return _reflector.DefaultValue;
        }
    }

    internal MethodInfo Getter
    {
        get
        {
            EnsureReflector();
            if (!_reflector.GetterIsSet) _reflector.Getter = LookupUnderlyingGetter();

            return _reflector.Getter;
        }
    }

    // Requires live reflection - only use from XOW/XOR
    internal bool HasDefaultValue
    {
        get
        {
            EnsureDefaultValue();
            return !_reflector.DefaultValueIsNotPresent;
        }
    }

    internal bool HasSerializationVisibility
    {
        get
        {
            EnsureReflector();
            if (!_reflector.DesignerSerializationVisibilityIsSet)
                _reflector.SerializationVisibility = LookupSerializationVisibility();

            return _reflector.SerializationVisibility.HasValue;
        }
    }

    internal MethodInfo Setter
    {
        get
        {
            EnsureReflector();
            if (!_reflector.SetterIsSet) _reflector.Setter = LookupUnderlyingSetter();

            return _reflector.Setter;
        }
    }

    private bool IsReadPublicIgnoringType
    {
        get
        {
            EnsureReflector();
            var result = _reflector.GetFlag(BoolMemberBits.ReadPublic);
            if (!result.HasValue)
            {
                result = LookupIsReadPublic();
                _reflector.SetFlag(BoolMemberBits.ReadPublic, result.Value);
            }

            return result.Value;
        }
    }

    private bool IsWritePublicIgnoringType
    {
        get
        {
            EnsureReflector();
            var result = _reflector.GetFlag(BoolMemberBits.WritePublic);
            if (!result.HasValue)
            {
                result = LookupIsWritePublic();
                _reflector.SetFlag(BoolMemberBits.WritePublic, result.Value);
            }

            return result.Value;
        }
    }

    // This property needs to be checked before any attribute lookups on _reflector. It's not
    // only informational, it also ensures that the right state is initialized.
    private bool AreAttributesAvailable
    {
        get
        {
            EnsureReflector();

            // Make sure that AttributeProvider is initialized
            // Note: Don't short-circuit the AttributeProvider lookup, even if UnderlyingMember
            // is non-null; a derived class can use AttributeProvider to override attribute lookup

            // Volatile read/write of CustomAttributeProvider to make sure that threads that see
            // CustomAttributeProviderIsSet == true also see the write to _reflector.UnderlyingMember
            if (!_reflector.CustomAttributeProviderIsSetVolatile)
            {
                var attrProvider = LookupCustomAttributeProvider();
                if (attrProvider is null)
                    // Set the member that _reflector will use. Note this also ensures that
                    // _underlyingMember is initialized, so it's safe to access the field directly below.
                    _reflector.UnderlyingMember = UnderlyingMember;

                _reflector.SetCustomAttributeProviderVolatile(attrProvider);
            }

            return _reflector.CustomAttributeProvider is not null || UnderlyingMemberInternal.Value is not null;
        }
    }

    private XamlSchemaContext SchemaContext => DeclaringType.SchemaContext;

    public bool Equals(XamlMember other)
    {
        return this == other;
    }

    public virtual IList<string> GetXamlNamespaces()
    {
        return DeclaringType.GetXamlNamespaces();
    }

    public override string ToString()
    {
        Debug.Assert(DeclaringType is not null, "XamlDirective should not call base.ToString");
        return $"{DeclaringType}.{Name}";
    }

    // Security note:
    // Keep this internal so that people don't use it for real security decisions.
    // This is only for convenience filtering, we still depend on the CLR for our real security.
    //
    // Usage note: Assumes the declaring type is visible and is public or internal
    //
    // Extensibility note:
    // This is not overridable since it does not make sense in a non-CLR context.
    internal bool IsReadVisibleTo(Assembly accessingAssembly, Type accessingType)
    {
        if (IsReadPublicIgnoringType) return true;

        var getter = Getter;
        if (getter is not null)
            return MemberReflector.GenericArgumentsAreVisibleTo(getter, accessingAssembly, SchemaContext) &&
                   (MemberReflector.IsInternalVisibleTo(getter, accessingAssembly, SchemaContext) ||
                    MemberReflector.IsProtectedVisibleTo(getter, accessingType, SchemaContext));

        return false;
    }

    // See notes on IsReadVisibleTo
    internal bool IsWriteVisibleTo(Assembly accessingAssembly, Type accessingType)
    {
        if (IsWritePublicIgnoringType) return true;

        var setter = Setter;
        if (setter is not null)
            return MemberReflector.GenericArgumentsAreVisibleTo(setter, accessingAssembly, SchemaContext) &&
                   (MemberReflector.IsInternalVisibleTo(setter, accessingAssembly, SchemaContext) ||
                    MemberReflector.IsProtectedVisibleTo(setter, accessingType, SchemaContext));

        return false;
    }

    // If any new virtuals are added below, be sure to also override them in XamlDirective

    protected virtual XamlMemberInvoker LookupInvoker()
    {
        if (UnderlyingMember is not null) return new XamlMemberInvoker(this);

        return null;
    }

    protected virtual ICustomAttributeProvider LookupCustomAttributeProvider()
    {
        return null;
    }

    protected virtual XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
    {
        if (AreAttributesAvailable)
        {
            var loaderTypes = _reflector.GetAttributeTypes(typeof(XamlDeferLoadAttribute), 2);
            if (loaderTypes is not null)
                return SchemaContext.GetValueConverter<XamlDeferringLoader>(loaderTypes[0], null);
        }

        if (Type is not null) return Type.DeferringLoader;

        return null;
    }

    protected virtual IList<XamlMember> LookupDependsOn()
    {
        if (!AreAttributesAvailable) return null;

        var doPropertyNames = _reflector.GetAllAttributeContents<string>(typeof(DependsOnAttribute));
        if (doPropertyNames is null || doPropertyNames.Count == 0) return null;

        List<XamlMember> result = new();
        foreach (var name in doPropertyNames)
        {
            var member = DeclaringType.GetMember(name);

            // Normally we want to throw if property lookup fails to return anything
            // but here we can not throw because v3.0 does not
            if (member is not null) result.Add(member);
        }

        return XamlType.GetReadOnly(result);
    }

    private DesignerSerializationVisibility? LookupSerializationVisibility()
    {
        DesignerSerializationVisibility? result = null;
        if (AreAttributesAvailable)
            result = _reflector.GetAttributeValue<DesignerSerializationVisibility>(
                typeof(DesignerSerializationVisibilityAttribute));

        return result;
    }

    protected virtual bool LookupIsAmbient()
    {
        if (AreAttributesAvailable) return _reflector.IsAttributePresent(typeof(AmbientAttribute));

        return GetDefaultFlag(BoolMemberBits.Ambient);
    }

    protected virtual bool LookupIsEvent()
    {
        return UnderlyingMember is EventInfo;
    }

    // Note: this returns whether the member itself is public or not. The visibility of the
    // declaring type is considered in the IsReadPublic property, not here.
    protected virtual bool LookupIsReadPublic()
    {
        var getter = Getter;
        if (getter is not null && !getter.IsPublic) return false;

        return !IsWriteOnly;
    }

    protected virtual bool LookupIsReadOnly()
    {
        if (UnderlyingMember is not null) return Setter is null;

        return GetDefaultFlag(BoolMemberBits.ReadOnly);
    }

    protected virtual bool LookupIsUnknown()
    {
        if (_reflector is not null) return _reflector.IsUnknown;

        return UnderlyingMember is null;
    }

    protected virtual bool LookupIsWriteOnly()
    {
        if (UnderlyingMember is not null) return Getter is null;

        return GetDefaultFlag(BoolMemberBits.WriteOnly);
    }

    // Note: this returns whether the member itself is public or not. The visibility of the
    // declaring type is considered in the IsWritePublic property, not here.
    protected virtual bool LookupIsWritePublic()
    {
        var setter = Setter;
        if (setter is not null && !setter.IsPublic) return false;

        return !IsReadOnly;
    }

    protected virtual XamlType LookupTargetType()
    {
        if (IsAttachable)
        {
            var accessor = UnderlyingMember as MethodInfo;
            if (accessor is not null)
            {
                var parameters = accessor.GetParameters();
                if (parameters.Length > 0)
                {
                    var result = parameters[0].ParameterType;
                    return SchemaContext.GetXamlType(result);
                }
            }

            return XamlLanguage.Object;
        }

        return DeclaringType;
    }

    protected virtual XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        XamlValueConverter<TypeConverter> result = null;
        if (AreAttributesAvailable)
        {
            var converterType = _reflector.GetAttributeType(typeof(TypeConverterAttribute));
            if (converterType is not null) result = SchemaContext.GetValueConverter<TypeConverter>(converterType, null);
        }

        if (result is null && Type is not null) result = Type.TypeConverter;

        return result;
    }

    protected virtual XamlValueConverter<ValueSerializer> LookupValueSerializer()
    {
        XamlValueConverter<ValueSerializer> result = null;
        if (AreAttributesAvailable)
        {
            var converterType = _reflector.GetAttributeType(typeof(ValueSerializerAttribute));
            if (converterType is not null)
                result = SchemaContext.GetValueConverter<ValueSerializer>(converterType, null);
        }

        if (result is null && Type is not null) result = Type.ValueSerializer;

        return result;
    }

    protected virtual IReadOnlyDictionary<char, char> LookupMarkupExtensionBracketCharacters()
    {
        if (AreAttributesAvailable)
        {
            var bracketCharactersList =
                _reflector.GetBracketCharacterAttributes(typeof(MarkupExtensionBracketCharactersAttribute));
            if (bracketCharactersList is not null)
                _reflector.MarkupExtensionBracketCharactersArgument = bracketCharactersList;
        }

        return _reflector.MarkupExtensionBracketCharactersArgument;
    }

    protected virtual XamlType LookupType()
    {
        var systemType = LookupSystemType();
        return systemType is not null ? SchemaContext.GetXamlType(systemType) : null;
    }

    protected virtual MethodInfo LookupUnderlyingGetter()
    {
        EnsureReflector();
        // Through normal paths, _reflector.Getter should always be null here.
        // But a user could always call this protected method directly, so check just in case
        if (_reflector.Getter is not null) return _reflector.Getter;

        var pi = UnderlyingMember as PropertyInfo;
        return pi?.GetGetMethod(true);
    }

    protected virtual MethodInfo LookupUnderlyingSetter()
    {
        EnsureReflector();
        // Through normal paths, _reflector.Setter should always be null here.
        // But a user could always call this protected method directly, so check just in case
        if (_reflector.Setter is not null) return _reflector.Setter;

        var pi = UnderlyingMember as PropertyInfo;
        if (pi is not null) return pi.GetSetMethod(true);

        var ei = UnderlyingMember as EventInfo;
        return ei?.GetAddMethod(true);
    }

    protected virtual MemberInfo LookupUnderlyingMember()
    {
        // If UnderlyingMember wasn't set in ctor, this will return null.
        // If UnderlyingMember was set in ctor, it shouldn't be necessary to call this
        // (UnderlyingMember property will already be set), but returning the correct
        // value here just in case a users calls it anyway.
        return UnderlyingMemberInternal.Value;
    }

    private static void ValidateGetter(MethodInfo method, string argumentName)
    {
        if (method is null) return;

        if (method.GetParameters().Length != 1 || method.ReturnType == typeof(void))
            throw new ArgumentException(SR.IncorrectGetterParamNum, argumentName);
    }

    private static void ValidateSetter(MethodInfo method, string argumentName)
    {
        if (method is not null && method.GetParameters().Length != 2)
            throw new ArgumentException(SR.IncorrectSetterParamNum, argumentName);
    }

    private static bool GetDefaultFlag(BoolMemberBits flagBit)
    {
        return (BoolMemberBits.Default & flagBit) == flagBit;
    }

    private void CreateReflector()
    {
        var isUnknown = LookupIsUnknown();
        var reflector = isUnknown ? MemberReflector.UnknownReflector : new MemberReflector();
        Interlocked.CompareExchange(ref _reflector, reflector, null);
    }

    private void EnsureDefaultValue()
    {
        EnsureReflector();
        if (!_reflector.DefaultValueIsSet)
        {
            DefaultValueAttribute defaultValueAttrib = null;
            // Unlike other component-model attributes, DefaultValueAttribute is unsealed, and the
            // Value property is virtual. So we cannot reliably process DefaultValueAttribute in ROL.
            // The DefaultValue property is internal and is only called from XamlObjectReader, so it
            // is safe to use live reflection.
            if (AreAttributesAvailable)
            {
                var attributeProvider = _reflector.CustomAttributeProvider ?? UnderlyingMember;
                var attribs = attributeProvider.GetCustomAttributes(typeof(DefaultValueAttribute), true);
                if (attribs.Length > 0) defaultValueAttrib = (DefaultValueAttribute)attribs[0];
            }

            if (defaultValueAttrib is not null)
                _reflector.DefaultValue = defaultValueAttrib.Value;
            else
                _reflector.DefaultValueIsNotPresent = true;
        }
    }

    // We call this method a lot. Keep it really small, to make sure it inlines.
    private void EnsureReflector()
    {
        if (_reflector is null) CreateReflector();
    }

    private bool GetFlag(BoolMemberBits flagBit)
    {
        EnsureReflector();
        var result = _reflector.GetFlag(flagBit);
        if (!result.HasValue)
        {
            result = LookupBooleanValue(flagBit);
            _reflector.SetFlag(flagBit, result.Value);
        }

        return result.Value;
    }

    private bool LookupBooleanValue(BoolMemberBits flag)
    {
        bool result;
        switch (flag)
        {
            case BoolMemberBits.Ambient:
                result = LookupIsAmbient();
                break;
            case BoolMemberBits.Event:
                result = LookupIsEvent();
                break;
            case BoolMemberBits.ReadOnly:
                result = LookupIsReadOnly();
                break;
            case BoolMemberBits.ReadPublic:
                result = LookupIsReadPublic();
                break;
            case BoolMemberBits.WriteOnly:
                result = LookupIsWriteOnly();
                break;
            case BoolMemberBits.WritePublic:
                result = LookupIsWritePublic();
                break;
            default:
                Debug.Fail("Enum out of range");
                result = GetDefaultFlag(flag);
                break;
        }

        return result;
    }

    private string LookupConstructorArgument()
    {
        string result = null;
        if (AreAttributesAvailable) result = _reflector.GetAttributeString(typeof(ConstructorArgumentAttribute), out _);

        return result;
    }

    private Type LookupSystemType()
    {
        var underlyingMember = UnderlyingMember;
        var pi = underlyingMember as PropertyInfo;
        if (pi is not null) return pi.PropertyType;

        var ei = underlyingMember as EventInfo;
        if (ei is not null) return ei.EventHandlerType;

        var mi = underlyingMember as MethodInfo;
        if (mi is not null)
        {
            if (mi.ReturnType is not null && mi.ReturnType != typeof(void)) return mi.ReturnType;

            var parameters = mi.GetParameters();
            if (parameters.Length == 2) return parameters[1].ParameterType;
        }

        return null;
    }


    public override bool Equals(object obj)
    {
        var member = obj as XamlMember;
        return this == member;
    }

    public override int GetHashCode()
    {
        Debug.Assert(DeclaringType is not null, "XamlDirective should not call into base.GetHashCode");
        return (Name is null ? 0 : Name.GetHashCode()) ^ (int)_memberType ^ DeclaringType.GetHashCode();
    }

    public static bool operator ==(XamlMember xamlMember1, XamlMember xamlMember2)
    {
        if (ReferenceEquals(xamlMember1, xamlMember2)) return true;

        if (xamlMember1 is null || xamlMember2 is null) return false;

        if (xamlMember1._memberType != xamlMember2._memberType || xamlMember1.Name != xamlMember2.Name) return false;

        if (xamlMember1.IsDirective)
        {
            Debug.Assert(xamlMember2.IsDirective);
            // DeclaringType is null for directives, so we need to compare namespaces.
            // Known and unknown directives are equal if the names and namespaces match
            return XamlDirective.NamespacesAreEqual((XamlDirective)xamlMember1, (XamlDirective)xamlMember2);
        }

        // Known and unknown members are not equal, even if they otherwise match
        return xamlMember1.DeclaringType == xamlMember2.DeclaringType &&
               xamlMember1.IsUnknown == xamlMember2.IsUnknown;
    }

    public static bool operator !=(XamlMember xamlMember1, XamlMember xamlMember2)
    {
        return !(xamlMember1 == xamlMember2);
    }


    private enum MemberType : byte
    {
        Instance,
        Attachable,
        Directive
    }
}