// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

public class MouseActionConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // We can only handle string
        return sourceType == typeof(string);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // We can convert to an InstanceDescriptor or to a string
        if (destinationType != typeof(string))
            return false;

        // When invoked by the serialization engine we can convert to string only for known type
        if (context is null || context.Instance is null)
            return false;

        // Make sure the value falls within defined set
        return IsDefinedMouseAction((MouseAction)context.Instance);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not string mouseAction)
            throw GetConvertFromException(source);

        var mouseActionToken = mouseAction.AsSpan().Trim();
        return mouseActionToken switch
        {
            _ when mouseActionToken.IsEmpty => MouseAction.None, // Special casing as produced by "ConvertTo"
            _ when mouseActionToken.Equals("None", StringComparison.OrdinalIgnoreCase) => MouseAction.None,
            _ when mouseActionToken.Equals("LeftClick", StringComparison.OrdinalIgnoreCase) => MouseAction.LeftClick,
            _ when mouseActionToken.Equals("RightClick", StringComparison.OrdinalIgnoreCase) => MouseAction.RightClick,
            _ when mouseActionToken.Equals("MiddleClick", StringComparison.OrdinalIgnoreCase) =>
                MouseAction.MiddleClick,
            _ when mouseActionToken.Equals("WheelClick", StringComparison.OrdinalIgnoreCase) => MouseAction.WheelClick,
            _ when mouseActionToken.Equals("LeftDoubleClick", StringComparison.OrdinalIgnoreCase) => MouseAction
                .LeftDoubleClick,
            _ when mouseActionToken.Equals("RightDoubleClick", StringComparison.OrdinalIgnoreCase) => MouseAction
                .RightDoubleClick,
            _ when mouseActionToken.Equals("MiddleDoubleClick", StringComparison.OrdinalIgnoreCase) => MouseAction
                .MiddleDoubleClick,
            _ => throw new NotSupportedException(SR.Format(SR.Unsupported_MouseAction, mouseActionToken.ToString()))
        };
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        if (value is null || destinationType != typeof(string))
            throw GetConvertToException(value, destinationType);

        var mouseAction = (MouseAction)value;
        return mouseAction switch
        {
            MouseAction.None => string.Empty,
            MouseAction.LeftClick => "LeftClick",
            MouseAction.RightClick => "RightClick",
            MouseAction.MiddleClick => "MiddleClick",
            MouseAction.WheelClick => "WheelClick",
            MouseAction.LeftDoubleClick => "LeftDoubleClick",
            MouseAction.RightDoubleClick => "RightDoubleClick",
            MouseAction.MiddleDoubleClick => "MiddleDoubleClick",
            _ => throw new InvalidEnumArgumentException(nameof(value), (int)mouseAction, typeof(MouseAction))
        };
    }

    internal static bool IsDefinedMouseAction(MouseAction mouseAction)
    {
        return mouseAction is >= MouseAction.None and <= MouseAction.MiddleDoubleClick;
    }
}