// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text run Typography properties
//
//  Spec:      Text Formatting API.doc
//
//


using MS.Internal.Text.TextInterface;

namespace System.Windows.Media.TextFormatting;

public abstract class TextRunTypographyProperties
{
    public abstract bool StandardLigatures { get; }

    public abstract bool ContextualLigatures { get; }

    public abstract bool DiscretionaryLigatures { get; }

    public abstract bool HistoricalLigatures { get; }

    public abstract bool ContextualAlternates { get; }

    public abstract bool HistoricalForms { get; }

    public abstract bool Kerning { get; }

    public abstract bool CapitalSpacing { get; }

    public abstract bool CaseSensitiveForms { get; }

    public abstract bool StylisticSet1 { get; }

    public abstract bool StylisticSet2 { get; }

    public abstract bool StylisticSet3 { get; }

    public abstract bool StylisticSet4 { get; }

    public abstract bool StylisticSet5 { get; }

    public abstract bool StylisticSet6 { get; }

    public abstract bool StylisticSet7 { get; }

    public abstract bool StylisticSet8 { get; }

    public abstract bool StylisticSet9 { get; }

    public abstract bool StylisticSet10 { get; }

    public abstract bool StylisticSet11 { get; }

    public abstract bool StylisticSet12 { get; }

    public abstract bool StylisticSet13 { get; }

    public abstract bool StylisticSet14 { get; }

    public abstract bool StylisticSet15 { get; }

    public abstract bool StylisticSet16 { get; }

    public abstract bool StylisticSet17 { get; }

    public abstract bool StylisticSet18 { get; }

    public abstract bool StylisticSet19 { get; }

    public abstract bool StylisticSet20 { get; }

    public abstract bool SlashedZero { get; }

    public abstract bool MathematicalGreek { get; }

    public abstract bool EastAsianExpertForms { get; }

    public abstract FontVariants Variants { get; }

    public abstract FontCapitals Capitals { get; }

    public abstract FontFraction Fraction { get; }

    public abstract FontNumeralStyle NumeralStyle { get; }

    public abstract FontNumeralAlignment NumeralAlignment { get; }

    public abstract FontEastAsianWidths EastAsianWidths { get; }

    public abstract FontEastAsianLanguage EastAsianLanguage { get; }

    public abstract int StandardSwashes { get; }

    public abstract int ContextualSwashes { get; }

    public abstract int StylisticAlternates { get; }

    public abstract int AnnotationAlternates { get; }

    internal DWriteFontFeature[] CachedFeatureSet { get; set; }


    protected void OnPropertiesChanged()
    {
        CachedFeatureSet = null;
    }
}