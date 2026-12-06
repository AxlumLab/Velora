// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections.Concurrent;
using System.Xaml.MS.Impl;
using MS.Internal.Xaml.Parser;

namespace System.Xaml.Schema;

internal class XamlNamespace
{
    public readonly XamlSchemaContext SchemaContext;
    private ICollection<XamlType> _allPublicTypes;

    private AssemblyNamespacePair[] _assemblyNamespaces;
    private ConcurrentDictionary<string, XamlType> _typeCache;

    public XamlNamespace(XamlSchemaContext schemaContext)
    {
        SchemaContext = schemaContext;
    }

    // This ctor is used for "clr-namespace" uri's where there is only one pair
    public XamlNamespace(XamlSchemaContext schemaContext, string clrNs, string assemblyName)
    {
        SchemaContext = schemaContext;
        _assemblyNamespaces = GetClrNamespacePair(clrNs, assemblyName);
        // For now we just ignore failures, including swalloing assembly load exceptions.
        // Any types in this namespace will be treated as unknown. But it would be useful to
        // surface errors here through tracing or an event.
        if (_assemblyNamespaces is not null) Initialize();

        IsClrNamespace = true;
    }

    public bool IsClrNamespace { get; }

    public bool IsResolved => _assemblyNamespaces is not null;

    internal int RevisionNumber =>
        // The only external mutation we allow is adding new namespaces. So the count of
        // namespaces also serves as a revision number.
        _assemblyNamespaces?.Length ?? 0;

    private void Initialize()
    {
        _typeCache = XamlSchemaContext.CreateDictionary<string, XamlType>();
    }

    public ICollection<XamlType> GetAllXamlTypes()
    {
        return _allPublicTypes ??= LookupAllTypes();
    }

    public XamlType GetXamlType(string typeName, params XamlType[] typeArgs)
    {
        if (!IsResolved) return null;

        if (typeArgs is null || typeArgs.Length == 0)
            return TryGetXamlType(typeName) ?? TryGetXamlType(GetTypeExtensionName(typeName));

        var clrTypeArgs = ConvertArrayOfXamlTypesToTypes(typeArgs);
        return TryGetXamlType(typeName, clrTypeArgs) ?? TryGetXamlType(GetTypeExtensionName(typeName), clrTypeArgs);
    }

    private XamlType TryGetXamlType(string typeName)
    {
        // Look up the type in our cache. If it's there, we're done.
        if (_typeCache.TryGetValue(typeName, out var xamlType)) return xamlType;

        // Otherwise, look up the type via reflection
        var type = TryGetType(typeName);
        if (type is null) return null;

        // And save it in our cache
        xamlType = SchemaContext.GetXamlType(type);
        if (xamlType is null) return null;

        return XamlSchemaContext.TryAdd(_typeCache, typeName, xamlType);
    }

    private XamlType TryGetXamlType(string typeName, Type[] typeArgs)
    {
        Debug.Assert(typeArgs.Length > 0, "This method should only be called for generic types.");

        // It is not possible to get an array of open generic and then call
        // MakeGenericType on it so we need to process array subscripts.
        var typeNameSpan = GenericTypeNameScanner.StripSubscript(typeName, out var subscript);
        var mangledTypeName = MangleGenericTypeName(typeNameSpan, typeArgs.Length);

        // Get the open generic type.
        var openXamlType = TryGetXamlType(mangledTypeName);
        var openType = openXamlType?.UnderlyingType;
        if (openType is null) return null;

        // Close the open generic type.
        var closedType = openType.MakeGenericType(typeArgs);
        if (!subscript.IsEmpty)
        {
            closedType = MakeArrayType(closedType, subscript);
            if (closedType is null)
                // Invalid array subscript.
                return null;
        }

        return SchemaContext.GetXamlType(closedType);
    }

    private static Type MakeArrayType(Type elementType, ReadOnlySpan<char> subscript)
    {
        var type = elementType;
        var pos = 0;
        do
        {
            var rank = GenericTypeNameScanner.ParseSubscriptSegment(subscript, ref pos);
            if (rank == 0)
                // Invalid array subscript.
                return null;

            type = rank == 1 ? type.MakeArrayType() : type.MakeArrayType(rank);
        } while (pos < subscript.Length);

        return type;
    }

