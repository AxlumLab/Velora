// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace System.Windows;

public static class SystemFonts
{
    private const double FallbackFontSize = 11.0; // To use if unable to get the system size

    private static TextDecorationCollection _iconFontTextDecorations;
    private static TextDecorationCollection _messageFontTextDecorations;
    private static TextDecorationCollection _statusFontTextDecorations;
    private static TextDecorationCollection _menuFontTextDecorations;
    private static TextDecorationCollection _smallCaptionFontTextDecorations;
    private static TextDecorationCollection _captionFontTextDecorations;

    private static FontFamily _iconFontFamily;
    private static FontFamily _messageFontFamily;
    private static FontFamily _statusFontFamily;
    private static FontFamily _menuFontFamily;
    private static FontFamily _smallCaptionFontFamily;
    private static FontFamily _captionFontFamily;

    private static SystemResourceKey _cacheIconFontSize;
    private static SystemResourceKey _cacheIconFontFamily;
    private static SystemResourceKey _cacheIconFontStyle;
    private static SystemResourceKey _cacheIconFontWeight;
    private static SystemResourceKey _cacheIconFontTextDecorations;
    private static SystemResourceKey _cacheCaptionFontSize;
    private static SystemResourceKey _cacheCaptionFontFamily;
    private static SystemResourceKey _cacheCaptionFontStyle;
    private static SystemResourceKey _cacheCaptionFontWeight;
    private static SystemResourceKey _cacheCaptionFontTextDecorations;
    private static SystemResourceKey _cacheSmallCaptionFontSize;
    private static SystemResourceKey _cacheSmallCaptionFontFamily;
    private static SystemResourceKey _cacheSmallCaptionFontStyle;
    private static SystemResourceKey _cacheSmallCaptionFontWeight;
    private static SystemResourceKey _cacheSmallCaptionFontTextDecorations;
    private static SystemResourceKey _cacheMenuFontSize;
    private static SystemResourceKey _cacheMenuFontFamily;
    private static SystemResourceKey _cacheMenuFontStyle;
    private static SystemResourceKey _cacheMenuFontWeight;
    private static SystemResourceKey _cacheMenuFontTextDecorations;
    private static SystemResourceKey _cacheStatusFontSize;
    private static SystemResourceKey _cacheStatusFontFamily;
    private static SystemResourceKey _cacheStatusFontStyle;
    private static SystemResourceKey _cacheStatusFontWeight;
    private static SystemResourceKey _cacheStatusFontTextDecorations;
    private static SystemResourceKey _cacheMessageFontSize;
    private static SystemResourceKey _cacheMessageFontFamily;
    private static SystemResourceKey _cacheMessageFontStyle;
    private static SystemResourceKey _cacheMessageFontWeight;
    private static SystemResourceKey _cacheMessageFontTextDecorations;


    public static double IconFontSize => ConvertFontHeight(SystemParameters.IconMetrics.lfFont.lfHeight);

    public static FontFamily IconFontFamily
    {
        get
        {
            _iconFontFamily ??= new FontFamily(SystemParameters.IconMetrics.lfFont.lfFaceName);

            return _iconFontFamily;
        }
    }

    public static FontStyle IconFontStyle =>
        SystemParameters.IconMetrics.lfFont.lfItalic != 0 ? FontStyles.Italic : FontStyles.Normal;

    public static FontWeight IconFontWeight =>
        FontWeight.FromOpenTypeWeight(SystemParameters.IconMetrics.lfFont.lfWeight);

    public static TextDecorationCollection IconFontTextDecorations
    {
        get
        {
            if (_iconFontTextDecorations == null)
            {
                _iconFontTextDecorations = new TextDecorationCollection();

                if (SystemParameters.IconMetrics.lfFont.lfUnderline != 0)
                    CopyTextDecorationCollection(TextDecorations.Underline, _iconFontTextDecorations);

                if (SystemParameters.IconMetrics.lfFont.lfStrikeOut != 0)
                    CopyTextDecorationCollection(TextDecorations.Strikethrough, _iconFontTextDecorations);

                _iconFontTextDecorations.Freeze();
            }

            return _iconFontTextDecorations;
        }
    }

