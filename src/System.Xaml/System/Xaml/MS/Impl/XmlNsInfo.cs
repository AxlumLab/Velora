// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Xaml.Schema;
using MS.Internal;

namespace System.Xaml.MS.Impl;

internal class XmlNsInfo
{
    private readonly WeakReference _assembly;
    private readonly bool _fullyQualifyAssemblyName;
    private IList<CustomAttributeData> _attributeData;

    // Note this, is the only dictionary that we synchronize, because XamlSchemaContext adds to it
    private ConcurrentDictionary<string, IList<string>> _clrToXmlNs;

    private ICollection<AssemblyName> _internalsVisibleTo;

    private IList<XmlNsDefinition> _nsDefs;

    private Dictionary<string, string> _oldToNewNs;

    private Dictionary<string, string> _prefixes;

    private string _rootNamespace;

    internal XmlNsInfo(Assembly assembly, bool fullyQualifyAssemblyName)
    {
        _assembly = new WeakReference(assembly);
        _fullyQualifyAssemblyName = fullyQualifyAssemblyName;
    }
    // Thread-safety: any lazily initalized fields in this class must be assigned idempotently.
    // I.e. never assign until the result is complete; and if multiple threads are assigning
    // at the same time, the results should be equivalent.

    // This property will always be non-null, unless the assembly is a collectible dynamic
    // assembly, and gets unloaded.
    internal Assembly Assembly => (Assembly)_assembly.Target;

    internal IList<XmlNsDefinition> NsDefs
    {
        get
        {
            _nsDefs ??= LoadNsDefs();

            return _nsDefs;
        }
    }

    internal ConcurrentDictionary<string, IList<string>> ClrToXmlNs
    {
        get
        {
            _clrToXmlNs ??= LoadClrToXmlNs();

            return _clrToXmlNs;
        }
    }

    internal ICollection<AssemblyName> InternalsVisibleTo
    {
        get
        {
            _internalsVisibleTo ??= LoadInternalsVisibleTo();

            return _internalsVisibleTo;
        }
    }

    internal Dictionary<string, string> OldToNewNs
    {
        get
        {
            _oldToNewNs ??= LoadOldToNewNs();

            return _oldToNewNs;
        }
    }

    internal Dictionary<string, string> Prefixes
    {
        get
        {
            _prefixes ??= LoadPrefixes();

            return _prefixes;
        }
    }

    internal string RootNamespace
    {
        get
        {
            _rootNamespace ??= LoadRootNamespace() ?? string.Empty;

            return _rootNamespace;
        }
    }

    private void EnsureReflectionOnlyAttributeData()
    {
        if (_attributeData is null)
        {
            // We don't scoop RefOnly assemblies out of the AppDomain; they'll always be rooted
            // in XamlSchemaContext._referenceAssemblies or _xmlnsInfoForUnreferencedAssemblies.
            // So they should never be collected.
            Debug.Assert(Assembly is not null, "RefOnly assemblies shouldn't be GCed");
            _attributeData = Assembly.GetCustomAttributesData();
        }
    }

    internal static string GetPreferredPrefix(string prefix1, string prefix2)
    {
        if (prefix1.Length < prefix2.Length) return prefix1;

        if (prefix2.Length < prefix1.Length) return prefix2;

        if (StringComparer.Ordinal.Compare(prefix1, prefix2) < 0) return prefix1;

        return prefix2;
    }

    private IList<XmlNsDefinition> LoadNsDefs()
    {
        IList<XmlNsDefinition> result = new List<XmlNsDefinition>();

        var assembly = Assembly;
        if (assembly is null) return result;

        if (assembly.ReflectionOnly)
        {
            EnsureReflectionOnlyAttributeData();
            foreach (var cad in _attributeData)
                if (LooseTypeExtensions.AssemblyQualifiedNameEquals(cad.Constructor.DeclaringType,
                        typeof(XmlnsDefinitionAttribute)))
                {
                    // WPF 3.0 ignores XmlnsDefinitionAttribute.AssemblyName, and so do we
                    var xmlns = cad.ConstructorArguments[0].Value as string;
                    var clrns = cad.ConstructorArguments[1].Value as string;
                    LoadNsDefHelper(result, xmlns, clrns, assembly);
                }
        }
        else
        {
            Attribute[] attributes;
            attributes = Attribute.GetCustomAttributes(assembly, typeof(XmlnsDefinitionAttribute));
            foreach (var attr in attributes)
            {
                var xmlnsDefAttr = (XmlnsDefinitionAttribute)attr;

                var xmlns = xmlnsDefAttr.XmlNamespace;
                var clrns = xmlnsDefAttr.ClrNamespace;
                LoadNsDefHelper(result, xmlns, clrns, assembly);
            }
        }

        return result;
    }

