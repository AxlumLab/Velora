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

public class InputScopeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle string.
        if (sourceType == typeof(string)) return true;
        return false;
    }


    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
#if false
        if (typeof(string) == destinationType)
        {
            if (null == context)
            {
                    return true;
            }
            if (null != context.Instance && context.Instance is DependencyObject)
            {
                InputScope inputscope =
 (InputScope)((DependencyObject)context.Instance).GetValue(InputMethod.InputScopeProperty);
                if (inputscope != null && inputscope.Names.Count == 1)
                {
                    return true;
                }
            }
        }
#endif
        return false;
    }


    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        var sn = InputScopeNameValue.Default;
        InputScope inputScope;

        if (source is string stringSource)
        {
            ReadOnlySpan<char> spanSource = stringSource;
            spanSource = spanSource.Trim();

            var periodPos = spanSource.LastIndexOf('.');
            if (periodPos != -1) spanSource = spanSource[(periodPos + 1)..];

            if (!spanSource.IsEmpty) sn = Enum.Parse<InputScopeNameValue>(spanSource);
        }

        inputScope = new InputScope();
        inputScope.Names.Add(new InputScopeName(sn));
        return inputScope;
    }

#if true
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (null != destinationType && value is InputScope inputScope)
            if (destinationType == typeof(string))
                return Enum.GetName(((InputScopeName)inputScope.Names[0]).NameValue);

        return base.ConvertTo(context, culture, value, destinationType);
    }
#endif
}