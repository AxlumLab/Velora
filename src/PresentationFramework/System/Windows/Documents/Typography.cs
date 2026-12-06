// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Element representing text typogrpahy properties for
//              Text, FlowDocument, TextRange
//

using MS.Internal.Text;

namespace System.Windows.Documents;

public sealed class Typography
{
    private static readonly Type _typeofThis = typeof(Typography);
    private static readonly Type _typeofBool = typeof(bool);


    public static readonly DependencyProperty StandardLigaturesProperty =
        DependencyProperty.RegisterAttached(
            "StandardLigatures",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty ContextualLigaturesProperty =
        DependencyProperty.RegisterAttached(
            "ContextualLigatures",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty DiscretionaryLigaturesProperty =
        DependencyProperty.RegisterAttached(
            "DiscretionaryLigatures",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty HistoricalLigaturesProperty =
        DependencyProperty.RegisterAttached(
            "HistoricalLigatures",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty AnnotationAlternatesProperty =
        DependencyProperty.RegisterAttached(
            "AnnotationAlternates",
            typeof(int),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty ContextualAlternatesProperty =
        DependencyProperty.RegisterAttached(
            "ContextualAlternates",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty HistoricalFormsProperty =
        DependencyProperty.RegisterAttached(
            "HistoricalForms",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty KerningProperty =
        DependencyProperty.RegisterAttached(
            "Kerning",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty CapitalSpacingProperty =
        DependencyProperty.RegisterAttached(
            "CapitalSpacing",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty CaseSensitiveFormsProperty =
        DependencyProperty.RegisterAttached(
            "CaseSensitiveForms",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet1Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet1",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet2Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet2",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet3Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet3",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet4Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet4",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet5Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet5",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet6Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet6",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet7Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet7",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet8Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet8",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet9Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet9",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet10Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet10",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet11Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet11",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet12Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet12",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet13Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet13",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet14Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet14",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet15Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet15",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet16Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet16",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet17Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet17",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet18Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet18",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet19Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet19",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticSet20Property =
        DependencyProperty.RegisterAttached(
            "StylisticSet20",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty FractionProperty =
        DependencyProperty.RegisterAttached(
            "Fraction",
            typeof(FontFraction),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontFraction.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty SlashedZeroProperty =
        DependencyProperty.RegisterAttached(
            "SlashedZero",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty MathematicalGreekProperty =
        DependencyProperty.RegisterAttached(
            "MathematicalGreek",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty EastAsianExpertFormsProperty =
        DependencyProperty.RegisterAttached(
            "EastAsianExpertForms",
            _typeofBool,
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty VariantsProperty =
        DependencyProperty.RegisterAttached(
            "Variants",
            typeof(FontVariants),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontVariants.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty CapitalsProperty =
        DependencyProperty.RegisterAttached(
            "Capitals",
            typeof(FontCapitals),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontCapitals.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty NumeralStyleProperty =
        DependencyProperty.RegisterAttached(
            "NumeralStyle",
            typeof(FontNumeralStyle),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontNumeralStyle.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty NumeralAlignmentProperty =
        DependencyProperty.RegisterAttached(
            "NumeralAlignment",
            typeof(FontNumeralAlignment),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontNumeralAlignment.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty EastAsianWidthsProperty =
        DependencyProperty.RegisterAttached(
            "EastAsianWidths",
            typeof(FontEastAsianWidths),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontEastAsianWidths.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty EastAsianLanguageProperty =
        DependencyProperty.RegisterAttached(
            "EastAsianLanguage",
            typeof(FontEastAsianLanguage),
            _typeofThis,
            new FrameworkPropertyMetadata(
                FontEastAsianLanguage.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StandardSwashesProperty =
        DependencyProperty.RegisterAttached(
            "StandardSwashes",
            typeof(int),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty ContextualSwashesProperty =
        DependencyProperty.RegisterAttached(
            "ContextualSwashes",
            typeof(int),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty StylisticAlternatesProperty =
        DependencyProperty.RegisterAttached(
            "StylisticAlternates",
            typeof(int),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    internal static DependencyProperty[] TypographyPropertiesList =
    [
        StandardLigaturesProperty,
        ContextualLigaturesProperty,
        DiscretionaryLigaturesProperty,
        HistoricalLigaturesProperty,
        AnnotationAlternatesProperty,
        ContextualAlternatesProperty,
        HistoricalFormsProperty,
        KerningProperty,
        CapitalSpacingProperty,
        CaseSensitiveFormsProperty,
        StylisticSet1Property,
        StylisticSet2Property,
        StylisticSet3Property,
        StylisticSet4Property,
        StylisticSet5Property,
        StylisticSet6Property,
        StylisticSet7Property,
        StylisticSet8Property,
        StylisticSet9Property,
        StylisticSet10Property,
        StylisticSet11Property,
        StylisticSet12Property,
        StylisticSet13Property,
        StylisticSet14Property,
        StylisticSet15Property,
        StylisticSet16Property,
        StylisticSet17Property,
        StylisticSet18Property,
        StylisticSet19Property,
        StylisticSet20Property,
        FractionProperty,
        SlashedZeroProperty,
        MathematicalGreekProperty,
        EastAsianExpertFormsProperty,
        VariantsProperty,
        CapitalsProperty,
        NumeralStyleProperty,
        NumeralAlignmentProperty,
        EastAsianWidthsProperty,
        EastAsianLanguageProperty,
        StandardSwashesProperty,
        ContextualSwashesProperty,
        StylisticAlternatesProperty
    ];


    internal static readonly TypographyProperties Default = new();

    private readonly DependencyObject _owner;

    static Typography()
    {
        // Set typography properties to values that match those in property
        // definitions in Typography class.
        Default.SetStandardLigatures(true);
        Default.SetContextualAlternates(true);
        Default.SetContextualLigatures(true);
        Default.SetKerning(true);
    }


    internal Typography(DependencyObject owner)
    {
        //there should be actual owner
        ArgumentNullException.ThrowIfNull(owner);
        _owner = owner;
    }


    public bool StandardLigatures
    {
        get => (bool)_owner.GetValue(StandardLigaturesProperty);
        set => _owner.SetValue(StandardLigaturesProperty, value);
    }

    public bool ContextualLigatures
    {
        get => (bool)_owner.GetValue(ContextualLigaturesProperty);
        set => _owner.SetValue(ContextualLigaturesProperty, value);
    }

    public bool DiscretionaryLigatures
    {
        get => (bool)_owner.GetValue(DiscretionaryLigaturesProperty);
        set => _owner.SetValue(DiscretionaryLigaturesProperty, value);
    }

    public bool HistoricalLigatures
    {
        get => (bool)_owner.GetValue(HistoricalLigaturesProperty);
        set => _owner.SetValue(HistoricalLigaturesProperty, value);
    }

    public int AnnotationAlternates
    {
        get => (int)_owner.GetValue(AnnotationAlternatesProperty);
        set => _owner.SetValue(AnnotationAlternatesProperty, value);
    }

    public bool ContextualAlternates
    {
        get => (bool)_owner.GetValue(ContextualAlternatesProperty);
        set => _owner.SetValue(ContextualAlternatesProperty, value);
    }

    public bool HistoricalForms
    {
        get => (bool)_owner.GetValue(HistoricalFormsProperty);
        set => _owner.SetValue(HistoricalFormsProperty, value);
    }

    public bool Kerning
    {
        get => (bool)_owner.GetValue(KerningProperty);
        set => _owner.SetValue(KerningProperty, value);
    }

    public bool CapitalSpacing
    {
        get => (bool)_owner.GetValue(CapitalSpacingProperty);
        set => _owner.SetValue(CapitalSpacingProperty, value);
    }

    public bool CaseSensitiveForms
    {
        get => (bool)_owner.GetValue(CaseSensitiveFormsProperty);
        set => _owner.SetValue(CaseSensitiveFormsProperty, value);
    }

    public bool StylisticSet1
    {
        get => (bool)_owner.GetValue(StylisticSet1Property);
        set => _owner.SetValue(StylisticSet1Property, value);
    }

    public bool StylisticSet2
    {
        get => (bool)_owner.GetValue(StylisticSet2Property);
        set => _owner.SetValue(StylisticSet2Property, value);
    }

    public bool StylisticSet3
    {
        get => (bool)_owner.GetValue(StylisticSet3Property);
        set => _owner.SetValue(StylisticSet3Property, value);
    }

    public bool StylisticSet4
    {
        get => (bool)_owner.GetValue(StylisticSet4Property);
        set => _owner.SetValue(StylisticSet4Property, value);
    }

    public bool StylisticSet5
    {
        get => (bool)_owner.GetValue(StylisticSet5Property);
        set => _owner.SetValue(StylisticSet5Property, value);
    }

    public bool StylisticSet6
    {
        get => (bool)_owner.GetValue(StylisticSet6Property);
        set => _owner.SetValue(StylisticSet6Property, value);
    }

    public bool StylisticSet7
    {
        get => (bool)_owner.GetValue(StylisticSet7Property);
        set => _owner.SetValue(StylisticSet7Property, value);
    }

    public bool StylisticSet8
    {
        get => (bool)_owner.GetValue(StylisticSet8Property);
        set => _owner.SetValue(StylisticSet8Property, value);
    }

    public bool StylisticSet9
    {
        get => (bool)_owner.GetValue(StylisticSet9Property);
        set => _owner.SetValue(StylisticSet9Property, value);
    }

    public bool StylisticSet10
    {
        get => (bool)_owner.GetValue(StylisticSet10Property);
        set => _owner.SetValue(StylisticSet10Property, value);
    }

    public bool StylisticSet11
    {
        get => (bool)_owner.GetValue(StylisticSet11Property);
        set => _owner.SetValue(StylisticSet11Property, value);
    }

    public bool StylisticSet12
    {
        get => (bool)_owner.GetValue(StylisticSet12Property);
        set => _owner.SetValue(StylisticSet12Property, value);
    }

    public bool StylisticSet13
    {
        get => (bool)_owner.GetValue(StylisticSet13Property);
        set => _owner.SetValue(StylisticSet13Property, value);
    }

    public bool StylisticSet14
    {
        get => (bool)_owner.GetValue(StylisticSet14Property);
        set => _owner.SetValue(StylisticSet14Property, value);
    }

    public bool StylisticSet15
    {
        get => (bool)_owner.GetValue(StylisticSet15Property);
        set => _owner.SetValue(StylisticSet15Property, value);
    }

    public bool StylisticSet16
    {
        get => (bool)_owner.GetValue(StylisticSet16Property);
        set => _owner.SetValue(StylisticSet16Property, value);
    }

    public bool StylisticSet17
    {
        get => (bool)_owner.GetValue(StylisticSet17Property);
        set => _owner.SetValue(StylisticSet17Property, value);
    }

    public bool StylisticSet18
    {
        get => (bool)_owner.GetValue(StylisticSet18Property);
        set => _owner.SetValue(StylisticSet18Property, value);
    }

    public bool StylisticSet19
    {
        get => (bool)_owner.GetValue(StylisticSet19Property);
        set => _owner.SetValue(StylisticSet19Property, value);
    }

    public bool StylisticSet20
    {
        get => (bool)_owner.GetValue(StylisticSet20Property);
        set => _owner.SetValue(StylisticSet20Property, value);
    }

    public FontFraction Fraction
    {
        get => (FontFraction)_owner.GetValue(FractionProperty);
        set => _owner.SetValue(FractionProperty, value);
    }

    public bool SlashedZero
    {
        get => (bool)_owner.GetValue(SlashedZeroProperty);
        set => _owner.SetValue(SlashedZeroProperty, value);
    }

    public bool MathematicalGreek
    {
        get => (bool)_owner.GetValue(MathematicalGreekProperty);
        set => _owner.SetValue(MathematicalGreekProperty, value);
    }

    public bool EastAsianExpertForms
    {
        get => (bool)_owner.GetValue(EastAsianExpertFormsProperty);
        set => _owner.SetValue(EastAsianExpertFormsProperty, value);
    }

    public FontVariants Variants
    {
        get => (FontVariants)_owner.GetValue(VariantsProperty);
        set => _owner.SetValue(VariantsProperty, value);
    }

    public FontCapitals Capitals
    {
        get => (FontCapitals)_owner.GetValue(CapitalsProperty);
        set => _owner.SetValue(CapitalsProperty, value);
    }

    public FontNumeralStyle NumeralStyle
    {
        get => (FontNumeralStyle)_owner.GetValue(NumeralStyleProperty);
        set => _owner.SetValue(NumeralStyleProperty, value);
    }

    public FontNumeralAlignment NumeralAlignment
    {
        get => (FontNumeralAlignment)_owner.GetValue(NumeralAlignmentProperty);
        set => _owner.SetValue(NumeralAlignmentProperty, value);
    }

    public FontEastAsianWidths EastAsianWidths
    {
        get => (FontEastAsianWidths)_owner.GetValue(EastAsianWidthsProperty);
        set => _owner.SetValue(EastAsianWidthsProperty, value);
    }

    public FontEastAsianLanguage EastAsianLanguage
    {
        get => (FontEastAsianLanguage)_owner.GetValue(EastAsianLanguageProperty);
        set => _owner.SetValue(EastAsianLanguageProperty, value);
    }

    public int StandardSwashes
    {
        get => (int)_owner.GetValue(StandardSwashesProperty);
        set => _owner.SetValue(StandardSwashesProperty, value);
    }

    public int ContextualSwashes
    {
        get => (int)_owner.GetValue(ContextualSwashesProperty);
        set => _owner.SetValue(ContextualSwashesProperty, value);
    }

    public int StylisticAlternates
    {
        get => (int)_owner.GetValue(StylisticAlternatesProperty);
        set => _owner.SetValue(StylisticAlternatesProperty, value);
    }


    public static void SetStandardLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StandardLigaturesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStandardLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StandardLigaturesProperty);
    }

    public static void SetContextualLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ContextualLigaturesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetContextualLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(ContextualLigaturesProperty);
    }

    public static void SetDiscretionaryLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(DiscretionaryLigaturesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetDiscretionaryLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(DiscretionaryLigaturesProperty);
    }

    public static void SetHistoricalLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(HistoricalLigaturesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetHistoricalLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(HistoricalLigaturesProperty);
    }

    public static void SetAnnotationAlternates(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(AnnotationAlternatesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetAnnotationAlternates(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(AnnotationAlternatesProperty);
    }

    public static void SetContextualAlternates(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ContextualAlternatesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetContextualAlternates(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(ContextualAlternatesProperty);
    }

    public static void SetHistoricalForms(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(HistoricalFormsProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetHistoricalForms(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(HistoricalFormsProperty);
    }

    public static void SetKerning(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(KerningProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetKerning(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(KerningProperty);
    }

    public static void SetCapitalSpacing(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(CapitalSpacingProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetCapitalSpacing(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(CapitalSpacingProperty);
    }

    public static void SetCaseSensitiveForms(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(CaseSensitiveFormsProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetCaseSensitiveForms(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(CaseSensitiveFormsProperty);
    }

    public static void SetStylisticSet1(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet1Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet1(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet1Property);
    }

    public static void SetStylisticSet2(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet2Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet2(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet2Property);
    }

    public static void SetStylisticSet3(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet3Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet3(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet3Property);
    }

    public static void SetStylisticSet4(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet4Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet4(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet4Property);
    }

    public static void SetStylisticSet5(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet5Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet5(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet5Property);
    }

    public static void SetStylisticSet6(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet6Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet6(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet6Property);
    }

    public static void SetStylisticSet7(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet7Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet7(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet7Property);
    }

    public static void SetStylisticSet8(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet8Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet8(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet8Property);
    }

    public static void SetStylisticSet9(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet9Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet9(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet9Property);
    }

    public static void SetStylisticSet10(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet10Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet10(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet10Property);
    }

    public static void SetStylisticSet11(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet11Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet11(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet11Property);
    }

    public static void SetStylisticSet12(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet12Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet12(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet12Property);
    }

    public static void SetStylisticSet13(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet13Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet13(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet13Property);
    }

    public static void SetStylisticSet14(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet14Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet14(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet14Property);
    }

    public static void SetStylisticSet15(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet15Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet15(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet15Property);
    }

    public static void SetStylisticSet16(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet16Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet16(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet16Property);
    }

    public static void SetStylisticSet17(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet17Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet17(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet17Property);
    }

    public static void SetStylisticSet18(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet18Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet18(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet18Property);
    }

    public static void SetStylisticSet19(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet19Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet19(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet19Property);
    }

    public static void SetStylisticSet20(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticSet20Property, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetStylisticSet20(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(StylisticSet20Property);
    }

    public static void SetFraction(DependencyObject element, FontFraction value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(FractionProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontFraction GetFraction(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontFraction)element.GetValue(FractionProperty);
    }

    public static void SetSlashedZero(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(SlashedZeroProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetSlashedZero(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(SlashedZeroProperty);
    }

    public static void SetMathematicalGreek(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(MathematicalGreekProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetMathematicalGreek(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(MathematicalGreekProperty);
    }

    public static void SetEastAsianExpertForms(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(EastAsianExpertFormsProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetEastAsianExpertForms(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(EastAsianExpertFormsProperty);
    }

    public static void SetVariants(DependencyObject element, FontVariants value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(VariantsProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontVariants GetVariants(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontVariants)element.GetValue(VariantsProperty);
    }

    public static void SetCapitals(DependencyObject element, FontCapitals value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(CapitalsProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontCapitals GetCapitals(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontCapitals)element.GetValue(CapitalsProperty);
    }

    public static void SetNumeralStyle(DependencyObject element, FontNumeralStyle value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(NumeralStyleProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontNumeralStyle GetNumeralStyle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontNumeralStyle)element.GetValue(NumeralStyleProperty);
    }

    public static void SetNumeralAlignment(DependencyObject element, FontNumeralAlignment value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(NumeralAlignmentProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontNumeralAlignment GetNumeralAlignment(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontNumeralAlignment)element.GetValue(NumeralAlignmentProperty);
    }

    public static void SetEastAsianWidths(DependencyObject element, FontEastAsianWidths value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(EastAsianWidthsProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontEastAsianWidths GetEastAsianWidths(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontEastAsianWidths)element.GetValue(EastAsianWidthsProperty);
    }

    public static void SetEastAsianLanguage(DependencyObject element, FontEastAsianLanguage value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(EastAsianLanguageProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static FontEastAsianLanguage GetEastAsianLanguage(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontEastAsianLanguage)element.GetValue(EastAsianLanguageProperty);
    }

    public static void SetStandardSwashes(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StandardSwashesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetStandardSwashes(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(StandardSwashesProperty);
    }

    public static void SetContextualSwashes(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ContextualSwashesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetContextualSwashes(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(ContextualSwashesProperty);
    }

    public static void SetStylisticAlternates(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(StylisticAlternatesProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetStylisticAlternates(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(StylisticAlternatesProperty);
    }
}