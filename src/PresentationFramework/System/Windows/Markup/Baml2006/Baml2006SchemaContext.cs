// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using XamlReader = System.Windows.Markup.XamlReader;

namespace System.Windows.Baml2006;

internal partial class Baml2006SchemaContext : XamlSchemaContext
{
    internal const short StaticExtensionTypeId = 602;
    internal const short StaticResourceTypeId = 603;
    internal const short DynamicResourceTypeId = 189;
    internal const short TemplateBindingTypeId = 634;
    internal const short TypeExtensionTypeId = 691;
    internal const string WpfNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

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


    // Assignments to these collections are idempotent, thus threadsafe
    private readonly List<BamlAssembly> _bamlAssembly = new();
    private readonly List<object> _bamlProperty = new();
    private readonly List<string> _bamlString = new();
    private readonly List<object> _bamlType = new();
    private readonly Dictionary<string, short[]> _bamlXmlnsMappings = new();

    private readonly XamlSchemaContext _parentSchemaContext;

    private readonly object _syncObject = new();

    public Baml2006SchemaContext(Assembly localAssembly) :
        this(localAssembly, XamlReader.BamlSharedSchemaContext)
    {
    }

    internal Baml2006SchemaContext(Assembly localAssembly, XamlSchemaContext parentSchemaContext)
        : base(Array.Empty<Assembly>())
    {
        LocalAssembly = localAssembly;
        _parentSchemaContext = parentSchemaContext;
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

    internal Assembly LocalAssembly { get; }

    internal Baml2006ReaderSettings Settings { get; set; }


    public override bool TryGetCompatibleXamlNamespace(string xamlNamespace, out string compatibleNamespace)
    {
        return _parentSchemaContext.TryGetCompatibleXamlNamespace(xamlNamespace, out compatibleNamespace);
    }

    public override XamlDirective GetXamlDirective(string xamlNamespace, string name)
    {
        return _parentSchemaContext.GetXamlDirective(xamlNamespace, name);
    }

    public override IEnumerable<string> GetAllXamlNamespaces()
    {
        return _parentSchemaContext.GetAllXamlNamespaces();
    }

    public override ICollection<XamlType> GetAllXamlTypes(string xamlNamespace)
    {
        return _parentSchemaContext.GetAllXamlTypes(xamlNamespace);
    }

    public override string GetPreferredPrefix(string xmlns)
    {
        return _parentSchemaContext.GetPreferredPrefix(xmlns);
    }

    public override XamlType GetXamlType(Type type)
    {
        return _parentSchemaContext.GetXamlType(type);
    }

    protected override XamlType GetXamlType(string xamlNamespace, string name, params XamlType[] typeArguments)
    {
        EnsureXmlnsAssembliesLoaded(xamlNamespace);
        XamlTypeName fullTypeName = new() { Namespace = xamlNamespace, Name = name };
        if (typeArguments != null)
            foreach (var typeArg in typeArguments)
                fullTypeName.TypeArguments.Add(new XamlTypeName(typeArg));

        return _parentSchemaContext.GetXamlType(fullTypeName);
    }


    internal void Reset()
    {
        lock (_syncObject)
        {
            _bamlAssembly.Clear();
            _bamlType.Clear();
            _bamlProperty.Clear();
            _bamlString.Clear();
            _bamlXmlnsMappings.Clear();
        }
    }


    internal Assembly GetAssembly(short assemblyId)
    {
        if (TryGetBamlAssembly(assemblyId, out var bamlAssembly)) return ResolveAssembly(bamlAssembly);

        throw new KeyNotFoundException();
    }

    internal string GetAssemblyName(short assemblyId)
    {
        if (TryGetBamlAssembly(assemblyId, out var bamlAssembly)) return bamlAssembly.Name;

        throw new KeyNotFoundException(SR.Format(SR.BamlAssemblyIdNotFound,
            assemblyId.ToString(TypeConverterHelper.InvariantEnglishUS)));
    }

    internal Type GetClrType(short typeId)
    {
        if (TryGetBamlType(typeId, out var bamlType, out var xamlType))
        {
            if (xamlType != null) return xamlType.UnderlyingType;
            return ResolveBamlTypeToType(bamlType);
        }

        throw new KeyNotFoundException(SR.Format(SR.BamlTypeIdNotFound,
            typeId.ToString(TypeConverterHelper.InvariantEnglishUS)));
    }

    internal XamlType GetXamlType(short typeId)
    {
        if (TryGetBamlType(typeId, out var bamlType, out var xamlType))
        {
            if (xamlType != null) return xamlType;
            return ResolveBamlType(bamlType, typeId);
        }

        throw new KeyNotFoundException(SR.Format(SR.BamlTypeIdNotFound,
            typeId.ToString(TypeConverterHelper.InvariantEnglishUS)));
    }

    internal DependencyProperty GetDependencyProperty(short propertyId)
    {
        var member = GetProperty(propertyId, false);
        var wpfMember = member as WpfXamlMember;
        if (wpfMember != null)
        {
            Debug.Assert(wpfMember.DependencyProperty != null);
            return wpfMember.DependencyProperty;
        }

        throw new KeyNotFoundException();
    }

    internal XamlMember GetProperty(short propertyId, XamlType parentType)
    {
        if (TryGetBamlProperty(propertyId, out var bamlProperty, out var xamlMember))
        {
            if (xamlMember != null) return xamlMember;
            var declaringType = GetXamlType(bamlProperty.DeclaringTypeId);

            // If the parent type & declaring type are assignable, then it could
            // be either a regular property or attachable.
            if (parentType.CanAssignTo(declaringType))
            {
                xamlMember = declaringType.GetMember(bamlProperty.Name);
                if (xamlMember == null) xamlMember = declaringType.GetAttachableMember(bamlProperty.Name);
            }
            else
            {
                //If not assignable, it has to be an attachable member
                xamlMember = declaringType.GetAttachableMember(bamlProperty.Name);
            }

            lock (_syncObject)
            {
                _bamlProperty[propertyId] = xamlMember;
            }

            return xamlMember;
        }

        throw new KeyNotFoundException();
    }


    internal XamlMember GetProperty(short propertyId, bool isAttached)
    {
        if (TryGetBamlProperty(propertyId, out var bamlProperty, out var xamlMember))
        {
            XamlType declaringType;
            if (xamlMember != null)
            {
                // If we ask for the Attachable member and we cached the non-Attachable
                // member, look for the correct member
                if (xamlMember.IsAttachable != isAttached)
                {
                    declaringType = xamlMember.DeclaringType;
                    if (isAttached)
                        xamlMember = declaringType.GetAttachableMember(xamlMember.Name);
                    else
                        xamlMember = declaringType.GetMember(xamlMember.Name);
                }

                return xamlMember;
            }

            declaringType = GetXamlType(bamlProperty.DeclaringTypeId);
            if (isAttached)
                xamlMember = declaringType.GetAttachableMember(bamlProperty.Name);
            else
                xamlMember = declaringType.GetMember(bamlProperty.Name);
            lock (_syncObject)
            {
                _bamlProperty[propertyId] = xamlMember;
            }

            return xamlMember;
        }

        throw new KeyNotFoundException();
    }

    internal XamlType GetPropertyDeclaringType(short propertyId)
    {
        // IsAttachable doesn't matter since we're only looking for the DeclaringType
        if (TryGetBamlProperty(propertyId, out var bamlProperty, out var xamlMember))
        {
            if (xamlMember != null) return xamlMember.DeclaringType;
            return GetXamlType(bamlProperty.DeclaringTypeId);
        }

        throw new KeyNotFoundException();
    }

    internal string GetPropertyName(short propertyId, bool fullName)
    {
        // IsAttachable doesn't matter since we're only looking for the name
        if (TryGetBamlProperty(propertyId, out var bamlProperty, out var xamlMember))
        {
            if (xamlMember != null) return xamlMember.Name;
            return bamlProperty.Name;
        }

        throw new KeyNotFoundException();
    }

    internal string GetString(short stringId)
    {
        string result;
        lock (_syncObject)
        {
            if (stringId >= 0 && stringId < _bamlString.Count)
                result = _bamlString[stringId];
            else
                result = KnownTypes.GetKnownString(stringId);
        }

        if (result == null) throw new KeyNotFoundException();

        return result;
    }

    internal void AddAssembly(short assemblyId, string assemblyName)
    {
        if (assemblyId < 0) throw new ArgumentOutOfRangeException(nameof(assemblyId));

        ArgumentNullException.ThrowIfNull(assemblyName);

        lock (_bamlAssembly)
        {
            if (assemblyId == _bamlAssembly.Count)
            {
                BamlAssembly assembly = new(assemblyName);
                _bamlAssembly.Add(assembly);
            }
            else if (assemblyId > _bamlAssembly.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(assemblyId),
                    SR.Format(SR.AssemblyIdOutOfSequence, assemblyId));
            }
        }
        // Duplicate IDs (assemblyId < _bamlAssembly.Count) are ignored
    }

