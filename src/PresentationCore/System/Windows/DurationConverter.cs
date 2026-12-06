// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;

namespace System.Windows;

public class DurationConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        return t == typeof(string);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        return destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo cultureInfo, object value)
    {
        // In case value is not a string, we can try to check InstanceDescriptor or we just throw NotSupportedException
        if (value is not string stringValue)
            return base.ConvertFrom(td, cultureInfo, value);

        // Sanitize the input
        var valueSpan = stringValue.AsSpan().Trim();

        // In case it is not a pre-defined value, we will try to parse the TimeSpan and if it throws,
        // we will catch it as TimeSpanConverter does and rethrow with the inner exception information.
        if (valueSpan.Equals("Automatic", StringComparison.Ordinal))
            return Duration.Automatic;
        if (valueSpan.Equals("Forever", StringComparison.Ordinal))
            return Duration.Forever;
        return ParseTimeSpan(valueSpan, cultureInfo);
    }

    private static Duration ParseTimeSpan(ReadOnlySpan<char> valueSpan, CultureInfo cultureInfo)
    {
        try
        {
            return new Duration(TimeSpan.Parse(valueSpan, cultureInfo));
        }
        catch (FormatException e)
        {
            throw new FormatException($"{valueSpan} is not a valid value for {nameof(TimeSpan)}.", e);
        }
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo cultureInfo, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        // Check that we actually support the conversion, NULL value results in string.Empty, others throw
        if (value is not Duration duration ||
            (destinationType != typeof(InstanceDescriptor) && destinationType != typeof(string)))
            return base.ConvertTo(context, cultureInfo, value, destinationType);

        // The current behaviour produces culture-invariant result in case of a Duration with HasTimeSpan,
        // whereas ConvertFrom accepts localized input, provided the correct cultureInfo was supplied.
        if (destinationType == typeof(string))
            return duration.ToStringInvariant();

        // InstanceDescriptor reflection magic
        if (duration.HasTimeSpan)
        {
            MemberInfo mi = typeof(Duration).GetConstructor([typeof(TimeSpan)]);
            return new InstanceDescriptor(mi, new object[] { duration.TimeSpan });
        }

        if (duration == Duration.Forever)
        {
            MemberInfo mi = typeof(Duration).GetProperty("Forever");
            return new InstanceDescriptor(mi, null);
        }
        else
        {
            Debug.Assert(duration == Duration.Automatic); // Only other legal duration type

            MemberInfo mi = typeof(Duration).GetProperty("Automatic");
            return new InstanceDescriptor(mi, null);
        }
    }
}