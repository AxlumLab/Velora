// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Media.Animation;

public sealed class RepeatBehaviorConverter : TypeConverter
{
    private const char _iterationCharacter = 'x';


    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        if (t == typeof(string)) return true;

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
        ITypeDescriptorContext td,
        CultureInfo cultureInfo,
        object value)
    {
        var stringValue = value as string;

        if (stringValue != null)
        {
            stringValue = stringValue.Trim();

            if (stringValue == "Forever") return RepeatBehavior.Forever;

            if (stringValue.Length > 0
                && stringValue[^1] == _iterationCharacter)
            {
                var stringDoubleValue = stringValue.TrimEnd(_iterationCharacter);

                var doubleValue = (double)TypeDescriptor.GetConverter(typeof(double))
                    .ConvertFrom(td, cultureInfo, stringDoubleValue);

                return new RepeatBehavior(doubleValue);
            }
        }

        // The value is not Forever or an iteration count so it's either a TimeSpan
        // or we'll let the TimeSpanConverter raise the appropriate exception.

        var timeSpanValue =
            (TimeSpan)TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFrom(td, cultureInfo, stringValue);

        return new RepeatBehavior(timeSpanValue);
    }

    public override object ConvertTo(
        ITypeDescriptorContext context,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        if (value is RepeatBehavior
            && destinationType != null)
        {
            var repeatBehavior = (RepeatBehavior)value;

            if (destinationType == typeof(InstanceDescriptor))
            {
                MemberInfo mi;

                if (repeatBehavior == RepeatBehavior.Forever)
                {
                    mi = typeof(RepeatBehavior).GetProperty("Forever");

                    return new InstanceDescriptor(mi, null);
                }

                if (repeatBehavior.HasCount)
                {
                    mi = typeof(RepeatBehavior).GetConstructor([typeof(double)]);

                    return new InstanceDescriptor(mi, new object[] { repeatBehavior.Count });
                }

                if (repeatBehavior.HasDuration)
                {
                    mi = typeof(RepeatBehavior).GetConstructor([typeof(TimeSpan)]);

                    return new InstanceDescriptor(mi, new object[] { repeatBehavior.Duration });
                }

                Debug.Fail("Unknown type of RepeatBehavior passed to RepeatBehaviorConverter.");
            }
            else if (destinationType == typeof(string))
            {
                return repeatBehavior.InternalToString(null, cultureInfo);
            }
        }

        // We can't do the conversion, let the base class raise the
        // appropriate exception.

        return base.ConvertTo(context, cultureInfo, value, destinationType);
    }
}