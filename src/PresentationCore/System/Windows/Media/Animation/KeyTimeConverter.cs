// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows.Media.Animation;

namespace System.Windows;

public class KeyTimeConverter : TypeConverter
{
    public override bool CanConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        Type type)
    {
        if (type == typeof(string)) return true;

        return base.CanConvertFrom(
            typeDescriptorContext,
            type);
    }

    public override bool CanConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        Type type)
    {
        if (type == typeof(InstanceDescriptor)
            || type == typeof(string))
            return true;

        return base.CanConvertTo(
            typeDescriptorContext,
            type);
    }

    public override object ConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value)
    {
        if (value is string stringValue)
        {
            stringValue = stringValue.Trim();

            if (stringValue == "Uniform") return KeyTime.Uniform;

            if (stringValue == "Paced") return KeyTime.Paced;

            if (stringValue[^1] == '%')
            {
                stringValue = stringValue.TrimEnd('%');

                var doubleValue = (double)TypeDescriptor.GetConverter(
                    typeof(double)).ConvertFrom(
                    typeDescriptorContext,
                    cultureInfo,
                    stringValue);

                if (doubleValue == 0.0) return KeyTime.FromPercent(0.0);

                if (doubleValue == 100.0) return KeyTime.FromPercent(1.0);

                return KeyTime.FromPercent(doubleValue / 100.0);
            }

            var timeSpanValue = (TimeSpan)TypeDescriptor.GetConverter(
                typeof(TimeSpan)).ConvertFrom(
                typeDescriptorContext,
                cultureInfo,
                stringValue);

            return KeyTime.FromTimeSpan(timeSpanValue);
        }

        return base.ConvertFrom(
            typeDescriptorContext,
            cultureInfo,
            value);
    }

    public override object ConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        if (value is not null
            and KeyTime)
        {
            var keyTime = (KeyTime)value;

            if (destinationType == typeof(InstanceDescriptor))
            {
                MemberInfo mi;

                switch (keyTime.Type)
                {
                    case KeyTimeType.Percent:

                        mi = typeof(KeyTime).GetMethod("FromPercent", [typeof(double)]);

                        return new InstanceDescriptor(mi, new object[] { keyTime.Percent });

                    case KeyTimeType.TimeSpan:

                        mi = typeof(KeyTime).GetMethod("FromTimeSpan", [typeof(TimeSpan)]);

                        return new InstanceDescriptor(mi, new object[] { keyTime.TimeSpan });

                    case KeyTimeType.Uniform:

                        mi = typeof(KeyTime).GetProperty("Uniform");

                        return new InstanceDescriptor(mi, null);

                    case KeyTimeType.Paced:

                        mi = typeof(KeyTime).GetProperty("Paced");

                        return new InstanceDescriptor(mi, null);
                }
            }
            else if (destinationType == typeof(string))
            {
                switch (keyTime.Type)
                {
                    case KeyTimeType.Uniform:

                        return "Uniform";

                    case KeyTimeType.Paced:

                        return "Paced";

                    case KeyTimeType.Percent:

                        var returnValue = (string)TypeDescriptor.GetConverter(
                            typeof(double)).ConvertTo(
                            typeDescriptorContext,
                            cultureInfo,
                            keyTime.Percent * 100.0,
                            destinationType);

                        return string.Concat(returnValue, stackalloc char[] { '%' });

                    case KeyTimeType.TimeSpan:

                        return TypeDescriptor.GetConverter(
                            typeof(TimeSpan)).ConvertTo(
                            typeDescriptorContext,
                            cultureInfo,
                            keyTime.TimeSpan,
                            destinationType);
                }
            }
        }

        return base.ConvertTo(
            typeDescriptorContext,
            cultureInfo,
            value,
            destinationType);
    }
}