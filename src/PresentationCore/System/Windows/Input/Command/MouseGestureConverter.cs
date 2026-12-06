// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: MouseGestureConverter - Converts a MouseGesture string 
//              to the *Type* that the string represents 
//
//

using System.ComponentModel;
using System.Globalization;
// for TypeConverter

// for CultureInfo

namespace System.Windows.Input;

public class MouseGestureConverter : TypeConverter
{
    private const char MODIFIERS_DELIMITER = '+';

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle string.
        if (sourceType == typeof(string)) return true;

        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is string and not null)
        {
            var fullName = ((string)source).Trim();
            string mouseActionToken;
            string modifiersToken;

            if (fullName.Length == 0)
                return new MouseGesture(MouseAction.None, ModifierKeys.None);

            // break apart LocalName and Prefix
            var Offset = fullName.LastIndexOf(MODIFIERS_DELIMITER);
            if (Offset >= 0)
            {
                // modifiers exists
                modifiersToken = fullName[..Offset];
                mouseActionToken = fullName[(Offset + 1)..];
            }
            else
            {
                modifiersToken = string.Empty;
                mouseActionToken = fullName;
            }

            var mouseActionConverter = TypeDescriptor.GetConverter(typeof(MouseAction));
            if (null != mouseActionConverter)
            {
                var mouseAction = mouseActionConverter.ConvertFrom(context, culture, mouseActionToken);
                // mouseAction Converter will throw Exception, if it fails, 
                // so we don't need to check once more for bogus 
                // MouseAction values
                if (mouseAction != null)
                {
                    if (modifiersToken != string.Empty)
                    {
                        var modifierKeysConverter = TypeDescriptor.GetConverter(typeof(ModifierKeys));
                        if (null != modifierKeysConverter)
                        {
                            var modifierKeys = modifierKeysConverter.ConvertFrom(context, culture, modifiersToken);

                            if (modifierKeys is not null and ModifierKeys)
                                return new MouseGesture((MouseAction)mouseAction, (ModifierKeys)modifierKeys);
                        }
                    }
                    else
                    {
                        return new MouseGesture((MouseAction)mouseAction);
                    }
                }
            }
        }

        throw GetConvertFromException(source);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string.
        if (destinationType == typeof(string))
            // When invoked by the serialization engine we can convert to string only for known type
            if (context != null && context.Instance != null)
                if (context.Instance is MouseGesture mouseGesture)
                    return ModifierKeysConverter.IsDefinedModifierKeys(mouseGesture.Modifiers)
                           && MouseActionConverter.IsDefinedMouseAction(mouseGesture.MouseAction);

        return false;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType == typeof(string))
        {
            if (value == null)
                return string.Empty;

            if (value is MouseGesture mouseGesture)
            {
                var strGesture = "";

                var modifierKeysConverter = TypeDescriptor.GetConverter(typeof(ModifierKeys));
                if (null != modifierKeysConverter)
                {
                    strGesture +=
                        modifierKeysConverter.ConvertTo(context, culture, mouseGesture.Modifiers, destinationType) as
                            string;
                    if (strGesture != string.Empty) strGesture += MODIFIERS_DELIMITER;
                }

                var mouseActionConverter = TypeDescriptor.GetConverter(typeof(MouseAction));
                if (null != mouseActionConverter)
                    strGesture +=
                        mouseActionConverter.ConvertTo(context, culture, mouseGesture.MouseAction, destinationType) as
                            string;
                return strGesture;
            }
        }

        throw GetConvertToException(value, destinationType);
    }
}