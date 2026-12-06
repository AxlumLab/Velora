// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using MS.Internal;

//
// Description: Set of static methods implementing text range serialization
//

namespace System.Windows.Documents;

internal class DPTypeDescriptorContext : ITypeDescriptorContext
{
    private readonly object _propertyValue;


    private DependencyProperty _property;


    private DPTypeDescriptorContext(DependencyProperty property, object propertyValue)
    {
        Invariant.Assert(property != null, "property == null");
        Invariant.Assert(propertyValue != null, "propertyValue == null");
        Invariant.Assert(property.IsValidValue(propertyValue),
            "propertyValue must be of suitable type for the given dependency property");

        _property = property;
        _propertyValue = propertyValue;
    }


    IContainer ITypeDescriptorContext.Container => null;

    // Returns a value of a property - to be detected for convertability to string in a type converter
    object ITypeDescriptorContext.Instance => _propertyValue;

    void ITypeDescriptorContext.OnComponentChanged()
    {
    }

    bool ITypeDescriptorContext.OnComponentChanging()
    {
        return false;
    }

    PropertyDescriptor ITypeDescriptorContext.PropertyDescriptor => null;


    object IServiceProvider.GetService(Type serviceType)
    {
        return null;
    }


    // Returns non-null string if this value can be converted to a string,
    // null otherwise.
    internal static string GetStringValue(DependencyProperty property, object propertyValue)
    {
        string stringValue = null;

        // Special cases working around incorrectly implemented type converters
        if (property == UIElement.BitmapEffectProperty) return null; // Always treat BitmapEffects as complex value

        if (property == Inline.TextDecorationsProperty)
            stringValue = TextDecorationsFixup((TextDecorationCollection)propertyValue);
        else if
            (typeof(CultureInfo).IsAssignableFrom(property.PropertyType)) //NumberSubstitution.CultureOverrideProperty
            stringValue = CultureInfoFixup(property, (CultureInfo)propertyValue);

        if (stringValue == null)
        {
            DPTypeDescriptorContext context = new(property, propertyValue);

            var typeConverter = TypeDescriptor.GetConverter(property.PropertyType);
            Invariant.Assert(typeConverter != null);
            if (typeConverter.CanConvertTo(context, typeof(string)))
                stringValue = (string)typeConverter.ConvertTo(
                    context, CultureInfo.InvariantCulture, propertyValue, typeof(string));
        }

        return stringValue;
    }

    private static string TextDecorationsFixup(TextDecorationCollection textDecorations)
    {
        string stringValue = null;
        // Work around for incorrect serialization for TextDecorations property
        //  This code must be in TextDecorationCollectionConverter.cs type converter

        // Special case for TextDecorations serialization
        if (TextDecorations.Underline.ValueEquals(textDecorations))
            stringValue = "Underline";
        else if (TextDecorations.Strikethrough.ValueEquals(textDecorations))
            stringValue = "Strikethrough";
        else if (TextDecorations.OverLine.ValueEquals(textDecorations))
            stringValue = "OverLine";
        else if (TextDecorations.Baseline.ValueEquals(textDecorations))
            stringValue = "Baseline";
        else if (textDecorations.Count == 0) stringValue = string.Empty;

        return stringValue;
    }

    private static string CultureInfoFixup(DependencyProperty property, CultureInfo cultureInfo)
    {
        string stringValue = null;

        // Parser uses a specific type coverter for converting instances of other types to and from CultureInfo.
        // This class differs from System.ComponentModel.CultureInfoConverter, the default type converter 
        // for the CultureInfo class. 
        // It uses a string representation based on the IetfLanguageTag property rather than the Name property 
        // (i.e., RFC 3066 rather than RFC 1766). 
        // In order to guarantee roundtripability of serialized xaml, textrange serialization needs to use
        // this type coverter for CultureInfo types.

        DPTypeDescriptorContext context = new(property, cultureInfo);
        TypeConverter typeConverter = new CultureInfoIetfLanguageTagConverter();

        if (typeConverter.CanConvertTo(context, typeof(string)))
            stringValue = (string)typeConverter.ConvertTo(
                context, CultureInfo.InvariantCulture, cultureInfo, typeof(string));
        return stringValue;
    }
}