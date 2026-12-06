// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Highlight render properties for selected text.
//

using System.Windows.Media;

namespace System.Windows.Documents;

internal static class SelectionHighlightInfo
{
    // Brush used to highlight selected embedded objects.


    // Static constructor.
    static SelectionHighlightInfo()
    {
        ObjectMaskBrush = new SolidColorBrush(SystemColors.HighlightColor)
        {
            Opacity = 0.5
        };
        ObjectMaskBrush.Freeze();
    }


    internal static Brush ForegroundBrush => SystemColors.HighlightTextBrush;

    internal static Brush BackgroundBrush => SystemColors.HighlightBrush;

    internal static Brush ObjectMaskBrush { get; }
}