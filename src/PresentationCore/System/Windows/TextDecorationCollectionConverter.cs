// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

public sealed class TextDecorationCollectionConverter : TypeConverter
{
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // Return false for any other target type. Don't call base.CanConvertTo() because it would be confusing 
        // in some cases. For example, for destination typeof(string), base TypeConverter just converts the
        // ITypeDescriptorContext to the full name string of the given type.
        return destinationType == typeof(InstanceDescriptor);
    }

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        return sourceType == typeof(string);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object input)
    {
        if (input is null)
            throw GetConvertFromException(input);

        if (input is not string value)
            throw new ArgumentException(SR.Format(SR.General_BadType, "ConvertFrom"), nameof(input));

        return ConvertFromString(value);
    }

    public new static TextDecorationCollection ConvertFromString(string text)
    {
        if (text is null)
            return null;

        // Flags indicating which pre-defined TextDecoration have been matched
        var matchedDecorations = Decorations.None;

        // Sanitize the input
        var decorationsSpan = text.AsSpan().Trim();

        // Test for "None", which equals to empty collection and needs to be specified alone
        if (decorationsSpan.IsEmpty || decorationsSpan.Equals("None", StringComparison.OrdinalIgnoreCase))
            return new TextDecorationCollection();

        // Create new collection, save re-allocations
        TextDecorationCollection textDecorations = new(1 + decorationsSpan.Count(','));
        foreach (var segment in decorationsSpan.Split(','))
        {
            var decoration = decorationsSpan[segment].Trim();

            if (decoration.Equals("Overline", StringComparison.OrdinalIgnoreCase) &&
                !matchedDecorations.HasFlag(Decorations.OverlineMatch))
            {
                textDecorations.Add(TextDecorations.OverLine[0]);
                matchedDecorations |= Decorations.OverlineMatch;
            }
            else if (decoration.Equals("Baseline", StringComparison.OrdinalIgnoreCase) &&
                     !matchedDecorations.HasFlag(Decorations.BaselineMatch))
            {
                textDecorations.Add(TextDecorations.Baseline[0]);
                matchedDecorations |= Decorations.BaselineMatch;
            }
            else if (decoration.Equals("Underline", StringComparison.OrdinalIgnoreCase) &&
                     !matchedDecorations.HasFlag(Decorations.UnderlineMatch))
            {
                textDecorations.Add(TextDecorations.Underline[0]);
                matchedDecorations |= Decorations.UnderlineMatch;
            }
            else if (decoration.Equals("Strikethrough", StringComparison.OrdinalIgnoreCase) &&
                     !matchedDecorations.HasFlag(Decorations.StrikethroughMatch))
            {
                textDecorations.Add(TextDecorations.Strikethrough[0]);
                matchedDecorations |= Decorations.StrikethroughMatch;
            }
            else
            {
                throw new ArgumentException(SR.Format(SR.InvalidTextDecorationCollectionString, text));
            }
        }

        return textDecorations;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor) && value is IEnumerable<TextDecoration>)
        {
            var ci = typeof(TextDecorationCollection).GetConstructor([typeof(IEnumerable<TextDecoration>)]);

            return new InstanceDescriptor(ci, new[] { value });
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, culture, value, destinationType);
    }

    [Flags]
    private enum Decorations : byte
    {
        None = 0,
        OverlineMatch = 1 << 0,
        BaselineMatch = 1 << 1,
        UnderlineMatch = 1 << 2,
        StrikethroughMatch = 1 << 3
    }
}