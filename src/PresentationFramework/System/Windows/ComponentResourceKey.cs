// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace System.Windows;

[TypeConverter(typeof(ComponentResourceKeyConverter))]
public class ComponentResourceKey : ResourceKey
{
    private object _resourceId;
    private bool _resourceIdInitialized;

    private Type _typeInTargetAssembly;
    private bool _typeInTargetAssemblyInitialized;

    public ComponentResourceKey()
    {
    }

    public ComponentResourceKey(Type typeInTargetAssembly, object resourceId)
    {
        ArgumentNullException.ThrowIfNull(typeInTargetAssembly);
        ArgumentNullException.ThrowIfNull(resourceId);

        _typeInTargetAssembly = typeInTargetAssembly;
        _typeInTargetAssemblyInitialized = true;

        _resourceId = resourceId;
        _resourceIdInitialized = true;
    }

    public Type TypeInTargetAssembly
    {
        get => _typeInTargetAssembly;

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_typeInTargetAssemblyInitialized) throw new InvalidOperationException(SR.ChangingTypeNotAllowed);
            _typeInTargetAssembly = value;
            _typeInTargetAssemblyInitialized = true;
        }
    }

    public override Assembly Assembly => _typeInTargetAssembly?.Assembly;

    public object ResourceId
    {
        get => _resourceId;

        set
        {
            if (_resourceIdInitialized) throw new InvalidOperationException(SR.ChangingIdNotAllowed);
            _resourceId = value;
            _resourceIdInitialized = true;
        }
    }

    public override bool Equals(object o)
    {
        if (o is ComponentResourceKey key)
            return (key._typeInTargetAssembly != null
                       ? key._typeInTargetAssembly.Equals(_typeInTargetAssembly)
                       : _typeInTargetAssembly == null) &&
                   (key._resourceId != null ? key._resourceId.Equals(_resourceId) : _resourceId == null);

        return false;
    }

    public override int GetHashCode()
    {
        return (_typeInTargetAssembly != null ? _typeInTargetAssembly.GetHashCode() : 0) ^
               (_resourceId != null ? _resourceId.GetHashCode() : 0);
    }

    public override string ToString()
    {
        return string.Create(null, stackalloc char[256],
            $"TargetType={(_typeInTargetAssembly != null ? _typeInTargetAssembly.FullName : "null")} ID={(_resourceId != null ? _resourceId.ToString() : "null")}");
    }
}