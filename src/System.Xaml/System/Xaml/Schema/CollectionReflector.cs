// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections;
using System.Reflection;
using System.Xaml.MS.Impl;

namespace System.Xaml.Schema;

internal static class CollectionReflector
{
    private static Type[] s_typeOfObjectArray;
    private static Type[] s_typeOfTwoObjectArray;
    private static MethodInfo s_getEnumeratorMethod;
    private static MethodInfo s_listAddMethod;
    private static MethodInfo s_dictionaryAddMethod;

    private static Type[] TypeOfObjectArray
    {
        get
        {
            s_typeOfObjectArray ??= [typeof(object)];

            return s_typeOfObjectArray;
        }
    }

    private static Type[] TypeOfTwoObjectArray
    {
        get
        {
            s_typeOfTwoObjectArray ??= [typeof(object), typeof(object)];

            return s_typeOfTwoObjectArray;
        }
    }

    private static MethodInfo IEnumerableGetEnumeratorMethod
    {
        get
        {
            s_getEnumeratorMethod ??= typeof(IEnumerable).GetMethod(KnownStrings.GetEnumerator);

            return s_getEnumeratorMethod;
        }
    }

    private static MethodInfo IListAddMethod
    {
        get
        {
            s_listAddMethod ??= typeof(IList).GetMethod(KnownStrings.Add);

            return s_listAddMethod;
        }
    }

    private static MethodInfo IDictionaryAddMethod
    {
        get
        {
            s_dictionaryAddMethod ??= typeof(IDictionary).GetMethod(KnownStrings.Add);

            return s_dictionaryAddMethod;
        }
    }

    // Collection Lookup algorithm:
    // If the type is an array, it's an array. :)
    // Else if it implements (or is) IDictionary or IDictionary<K,V>, it is a dictionary.
    // Else if it implements (or is) IList or ICollection<T>, it is a collection.
    // Else if it implements IEnumerable, or has a method 'IEnumerator GetEnumerable()':
    //   If it has a method Add(x,y) it is a dictionary
    //   Else if has a method Add(x) it is a collection
    // Else it is none.
    // Note that the options are mutually exclusive: arrays and dictionaries are not collections.
    internal static XamlCollectionKind LookupCollectionKind(Type type, out MethodInfo addMethod)
    {
        addMethod = null;

        // Check for array first; it's fast and easy
        if (type.IsArray) return XamlCollectionKind.Array;

        // Dictionaries and Collections must implement IEnumerable or have method
        // GetEnumerator() where return type is assignable to IEnumerator
        var isIEnumerable = typeof(IEnumerable).IsAssignableFrom(type);
        if (!isIEnumerable && LookupEnumeratorMethod(type) is null) return XamlCollectionKind.None;

        // Many dictionaries are also collections, so check for dictionary first, then collection
        if (typeof(IDictionary).IsAssignableFrom(type)) return XamlCollectionKind.Dictionary;

        if (TryGetIDictionaryAdder(type, out addMethod)) return XamlCollectionKind.Dictionary;

        if (typeof(IList).IsAssignableFrom(type)) return XamlCollectionKind.Collection;

        if (TryGetICollectionAdder(type, out addMethod)) return XamlCollectionKind.Collection;

        // If the type doesn't match any of the interfaces, check for Add methods
        if (TryGetDictionaryAdder(type, false, out addMethod)) return XamlCollectionKind.Dictionary;

        if (TryGetCollectionAdder(type, false, out addMethod)) return XamlCollectionKind.Collection;

        return XamlCollectionKind.None;
    }

    internal static MethodInfo LookupAddMethod(Type type, XamlCollectionKind collectionKind)
    {
        MethodInfo result = null;
        switch (collectionKind)
        {
            case XamlCollectionKind.Collection:
                var isCollection = TryGetCollectionAdder(type, true, out result);
                if (isCollection && result is null)
                    throw new XamlSchemaException(SR.Format(SR.AmbiguousCollectionItemType, type));

                break;
            case XamlCollectionKind.Dictionary:
                var isDictionary = TryGetDictionaryAdder(type, true, out result);
                if (isDictionary && result is null)
                    throw new XamlSchemaException(SR.Format(SR.AmbiguousDictionaryItemType, type));

                break;
        }

        return result;
    }

    // Returns true if the type is an ICollection<T>. Additionally, if only one <T> is
    // implemented, returns the Add method for that type.
    private static bool TryGetICollectionAdder(Type type, out MethodInfo addMethod)
    {
        var genericICollection = GetGenericInterface(type, typeof(ICollection<>), out var hasMoreThanOneICollection);
        if (genericICollection is not null)
        {
            addMethod = genericICollection.GetMethod(KnownStrings.Add);
            return true;
        }

        addMethod = null;
        return hasMoreThanOneICollection;
    }

    // Returns true if the type is a collection. Additionally, if the item type could be
    // determined unambiguously, returns the Add method for that type.
    private static bool TryGetCollectionAdder(Type type, bool mayBeICollection, out MethodInfo addMethod)
    {
        var hasMoreThanOneICollection = false;
        if (mayBeICollection)
            // Look for ICollection<T> implementation
            if (TryGetICollectionAdder(type, out addMethod))
            {
                if (addMethod is not null) return true;

                hasMoreThanOneICollection = true;
            }

        // If type has one and only one Add() taking one parameter, that parameter is the item type
        // Else if it implements IList, the item type is Object
        addMethod = GetAddMethod(type, 1, out var hasMoreThanOneAddMethod);
        if (addMethod is null && typeof(IList).IsAssignableFrom(type)) addMethod = IListAddMethod;

        if (addMethod is not null) return true;

        // If type has more than one Add() taking one parameter, or more than one ICollection<T>,
        // and no non-generic IList, we require Add(object), or else we return null.
        if (hasMoreThanOneAddMethod || hasMoreThanOneICollection)
        {
            addMethod = GetMethod(type, KnownStrings.Add, TypeOfObjectArray);
            return true;
        }

        // No Add methods, no ICollection... not a collection
        return false;
    }

