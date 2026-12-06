// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Helper methods to retrive dynami properties from
//              DependencyObjects.
//


using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;

namespace MS.Internal.Text;

internal static class DynamicPropertyReader
{
    internal static Typeface GetTypeface(DependencyObject element)
    {
        Debug.Assert(element != null);

        var fontFamily = (FontFamily)element.GetValue(TextElement.FontFamilyProperty);
        var fontStyle = (FontStyle)element.GetValue(TextElement.FontStyleProperty);
        var fontWeight = (FontWeight)element.GetValue(TextElement.FontWeightProperty);
        var fontStretch = (FontStretch)element.GetValue(TextElement.FontStretchProperty);

        return new Typeface(fontFamily, fontStyle, fontWeight, fontStretch);
    }

    internal static Typeface GetModifiedTypeface(DependencyObject element, FontFamily fontFamily)
    {
        Debug.Assert(element != null);

        var fontStyle = (FontStyle)element.GetValue(TextElement.FontStyleProperty);
        var fontWeight = (FontWeight)element.GetValue(TextElement.FontWeightProperty);
        var fontStretch = (FontStretch)element.GetValue(TextElement.FontStretchProperty);

        return new Typeface(fontFamily, fontStyle, fontWeight, fontStretch);
    }

    internal static TextDecorationCollection GetTextDecorationsForInlineObject(DependencyObject element,
        TextDecorationCollection textDecorations)
    {
        Debug.Assert(element != null);

        var parent = LogicalTreeHelper.GetParent(element);
        TextDecorationCollection parentTextDecorations = null;

        if (parent != null)
            // Get parent text decorations if it is non-null
            parentTextDecorations = GetTextDecorations(parent);

        // see if the two text decorations are equal.
        var textDecorationsEqual = textDecorations == null
            ? parentTextDecorations == null
            : textDecorations.ValueEquals(parentTextDecorations);

        if (!textDecorationsEqual)
        {
            if (parentTextDecorations == null)
            {
                textDecorations = null;
            }
            else
            {
                textDecorations = new TextDecorationCollection();
                var count = parentTextDecorations.Count;
                for (var i = 0; i < count; ++i) textDecorations.Add(parentTextDecorations[i]);
            }
        }

        return textDecorations;
    }

    internal static TextDecorationCollection GetTextDecorations(DependencyObject element)
    {
        return GetCollectionValue(element, Inline.TextDecorationsProperty) as TextDecorationCollection;
    }

    internal static TextEffectCollection GetTextEffects(DependencyObject element)
    {
        return GetCollectionValue(element, TextElement.TextEffectsProperty) as TextEffectCollection;
    }

    private static object GetCollectionValue(DependencyObject element, DependencyProperty property)
    {
        if (element.GetValueSource(property, null, out var hasModifiers)
            != BaseValueSourceInternal.Default || hasModifiers)
            return element.GetValue(property);

        return null;
    }


    internal static bool GetKeepTogether(DependencyObject element)
    {
        return element is Paragraph p ? p.KeepTogether : false;
    }

    internal static bool GetKeepWithNext(DependencyObject element)
    {
        return element is Paragraph p ? p.KeepWithNext : false;
    }

    internal static int GetMinWidowLines(DependencyObject element)
    {
        return element is Paragraph p ? p.MinWidowLines : 0;
    }

    internal static int GetMinOrphanLines(DependencyObject element)
    {
        return element is Paragraph p ? p.MinOrphanLines : 0;
    }


    internal static double GetLineHeightValue(DependencyObject d)
    {
        var lineHeight = (double)d.GetValue(Block.LineHeightProperty);
        // If LineHeight value is 'Auto', treat it as LineSpacing * FontSize.
        if (double.IsNaN(lineHeight))
        {
            var fontFamily = (FontFamily)d.GetValue(TextElement.FontFamilyProperty);
            var fontSize = (double)d.GetValue(TextElement.FontSizeProperty);
            lineHeight = fontFamily.LineSpacing * fontSize;
        }

        return Math.Max(TextDpi.MinWidth, Math.Min(TextDpi.MaxWidth, lineHeight));
    }

