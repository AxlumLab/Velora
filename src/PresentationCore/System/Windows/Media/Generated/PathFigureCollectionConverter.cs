// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

public sealed class PathFigureCollectionConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (sourceType == typeof(string)) return true;

        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(string))
        {
            // When invoked by the serialization engine we can convert to string only for some instances
            if (context != null && context.Instance != null)
            {
                if (context.Instance is not PathFigureCollection)
                    throw new ArgumentException(SR.Format(SR.General_Expected_Type, "PathFigureCollection"),
                        nameof(context));

                var value = (PathFigureCollection)context.Instance;

                return value.CanSerializeToString();
            }

            return true;
        }

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value == null) throw GetConvertFromException(value);


        if (value is string source) return PathFigureCollection.Parse(source);

        return base.ConvertFrom(context, culture, value);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType != null && value is PathFigureCollection)
        {
            var instance = (PathFigureCollection)value;

            if (destinationType == typeof(string))
            {
                // When invoked by the serialization engine we can convert to string only for some instances
                if (context != null && context.Instance != null)
                    if (!instance.CanSerializeToString())
                        throw new NotSupportedException(SR.Converter_ConvertToNotSupported);

                // Delegate to the formatting/culture-aware ConvertToString method.
                return instance.ConvertToString(null, culture);
            }
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, culture, value, destinationType);
    }
}