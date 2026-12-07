// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows;

namespace Microsoft.Windows.Themes
{
    public static class PlatformCulture
    {
        public static FlowDirection FlowDirection =>
            CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft
                ? FlowDirection.RightToLeft
                : FlowDirection.LeftToRight;
    }
}
