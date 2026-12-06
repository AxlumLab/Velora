// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Contains the DialogResultConverter: TypeConverter for the DialogResult class.
//
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows;

public class DialogResultConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        // We don't support ConvertFrom
        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // We don't support ConvertTo
        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        throw new InvalidOperationException(SR.CantSetInMarkup);
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        throw new InvalidOperationException(SR.CantSetInMarkup);
    }
}