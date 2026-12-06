// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: KeyGestureConverter - Converts a KeyGesture string
//              to the *Type* that the string represents
//

using System.ComponentModel;
using System.Globalization;
// for TypeConverter

// for CultureInfo

namespace System.Windows.Input;

public class KeyGestureConverter : TypeConverter
{
    private const char MODIFIERS_DELIMITER = '+';
    internal const char DISPLAYSTRING_SEPARATOR = ',';

    private static readonly KeyConverter keyConverter = new();
    private static readonly ModifierKeysConverter modifierKeysConverter = new();

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle string.
        if (sourceType == typeof(string)) return true;

        return false;
    }


    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string.
        if (destinationType == typeof(string))
            // When invoked by the serialization engine we can convert to string only for known type
            if (context != null && context.Instance != null)
                if (context.Instance is KeyGesture keyGesture)
                    return ModifierKeysConverter.IsDefinedModifierKeys(keyGesture.Modifiers)
                           && IsDefinedKey(keyGesture.Key);

        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not null and string)
        {
            var fullName = ((string)source).Trim();
            if (fullName.Length == 0)
                return new KeyGesture(Key.None);

            string keyToken;
            string modifiersToken;
            string displayString;

            // break apart display string
            var index = fullName.IndexOf(DISPLAYSTRING_SEPARATOR);
            if (index >= 0)
            {
                displayString = fullName[(index + 1)..].Trim();
                fullName = fullName[..index].Trim();
            }
            else
            {
                displayString = string.Empty;
            }

            // break apart key and modifiers
            index = fullName.LastIndexOf(MODIFIERS_DELIMITER);
            if (index >= 0)
            {
                // modifiers exists
                modifiersToken = fullName[..index];
                keyToken = fullName[(index + 1)..];
            }
            else
            {
                modifiersToken = string.Empty;
                keyToken = fullName;
            }

            var modifiers = ModifierKeys.None;
            var resultkey = keyConverter.ConvertFrom(context, culture, keyToken);
            if (resultkey != null)
            {
                var temp = modifierKeysConverter.ConvertFrom(context, culture, modifiersToken);
                if (temp != null) modifiers = (ModifierKeys)temp;
                return new KeyGesture((Key)resultkey, modifiers, displayString);
            }
        }

        throw GetConvertFromException(source);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType == typeof(string))
        {
            if (value != null)
            {
                if (value is KeyGesture keyGesture)
                {
                    if (keyGesture.Key == Key.None)
                        return string.Empty;

                    var strBinding = "";
                    var strKey = (string)keyConverter.ConvertTo(context, culture, keyGesture.Key, destinationType);
                    if (strKey != string.Empty)
                    {
                        strBinding +=
                            modifierKeysConverter.ConvertTo(context, culture, keyGesture.Modifiers, destinationType) as
                                string;
                        if (strBinding != string.Empty) strBinding += MODIFIERS_DELIMITER;
                        strBinding += strKey;

                        if (!string.IsNullOrEmpty(keyGesture.DisplayString))
                            strBinding += DISPLAYSTRING_SEPARATOR + keyGesture.DisplayString;
                    }

                    return strBinding;
                }
            }
            else
            {
                return string.Empty;
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    // Check for Valid enum, as any int can be casted to the enum.
    internal static bool IsDefinedKey(Key key)
    {
        return key is >= Key.None and <= Key.OemClear;
    }
}