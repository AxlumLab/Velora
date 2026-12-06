// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable enable

using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata;

namespace System.Windows;

public static class DataObjectExtensions
{
    private static ITypedDataObject GetTypedDataObjectOrThrow(IDataObject dataObject)
    {
        ArgumentNullException.ThrowIfNull(dataObject);

        if (dataObject is not ITypedDataObject typed)
            throw new NotSupportedException(string.Format(
                SR.ITypeDataObject_Not_Implemented,
                dataObject.GetType().FullName));

        return typed;
    }

    public static bool TryGetData<T>(
        this IDataObject dataObject,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return GetTypedDataObjectOrThrow(dataObject).TryGetData(out data);
    }

    public static bool TryGetData<T>(
        this IDataObject dataObject,
        string format,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return GetTypedDataObjectOrThrow(dataObject).TryGetData(format, out data);
    }

    public static bool TryGetData<T>(
        this IDataObject dataObject,
        string format,
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return GetTypedDataObjectOrThrow(dataObject).TryGetData(format, autoConvert, out data);
    }

    [CLSCompliant(false)]
    public static bool TryGetData<T>(
        this IDataObject dataObject,
        string format,
        Func<TypeName, Type?> resolver,
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return GetTypedDataObjectOrThrow(dataObject).TryGetData(format, resolver, autoConvert, out data);
    }
}