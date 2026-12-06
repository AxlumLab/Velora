// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Xaml.Schema;

namespace System.Windows.Baml2006;

internal class WpfKnownTypeInvoker : XamlTypeInvoker
{
    private readonly WpfKnownType _type;

    public WpfKnownTypeInvoker(WpfKnownType type)
        : base(type)
    {
        _type = type;
    }

    public override object CreateInstance(object[] arguments)
    {
        if ((arguments == null || arguments.Length == 0) && _type.DefaultConstructor != null)
            return _type.DefaultConstructor.Invoke();

        if (_type.IsMarkupExtension)
        {
            if (!_type.Constructors.TryGetValue(arguments.Length, out var ctorInfo))
                throw new InvalidOperationException(SR.PositionalArgumentsWrongLength);
            return ctorInfo.Constructor(arguments);
        }

        return base.CreateInstance(arguments);
    }
}