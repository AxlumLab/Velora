// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextOptions groups attached properties that affect the way 
//              WPF displays text such as TextFormattingMode 
//              and TextRenderingMode.
//

using MS.Internal.Media;

namespace System.Windows.Media;

public static class TextOptions
{
    public static readonly DependencyProperty TextFormattingModeProperty =
        DependencyProperty.RegisterAttached(
            "TextFormattingMode",
            typeof(TextFormattingMode),
            typeof(TextOptions),
            new FrameworkPropertyMetadata(
                TextFormattingMode.Ideal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits),
            IsTextFormattingModeValid);

    public static readonly DependencyProperty TextRenderingModeProperty =
        DependencyProperty.RegisterAttached(
            "TextRenderingMode",
            typeof(TextRenderingMode),
            typeof(TextOptions),
            new FrameworkPropertyMetadata(
                TextRenderingMode.Auto,
                FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits),
            ValidateEnums.IsTextRenderingModeValid);

    public static readonly DependencyProperty TextHintingModeProperty =
        TextOptionsInternal.TextHintingModeProperty.AddOwner(
            typeof(TextOptions));

    internal static bool IsTextFormattingModeValid(object valueObject)
    {
        var value = (TextFormattingMode)valueObject;

        return value is TextFormattingMode.Ideal or
            TextFormattingMode.Display;
    }


    public static void SetTextFormattingMode(DependencyObject element, TextFormattingMode value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextFormattingModeProperty, value);
    }

    public static TextFormattingMode GetTextFormattingMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (TextFormattingMode)element.GetValue(TextFormattingModeProperty);
    }

    public static void SetTextRenderingMode(DependencyObject element, TextRenderingMode value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextRenderingModeProperty, value);
    }

    public static TextRenderingMode GetTextRenderingMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (TextRenderingMode)element.GetValue(TextRenderingModeProperty);
    }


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