    private void LoadNsDefHelper(IList<XmlNsDefinition> result, string xmlns, string clrns, Assembly assembly)
    {
        if (string.IsNullOrEmpty(xmlns) || clrns is null)
            throw new XamlSchemaException(SR.Format(SR.BadXmlnsDefinition, assembly.FullName));

        result.Add(new XmlNsDefinition { ClrNamespace = clrns, XmlNamespace = xmlns });
    }

    private ConcurrentDictionary<string, IList<string>> LoadClrToXmlNs()
    {
        var result =
            XamlSchemaContext.CreateDictionary<string, IList<string>>();

        var assembly = Assembly;
        if (assembly is null) return result;

        foreach (var nsDef in NsDefs)
        {
            if (!result.TryGetValue(nsDef.ClrNamespace, out var xmlNamespaceList))
            {
                xmlNamespaceList = new List<string>();
                result.TryAdd(nsDef.ClrNamespace, xmlNamespaceList);
            }

            xmlNamespaceList.Add(nsDef.XmlNamespace);
        }

        var assemblyName = _fullyQualifyAssemblyName
            ? assembly.FullName
            : ReflectionUtils.GetAssemblyPartialName(assembly).ToString();
        foreach (var clrToXmlNs in result)
        {
            // Sort namespaces in preference order
            var nsList = (List<string>)clrToXmlNs.Value;
            NamespaceComparer comparer = new(this, assembly);
            nsList.Sort(comparer.CompareNamespacesByPreference);
            // Add clr-namespace form as last choice
            var clrNsUri = ClrNamespaceUriParser.GetUri(clrToXmlNs.Key, assemblyName);
            nsList.Add(clrNsUri);
        }

        // Convert to read-only lists so we can safely return these from public API
        MakeListsImmutable(result);
        return result;
    }

    private ICollection<AssemblyName> LoadInternalsVisibleTo()
    {
        var result = new List<AssemblyName>();

        var assembly = Assembly;
        if (assembly is null) return result;

        if (assembly.ReflectionOnly)
        {
            EnsureReflectionOnlyAttributeData();
            foreach (var cad in _attributeData)
                if (LooseTypeExtensions.AssemblyQualifiedNameEquals(cad.Constructor.DeclaringType,
                        typeof(InternalsVisibleToAttribute)))
                {
                    var assemblyName = cad.ConstructorArguments[0].Value as string;
                    LoadInternalsVisibleToHelper(result, assemblyName, assembly);
                }
        }
        else
        {
            var attributes = Attribute.GetCustomAttributes(assembly, typeof(InternalsVisibleToAttribute));
            for (var i = 0; i < attributes.Length; i++)
            {
                var ivAttrib = (InternalsVisibleToAttribute)attributes[i];
                LoadInternalsVisibleToHelper(result, ivAttrib.AssemblyName, assembly);
            }
        }

        return result;
    }

    private void LoadInternalsVisibleToHelper(List<AssemblyName> result, string assemblyName, Assembly assembly)
    {
        if (assemblyName is null)
            throw new XamlSchemaException(SR.Format(SR.BadInternalsVisibleTo1, assembly.FullName));

        try
        {
            result.Add(new AssemblyName(assemblyName));
        }
        catch (ArgumentException ex)
        {
            throw new XamlSchemaException(SR.Format(SR.BadInternalsVisibleTo2, assemblyName, assembly.FullName), ex);
        }

        // AssemblyName.ctor throws FLE on malformed assembly name
        catch (FileLoadException ex)
        {
            throw new XamlSchemaException(SR.Format(SR.BadInternalsVisibleTo2, assemblyName, assembly.FullName), ex);
        }
    }