    public static double CaptionFontSize => ConvertFontHeight(SystemParameters.NonClientMetrics.lfCaptionFont.lfHeight);


    public static FontFamily CaptionFontFamily
    {
        get
        {
            _captionFontFamily ??= new FontFamily(SystemParameters.NonClientMetrics.lfCaptionFont.lfFaceName);

            return _captionFontFamily;
        }
    }


    public static FontStyle CaptionFontStyle => SystemParameters.NonClientMetrics.lfCaptionFont.lfItalic != 0
        ? FontStyles.Italic
        : FontStyles.Normal;


    public static FontWeight CaptionFontWeight =>
        FontWeight.FromOpenTypeWeight(SystemParameters.NonClientMetrics.lfCaptionFont.lfWeight);


    public static TextDecorationCollection CaptionFontTextDecorations
    {
        get
        {
            if (_captionFontTextDecorations == null)
            {
                _captionFontTextDecorations = new TextDecorationCollection();

                if (SystemParameters.NonClientMetrics.lfCaptionFont.lfUnderline != 0)
                    CopyTextDecorationCollection(TextDecorations.Underline, _captionFontTextDecorations);

                if (SystemParameters.NonClientMetrics.lfCaptionFont.lfStrikeOut != 0)
                    CopyTextDecorationCollection(TextDecorations.Strikethrough, _captionFontTextDecorations);
                _captionFontTextDecorations.Freeze();
            }

            return _captionFontTextDecorations;
        }
    }

    public static double SmallCaptionFontSize =>
        ConvertFontHeight(SystemParameters.NonClientMetrics.lfSmCaptionFont.lfHeight);


    public static FontFamily SmallCaptionFontFamily
    {
        get
        {
            _smallCaptionFontFamily ??= new FontFamily(SystemParameters.NonClientMetrics.lfSmCaptionFont.lfFaceName);

            return _smallCaptionFontFamily;
        }
    }


    public static FontStyle SmallCaptionFontStyle => SystemParameters.NonClientMetrics.lfSmCaptionFont.lfItalic != 0
        ? FontStyles.Italic
        : FontStyles.Normal;


    public static FontWeight SmallCaptionFontWeight =>
        FontWeight.FromOpenTypeWeight(SystemParameters.NonClientMetrics.lfSmCaptionFont.lfWeight);


    public static TextDecorationCollection SmallCaptionFontTextDecorations
    {
        get
        {
            if (_smallCaptionFontTextDecorations == null)
            {
                _smallCaptionFontTextDecorations = new TextDecorationCollection();

                if (SystemParameters.NonClientMetrics.lfSmCaptionFont.lfUnderline != 0)
                    CopyTextDecorationCollection(TextDecorations.Underline, _smallCaptionFontTextDecorations);

                if (SystemParameters.NonClientMetrics.lfSmCaptionFont.lfStrikeOut != 0)
                    CopyTextDecorationCollection(TextDecorations.Strikethrough, _smallCaptionFontTextDecorations);

                _smallCaptionFontTextDecorations.Freeze();
            }

            return _smallCaptionFontTextDecorations;
        }
    }

    public static double MenuFontSize => ConvertFontHeight(SystemParameters.NonClientMetrics.lfMenuFont.lfHeight);

    public static FontFamily MenuFontFamily
    {
        get
        {
            _menuFontFamily ??= new FontFamily(SystemParameters.NonClientMetrics.lfMenuFont.lfFaceName);

            return _menuFontFamily;
        }
    }

    public static FontStyle MenuFontStyle => SystemParameters.NonClientMetrics.lfMenuFont.lfItalic != 0
        ? FontStyles.Italic
        : FontStyles.Normal;

    public static FontWeight MenuFontWeight =>
        FontWeight.FromOpenTypeWeight(SystemParameters.NonClientMetrics.lfMenuFont.lfWeight);

