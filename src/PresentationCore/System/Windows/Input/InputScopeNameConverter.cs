// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: class for input scope type-converter
//
// Please refer to the design specfication http://avalon/Cicero/Specifications/Stylable%20InputScope.mht
// 
//

using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

public class InputScopeNameConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle string.
        if (sourceType == typeof(string)) return true;
        return false;
    }


    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (typeof(string) == destinationType && null != context && null != context.Instance &&
            context.Instance is InputScopeName) return true;
        return false;
    }


    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        var nameValue = InputScopeNameValue.Default;
        InputScopeName inputScopeName;

        if (source is string stringSource)
        {
            stringSource = stringSource.Trim();

            if (-1 != stringSource.LastIndexOf('.'))
                stringSource = stringSource[(stringSource.LastIndexOf('.') + 1)..];

            if (!stringSource.Equals(string.Empty)) nameValue = Enum.Parse<InputScopeNameValue>(stringSource);
        }

        inputScopeName = new InputScopeName
        {
            NameValue = nameValue
        };
        return inputScopeName;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (null != destinationType && value is InputScopeName inputScopeName)
            if (destinationType == typeof(string))
                return Enum.GetName(inputScopeName.NameValue);

        return base.ConvertTo(context, culture, value, destinationType);
    }
}