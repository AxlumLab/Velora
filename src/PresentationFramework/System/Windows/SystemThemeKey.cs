// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace System.Windows;

[TypeConverter(typeof(SystemKeyConverter))]
internal class SystemThemeKey : ResourceKey
{
    private static Assembly _presentationFrameworkAssembly;


    internal SystemThemeKey(SystemResourceKeyID id)
    {
        InternalKey = id;
        Debug.Assert(id is > SystemResourceKeyID.InternalSystemThemeStylesStart and
            < SystemResourceKeyID.InternalSystemThemeStylesEnd);
    }

    public override Assembly Assembly
    {
        get
        {
            if (_presentationFrameworkAssembly == null)
                _presentationFrameworkAssembly = typeof(FrameworkElement).Assembly;

            return _presentationFrameworkAssembly;
        }
    }


    internal SystemResourceKeyID InternalKey { get; }

    public override bool Equals(object o)
    {
        if (o is SystemThemeKey key) return key.InternalKey == InternalKey;

        return false;
    }

    public override int GetHashCode()
    {
        return (int)InternalKey;
    }

    public override string ToString()
    {
        return InternalKey.ToString();
    }
}