// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: MouseGestureValueSerializer - Serializes a MouseGesture 
//

using System.ComponentModel;
using System.Windows.Markup;
// for TypeConverter

namespace System.Windows.Input;

public class MouseGestureValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        var result = false;

        if (value is MouseGesture mouseGesture)
            if (ModifierKeysConverter.IsDefinedModifierKeys(mouseGesture.Modifiers)
                && MouseActionConverter.IsDefinedMouseAction(mouseGesture.MouseAction))
                result = true;

        return result;
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        var converter = TypeDescriptor.GetConverter(typeof(MouseGesture));
        if (converter != null)
            return converter.ConvertFromString(value);
        return base.ConvertFromString(value, context);
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        var converter = TypeDescriptor.GetConverter(typeof(MouseGesture));
        if (converter != null)
            return converter.ConvertToInvariantString(value);
        return base.ConvertToString(value, context);
    }
}