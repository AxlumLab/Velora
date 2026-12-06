// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: The KeyGesture class is used by the developer to create Keyboard Input Bindings
//
//              See spec at : http://avalon/coreUI/Specs/Commanding%20--%20design.htm
//
//* KeyGesture class serves the purpose of Input Bindings for Keyboard Device.
//* one will be passing the instance of this around with CommandLink to represent Accelerator Keys
//
//

using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Input;

[TypeConverter(typeof(KeyGestureConverter))]
[ValueSerializer(typeof(KeyGestureValueSerializer))]
public class KeyGesture : InputGesture
{
    private const char MULTIPLEGESTURE_DELIMITER = ';';
    private static readonly TypeConverter _keyGestureConverter = new KeyGestureConverter();


    public KeyGesture(Key key)
        : this(key, ModifierKeys.None)
    {
    }

    public KeyGesture(Key key, ModifierKeys modifiers)
        : this(key, modifiers, string.Empty, true)
    {
    }

    public KeyGesture(Key key, ModifierKeys modifiers, string displayString)
        : this(key, modifiers, displayString, true)
    {
    }


    internal KeyGesture(Key key, ModifierKeys modifiers, bool validateGesture)
        : this(key, modifiers, string.Empty, validateGesture)
    {
    }

    private KeyGesture(Key key, ModifierKeys modifiers, string displayString, bool validateGesture)
    {
        if (!ModifierKeysConverter.IsDefinedModifierKeys(modifiers))
            throw new InvalidEnumArgumentException("modifiers", (int)modifiers, typeof(ModifierKeys));

        if (!IsDefinedKey(key))
            throw new InvalidEnumArgumentException("key", (int)key, typeof(Key));

        ArgumentNullException.ThrowIfNull(displayString);

        if (validateGesture && !IsValid(key, modifiers))
            throw new NotSupportedException(SR.Format(SR.KeyGesture_Invalid, modifiers, key));

        Modifiers = modifiers;
        Key = key;
        DisplayString = displayString;
    }

    public ModifierKeys Modifiers { get; } = ModifierKeys.None;

    public Key Key { get; } = Key.None;

    public string DisplayString { get; }

    public string GetDisplayStringForCulture(CultureInfo culture)
    {
        // return the DisplayString, if it was set by the ctor
        if (!string.IsNullOrEmpty(DisplayString)) return DisplayString;

        // otherwise use the type converter
        return (string)_keyGestureConverter.ConvertTo(null, culture, this, typeof(string));
    }

    public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
    {
        if (inputEventArgs is KeyEventArgs keyEventArgs && IsDefinedKey(keyEventArgs.Key))
            return (int)Key == (int)keyEventArgs.RealKey && Modifiers == Keyboard.Modifiers;
        return false;
    }

    // Check for Valid enum, as any int can be casted to the enum.
    internal static bool IsDefinedKey(Key key)
    {
        return key is >= Key.None and <= Key.OemClear;
    }


    internal static bool IsValid(Key key, ModifierKeys modifiers)
    {
        //
        //  Don't enforce any rules on the Function keys or on the number pad keys.
        //
        if (key is not (>= Key.F1 and <= Key.F24 or >= Key.NumPad0 and <= Key.Divide))
        {
            //
            //  We check whether Control/Alt/Windows key is down for modifiers. We don't check
            //  for shift at this time as Shift with any combination is already covered in above check.
            //  Shift alone as modifier case, we defer to the next condition to avoid conflicing with
            //  TextInput.

            if ((modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != 0)
                return key switch
                {
                    Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin => false,
                    _ => true
                };

            if (key is >= Key.D0 and <= Key.D9 or >= Key.A and <= Key.Z) return false;
        }

        return true;
    }

    internal static void AddGesturesFromResourceStrings(string keyGestures, string displayStrings,
        InputGestureCollection gestures)
    {
        while (!string.IsNullOrEmpty(keyGestures))
        {
            string keyGestureToken;
            string keyDisplayString;

            // break apart first gesture from the rest
            var index = keyGestures.IndexOf(MULTIPLEGESTURE_DELIMITER);
            if (index >= 0)
            {
                // multiple gestures exist
                keyGestureToken = keyGestures[..index];
                keyGestures = keyGestures[(index + 1)..];
            }
            else
            {
                keyGestureToken = keyGestures;
                keyGestures = string.Empty;
            }

            // similarly, break apart first display string from the rest
            index = displayStrings.IndexOf(MULTIPLEGESTURE_DELIMITER);
            if (index >= 0)
            {
                // multiple display strings exist
                keyDisplayString = displayStrings[..index];
                displayStrings = displayStrings[(index + 1)..];
            }
            else
            {
                keyDisplayString = displayStrings;
                displayStrings = string.Empty;
            }

            var keyGesture = CreateFromResourceStrings(keyGestureToken, keyDisplayString);

            if (keyGesture != null) gestures.Add(keyGesture);
        }
    }

    internal static KeyGesture CreateFromResourceStrings(string keyGestureToken, string keyDisplayString)
    {
        // combine the gesture and the display string, producing a string
        // that the type converter will recognize
        if (!string.IsNullOrEmpty(keyDisplayString))
            keyGestureToken += KeyGestureConverter.DISPLAYSTRING_SEPARATOR + keyDisplayString;

        return _keyGestureConverter.ConvertFromInvariantString(keyGestureToken) as KeyGesture;
    }
    //private static bool    _classRegistered = false;
}