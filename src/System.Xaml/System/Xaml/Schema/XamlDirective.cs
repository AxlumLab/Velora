// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Xaml.Schema;

namespace System.Xaml;

public class XamlDirective : XamlMember
{
    private readonly ReadOnlyCollection<string> _xamlNamespaces;

    internal XamlDirective(ReadOnlyCollection<string> immutableXamlNamespaces, string name,
        AllowedMemberLocations allowedLocation, MemberReflector reflector)
        : base(name, reflector)
    {
#if DEBUG
        Debug.Assert(immutableXamlNamespaces is not null);
        foreach (var ns in immutableXamlNamespaces) Debug.Assert(ns is not null);
#endif
        _xamlNamespaces = immutableXamlNamespaces;
        AllowedLocation = allowedLocation;
    }

    public XamlDirective(IEnumerable<string> xamlNamespaces, string name, XamlType xamlType,
        XamlValueConverter<TypeConverter> typeConverter, AllowedMemberLocations allowedLocation)
        : base(name, new MemberReflector(xamlType, typeConverter))
    {
        ArgumentNullException.ThrowIfNull(xamlType);
        ArgumentNullException.ThrowIfNull(xamlNamespaces);

        List<string> nsList = new(xamlNamespaces);
        foreach (var ns in nsList)
            if (ns is null)
                throw new ArgumentException(SR.CollectionCannotContainNulls, nameof(xamlNamespaces));

        _xamlNamespaces = nsList.AsReadOnly();
        AllowedLocation = allowedLocation;
    }

    public XamlDirective(string xamlNamespace, string name)
        : base(name, null)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace);

        _xamlNamespaces = new ReadOnlyCollection<string>(new[] { xamlNamespace });
        AllowedLocation = AllowedMemberLocations.Any;
    }

    public AllowedMemberLocations AllowedLocation { get; }

    public override int GetHashCode()
    {
        var result = Name is null ? 0 : Name.GetHashCode();

        var ns = _xamlNamespaces;
        for (var i = 0; i < ns.Count; i++) result ^= ns[i].GetHashCode();

        return result;
    }

    public override string ToString()
    {
        if (_xamlNamespaces.Count > 0) return $"{{{_xamlNamespaces[0]}}}{Name}";

        return Name;
    }

    public override IList<string> GetXamlNamespaces()
    {
        return _xamlNamespaces;
    }

    // We use the private field _xamlNamespaces to avoid expensive lookups or mutable
    // return values from overriden implementations of GetXamlNamespaces. But this will produce
    // hard-to-understand behavior if the namespaces returned from GetXamlNamespaces are different
    // from the ones passed in the ctor. Ideally we would provide overridable equality here.
    internal static bool NamespacesAreEqual(XamlDirective directive1, XamlDirective directive2)
    {
        var ns1 = directive1._xamlNamespaces;
        var ns2 = directive2._xamlNamespaces;

        if (ns1.Count != ns2.Count) return false;

        for (var i = 0; i < ns1.Count; i++)
            if (ns1[i] != ns2[i])
                return false;

        return true;
    }

    protected sealed override XamlMemberInvoker LookupInvoker()
    {
        return XamlMemberInvoker.DirectiveInvoker;
    }

    protected sealed override ICustomAttributeProvider LookupCustomAttributeProvider()
    {
        return null;
    }

    protected sealed override IList<XamlMember> LookupDependsOn()
    {
        return null;
    }

    protected sealed override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
    {
        return null;
    }

    protected sealed override bool LookupIsAmbient()
    {
        return false;
    }

    protected sealed override bool LookupIsEvent()
    {
        return false;
    }

    protected sealed override bool LookupIsReadOnly()
    {
        return false;
    }

    protected sealed override bool LookupIsReadPublic()
    {
        return true;
    }

    protected sealed override bool LookupIsUnknown()
    {
        return IsUnknown;
    }

    protected sealed override bool LookupIsWriteOnly()
    {
        return false;
    }

    protected sealed override bool LookupIsWritePublic()
    {
        return true;
    }

    protected sealed override XamlType LookupTargetType()
    {
        return null;
    }

    protected sealed override XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        // We set this value in ctor, so this call won't produce infinite loop
        return TypeConverter;
    }

    protected sealed override XamlType LookupType()
    {
        // We set this value in ctor, so this call won't produce infinite loop
        return Type;
    }

    protected sealed override MethodInfo LookupUnderlyingGetter()
    {
        return null;
    }

    protected sealed override MemberInfo LookupUnderlyingMember()
    {
        return null;
    }

    protected sealed override MethodInfo LookupUnderlyingSetter()
    {
        return null;
    }
}