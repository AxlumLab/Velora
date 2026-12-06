// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Text run properties provider. 
//


using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal sealed class TextProperties : TextRunProperties
{
    private Brush _backgroundBrush;

    private CultureInfo _cultureInfo;

    private double _fontSize;

    private Brush _foreground;

    private NumberSubstitution _numberSubstitution;

    private TextDecorationCollection _textDecorations;

    private TextEffectCollection _textEffects;

    private Typeface _typeface;


    internal TextProperties(FrameworkElement target, bool isTypographyDefaultValue)
    {
        // if none of the number substitution properties have changed, initialize the
        // _numberSubstitution field to a known default value
        if (!target.HasNumberSubstitutionChanged) _numberSubstitution = FrameworkElement.DefaultNumberSubstitution;

        PixelsPerDip = target.GetDpi().PixelsPerDip;

        InitCommon(target);
        if (!isTypographyDefaultValue)
            TypographyProperties = TextElement.GetTypographyProperties(target);
        else
            TypographyProperties = Typography.Default;

        BaselineAlignment = BaselineAlignment.Baseline;
    }

    internal TextProperties(DependencyObject target, StaticTextPointer position, bool inlineObjects, bool getBackground,
        double pixelsPerDip)
    {
        // if none of the number substitution properties have changed, we may be able to
        // initialize the _numberSubstitution field to a known default value
        if (target is FrameworkContentElement fce)
        {
            if (!fce.HasNumberSubstitutionChanged)
                _numberSubstitution = FrameworkContentElement.DefaultNumberSubstitution;
        }
        else
        {
            if (target is FrameworkElement fe && !fe.HasNumberSubstitutionChanged)
                _numberSubstitution = FrameworkElement.DefaultNumberSubstitution;
        }

        PixelsPerDip = pixelsPerDip;
        InitCommon(target);

        TypographyProperties = GetTypographyProperties(target);
        if (!inlineObjects)
        {
            BaselineAlignment = DynamicPropertyReader.GetBaselineAlignment(target);

            if (!position.IsNull)
            {
                var highlightDecorations = GetHighlightTextDecorations(position);
                if (highlightDecorations != null)
                    // Highlights (if present) take precedence over property value TextDecorations.
                    _textDecorations = highlightDecorations;
            }

            if (getBackground) _backgroundBrush = DynamicPropertyReader.GetBackgroundBrush(target);
        }
        else
        {
            BaselineAlignment = DynamicPropertyReader.GetBaselineAlignmentForInlineObject(target);
            _textDecorations = DynamicPropertyReader.GetTextDecorationsForInlineObject(target, _textDecorations);

            if (getBackground) _backgroundBrush = DynamicPropertyReader.GetBackgroundBrushForInlineObject(position);
        }
    }

    // Copy constructor, with override for default TextDecorationCollection value.
    internal TextProperties(TextProperties source, TextDecorationCollection textDecorations)
    {
        _backgroundBrush = source._backgroundBrush;
        _typeface = source._typeface;
        _fontSize = source._fontSize;
        _foreground = source._foreground;
        _textEffects = source._textEffects;
        _cultureInfo = source._cultureInfo;
        _numberSubstitution = source._numberSubstitution;
        TypographyProperties = source.TypographyProperties;
        BaselineAlignment = source.BaselineAlignment;
        PixelsPerDip = source.PixelsPerDip;
        _textDecorations = textDecorations;
    }


    public override Typeface Typeface => _typeface;

    public override double FontRenderingEmSize
    {
        get
        {
            var emSize = _fontSize;
            // Make sure that TextFormatter limitations are not exceeded.
            TextDpi.EnsureValidLineOffset(ref emSize);
            return emSize;
        }
    }

    public override double FontHintingEmSize => 12.0;

    public override TextDecorationCollection TextDecorations => _textDecorations;

    public override Brush ForegroundBrush => _foreground;

    public override Brush BackgroundBrush => _backgroundBrush;

    public override BaselineAlignment BaselineAlignment { get; }

    public override CultureInfo CultureInfo => _cultureInfo;

    public override NumberSubstitution NumberSubstitution => _numberSubstitution;

    public override TextRunTypographyProperties TypographyProperties { get; }

    public override TextEffectCollection TextEffects => _textEffects;

    // assigns values to all fields except for _typographyProperties, _baselineAlignment,
    // and _background, which are set appropriately in each constructor
    private void InitCommon(DependencyObject target)
    {
        _typeface = DynamicPropertyReader.GetTypeface(target);

        _fontSize = (double)target.GetValue(TextElement.FontSizeProperty);
        _foreground = (Brush)target.GetValue(TextElement.ForegroundProperty);
        _textEffects = DynamicPropertyReader.GetTextEffects(target);

        _cultureInfo = DynamicPropertyReader.GetCultureInfo(target);
        _textDecorations = DynamicPropertyReader.GetTextDecorations(target);

        // as an optimization, we may have already initialized _numberSubstitution to a default
        // value if none of the NumberSubstitution dependency properties have changed
        _numberSubstitution ??= DynamicPropertyReader.GetNumberSubstitution(target);
    }

    // Gathers text decorations set on scoping highlights.
    // If no highlight properties are found, returns null
    private static TextDecorationCollection GetHighlightTextDecorations(StaticTextPointer highlightPosition)
    {
        TextDecorationCollection textDecorations = null;
        var highlights = highlightPosition.TextContainer.Highlights;

        if (highlights == null) return textDecorations;

        //
        // Speller
        //
        textDecorations =
            highlights.GetHighlightValue(highlightPosition, LogicalDirection.Forward, typeof(SpellerHighlightLayer)) as
                TextDecorationCollection;

        //
        // IME composition
        //
#if UNUSED_IME_HIGHLIGHT_LAYER
        TextDecorationCollection imeTextDecorations =
 highlights.GetHighlightValue(highlightPosition, LogicalDirection.Forward, typeof(FrameworkTextComposition)) as TextDecorationCollection;
        if (imeTextDecorations != null)
        {
            textDecorations = imeTextDecorations;
        }
#endif

        return textDecorations;
    }

    private static TypographyProperties GetTypographyProperties(DependencyObject element)
    {
        Debug.Assert(element != null);

        if (element is TextBlock tb)
        {
            if (!tb.IsTypographyDefaultValue) return TextElement.GetTypographyProperties(element);

            return Typography.Default;
        }

        if (element is TextBox textBox)
        {
            if (!textBox.IsTypographyDefaultValue) return TextElement.GetTypographyProperties(element);

            return Typography.Default;
        }

        if (element is TextElement te) return te.TypographyPropertiesGroup;

        if (element is FlowDocument fd) return fd.TypographyPropertiesGroup;

        // return default typography properties group
        return Typography.Default;
    }

    internal void SetBackgroundBrush(Brush backgroundBrush)
    {
        _backgroundBrush = backgroundBrush;
    }

    internal void SetForegroundBrush(Brush foregroundBrush)
    {
        _foreground = foregroundBrush;
    }
}