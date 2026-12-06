// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Reflection;
using System.Windows.Navigation;

namespace System.Windows.Baml2006;

internal class SourceUriTypeConverterMarkupExtension : TypeConverterMarkupExtension
{
    private readonly Assembly _assemblyInfo;

    public SourceUriTypeConverterMarkupExtension(TypeConverter converter, object value, Assembly assemblyInfo) : base(
        converter, value)
    {
        _assemblyInfo = assemblyInfo;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var convertedValue = base.ProvideValue(serviceProvider);
        var convertedUri = convertedValue as Uri;

        if (convertedUri != null)
        {
            var appendedVersionUri = BaseUriHelper.AppendAssemblyVersion(convertedUri, _assemblyInfo);
            if (appendedVersionUri != null)
                return new ResourceDictionary.ResourceDictionarySourceUriWrapper(convertedUri, appendedVersionUri);
        }

        return convertedValue;
    }
}