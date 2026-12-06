// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

public class KeyValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        if (value is not Key)
            return false;
        var key = (Key)value;
        return (int)key is >= (int)Key.None and <= (int)Key.OemClear;
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        var converter = TypeDescriptor.GetConverter(typeof(Key));
        if (converter != null)
            return converter.ConvertFromString(value);
        return base.ConvertFromString(value, context);
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        var converter = TypeDescriptor.GetConverter(typeof(Key));
        if (converter != null)
            return converter.ConvertToInvariantString(value);
        return base.ConvertToString(value, context);
    }
}