    // Returns true if the type is an IDictionary<K,V>. Additionally, if only one <K,V> is
    // implemented, returns the Add method for those types.
    private static bool TryGetIDictionaryAdder(Type type, out MethodInfo addMethod)
    {
        var genericIDictionary = GetGenericInterface(type, typeof(IDictionary<,>), out var hasMoreThanOneIDictionary);
        if (genericIDictionary is not null)
        {
            addMethod = GetPublicMethod(genericIDictionary, KnownStrings.Add, 2);
            return true;
        }

        addMethod = null;
        return hasMoreThanOneIDictionary;
    }

    // Returns true if the type is a dictionary. Additionally, if the key and value could be
    // determined unambiguously, returns the Add method for those types.
    private static bool TryGetDictionaryAdder(Type type, bool mayBeIDictionary, out MethodInfo addMethod)
    {
        var hasMoreThanOneIDictionary = false;
        if (mayBeIDictionary)
            // Look for IDictionary<K,V> implementation
            if (TryGetIDictionaryAdder(type, out addMethod))
            {
                if (addMethod is not null) return true;

                hasMoreThanOneIDictionary = true;
            }

        // If type has one and only one Add() taking two parameters, they are key and value
        // Else if it implements non-generic IDictionary, key and item types are Object
        addMethod = GetAddMethod(type, 2, out var hasMoreThanOneAddMethod);
        if (addMethod is null && typeof(IDictionary).IsAssignableFrom(type)) addMethod = IDictionaryAddMethod;

        if (addMethod is not null) return true;

        // If type has more than one Add() taking two parameters, or more than one IDictionary<K,V>,
        // we require an Add(object, object), or else we return null.
        if (hasMoreThanOneAddMethod || hasMoreThanOneIDictionary)
        {
            addMethod = GetMethod(type, KnownStrings.Add, TypeOfTwoObjectArray);
            return true;
        }

        // No Add methods, no IDictionary... not a dictionary
        return false;
    }

    internal static MethodInfo GetAddMethod(Type type, Type contentType)
    {
        return GetMethod(type, KnownStrings.Add, [contentType]);
    }

    internal static MethodInfo GetEnumeratorMethod(Type type)
    {
        if (typeof(IEnumerable).IsAssignableFrom(type)) return IEnumerableGetEnumeratorMethod;

        return LookupEnumeratorMethod(type);
    }

    internal static MethodInfo GetIsReadOnlyMethod(Type collectionType, Type itemType)
    {
        var genericICollection = typeof(ICollection<>).MakeGenericType(itemType);
        if (genericICollection.IsAssignableFrom(collectionType))
        {
            var isReadOnlyMethod = genericICollection.GetProperty(KnownStrings.IsReadOnly).GetGetMethod();
            return isReadOnlyMethod;
        }

        return null;
    }

    private static MethodInfo LookupEnumeratorMethod(Type type)
    {
        var result = GetMethod(type, KnownStrings.GetEnumerator, Type.EmptyTypes);
        if (result is not null && !typeof(IEnumerator).IsAssignableFrom(result.ReturnType)) result = null;

        return result;
    }

    private static Type GetGenericInterface(Type type, Type interfaceType, out bool hasMultiple)
    {
        Type result = null;
        hasMultiple = false;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == interfaceType) return type;

        foreach (var currentInterface in type.GetInterfaces())
            if (currentInterface.IsGenericType && currentInterface.GetGenericTypeDefinition() == interfaceType)
            {
                if (result is not null)
                {
                    // More than one genericType<T> implemented
                    hasMultiple = true;
                    return null;
                }

                result = currentInterface;
            }

        return result;
    }

    private static MethodInfo GetAddMethod(Type type, int paramCount, out bool hasMoreThanOne)
    {
        MethodInfo result = null;
        var addMembers = type.GetMember(KnownStrings.Add, MemberTypes.Method, GetBindingFlags(type));
        if (addMembers is not null)
            foreach (var mi in addMembers)
            {
                var method = (MethodInfo)mi;
                if (!TypeReflector.IsPublicOrInternal(method)) continue;

                var paramInfos = method.GetParameters();
                if (paramInfos is null || paramInfos.Length != paramCount) continue;

                if (result is not null)
                {
                    // More than one Add method
                    hasMoreThanOne = true;
                    return null;
                }

                result = method;
            }

        hasMoreThanOne = false;
        return result;
    }

    private static BindingFlags GetBindingFlags(Type type)
    {
        // We don't support internal collection impl on public type, because then the fundamental
        // characteristics of the type (collection vs not) would change based on visibility
        var flags = BindingFlags.Instance | BindingFlags.Public;
        if (!type.IsVisible) flags |= BindingFlags.NonPublic;

        return flags;
    }

    private static MethodInfo GetMethod(Type type, string name, Type[] argTypes)
    {
        var result = type.GetMethod(name, GetBindingFlags(type), null, argTypes, null);
        if (result is not null && !TypeReflector.IsPublicOrInternal(result)) result = null;

        return result;
    }

    private static MethodInfo GetPublicMethod(Type type, string name, int argCount)
    {
        foreach (var mi in type.GetMember(name, MemberTypes.Method,
                     BindingFlags.Instance | BindingFlags.Public))
        {
            var method = (MethodInfo)mi;
            if (method.GetParameters().Length == argCount) return method;
        }

        return null;
    }
}