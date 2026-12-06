// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

public class ModifierKeysValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        return value is ModifierKeys && ModifierKeysConverter.IsDefinedModifierKeys((ModifierKeys)value);
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        var converter = TypeDescriptor.GetConverter(typeof(ModifierKeys));
        if (converter != null)
            return converter.ConvertFromString(value);
        return base.ConvertFromString(value, context);
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        var converter = TypeDescriptor.GetConverter(typeof(ModifierKeys));
        if (converter != null)
            return converter.ConvertToInvariantString(value);
        return base.ConvertToString(value, context);
    }
}