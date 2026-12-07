// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Windows.Baml2006;
using System.Xaml;

namespace Microsoft.Windows.Themes
{
    internal class KnownTypeHelper : ThemeKnownTypeHelper
    {
        static KnownTypeHelper()
        {
            _ = new KnownTypeHelper();
        }

        public override XamlType GetKnownXamlType(string name)
        {
            Type type = name switch
            {
                nameof(DataGridHeaderBorder) => typeof(DataGridHeaderBorder),
                nameof(PlatformCulture) => typeof(PlatformCulture),
                nameof(SystemDropShadowChrome) => typeof(SystemDropShadowChrome),
#if THEME_AERO || THEME_AERO2 || THEME_LUNA || THEME_ROYALE
                nameof(BulletChrome) => typeof(BulletChrome),
                nameof(ButtonChrome) => typeof(ButtonChrome),
#endif
#if THEME_AERO || THEME_AERO2
                nameof(ListBoxChrome) => typeof(ListBoxChrome),
                nameof(ProgressBarHighlightConverter) => typeof(ProgressBarHighlightConverter),
#endif
#if THEME_AERO || THEME_AERO2 || THEME_AEROLITE || THEME_LUNA || THEME_ROYALE
                nameof(ScrollChrome) => typeof(ScrollChrome),
                nameof(ScrollGlyph) => typeof(ScrollGlyph),
#endif
#if THEME_CLASSIC || THEME_LUNA || THEME_ROYALE || THEME_AEROLITE
                nameof(ProgressBarBrushConverter) => typeof(ProgressBarBrushConverter),
#endif
#if THEME_CLASSIC
                nameof(ClassicBorderDecorator) => typeof(ClassicBorderDecorator),
#endif
                _ => null
            };

            return type == null ? null : System.Windows.Markup.XamlReader.GetWpfSchemaContext().GetXamlType(type);
        }
    }
}
