// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Implements a converter to an instance descriptor for 
//             DynamicResourceExtension
//
//

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

public class DynamicResourceExtensionConverter : TypeConverter
{
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor)) return true;
        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor))
        {
            ArgumentNullException.ThrowIfNull(value);


            if (value is not DynamicResourceExtension dynamicResource)
                throw new ArgumentException(SR.Format(SR.MustBeOfType, "value", "DynamicResourceExtension"),
                    nameof(value));

            return new InstanceDescriptor(typeof(DynamicResourceExtension).GetConstructor([typeof(object)]),
                new[] { dynamicResource.ResourceKey });
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}