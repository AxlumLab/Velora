// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
// for MethodImplAttribute
// for TypeConverter

// for CultureInfo

namespace System.Windows.Input;

public class ModifierKeysConverter : TypeConverter
{
    private const ModifierKeys ModifiersAllBitsSet =
        ModifierKeys.Windows | ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Control;

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle string
        return sourceType == typeof(string);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // We can convert to a string
        if (destinationType != typeof(string))
            return false;

        // When invoked by the serialization engine we can convert to string only for known type
        if (context is null || context.Instance is not ModifierKeys modifiers)
            return false;

        return IsDefinedModifierKeys(modifiers);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not string stringSource)
            throw GetConvertFromException(source);

        var modifiersToken = stringSource.AsSpan().Trim();

        // Empty token means there were no modifiers, exit early
        if (modifiersToken.IsEmpty)
            return ModifierKeys.None;

        // Split modifier keys by the delimiter
        var modifiers = ModifierKeys.None;
        foreach (var token in modifiersToken.Split('+'))
        {
            var modifier = modifiersToken[token].Trim();

            // This would be a case where we have a token like "Ctrl + " for example,
            // which itself is invalid but we choose to support this malformed behaviour.
            if (modifier.IsEmpty)
                break;

            modifiers |= modifier switch
            {
                _ when modifier.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Control,
                _ when modifier.Equals("Control", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Control,
                _ when modifier.Equals("Win", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Windows,
                _ when modifier.Equals("Windows", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Windows,
                _ when modifier.Equals("Alt", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Alt,
                _ when modifier.Equals("Shift", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Shift,
                _ => throw new NotSupportedException(SR.Format(SR.Unsupported_Modifier, modifier.ToString()))
            };
        }

        return modifiers;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        // We can only convert to string
        if (destinationType != typeof(string))
            throw GetConvertToException(value, destinationType);

        // Check whether value falls within defined set
        var modifiers = (ModifierKeys)value;
        if (!IsDefinedModifierKeys(modifiers))
            throw new InvalidEnumArgumentException(nameof(value), (int)modifiers, typeof(ModifierKeys));

        // This is a fast path for when only a single modifier (or none) is set, which is a very common scenario.
        // Therefore we want a fast path with an allocation free return, taking advantage of interned strings.
        return modifiers switch
        {
            ModifierKeys.None => string.Empty,
            ModifierKeys.Control => "Ctrl",
            ModifierKeys.Alt => "Alt",
            ModifierKeys.Shift => "Shift",
            ModifierKeys.Windows => "Windows",
            // Since we were not able to match a single modifier alone, there must be multiple modifiers involved.
            _ => ConvertMultipleModifiers(modifiers)
        };
    }

    private static string ConvertMultipleModifiers(ModifierKeys modifiers)
    {
        // Ctrl+Alt+Windows+Shift is the maximum char length, though the composition of such value is improbable
        Span<char> modifierSpan = stackalloc char[22];
        var totalLength = 0;

        if (modifiers.HasFlag(ModifierKeys.Control))
            AppendWithDelimiter("Ctrl", ref totalLength, ref modifierSpan);

        if (modifiers.HasFlag(ModifierKeys.Alt))
            AppendWithDelimiter("Alt", ref totalLength, ref modifierSpan);

        if (modifiers.HasFlag(ModifierKeys.Windows))
            AppendWithDelimiter("Windows", ref totalLength, ref modifierSpan);

        if (modifiers.HasFlag(ModifierKeys.Shift))
            AppendWithDelimiter("Shift", ref totalLength, ref modifierSpan);

        //Helper function to concatenate modifiers
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void AppendWithDelimiter(string literal, ref int totalLength, ref Span<char> modifierSpan)
        {
            // If this is not the first modifier in the span, we prepend a delimiter (e.g. Ctrl -> Ctrl+Alt)
            if (totalLength > 0)
            {
                "+".CopyTo(modifierSpan[totalLength..]);
                totalLength++;
            }

            literal.CopyTo(modifierSpan[totalLength..]);
            totalLength += literal.Length;
        }

        return new string(modifierSpan[..totalLength]);
    }

    public static bool IsDefinedModifierKeys(ModifierKeys modifierKeys)
    {
        return modifierKeys == ModifierKeys.None || ((int)modifierKeys & ~(int)ModifiersAllBitsSet) == 0;
    }
}