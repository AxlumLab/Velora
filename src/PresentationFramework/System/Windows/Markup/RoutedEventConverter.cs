// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xaml;

namespace System.Windows.Markup;

public sealed class RoutedEventConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        // We can only convert from a string and that too only if we have all the contextual information
        // Note: Sometimes even the serializer calls CanConvertFrom in order 
        // to determine if it is a valid converter to use for serialization.
        if (sourceType == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        RoutedEvent routedEvent = null;

        if (source is string routedEventName)
        {
            routedEventName = routedEventName.Trim();

            if (typeDescriptorContext is IServiceProvider serviceProvider)
            {
                Type type = null;

                if (serviceProvider.GetService(typeof(IXamlTypeResolver)) is IXamlTypeResolver resolver)
                {
                    // Verify that there's at least one period.  (A simple
                    //  but not foolproof check for "[class].[event]")
                    var lastIndex = routedEventName.IndexOf('.');
                    if (lastIndex != -1)
                    {
                        var typeName = routedEventName[..lastIndex];
                        routedEventName = routedEventName[(lastIndex + 1)..];

                        type = resolver.Resolve(typeName);
                    }
                }

                if (type == null)
                {
                    var schemaContextProvider = typeDescriptorContext.GetService(typeof(IXamlSchemaContextProvider))
                        as IXamlSchemaContextProvider;


                    if (schemaContextProvider != null &&
                        serviceProvider.GetService(typeof(IAmbientProvider)) is IAmbientProvider iapp)
                    {
                        var schemaContext = schemaContextProvider.SchemaContext;

                        var styleXType = schemaContext.GetXamlType(typeof(Style));

                        List<XamlType> ceilingTypes = new();
                        ceilingTypes.Add(styleXType);

                        var styleTargetType = styleXType.GetMember("TargetType");

                        var firstAmbientValue = iapp.GetFirstAmbientValue(ceilingTypes, styleTargetType);

                        if (firstAmbientValue != null) type = firstAmbientValue.Value as Type;
                        if (type == null) type = typeof(FrameworkElement);
                    }
                }

                if (type != null)
                {
                    var currentType = type;

                    // Force load the Statics by walking up the hierarchy and running class constructors
                    while (null != currentType)
                    {
                        RuntimeHelpers.RunClassConstructor(currentType.TypeHandle);
                        currentType = currentType.BaseType;
                    }

                    routedEvent = EventManager.GetRoutedEventFromName(routedEventName, type);
                }
            }
        }

        if (routedEvent == null)
            // Falling through here means we are unable to perform the conversion.
            throw GetConvertFromException(source);

        return routedEvent;
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);

        throw GetConvertToException(value, destinationType);
    }

    // This routine is copied from TemplateBamlRecordReader.  This functionality
    //  is planned to be part of the utilities exposed by the parser, eliminating
    //  the need to duplicate code.  See task #18279
    private string ExtractNamespaceString(ref string nameString, ParserContext parserContext)
    {
        // The colon is what we look for to determine if there's a namespace prefix specifier.
        var nsIndex = nameString.IndexOf(':');
        var nsPrefix = string.Empty;
        if (nsIndex != -1)
        {
            // Found a namespace prefix separator, so create replacement propertyName.
            // String processing - split "foons" from "BarClass.BazProp"
            nsPrefix = nameString[..nsIndex];
            nameString = nameString[(nsIndex + 1)..];
        }

        // Find the namespace, even if its the default one
        var namespaceURI = parserContext.XmlnsDictionary[nsPrefix];
        if (namespaceURI == null)
            throw new ArgumentException(SR.Format(SR.ParserPrefixNSProperty, nsPrefix, nameString));

        return namespaceURI;
    }
}