    public static TextDecorationCollection MenuFontTextDecorations
    {
        get
        {
            if (_menuFontTextDecorations == null)
            {
                _menuFontTextDecorations = new TextDecorationCollection();

                if (SystemParameters.NonClientMetrics.lfMenuFont.lfUnderline != 0)
                    CopyTextDecorationCollection(TextDecorations.Underline, _menuFontTextDecorations);

                if (SystemParameters.NonClientMetrics.lfMenuFont.lfStrikeOut != 0)
                    CopyTextDecorationCollection(TextDecorations.Strikethrough, _menuFontTextDecorations);
                _menuFontTextDecorations.Freeze();
            }

            return _menuFontTextDecorations;
        }
    }

    public static double StatusFontSize => ConvertFontHeight(SystemParameters.NonClientMetrics.lfStatusFont.lfHeight);


    public static FontFamily StatusFontFamily
    {
        get
        {
            _statusFontFamily ??= new FontFamily(SystemParameters.NonClientMetrics.lfStatusFont.lfFaceName);

            return _statusFontFamily;
        }
    }


    public static FontStyle StatusFontStyle => SystemParameters.NonClientMetrics.lfStatusFont.lfItalic != 0
        ? FontStyles.Italic
        : FontStyles.Normal;


    public static FontWeight StatusFontWeight =>
        FontWeight.FromOpenTypeWeight(SystemParameters.NonClientMetrics.lfStatusFont.lfWeight);


    public static TextDecorationCollection StatusFontTextDecorations
    {
        get
        {
            if (_statusFontTextDecorations == null)
            {
                _statusFontTextDecorations = new TextDecorationCollection();

                if (SystemParameters.NonClientMetrics.lfStatusFont.lfUnderline != 0)
                    CopyTextDecorationCollection(TextDecorations.Underline, _statusFontTextDecorations);

                if (SystemParameters.NonClientMetrics.lfStatusFont.lfStrikeOut != 0)
                    CopyTextDecorationCollection(TextDecorations.Strikethrough, _statusFontTextDecorations);
                _statusFontTextDecorations.Freeze();
            }

            return _statusFontTextDecorations;
        }
    }

    public static double MessageFontSize => ConvertFontHeight(SystemParameters.NonClientMetrics.lfMessageFont.lfHeight);

    internal static double ThemeMessageFontSize
    {
        get
        {
            // TODO : Find a better solution to this. Difference in default size of font in Fluent and other themes.
            if (ThemeManager.IsFluentThemeEnabled
                || ThemeManager.IsFluentThemeDictionaryIncluded())
                return MessageFontSize * ThemeManager.DefaultFluentFontSizeFactor;

            return MessageFontSize;
        }
    }


    public static FontFamily MessageFontFamily
    {
        get
        {
            _messageFontFamily ??= new FontFamily(SystemParameters.NonClientMetrics.lfMessageFont.lfFaceName);

            return _messageFontFamily;
        }
    }


    public static FontStyle MessageFontStyle => SystemParameters.NonClientMetrics.lfMessageFont.lfItalic != 0
        ? FontStyles.Italic
        : FontStyles.Normal;

    public static FontWeight MessageFontWeight =>
        FontWeight.FromOpenTypeWeight(SystemParameters.NonClientMetrics.lfMessageFont.lfWeight);

    public static TextDecorationCollection MessageFontTextDecorations
    {
        get
        {
            if (_messageFontTextDecorations == null)
            {
                _messageFontTextDecorations = new TextDecorationCollection();

                if (SystemParameters.NonClientMetrics.lfMessageFont.lfUnderline != 0)
                    CopyTextDecorationCollection(TextDecorations.Underline, _messageFontTextDecorations);

                if (SystemParameters.NonClientMetrics.lfMessageFont.lfStrikeOut != 0)
                    CopyTextDecorationCollection(TextDecorations.Strikethrough, _messageFontTextDecorations);
                _messageFontTextDecorations.Freeze();
            }

            return _messageFontTextDecorations;
        }
    }


    public static ResourceKey IconFontSizeKey
    {
        get
        {
            _cacheIconFontSize ??= CreateInstance(SystemResourceKeyID.IconFontSize);

            return _cacheIconFontSize;
        }
    }

    public static ResourceKey IconFontFamilyKey
    {
        get
        {
            _cacheIconFontFamily ??= CreateInstance(SystemResourceKeyID.IconFontFamily);

            return _cacheIconFontFamily;
        }
    }

