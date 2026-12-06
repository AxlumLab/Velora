// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable enable

using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata;

namespace System.Windows;

public interface ITypedDataObject : IDataObject
{
    bool TryGetData<T>(
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data);

    bool TryGetData<T>(
        string format,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data);

    bool TryGetData<T>(
        string format,
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data);

    bool TryGetData<T>(
        string format,
#pragma warning disable CS3001 // Argument type is not CLS-compliant
        Func<TypeName, Type?> resolver,
#pragma warning restore CS3001
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data);
}