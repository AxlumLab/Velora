// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Windows.Themes
{
    public enum ScrollGlyph
    {
        None,

        LeftArrow,

        RightArrow,

        UpArrow,

        DownArrow,

        VerticalGripper,

        HorizontalGripper,

        // NOTE: if you add or remove any values in this enum, be sure to update ScrollChrome.IsValidScrollGlyph()    
    }
}
