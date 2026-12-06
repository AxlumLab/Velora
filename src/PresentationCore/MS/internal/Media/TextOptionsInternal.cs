// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: TextOptions groups attached properties that affect the way 
//              WPF displays text such as TextFormattingMode 
//              and TextRenderingMode.
//

using System.Windows;
using System.Windows.Media;
using ValidateEnums = System.Windows.Media.ValidateEnums;

namespace MS.Internal.Media;

internal static class TextOptionsInternal
{
    internal static readonly DependencyProperty TextHintingModeProperty =
        DependencyProperty.RegisterAttached(
            "TextHintingMode",
            typeof(TextHintingMode),
            typeof(TextOptionsInternal),
            new UIPropertyMetadata(TextHintingMode.Auto),
            ValidateEnums.IsTextHintingModeValid);


    public static void SetTextHintingMode(DependencyObject element, TextHintingMode value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextHintingModeProperty, value);
    }

    public static TextHintingMode GetTextHintingMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (TextHintingMode)element.GetValue(TextHintingModeProperty);
    }
}