    public static ResourceKey IconFontStyleKey
    {
        get
        {
            _cacheIconFontStyle ??= CreateInstance(SystemResourceKeyID.IconFontStyle);

            return _cacheIconFontStyle;
        }
    }

    public static ResourceKey IconFontWeightKey
    {
        get
        {
            _cacheIconFontWeight ??= CreateInstance(SystemResourceKeyID.IconFontWeight);

            return _cacheIconFontWeight;
        }
    }

    public static ResourceKey IconFontTextDecorationsKey
    {
        get
        {
            _cacheIconFontTextDecorations ??= CreateInstance(SystemResourceKeyID.IconFontTextDecorations);

            return _cacheIconFontTextDecorations;
        }
    }


    public static ResourceKey CaptionFontSizeKey
    {
        get
        {
            _cacheCaptionFontSize ??= CreateInstance(SystemResourceKeyID.CaptionFontSize);

            return _cacheCaptionFontSize;
        }
    }

    public static ResourceKey CaptionFontFamilyKey
    {
        get
        {
            _cacheCaptionFontFamily ??= CreateInstance(SystemResourceKeyID.CaptionFontFamily);

            return _cacheCaptionFontFamily;
        }
    }

    public static ResourceKey CaptionFontStyleKey
    {
        get
        {
            _cacheCaptionFontStyle ??= CreateInstance(SystemResourceKeyID.CaptionFontStyle);

            return _cacheCaptionFontStyle;
        }
    }

    public static ResourceKey CaptionFontWeightKey
    {
        get
        {
            _cacheCaptionFontWeight ??= CreateInstance(SystemResourceKeyID.CaptionFontWeight);

            return _cacheCaptionFontWeight;
        }
    }

    public static ResourceKey CaptionFontTextDecorationsKey
    {
        get
        {
            _cacheCaptionFontTextDecorations ??= CreateInstance(SystemResourceKeyID.CaptionFontTextDecorations);

            return _cacheCaptionFontTextDecorations;
        }
    }

    public static ResourceKey SmallCaptionFontSizeKey
    {
        get
        {
            _cacheSmallCaptionFontSize ??= CreateInstance(SystemResourceKeyID.SmallCaptionFontSize);

            return _cacheSmallCaptionFontSize;
        }
    }

    public static ResourceKey SmallCaptionFontFamilyKey
    {
        get
        {
            _cacheSmallCaptionFontFamily ??= CreateInstance(SystemResourceKeyID.SmallCaptionFontFamily);

            return _cacheSmallCaptionFontFamily;
        }
    }

    public static ResourceKey SmallCaptionFontStyleKey
    {
        get
        {
            _cacheSmallCaptionFontStyle ??= CreateInstance(SystemResourceKeyID.SmallCaptionFontStyle);

            return _cacheSmallCaptionFontStyle;
        }
    }

    public static ResourceKey SmallCaptionFontWeightKey
    {
        get
        {
            _cacheSmallCaptionFontWeight ??= CreateInstance(SystemResourceKeyID.SmallCaptionFontWeight);

            return _cacheSmallCaptionFontWeight;
        }
    }

    public static ResourceKey SmallCaptionFontTextDecorationsKey
    {
        get
        {
            _cacheSmallCaptionFontTextDecorations ??=
                CreateInstance(SystemResourceKeyID.SmallCaptionFontTextDecorations);

            return _cacheSmallCaptionFontTextDecorations;
        }
    }

    public static ResourceKey MenuFontSizeKey
    {
        get
        {
            _cacheMenuFontSize ??= CreateInstance(SystemResourceKeyID.MenuFontSize);

            return _cacheMenuFontSize;
        }
    }

    public static ResourceKey MenuFontFamilyKey
    {
        get
        {
            _cacheMenuFontFamily ??= CreateInstance(SystemResourceKeyID.MenuFontFamily);

            return _cacheMenuFontFamily;
        }
    }

    public static ResourceKey MenuFontStyleKey
    {
        get
        {
            _cacheMenuFontStyle ??= CreateInstance(SystemResourceKeyID.MenuFontStyle);

            return _cacheMenuFontStyle;
        }
    }

