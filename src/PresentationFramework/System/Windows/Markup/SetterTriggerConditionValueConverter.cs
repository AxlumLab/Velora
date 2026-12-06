// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*  Class for converting a given value (for Setter/Trigger/Condition) to and from a string
*
\***************************************************************************/

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Baml2006;
using System.Xaml;
using System.Xaml.Schema;
// for TypeConverter
// for CultureInfo

namespace System.Windows.Markup;

public sealed class SetterTriggerConditionValueConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only convert from a string and that too only if we have all the contextual information
        // Note: Sometimes even the serializer calls CanConvertFrom in order 
        // to determine if it is a valid converter to use for serialization.
        if (sourceType == typeof(string) || sourceType == typeof(byte[])) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        return ResolveValue(context, null, culture, source);
    }
    //    

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        throw GetConvertToException(value, destinationType);
    }


    internal static object ResolveValue(ITypeDescriptorContext serviceProvider,
        DependencyProperty property, CultureInfo culture, object source)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(source);

        // Only need to type convert strings and byte[]
        if (!(source is byte[] || source is string || source is Stream)) return source;

        var ixsc = serviceProvider.GetService(typeof(IXamlSchemaContextProvider))
            as IXamlSchemaContextProvider;
        if (ixsc == null)
            throw new NotSupportedException(SR.Format(SR.ParserCannotConvertPropertyValue, "Value",
                typeof(object).FullName));
        var schemaContext = ixsc.SchemaContext;

        if (property != null)
        {
            //Get XamlMember from dp
            var xamlProperty =
                schemaContext.GetXamlType(property.OwnerType).GetMember(property.Name);
            if (xamlProperty == null)
                xamlProperty =
                    schemaContext.GetXamlType(property.OwnerType).GetAttachableMember(property.Name);

            XamlValueConverter<TypeConverter> typeConverter = null;

            if (xamlProperty != null)
            {
                // If we have a Baml2006SchemaContext and the property is of type Enum, we already know that the 
                // type converter must be the EnumConverter.
                if (xamlProperty.Type.UnderlyingType.IsEnum && schemaContext is Baml2006SchemaContext)
                {
                    typeConverter =
                        XamlReader.BamlSharedSchemaContext.GetTypeConverter(xamlProperty.Type.UnderlyingType);
                }
                else
                {
                    typeConverter = xamlProperty.TypeConverter;

                    if (typeConverter == null) typeConverter = xamlProperty.Type.TypeConverter;
                }
            }
            else
            {
                typeConverter = schemaContext.GetXamlType(property.PropertyType).TypeConverter;
            }


            // No Type converter case...
            if (typeConverter.ConverterType == null) return source;

            TypeConverter converter = null;

            if (xamlProperty != null && xamlProperty.Type.UnderlyingType == typeof(bool))
            {
                if (source is string)
                {
                    converter = new BooleanConverter();
                }
                else if (source is byte[])
                {
                    if (source is byte[] bytes && bytes.Length == 1) return bytes[0] != 0;

                    throw new NotSupportedException(SR.Format(SR.ParserCannotConvertPropertyValue, "Value",
                        typeof(object).FullName));
                }
                else
                {
                    throw new NotSupportedException(SR.Format(SR.ParserCannotConvertPropertyValue, "Value",
                        typeof(object).FullName));
                }
            }
            else
            {
                converter = typeConverter.ConverterInstance;
            }

            return converter.ConvertFrom(serviceProvider, culture, source);
        }

        return source;
    }
}