    internal void AddXamlType(short typeId, short assemblyId, string typeName, TypeInfoFlags flags)
    {
        if (typeId < 0) throw new ArgumentOutOfRangeException(nameof(typeId));

        ArgumentNullException.ThrowIfNull(typeName);

        lock (_syncObject)
        {
            if (typeId == _bamlType.Count)
            {
                BamlType type = new(assemblyId, typeName)
                {
                    Flags = flags
                };
                _bamlType.Add(type);
            }
            else if (typeId > _bamlType.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(typeId), SR.Format(SR.TypeIdOutOfSequence, typeId));
            }
        }
        // Duplicate IDs (typeID < _bamlType.Count) are ignored
    }

    internal void AddProperty(short propertyId, short declaringTypeId, string propertyName)
    {
        if (propertyId < 0) throw new ArgumentOutOfRangeException(nameof(propertyId));

        ArgumentNullException.ThrowIfNull(propertyName);

        lock (_syncObject)
        {
            if (propertyId == _bamlProperty.Count)
            {
                BamlProperty property = new(declaringTypeId, propertyName);
                _bamlProperty.Add(property);
            }
            else if (propertyId > _bamlProperty.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(propertyId),
                    SR.Format(SR.PropertyIdOutOfSequence, propertyId));
            }
        }
        // Duplicate IDs (propertyId < _bamlProperty.Count) are ignored
    }

    internal void AddString(short stringId, string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        lock (_syncObject)
        {
            if (stringId == _bamlString.Count)
                _bamlString.Add(value);
            else if (stringId > _bamlString.Count)
                throw new ArgumentOutOfRangeException(nameof(stringId), SR.Format(SR.StringIdOutOfSequence, stringId));
        }
        // Duplicate IDs (stringId < _bamlString.Count) are ignored
    }

    internal void AddXmlnsMapping(string xmlns, short[] assemblies)
    {
        lock (_syncObject)
        {
            // If there are duplicate records for the same namespace, we overwrite
            _bamlXmlnsMappings[xmlns] = assemblies;
        }
    }


    private void EnsureXmlnsAssembliesLoaded(string xamlNamespace)
    {
        short[] assemblies;
        lock (_syncObject)
        {
            _bamlXmlnsMappings.TryGetValue(xamlNamespace, out assemblies);
        }

        if (assemblies != null)
            foreach (var assembly in assemblies)
                // Ensure that the assembly is loaded
                GetAssembly(assembly);
    }

    private Assembly ResolveAssembly(BamlAssembly bamlAssembly)
    {
        if (bamlAssembly.Assembly != null) return bamlAssembly.Assembly;

        AssemblyName assemblyName = new(bamlAssembly.Name);
        bamlAssembly.Assembly = MS.Internal.WindowsBase.SafeSecurityHelper.GetLoadedAssembly(assemblyName);
        if (bamlAssembly.Assembly == null)
        {
            var publicKeyToken = assemblyName.GetPublicKeyToken();
            if (assemblyName.Version != null || assemblyName.CultureInfo != null || publicKeyToken != null)
                try
                {
                    bamlAssembly.Assembly = Assembly.Load(assemblyName.FullName);
                }
                catch
                {
                    // Fall back to short name match.
                    if (bamlAssembly.Assembly == null)
                    {
                        // First try to match the local assembly (which may be in the LoadFrom/LoadFile context)
                        if (MatchesLocalAssembly(assemblyName.Name, publicKeyToken))
                        {
                            bamlAssembly.Assembly = LocalAssembly;
                        }
                        // Otherwise try Assembly.Load
                        else
                        {
                            AssemblyName shortName = new(assemblyName.Name);
                            if (publicKeyToken != null) shortName.SetPublicKeyToken(publicKeyToken);
                            bamlAssembly.Assembly = Assembly.Load(shortName);
                        }
                    }
                }
            else
                // Only a short name was provided.
                // Don't need to check for local assembly match, because if it matched the local
                // assembly, we would have caught it in GetLoadedAssembly up above.
                bamlAssembly.Assembly = Assembly.LoadWithPartialName(assemblyName.Name);
        }

        return bamlAssembly.Assembly;
    }

    private bool MatchesLocalAssembly(string shortName, byte[] publicKeyToken)
    {
        if (LocalAssembly == null) return false;
        AssemblyName localAssemblyName = new(LocalAssembly.FullName);
        if (shortName != localAssemblyName.Name) return false;
        if (publicKeyToken == null) return true;
        return MS.Internal.PresentationFramework.SafeSecurityHelper.IsSameKeyToken(
            publicKeyToken, localAssemblyName.GetPublicKeyToken());
    }

    private Type ResolveBamlTypeToType(BamlType bamlType)
    {
        if (TryGetBamlAssembly(bamlType.AssemblyId, out var bamlAssembly))
        {
            var assembly = ResolveAssembly(bamlAssembly);
            if (assembly != null) return assembly.GetType(bamlType.Name, false);
        }

        return null;
    }

    private XamlType ResolveBamlType(BamlType bamlType, short typeId)
    {
        var type = ResolveBamlTypeToType(bamlType);
        if (type != null)
        {
            bamlType.ClrNamespace = type.Namespace;
            var xType = _parentSchemaContext.GetXamlType(type);
            lock (_syncObject)
            {
                _bamlType[typeId] = xType;
            }

            return xType;
        }

        // NOTE: If XamlSchemaContext to can provide an UnknownType of name bamlType.Name
        // return a new UnknownType instead of throwing NotImplemented. 
        // return bamlType.XamlType = new UnknownType(new XamlTypeName(bamlType.Name), this, null);
        throw new NotImplementedException();
    }

    private bool TryGetBamlAssembly(short assemblyId, out BamlAssembly bamlAssembly)
    {
        lock (_syncObject)
        {
            if (assemblyId >= 0 && assemblyId < _bamlAssembly.Count)
            {
                bamlAssembly = _bamlAssembly[assemblyId];
                return true;
            }
        }

        var assembly = KnownTypes.GetKnownAssembly(assemblyId);
        if (assembly != null)
        {
            bamlAssembly = new BamlAssembly(assembly);
            return true;
        }

        bamlAssembly = null;
        return false;
    }

    private bool TryGetBamlType(short typeId, out BamlType bamlType, out XamlType xamlType)
    {
        bamlType = null;
        xamlType = null;
        lock (_syncObject)
        {
            if (typeId >= 0 && typeId < _bamlType.Count)
            {
                var type = _bamlType[typeId];
                bamlType = type as BamlType;
                xamlType = type as XamlType;
                return type != null;
            }
        }

        if (typeId < 0)
        {
            if (_parentSchemaContext == XamlReader.BamlSharedSchemaContext)
                xamlType = XamlReader.BamlSharedSchemaContext.GetKnownBamlType(typeId);
            else
                xamlType = _parentSchemaContext.GetXamlType(KnownTypes.GetKnownType(typeId));

            return true;
        }

        return bamlType != null;
    }

    private bool TryGetBamlProperty(short propertyId, out BamlProperty bamlProperty, out XamlMember xamlMember)
    {
        lock (_syncObject)
        {
            if (propertyId >= 0 && propertyId < _bamlProperty.Count)
            {
                var property = _bamlProperty[propertyId];
                xamlMember = property as XamlMember;
                bamlProperty = property as BamlProperty;
                return true;
            }
        }

        if (propertyId < 0)
        {
            if (_parentSchemaContext == XamlReader.BamlSharedSchemaContext)
            {
                xamlMember = XamlReader.BamlSharedSchemaContext.GetKnownBamlMember(propertyId);
            }
            else
            {
                KnownTypes.GetKnownProperty(propertyId, out var typeId, out var propertyName);
                xamlMember = GetXamlType(typeId).GetMember(propertyName);
            }

            bamlProperty = null;
            return true;
        }

        xamlMember = null;
        bamlProperty = null;
        return false;
    }


    private sealed class BamlAssembly
    {
        // Information needed to resolve a BamlAssembly to a CLR Assembly
        public readonly string Name;

        // Resolved BamlAssembly information
        internal Assembly Assembly;

        public BamlAssembly(string name)
        {
            ArgumentNullException.ThrowIfNull(name);

            Name = name;
            Assembly = null;
        }

        public BamlAssembly(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);

            Name = null;
            Assembly = assembly;
        }
    }

    private sealed class BamlType
    {
        // Information needed to resolve a BamlType to a XamlType
        public readonly short AssemblyId;
        public readonly string Name;

        // Resolved BamlType information
        public string ClrNamespace;
        public TypeInfoFlags Flags;

        public BamlType(short assemblyId, string name)
        {
            ArgumentNullException.ThrowIfNull(name);

            AssemblyId = assemblyId;
            Name = name;
        }
    }

    private sealed class BamlProperty
    {
        // Information needed to resolve a BamlProperty to a XamlMember
        public readonly short DeclaringTypeId;
        public readonly string Name;

        public BamlProperty(short declaringTypeId, string name)
        {
            ArgumentNullException.ThrowIfNull(name);

            DeclaringTypeId = declaringTypeId;
            Name = name;
        }
    }


    [Flags]
    internal enum TypeInfoFlags : byte
    {
        Internal = 0x1,
        UnusedTwo = 0x2,
        UnusedThree = 0x4
    }
}