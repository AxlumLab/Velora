// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Text;
using System.Windows.Markup;
using MS.Win32;

namespace System.Windows;

[MarkupExtensionReturnType(typeof(Uri))]
public class ThemeDictionaryExtension : MarkupExtension
{
    // Keep track of all dictionaries that have ThemeDictionaryExtensions applied to them
    // When the theme changes update the Source uri to point to the new theme info

    // This is the ResourceDictionary.Source property info
    private static PropertyInfo _sourceProperty;

    // Store a list of dictionaries and assembly info's.
    // When the theme changes, give the dictionaries a new Source Uri

    [ThreadStatic] private static List<ThemeDictionaryInfo> _themeDictionaryInfos;


    public ThemeDictionaryExtension()
    {
    }

    public ThemeDictionaryExtension(string assemblyName)
    {
        ArgumentNullException.ThrowIfNull(assemblyName);

        AssemblyName = assemblyName;
    }


    public string AssemblyName { get; set; }

    private static PropertyInfo SourceProperty
    {
        get
        {
            if (_sourceProperty == null) _sourceProperty = typeof(ResourceDictionary).GetProperty("Source");
            return _sourceProperty;
        }
    }


    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrEmpty(AssemblyName)) throw new InvalidOperationException(SR.ThemeDictionaryExtension_Name);

        if (serviceProvider.GetService(typeof(IProvideValueTarget)) is not IProvideValueTarget provideValueTarget)
            throw new InvalidOperationException(SR.Format(SR.MarkupExtensionNoContext, GetType().Name,
                "IProvideValueTarget"));

        var targetObject = provideValueTarget.TargetObject;
        var targetProperty = provideValueTarget.TargetProperty;

        var propertyInfo = targetProperty as PropertyInfo;

        // Allow targetProperty to be null or ResourceDictionary.Source
        if (targetObject is not ResourceDictionary dictionary ||
            (targetProperty != null && propertyInfo != SourceProperty))
            throw new InvalidOperationException(SR.ThemeDictionaryExtension_Source);

        Register(dictionary, AssemblyName);
        dictionary.IsSourcedFromThemeDictionary = true;

        return GenerateUri(AssemblyName, SystemResources.ResourceDictionaries.ThemedResourceName,
            UxThemeWrapper.ThemeName);
    }

    // Build the Uri for the assembly:
    // /AssemblyName;Component/themes/<CurrentTheme>.<Color>.xaml
    private static Uri GenerateUri(string assemblyName, string resourceName, ReadOnlySpan<char> themeName)
    {
        StringBuilder uri = new(assemblyName.Length + 50);

        uri.Append('/');
        uri.Append(assemblyName);

        // If assembly is PresentationFramework, append the Theme name
        if (assemblyName.Equals(SystemResources.PresentationFrameworkName, StringComparison.OrdinalIgnoreCase))
        {
            uri.Append('.');
            uri.Append(themeName);
        }

        uri.Append(";component/");
        uri.Append(resourceName);
        uri.Append(".xaml");

        return new Uri(uri.ToString(), UriKind.RelativeOrAbsolute);
    }

    internal static Uri GenerateFallbackUri(ResourceDictionary dictionary, string resourceName)
    {
        Span<Range> splitRegions = stackalloc Range[3];
        for (var i = 0; i < _themeDictionaryInfos.Count; i++)
        {
            var info = _themeDictionaryInfos[i];

            if (!info.DictionaryReference.IsAlive)
            {
                // Remove from list
                _themeDictionaryInfos.RemoveAt(i);
                i--;
                continue;
            }

            if ((ResourceDictionary)info.DictionaryReference.Target == dictionary)
            {
                var nameSpan = resourceName.AsSpan();
                if (nameSpan.Split(splitRegions, '/') < 2)
                    throw new IndexOutOfRangeException();

                return GenerateUri(info.AssemblyName, resourceName, nameSpan[splitRegions[1]]);
            }
        }

        return null;
    }

    private static void Register(ResourceDictionary dictionary, string assemblyName)
    {
        Debug.Assert(dictionary != null, "dictionary should not be null");
        Debug.Assert(assemblyName != null, "assemblyName should not be null");

        _themeDictionaryInfos ??= new List<ThemeDictionaryInfo>();
        ThemeDictionaryInfo info;

        for (var i = 0; i < _themeDictionaryInfos.Count; i++)
        {
            info = _themeDictionaryInfos[i];

            if (!info.DictionaryReference.IsAlive)
            {
                // Remove from list
                _themeDictionaryInfos.RemoveAt(i);
                i--;
                continue;
            }

            if (info.DictionaryReference.Target == dictionary)
            {
                info.AssemblyName = assemblyName;
                return;
            }
        }

        // Not present, add to list
        info = new ThemeDictionaryInfo
        {
            DictionaryReference = new WeakReference(dictionary),
            AssemblyName = assemblyName
        };

        _themeDictionaryInfos.Add(info);
    }

    internal static void OnThemeChanged()
    {
        // Update all resource dictionaries

        if (_themeDictionaryInfos != null)
            for (var i = 0; i < _themeDictionaryInfos.Count; i++)
            {
                var info = _themeDictionaryInfos[i];

                if (!info.DictionaryReference.IsAlive)
                {
                    // Remove from list
                    _themeDictionaryInfos.RemoveAt(i);
                    i--;
                    continue;
                }

                // Provide the new dictionary URI
                var dictionary = (ResourceDictionary)info.DictionaryReference.Target;
                dictionary.Source = GenerateUri(info.AssemblyName,
                    SystemResources.ResourceDictionaries.ThemedResourceName, UxThemeWrapper.ThemeName);
            }
    }

    private class ThemeDictionaryInfo
    {
        public string AssemblyName;
        public WeakReference DictionaryReference;
    }
}