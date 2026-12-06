// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Threading;
using Boolean = ABI.System.Boolean;
using Char = ABI.System.Char;

namespace WinRT;

internal static class Projections
{
    private static readonly ReaderWriterLockSlim rwlock = new();
    private static readonly Dictionary<Type, Type> CustomTypeToHelperTypeMappings = new();
    private static readonly Dictionary<Type, Type> CustomAbiTypeToTypeMappings = new();
    private static readonly Dictionary<string, Type> CustomAbiTypeNameToTypeMappings = new();
    private static readonly Dictionary<Type, string> CustomTypeToAbiTypeNameMappings = new();
    private static readonly HashSet<string> ProjectedRuntimeClassNames = new();

    static Projections()
    {
        RegisterCustomAbiTypeMappingNoLock(typeof(bool), typeof(Boolean), "Boolean");
        RegisterCustomAbiTypeMappingNoLock(typeof(char), typeof(Char), "Char");
        RegisterCustomAbiTypeMappingNoLock(typeof(IReadOnlyList<>),
            typeof(MS.Internal.WindowsRuntime.ABI.System.Collections.Generic.IReadOnlyList<>),
            "Windows.Foundation.Collections.IVectorView`1");
    }

    private static void RegisterCustomAbiTypeMappingNoLock(Type publicType, Type abiType, string winrtTypeName,
        bool isRuntimeClass = false)
    {
        CustomTypeToHelperTypeMappings.Add(publicType, abiType);
        CustomAbiTypeToTypeMappings.Add(abiType, publicType);
        CustomTypeToAbiTypeNameMappings.Add(publicType, winrtTypeName);
        CustomAbiTypeNameToTypeMappings.Add(winrtTypeName, publicType);
        if (isRuntimeClass) ProjectedRuntimeClassNames.Add(winrtTypeName);
    }

    public static Type FindCustomHelperTypeMapping(Type publicType)
    {
        rwlock.EnterReadLock();
        try
        {
            if (publicType.IsGenericType)
                return CustomTypeToHelperTypeMappings.TryGetValue(publicType.GetGenericTypeDefinition(),
                    out var abiTypeDefinition)
                    ? abiTypeDefinition.MakeGenericType(publicType.GetGenericArguments())
                    : null;
            return CustomTypeToHelperTypeMappings.TryGetValue(publicType, out var abiType) ? abiType : null;
        }
        finally
        {
            rwlock.ExitReadLock();
        }
    }

    public static Type FindCustomPublicTypeForAbiType(Type abiType)
    {
        rwlock.EnterReadLock();
        try
        {
            if (abiType.IsGenericType)
                return CustomAbiTypeToTypeMappings.TryGetValue(abiType.GetGenericTypeDefinition(),
                    out var publicTypeDefinition)
                    ? publicTypeDefinition.MakeGenericType(abiType.GetGenericArguments())
                    : null;
            return CustomAbiTypeToTypeMappings.TryGetValue(abiType, out var publicType) ? publicType : null;
        }
        finally
        {
            rwlock.ExitReadLock();
        }
    }

    public static Type FindCustomTypeForAbiTypeName(string abiTypeName)
    {
        rwlock.EnterReadLock();
        try
        {
            return CustomAbiTypeNameToTypeMappings.TryGetValue(abiTypeName, out var type) ? type : null;
        }
        finally
        {
            rwlock.ExitReadLock();
        }
    }

    public static string FindCustomAbiTypeNameForType(Type type)
    {
        rwlock.EnterReadLock();
        try
        {
            return CustomTypeToAbiTypeNameMappings.TryGetValue(type, out var typeName) ? typeName : null;
        }
        finally
        {
            rwlock.ExitReadLock();
        }
    }

    public static bool IsTypeWindowsRuntimeType(Type type)
    {
        var typeToTest = type;
        if (typeToTest.IsArray) typeToTest = typeToTest.GetElementType();
        return IsTypeWindowsRuntimeTypeNoArray(typeToTest);
    }

    private static bool IsTypeWindowsRuntimeTypeNoArray(Type type)
    {
        if (type.IsConstructedGenericType)
        {
            if (IsTypeWindowsRuntimeTypeNoArray(type.GetGenericTypeDefinition()))
            {
                foreach (var arg in type.GetGenericArguments())
                    if (!IsTypeWindowsRuntimeTypeNoArray(arg))
                        return false;

                return true;
            }

            return false;
        }

        return CustomTypeToAbiTypeNameMappings.ContainsKey(type)
               || type.IsPrimitive
               || type == typeof(string)
               || type == typeof(Guid)
               || type == typeof(object)
               || type.GetCustomAttribute<WindowsRuntimeTypeAttribute>() is not null;
    }

    public static bool TryGetCompatibleWindowsRuntimeTypeForVariantType(Type type, out Type compatibleType)
    {
        compatibleType = null;
        if (!type.IsConstructedGenericType) throw new ArgumentException(nameof(type));

        var definition = type.GetGenericTypeDefinition();

        if (!IsTypeWindowsRuntimeTypeNoArray(definition)) return false;

        var genericConstraints = definition.GetGenericArguments();
        var genericArguments = type.GetGenericArguments();
        var newArguments = new Type[genericArguments.Length];
        for (var i = 0; i < genericArguments.Length; i++)
            if (!IsTypeWindowsRuntimeTypeNoArray(genericArguments[i]))
            {
                var argumentCovariant =
                    (genericConstraints[i].GenericParameterAttributes & GenericParameterAttributes.VarianceMask) ==
                    GenericParameterAttributes.Covariant;
                if (argumentCovariant && !genericArguments[i].IsValueType)
                    newArguments[i] = typeof(object);
                else
                    return false;
            }
            else
            {
                newArguments[i] = genericArguments[i];
            }

        compatibleType = definition.MakeGenericType(newArguments);
        return true;
    }

    internal static bool TryGetDefaultInterfaceTypeForRuntimeClassType(Type runtimeClass, out Type defaultInterface)
    {
        defaultInterface = null;
        var attr = runtimeClass.GetCustomAttribute<ProjectedRuntimeClassAttribute>();
        if (attr is null) return false;

        defaultInterface = runtimeClass.GetProperty(attr.DefaultInterfaceProperty,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .PropertyType;
        return true;
    }

    internal static Type GetDefaultInterfaceTypeForRuntimeClassType(Type runtimeClass)
    {
        if (!TryGetDefaultInterfaceTypeForRuntimeClassType(runtimeClass, out var defaultInterface))
            throw new ArgumentException(
                $"The provided type '{runtimeClass.FullName}' is not a WinRT projected runtime class.",
                nameof(runtimeClass));
        return defaultInterface;
    }

    internal static bool TryGetMarshalerTypeForProjectedRuntimeClass(IObjectReference objectReference, out Type type)
    {
        if (objectReference.TryAs<IInspectable.Vftbl>(out var inspectablePtr) == 0)
        {
            rwlock.EnterReadLock();
            try
            {
                IInspectable inspectable = inspectablePtr;
                var runtimeClassName = inspectable.GetRuntimeClassName(true);
                if (runtimeClassName is not null)
                    if (ProjectedRuntimeClassNames.Contains(runtimeClassName))
                    {
                        type = CustomTypeToHelperTypeMappings[CustomAbiTypeNameToTypeMappings[runtimeClassName]];
                        return true;
                    }
            }
            finally
            {
                inspectablePtr.Dispose();
                rwlock.ExitReadLock();
            }
        }

        type = null;
        return false;
    }
}