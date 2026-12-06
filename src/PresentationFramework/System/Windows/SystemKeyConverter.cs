// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   TypeConverter for SystemResourceKey and SystemThemeKey.
//
//

using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Markup;

internal class SystemKeyConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        ArgumentNullException.ThrowIfNull(sourceType);

        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        // Validate Input Arguments
        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType == typeof(MarkupExtension) && context is IValueSerializerContext) return true;

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        return base.ConvertFrom(context, culture, value);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        // Input validation

        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType == typeof(MarkupExtension)
            &&
            CanConvertTo(context, destinationType))
        {
            SystemResourceKeyID keyId;

            // Get the SystemResourceKeyID

            if (value is SystemResourceKey)
                keyId = (value as SystemResourceKey).InternalKey;
            else if (value is SystemThemeKey)
                keyId = (value as SystemThemeKey).InternalKey;
            else
                throw new ArgumentException(SR.Format(SR.MustBeOfType, "value", "SystemResourceKey or SystemThemeKey"));

            // System resource keys can be converted into a MarkupExtension (StaticExtension)

            var keyType = GetSystemClassType(keyId);

            // Get the value serialization context
            if (context is IValueSerializerContext valueSerializerContext)
            {
                // And from that get a System.Type serializer
                var typeSerializer = valueSerializerContext.GetValueSerializerFor(typeof(Type));
                if (typeSerializer != null)
                {
                    // And use that to create the string-ized class name
                    var systemClassName = typeSerializer.ConvertToString(keyType, valueSerializerContext);

                    // And finally create the StaticExtension.
                    return new StaticExtension($"{systemClassName}.{GetSystemKeyName(keyId)}");
                }
            }
        }

        return base.CanConvertTo(context, destinationType);
    }


    internal static Type GetSystemClassType(SystemResourceKeyID id)
    {
        if (id is > SystemResourceKeyID.InternalSystemColorsStart and
            < SystemResourceKeyID.InternalSystemColorsEnd or
            > SystemResourceKeyID.InternalSystemColorsExtendedStart and
            < SystemResourceKeyID.InternalSystemColorsExtendedEnd)
            return typeof(SystemColors);

        if (id is > SystemResourceKeyID.InternalSystemFontsStart and
            < SystemResourceKeyID.InternalSystemFontsEnd)
            return typeof(SystemFonts);

        if (id is > SystemResourceKeyID.InternalSystemParametersStart and
            < SystemResourceKeyID.InternalSystemParametersEnd)
            return typeof(SystemParameters);

        if (SystemResourceKeyID.MenuItemSeparatorStyle == id) return typeof(MenuItem);

        if (id is >= SystemResourceKeyID.ToolBarButtonStyle and
            <= SystemResourceKeyID.ToolBarMenuStyle)
            return typeof(ToolBar);

        if (SystemResourceKeyID.StatusBarSeparatorStyle == id) return typeof(StatusBar);

        if (id is >= SystemResourceKeyID.GridViewScrollViewerStyle and
            <= SystemResourceKeyID.GridViewItemContainerStyle)
            return typeof(GridView);

        return null;
    }

    internal static string GetSystemClassName(SystemResourceKeyID id)
    {
        if (id is > SystemResourceKeyID.InternalSystemColorsStart and
            < SystemResourceKeyID.InternalSystemColorsEnd or
            > SystemResourceKeyID.InternalSystemColorsExtendedStart and
            < SystemResourceKeyID.InternalSystemColorsExtendedEnd)
            return "SystemColors";

        if (id is > SystemResourceKeyID.InternalSystemFontsStart and
            < SystemResourceKeyID.InternalSystemFontsEnd)
            return "SystemFonts";

        if (id is > SystemResourceKeyID.InternalSystemParametersStart and
            < SystemResourceKeyID.InternalSystemParametersEnd)
            return "SystemParameters";

        if (SystemResourceKeyID.MenuItemSeparatorStyle == id) return "MenuItem";

        if (id is >= SystemResourceKeyID.ToolBarButtonStyle and
            <= SystemResourceKeyID.ToolBarMenuStyle)
            return "ToolBar";

        if (SystemResourceKeyID.StatusBarSeparatorStyle == id) return "StatusBar";

        if (id is >= SystemResourceKeyID.GridViewScrollViewerStyle and
            <= SystemResourceKeyID.GridViewItemContainerStyle)
            return "GridView";

        return string.Empty;
    }

    internal static string GetSystemKeyName(SystemResourceKeyID id)
    {
        if (id is > SystemResourceKeyID.InternalSystemColorsStart and
            < SystemResourceKeyID.InternalSystemParametersEnd or
            > SystemResourceKeyID.InternalSystemColorsExtendedStart and
            < SystemResourceKeyID.InternalSystemColorsExtendedEnd or
            >= SystemResourceKeyID.GridViewScrollViewerStyle and
            <= SystemResourceKeyID.GridViewItemContainerStyle)
            return $"{Enum.GetName(id)}Key";

        if (id is SystemResourceKeyID.MenuItemSeparatorStyle or
            SystemResourceKeyID.StatusBarSeparatorStyle)
            return "SeparatorStyleKey";

        if (id is >= SystemResourceKeyID.ToolBarButtonStyle and
            <= SystemResourceKeyID.ToolBarMenuStyle)
        {
            var propName = $"{Enum.GetName(id)}Key";
            return propName[7..]; // Remove the "ToolBar" prefix
        }

        return string.Empty;
    }

    internal static string GetSystemPropertyName(SystemResourceKeyID id)
    {
        if (id is > SystemResourceKeyID.InternalSystemColorsStart and
            < SystemResourceKeyID.InternalSystemColorsExtendedEnd)
            return Enum.GetName(id);

        return string.Empty;
    }
}