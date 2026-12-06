// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Reflection;

namespace System.Windows;

[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ThemeInfoAttribute : Attribute
{
    public ThemeInfoAttribute(ResourceDictionaryLocation themeDictionaryLocation,
        ResourceDictionaryLocation genericDictionaryLocation)
    {
        ThemeDictionaryLocation = themeDictionaryLocation;
        GenericDictionaryLocation = genericDictionaryLocation;
    }

    public ResourceDictionaryLocation ThemeDictionaryLocation { get; }

    public ResourceDictionaryLocation GenericDictionaryLocation { get; }

    internal static ThemeInfoAttribute FromAssembly(Assembly assembly)
    {
        return GetCustomAttribute(assembly, typeof(ThemeInfoAttribute)) as ThemeInfoAttribute;
    }
}