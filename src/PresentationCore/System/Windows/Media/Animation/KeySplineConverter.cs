// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Media.Animation;
using MS.Internal;

namespace System.Windows;

public class KeySplineConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptor, Type destinationType)
    {
        if (destinationType == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor)
            || destinationType == typeof(string))
            return true;

        return false;
    }

    public override object ConvertFrom(
        ITypeDescriptorContext context,
        CultureInfo cultureInfo,
        object value)
    {
        var stringValue = value as string;

        if (value == null) throw new NotSupportedException(SR.Converter_ConvertFromNotSupported);

        TokenizerHelper th = new(stringValue, cultureInfo);

        return new KeySpline(
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo),
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo),
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo),
            Convert.ToDouble(th.NextTokenRequired(), cultureInfo));
    }

    public override object ConvertTo(
        ITypeDescriptorContext context,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        if (value is KeySpline keySpline && destinationType != null)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(KeySpline).GetConstructor(
                [
                    typeof(double), typeof(double),
                    typeof(double), typeof(double)
                ]);

                return new InstanceDescriptor(ci, new object[]
                {
                    keySpline.ControlPoint1.X, keySpline.ControlPoint1.Y,
                    keySpline.ControlPoint2.X, keySpline.ControlPoint2.Y
                });
            }

            if (destinationType == typeof(string))
                return string.Format(
                    cultureInfo,
                    "{0}{4}{1}{4}{2}{4}{3}",
                    keySpline.ControlPoint1.X,
                    keySpline.ControlPoint1.Y,
                    keySpline.ControlPoint2.X,
                    keySpline.ControlPoint2.Y,
                    cultureInfo != null
                        ? cultureInfo.TextInfo.ListSeparator
                        : CultureInfo.InvariantCulture.TextInfo.ListSeparator);
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, cultureInfo, value, destinationType);
    }
}