    private static string MangleGenericTypeName(ReadOnlySpan<char> typeName, int paramNum)
    {
        return $"{typeName}{KnownStrings.GraveQuote}{paramNum}";
    }

    private Type[] ConvertArrayOfXamlTypesToTypes(XamlType[] typeArgs)
    {
        var clrTypeArgs = new Type[typeArgs.Length];
        for (var n = 0; n < typeArgs.Length; n++)
        {
            // Checking for nulls and unknowns is done in public API layer before we ever get here
            Debug.Assert(typeArgs[n] is not null);
            Debug.Assert(typeArgs[n].UnderlyingType is not null);

            clrTypeArgs[n] = typeArgs[n].UnderlyingType;
        }

        return clrTypeArgs;
    }

    private Type TryGetType(string typeName)
    {
        var type = SearchAssembliesForShortName(typeName);
        if (type is null && IsClrNamespace)
        {
            Debug.Assert(_assemblyNamespaces.Length == 1);
            type = XamlLanguage.LookupClrNamespaceType(_assemblyNamespaces[0], typeName);
        }

        if (type is null) return null;

        // Discard private nested types
        var currentType = type;
        while (currentType.IsNested)
        {
            if (currentType.IsNestedPrivate) return null;

            currentType = currentType.DeclaringType;
        }

        return type;
    }

    private ICollection<XamlType> LookupAllTypes()
    {
        List<XamlType> xamlTypeList = new();
        if (IsResolved)
            foreach (var assemblyNamespacePair in _assemblyNamespaces)
            {
                var asm = assemblyNamespacePair.Assembly;
                if (asm is null)
                    // This is a dynamic assembly that got unloaded; ignore it
                    continue;

                var clrPrefix = assemblyNamespacePair.ClrNamespace;

                var types = asm.GetTypes();

                foreach (var t in types)
                {
                    if (!KS.Eq(t.Namespace, clrPrefix))
                        continue;

                    var xamlType = SchemaContext.GetXamlType(t);
                    xamlTypeList.Add(xamlType);
                }
            }

        return xamlTypeList.AsReadOnly();
    }

    private AssemblyNamespacePair[] GetClrNamespacePair(string clrNs, string assemblyName)
    {
        var asm = SchemaContext.OnAssemblyResolve(assemblyName);
        if (asm is null)
            return null;

        return [new AssemblyNamespacePair(asm, clrNs)];
    }

    private Type SearchAssembliesForShortName(string shortName)
    {
        foreach (var assemblyNamespacePair in _assemblyNamespaces)
        {
            var asm = assemblyNamespacePair.Assembly;
            if (asm is null)
                // This is a dynamic assembly that got unloaded; ignore it
                continue;

            var longName = $"{assemblyNamespacePair.ClrNamespace}.{shortName}";

            var type = asm.GetType(longName);
            if (type is not null) return type;
        }

        return null;
    }

    // This method should only be called inside SchemaContext._syncExaminingAssemblies lock
    internal void AddAssemblyNamespacePair(AssemblyNamespacePair pair)
    {
        // To allow the array to be read concurrently by multiple threads, we create a new array, add the pair,
        // then assign it back to the original variable. Assignments are guaranteed to be atomic for word size.

        AssemblyNamespacePair[] assemblyNamespacesCopy;
        if (_assemblyNamespaces is null)
        {
            assemblyNamespacesCopy = new AssemblyNamespacePair[1];
            Initialize();
        }
        else
        {
            // Copy items over to the new collection
            assemblyNamespacesCopy = new AssemblyNamespacePair[_assemblyNamespaces.Length + 1];
            _assemblyNamespaces.CopyTo(assemblyNamespacesCopy, 0);
        }

        // Add new pair as the last one
        assemblyNamespacesCopy[^1] = pair;

        _assemblyNamespaces = assemblyNamespacesCopy;
    }

    private string GetTypeExtensionName(string typeName)
    {
        return typeName + KnownStrings.Extension;
    }
}