    public static ResourceKey MenuFontWeightKey
    {
        get
        {
            _cacheMenuFontWeight ??= CreateInstance(SystemResourceKeyID.MenuFontWeight);

            return _cacheMenuFontWeight;
        }
    }

    public static ResourceKey MenuFontTextDecorationsKey
    {
        get
        {
            _cacheMenuFontTextDecorations ??= CreateInstance(SystemResourceKeyID.MenuFontTextDecorations);

            return _cacheMenuFontTextDecorations;
        }
    }

    public static ResourceKey StatusFontSizeKey
    {
        get
        {
            _cacheStatusFontSize ??= CreateInstance(SystemResourceKeyID.StatusFontSize);

            return _cacheStatusFontSize;
        }
    }

    public static ResourceKey StatusFontFamilyKey
    {
        get
        {
            _cacheStatusFontFamily ??= CreateInstance(SystemResourceKeyID.StatusFontFamily);

            return _cacheStatusFontFamily;
        }
    }

    public static ResourceKey StatusFontStyleKey
    {
        get
        {
            _cacheStatusFontStyle ??= CreateInstance(SystemResourceKeyID.StatusFontStyle);

            return _cacheStatusFontStyle;
        }
    }

    public static ResourceKey StatusFontWeightKey
    {
        get
        {
            _cacheStatusFontWeight ??= CreateInstance(SystemResourceKeyID.StatusFontWeight);

            return _cacheStatusFontWeight;
        }
    }

    public static ResourceKey StatusFontTextDecorationsKey
    {
        get
        {
            _cacheStatusFontTextDecorations ??= CreateInstance(SystemResourceKeyID.StatusFontTextDecorations);

            return _cacheStatusFontTextDecorations;
        }
    }

    public static ResourceKey MessageFontSizeKey
    {
        get
        {
            _cacheMessageFontSize ??= CreateInstance(SystemResourceKeyID.MessageFontSize);

            return _cacheMessageFontSize;
        }
    }

    public static ResourceKey MessageFontFamilyKey
    {
        get
        {
            _cacheMessageFontFamily ??= CreateInstance(SystemResourceKeyID.MessageFontFamily);

            return _cacheMessageFontFamily;
        }
    }

    public static ResourceKey MessageFontStyleKey
    {
        get
        {
            _cacheMessageFontStyle ??= CreateInstance(SystemResourceKeyID.MessageFontStyle);

            return _cacheMessageFontStyle;
        }
    }

    public static ResourceKey MessageFontWeightKey
    {
        get
        {
            _cacheMessageFontWeight ??= CreateInstance(SystemResourceKeyID.MessageFontWeight);

            return _cacheMessageFontWeight;
        }
    }

    public static ResourceKey MessageFontTextDecorationsKey
    {
        get
        {
            _cacheMessageFontTextDecorations ??= CreateInstance(SystemResourceKeyID.MessageFontTextDecorations);

            return _cacheMessageFontTextDecorations;
        }
    }

    private static void CopyTextDecorationCollection(TextDecorationCollection from, TextDecorationCollection to)
    {
        var count = from.Count;
        for (var i = 0; i < count; ++i) to.Add(from[i]);
    }


    [MethodImpl(MethodImplOptions.NoInlining)]
    private static SystemResourceKey CreateInstance(SystemResourceKeyID KeyId)
    {
        return new SystemResourceKey(KeyId);
    }


    private static double ConvertFontHeight(int height)
    {
        var dpi = SystemParameters.Dpi;

        if (dpi != 0) return Math.Abs(height) * 96 / dpi;

        // Could not get the DPI to convert the size, using the hardcoded fallback value
        return FallbackFontSize;
    }

    internal static void InvalidateIconMetrics()
    {
        _iconFontTextDecorations = null;
        _iconFontFamily = null;
    }

    internal static void InvalidateNonClientMetrics()
    {
        _messageFontTextDecorations = null;
        _statusFontTextDecorations = null;
        _menuFontTextDecorations = null;
        _smallCaptionFontTextDecorations = null;
        _captionFontTextDecorations = null;

        _messageFontFamily = null;
        _statusFontFamily = null;
        _menuFontFamily = null;
        _smallCaptionFontFamily = null;
        _captionFontFamily = null;
    }
}