    private Dictionary<string, string> LoadOldToNewNs()
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);

        var assembly = Assembly;
        if (assembly is null) return result;

        if (assembly.ReflectionOnly)
        {
            EnsureReflectionOnlyAttributeData();

            foreach (var cad in _attributeData)
                if (LooseTypeExtensions.AssemblyQualifiedNameEquals(cad.Constructor.DeclaringType,
                        typeof(XmlnsCompatibleWithAttribute)))
                {
                    var oldns = cad.ConstructorArguments[0].Value as string;
                    var newns = cad.ConstructorArguments[1].Value as string;
                    LoadOldToNewNsHelper(result, oldns, newns, assembly);
                }
        }
        else
        {
            var attributes = Attribute.GetCustomAttributes(assembly, typeof(XmlnsCompatibleWithAttribute));
            foreach (var attr in attributes)
            {
                // Read in the attribute value
                var xmlnsCompatAttr = (XmlnsCompatibleWithAttribute)attr;
                LoadOldToNewNsHelper(result, xmlnsCompatAttr.OldNamespace, xmlnsCompatAttr.NewNamespace, assembly);
            }
        }

        return result;
    }

    private void LoadOldToNewNsHelper(Dictionary<string, string> result, string oldns, string newns, Assembly assembly)
    {
        if (string.IsNullOrEmpty(newns) || string.IsNullOrEmpty(oldns))
            throw new XamlSchemaException(SR.Format(SR.BadXmlnsCompat, assembly.FullName));

        if (result.ContainsKey(oldns))
            throw new XamlSchemaException(SR.Format(SR.DuplicateXmlnsCompat, assembly.FullName, oldns));

        result.Add(oldns, newns);
    }

    private Dictionary<string, string> LoadPrefixes()
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);

        var assembly = Assembly;
        if (assembly is null) return result;

        if (assembly.ReflectionOnly)
        {
            EnsureReflectionOnlyAttributeData();

            foreach (var cad in _attributeData)
                if (LooseTypeExtensions.AssemblyQualifiedNameEquals(cad.Constructor.DeclaringType,
                        typeof(XmlnsPrefixAttribute)))
                {
                    var xmlns = cad.ConstructorArguments[0].Value as string;
                    var prefix = cad.ConstructorArguments[1].Value as string;
                    LoadPrefixesHelper(result, xmlns, prefix, assembly);
                }
        }
        else
        {
            var attributes = Attribute.GetCustomAttributes(assembly, typeof(XmlnsPrefixAttribute));
            foreach (var attr in attributes)
            {
                var xmlnsPrefixAttr = (XmlnsPrefixAttribute)attr;
                LoadPrefixesHelper(result, xmlnsPrefixAttr.XmlNamespace, xmlnsPrefixAttr.Prefix, assembly);
            }
        }

        return result;
    }

    private void LoadPrefixesHelper(Dictionary<string, string> result, string xmlns, string prefix, Assembly assembly)
    {
        if (string.IsNullOrEmpty(prefix) || string.IsNullOrEmpty(xmlns))
            throw new XamlSchemaException(SR.Format(SR.BadXmlnsPrefix, assembly.FullName));

        if (!result.TryGetValue(xmlns, out var oldPrefix) ||
            GetPreferredPrefix(oldPrefix, prefix) == prefix)
            result[xmlns] = prefix;
    }

    private string LoadRootNamespace()
    {
        var assembly = Assembly;
        if (assembly is null) return null;

        if (assembly.ReflectionOnly)
        {
            EnsureReflectionOnlyAttributeData();

            foreach (var cad in _attributeData)
                if (LooseTypeExtensions.AssemblyQualifiedNameEquals(cad.Constructor.DeclaringType,
                        typeof(RootNamespaceAttribute)))
                    return cad.ConstructorArguments[0].Value as string;

            return null;
        }

        var rootNs = (RootNamespaceAttribute)
            Attribute.GetCustomAttribute(assembly, typeof(RootNamespaceAttribute));
        return rootNs?.Namespace;
    }

    private void MakeListsImmutable(IDictionary<string, IList<string>> dict)
    {
        // Need to copy the keys because we can't change a dictionary while iterating
        var keys = new string[dict.Count];
        dict.Keys.CopyTo(keys, 0);
        foreach (var key in keys) dict[key] = new ReadOnlyCollection<string>(dict[key]);
    }

    private class NamespaceComparer
    {
        private readonly XmlNsInfo _nsInfo;
        private readonly IDictionary<string, int> _subsumeCount;

        public NamespaceComparer(XmlNsInfo nsInfo, Assembly assembly)
        {
            _nsInfo = nsInfo;

            // Calculate the subsume count upfront, since this also serves as our cycle detection
            _subsumeCount = new Dictionary<string, int>(nsInfo.OldToNewNs.Count);

            HashSet<string> visited = new();

            // for every XmlnsCompatAttribute
            foreach (var newNs in nsInfo.OldToNewNs.Values)
            {
                visited.Clear();

                // Increment the subsume count for all transitive subsumers
                var ns = newNs;
                do
                {
                    if (!visited.Add(ns))
                        throw new XamlSchemaException(SR.Format(SR.XmlnsCompatCycle, assembly.FullName, ns));

                    IncrementSubsumeCount(ns);
                    ns = GetNewNs(ns);
                } while (ns is not null);
            }
        }

        public int CompareNamespacesByPreference(string ns1, string ns2)
        {
            if (KS.Eq(ns1, ns2)) return 0;

            const int Prefer_NS1 = -1;
            const int Prefer_NS2 = 1;

            // If one namespace subsumes the other, favor the subsumer
            var newNs = GetNewNs(ns1);
            while (newNs is not null)
            {
                if (newNs == ns2) return Prefer_NS2;

                newNs = GetNewNs(newNs);
            }

            newNs = GetNewNs(ns2);
            while (newNs is not null)
            {
                if (newNs == ns1) return Prefer_NS1;

                newNs = GetNewNs(newNs);
            }

            // Favor namespaces that aren't subsumed over ones that are
            if (GetNewNs(ns1) is null)
            {
                if (GetNewNs(ns2) is not null) return Prefer_NS1;
            }
            else if (GetNewNs(ns2) is null)
            {
                return Prefer_NS2;
            }

            // Favor namespaces that subsume a greater number of other namespaces
            _subsumeCount.TryGetValue(ns1, out var ns1count);
            _subsumeCount.TryGetValue(ns2, out var ns2count);
            if (ns1count > ns2count) return Prefer_NS1;

            if (ns2count > ns1count) return Prefer_NS2;

            // Favor namespaces with prefixes over namespaces without prefixes
            // Favor namespaces with shorter prefixes over namespaces with longer ones
            _nsInfo.Prefixes.TryGetValue(ns1, out var prefix1);
            _nsInfo.Prefixes.TryGetValue(ns2, out var prefix2);
            if (string.IsNullOrEmpty(prefix1))
            {
                if (!string.IsNullOrEmpty(prefix2)) return Prefer_NS2;
            }
            else if (string.IsNullOrEmpty(prefix2))
            {
                return Prefer_NS1;
            }
            else if (prefix1.Length < prefix2.Length)
            {
                return Prefer_NS1;
            }
            else if (prefix2.Length < prefix1.Length)
            {
                return Prefer_NS2;
            }

            // fall back to ordinal comparison
            return StringComparer.Ordinal.Compare(ns1, ns2);
        }

        private string GetNewNs(string oldNs)
        {
            _nsInfo.OldToNewNs.TryGetValue(oldNs, out var newNs);
            return newNs;
        }

        private void IncrementSubsumeCount(string ns)
        {
            _subsumeCount.TryGetValue(ns, out var currentCount);
            currentCount++;
            _subsumeCount[ns] = currentCount;
        }
    }

    internal class XmlNsDefinition
    {
        public string ClrNamespace { get; set; }
        public string XmlNamespace { get; set; }
    }
}