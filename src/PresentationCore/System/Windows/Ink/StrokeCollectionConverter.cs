// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.IO;
using System.Windows.Ink;

namespace System.Windows;

public class StrokeCollectionConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (sourceType == typeof(string)) return true;
        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // This method overrides CanConvertTo from TypeConverter. This is called when someone
        //  wants to convert an instance of StrokeCollection to another type.  Here,
        //  only conversion to an InstanceDescriptor is supported.
        if (destinationType == typeof(InstanceDescriptor)) return true;
        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        //we only support converting to / from a string

        if (value is string text)
        {
            //always return an ink object
            //even if the string is empty
            text = text.Trim();

            if (text.Length != 0)
            {
                using MemoryStream ms = new(Convert.FromBase64String(text));
                return new StrokeCollection(ms);
            }

            return new StrokeCollection();
        }

        return base.ConvertFrom(context, culture, value);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);


        //if someone wants to convert to a string...
        if (value is StrokeCollection strokes)
        {
            if (destinationType == typeof(string))
            {
                using MemoryStream ms = new();
                strokes.Save(ms, true);
                ms.Position = 0;
                return Convert.ToBase64String(ms.ToArray());
            }
            //if someone wants to convert to an InstanceDescriptor

            if (destinationType == typeof(InstanceDescriptor))
            {
                //get a ref to the StrokeCollection objects constructor that takes a byte[]
                var ci = typeof(StrokeCollection).GetConstructor([typeof(Stream)]);

                // Presharp gives a warning when local IDisposable variables are not closed
                // in this case, we can't call Dispose since it will also close the underlying stream
                // which strokecollection needs open to read in the constructor
                MemoryStream stream = new();
                strokes.Save(stream, true);
                stream.Position = 0;
                return new InstanceDescriptor(ci, new object[] { stream });
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }

    public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
    {
        return false;
    }
}