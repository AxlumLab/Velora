// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Net.Cache;

namespace System.Windows.Media;

public sealed class RequestCachePolicyConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        if (t == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string.
        if (destinationType == typeof(InstanceDescriptor) ||
            destinationType == typeof(string))
            return true;

        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (null == value) throw GetConvertFromException(value);


        if (value is not string s)
            throw new ArgumentException(SR.Format(SR.General_BadType, "ConvertFrom"), nameof(value));

        var level = Enum.Parse<HttpRequestCacheLevel>(s, true);

        return new HttpRequestCachePolicy(level);
    }


    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is HttpRequestCachePolicy httpPolicy)
        {
            if (destinationType == typeof(string)) return httpPolicy.Level.ToString();

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(HttpRequestCachePolicy).GetConstructor([typeof(HttpRequestCachePolicy)]);
                return new InstanceDescriptor(ci, new object[] { httpPolicy.Level });
            }
        }

        //if it's not an HttpRequestCachePolicy, try a regular RequestCachePolicy
        if (value is RequestCachePolicy policy)
        {
            if (destinationType == typeof(string)) return policy.Level.ToString();

            if (destinationType == typeof(InstanceDescriptor))
            {
                var ci = typeof(RequestCachePolicy).GetConstructor([typeof(RequestCachePolicy)]);
                return new InstanceDescriptor(ci, new object[] { policy.Level });
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}