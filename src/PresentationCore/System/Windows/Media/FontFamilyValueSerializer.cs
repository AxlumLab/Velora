// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//+-----------------------------------------------------------------------
//
//
//
//  Contents:  FontFamilyValueSerializer implementation
//
//

using System.Windows.Markup;

namespace System.Windows.Media;

public class FontFamilyValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (string.IsNullOrEmpty(value)) throw GetConvertFromException(value);
        return new FontFamily(value);
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        return value is FontFamily fontFamily && fontFamily.Source != null && fontFamily.Source.Length != 0;
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is not FontFamily fontFamily || fontFamily.Source == null)
            throw GetConvertToException(value, typeof(string));
        return fontFamily.Source;
    }
}