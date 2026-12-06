// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Baml2006;

internal struct Baml6ConstructorInfo
{
    public Baml6ConstructorInfo(List<Type> types, Func<object[], object> ctor)
    {
        Types = types;
        Constructor = ctor;
    }

    public List<Type> Types { get; }

    public Func<object[], object> Constructor { get; }
}