    internal static Brush GetBackgroundBrush(DependencyObject element)
    {
        Debug.Assert(element != null);
        Brush backgroundBrush = null;

        // If 'element' is FrameworkElement, it is the host of the text content.
        // If 'element' is Block, the content is directly hosted by a block paragraph.
        // In such cases ignore background brush, because it is handled outside as paragraph's background.
        while (backgroundBrush == null && CanApplyBackgroundBrush(element))
        {
            backgroundBrush = (Brush)element.GetValue(TextElement.BackgroundProperty);
            Invariant.Assert(element is FrameworkContentElement);
            element = ((FrameworkContentElement)element).Parent;
        }

        return backgroundBrush;
    }

    internal static Brush GetBackgroundBrushForInlineObject(StaticTextPointer position)
    {
        object selected;
        Brush backgroundBrush;

        Debug.Assert(!position.IsNull);

        selected = position.TextContainer.Highlights.GetHighlightValue(position, LogicalDirection.Forward,
            typeof(TextSelection));

        if (selected == DependencyProperty.UnsetValue)
            backgroundBrush = (Brush)position.GetValue(TextElement.BackgroundProperty);
        else
            backgroundBrush = SelectionHighlightInfo.BackgroundBrush;
        return backgroundBrush;
    }

    internal static BaselineAlignment GetBaselineAlignment(DependencyObject element)
    {
        var i = element as Inline;
        var baselineAlignment = i != null ? i.BaselineAlignment : BaselineAlignment.Baseline;

        // Walk up the tree to check if it inherits BaselineAlignment from a parent
        while (i != null && BaselineAlignmentIsDefault(i)) i = i.Parent as Inline;

        if (i != null)
            // Found an Inline with non-default baseline alignment
            baselineAlignment = i.BaselineAlignment;
        return baselineAlignment;
    }

    internal static BaselineAlignment GetBaselineAlignmentForInlineObject(DependencyObject element)
    {
        return GetBaselineAlignment(LogicalTreeHelper.GetParent(element));
    }

    internal static CultureInfo GetCultureInfo(DependencyObject element)
    {
        var language = (XmlLanguage)element.GetValue(FrameworkElement.LanguageProperty);
        try
        {
            return language.GetSpecificCulture();
        }
        catch (InvalidOperationException)
        {
            // We default to en-US if no part of the language tag is recognized.
            return TypeConverterHelper.InvariantEnglishUS;
        }
    }

    internal static NumberSubstitution GetNumberSubstitution(DependencyObject element)
    {
        NumberSubstitution numberSubstitution = new()
        {
            CultureSource = (NumberCultureSource)element.GetValue(NumberSubstitution.CultureSourceProperty),
            CultureOverride = (CultureInfo)element.GetValue(NumberSubstitution.CultureOverrideProperty),
            Substitution = (NumberSubstitutionMethod)element.GetValue(NumberSubstitution.SubstitutionProperty)
        };

        return numberSubstitution;
    }

    private static bool CanApplyBackgroundBrush(DependencyObject element)
    {
        // If 'element' is FrameworkElement, it is the host of the text content.
        // If 'element' is Block, the content is directly hosted by a block paragraph.
        // In such cases ignore background brush, because it is handled outside as paragraph's background.
        // We will only apply background on Inline elements that are not AnchoredBlocks.
        // NOTE: We ideally do not need the AnchoredBlock check because when walking up the content tree we should hit a block before
        // an AnchoredBlock. Leaving it in in case this helper is used for other purposes.
        if (element is not Inline or AnchoredBlock) return false;
        return true;
    }

    private static bool BaselineAlignmentIsDefault(DependencyObject element)
    {
        Invariant.Assert(element != null);

        if (element.GetValueSource(Inline.BaselineAlignmentProperty, null, out var hasModifiers)
            != BaseValueSourceInternal.Default || hasModifiers)
            return false;
        return true;
    }
}