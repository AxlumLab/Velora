// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Typography properties. 
//


using System.Windows;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal sealed class TypographyProperties : TextRunTypographyProperties
{
    private int _annotationAlternates;

    private FontCapitals _capitals;

    private int _contextualSwashes;

    private FontEastAsianLanguage _eastAsianLanguage;

    private FontEastAsianWidths _eastAsianWidths;

    private FontFraction _fraction;

    private uint _idPropertySetFlags;

    private FontNumeralAlignment _numeralAlignment;

    private FontNumeralStyle _numeralStyle;

    private int _standardSwashes;

    private int _stylisticAlternates;

    private FontVariants _variant;

    public TypographyProperties()
    {
        // Flags are stored in uint (32 bits).
        // Any way to check it at compile time?
        Debug.Assert((uint)PropertyId.PropertyCount <= 32);
        ResetProperties();
    }

    public override bool StandardLigatures => IsBooleanPropertySet(PropertyId.StandardLigatures);

    public override bool ContextualLigatures => IsBooleanPropertySet(PropertyId.ContextualLigatures);

    public override bool DiscretionaryLigatures => IsBooleanPropertySet(PropertyId.DiscretionaryLigatures);

    public override bool HistoricalLigatures => IsBooleanPropertySet(PropertyId.HistoricalLigatures);

    public override bool CaseSensitiveForms => IsBooleanPropertySet(PropertyId.CaseSensitiveForms);

    public override bool ContextualAlternates => IsBooleanPropertySet(PropertyId.ContextualAlternates);

    public override bool HistoricalForms => IsBooleanPropertySet(PropertyId.HistoricalForms);

    public override bool Kerning => IsBooleanPropertySet(PropertyId.Kerning);

    public override bool CapitalSpacing => IsBooleanPropertySet(PropertyId.CapitalSpacing);

    public override bool StylisticSet1 => IsBooleanPropertySet(PropertyId.StylisticSet1);

    public override bool StylisticSet2 => IsBooleanPropertySet(PropertyId.StylisticSet2);

    public override bool StylisticSet3 => IsBooleanPropertySet(PropertyId.StylisticSet3);

    public override bool StylisticSet4 => IsBooleanPropertySet(PropertyId.StylisticSet4);

    public override bool StylisticSet5 => IsBooleanPropertySet(PropertyId.StylisticSet5);

    public override bool StylisticSet6 => IsBooleanPropertySet(PropertyId.StylisticSet6);

    public override bool StylisticSet7 => IsBooleanPropertySet(PropertyId.StylisticSet7);

    public override bool StylisticSet8 => IsBooleanPropertySet(PropertyId.StylisticSet8);

    public override bool StylisticSet9 => IsBooleanPropertySet(PropertyId.StylisticSet9);

    public override bool StylisticSet10 => IsBooleanPropertySet(PropertyId.StylisticSet10);

    public override bool StylisticSet11 => IsBooleanPropertySet(PropertyId.StylisticSet11);

    public override bool StylisticSet12 => IsBooleanPropertySet(PropertyId.StylisticSet12);

    public override bool StylisticSet13 => IsBooleanPropertySet(PropertyId.StylisticSet13);

    public override bool StylisticSet14 => IsBooleanPropertySet(PropertyId.StylisticSet14);

    public override bool StylisticSet15 => IsBooleanPropertySet(PropertyId.StylisticSet15);

    public override bool StylisticSet16 => IsBooleanPropertySet(PropertyId.StylisticSet16);

    public override bool StylisticSet17 => IsBooleanPropertySet(PropertyId.StylisticSet17);

    public override bool StylisticSet18 => IsBooleanPropertySet(PropertyId.StylisticSet18);

    public override bool StylisticSet19 => IsBooleanPropertySet(PropertyId.StylisticSet19);

    public override bool StylisticSet20 => IsBooleanPropertySet(PropertyId.StylisticSet20);

    public override FontFraction Fraction => _fraction;

    public override bool SlashedZero => IsBooleanPropertySet(PropertyId.SlashedZero);

    public override bool MathematicalGreek => IsBooleanPropertySet(PropertyId.MathematicalGreek);

    public override bool EastAsianExpertForms => IsBooleanPropertySet(PropertyId.EastAsianExpertForms);

    public override FontVariants Variants => _variant;

    public override FontCapitals Capitals => _capitals;

    public override FontNumeralStyle NumeralStyle => _numeralStyle;

    public override FontNumeralAlignment NumeralAlignment => _numeralAlignment;

    public override FontEastAsianWidths EastAsianWidths => _eastAsianWidths;

    public override FontEastAsianLanguage EastAsianLanguage => _eastAsianLanguage;

    public override int StandardSwashes => _standardSwashes;

    public override int ContextualSwashes => _contextualSwashes;

    public override int StylisticAlternates => _stylisticAlternates;

    public override int AnnotationAlternates => _annotationAlternates;

    public void SetStandardLigatures(bool value)
    {
        SetBooleanProperty(PropertyId.StandardLigatures, value);
    }

    public void SetContextualLigatures(bool value)
    {
        SetBooleanProperty(PropertyId.ContextualLigatures, value);
    }

    public void SetDiscretionaryLigatures(bool value)
    {
        SetBooleanProperty(PropertyId.DiscretionaryLigatures, value);
    }

    public void SetHistoricalLigatures(bool value)
    {
        SetBooleanProperty(PropertyId.HistoricalLigatures, value);
    }

    public void SetCaseSensitiveForms(bool value)
    {
        SetBooleanProperty(PropertyId.CaseSensitiveForms, value);
    }

    public void SetContextualAlternates(bool value)
    {
        SetBooleanProperty(PropertyId.ContextualAlternates, value);
    }

    public void SetHistoricalForms(bool value)
    {
        SetBooleanProperty(PropertyId.HistoricalForms, value);
    }

    public void SetKerning(bool value)
    {
        SetBooleanProperty(PropertyId.Kerning, value);
    }

    public void SetCapitalSpacing(bool value)
    {
        SetBooleanProperty(PropertyId.CapitalSpacing, value);
    }

    public void SetStylisticSet1(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet1, value);
    }

    public void SetStylisticSet2(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet2, value);
    }

    public void SetStylisticSet3(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet3, value);
    }

    public void SetStylisticSet4(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet4, value);
    }

    public void SetStylisticSet5(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet5, value);
    }

    public void SetStylisticSet6(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet6, value);
    }

    public void SetStylisticSet7(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet7, value);
    }

    public void SetStylisticSet8(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet8, value);
    }

    public void SetStylisticSet9(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet9, value);
    }

    public void SetStylisticSet10(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet10, value);
    }

    public void SetStylisticSet11(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet11, value);
    }

    public void SetStylisticSet12(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet12, value);
    }

    public void SetStylisticSet13(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet13, value);
    }

    public void SetStylisticSet14(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet14, value);
    }

    public void SetStylisticSet15(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet15, value);
    }

    public void SetStylisticSet16(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet16, value);
    }

    public void SetStylisticSet17(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet17, value);
    }

    public void SetStylisticSet18(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet18, value);
    }

    public void SetStylisticSet19(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet19, value);
    }

    public void SetStylisticSet20(bool value)
    {
        SetBooleanProperty(PropertyId.StylisticSet20, value);
    }

    public void SetFraction(FontFraction value)
    {
        _fraction = value;
        OnPropertiesChanged();
    }

    public void SetSlashedZero(bool value)
    {
        SetBooleanProperty(PropertyId.SlashedZero, value);
    }

    public void SetMathematicalGreek(bool value)
    {
        SetBooleanProperty(PropertyId.MathematicalGreek, value);
    }

    public void SetEastAsianExpertForms(bool value)
    {
        SetBooleanProperty(PropertyId.EastAsianExpertForms, value);
    }

    public void SetVariants(FontVariants value)
    {
        _variant = value;
        OnPropertiesChanged();
    }

    public void SetCapitals(FontCapitals value)
    {
        _capitals = value;
        OnPropertiesChanged();
    }

    public void SetNumeralStyle(FontNumeralStyle value)
    {
        _numeralStyle = value;
        OnPropertiesChanged();
    }

    public void SetNumeralAlignment(FontNumeralAlignment value)
    {
        _numeralAlignment = value;
        OnPropertiesChanged();
    }

    public void SetEastAsianWidths(FontEastAsianWidths value)
    {
        _eastAsianWidths = value;
        OnPropertiesChanged();
    }

    public void SetEastAsianLanguage(FontEastAsianLanguage value)
    {
        _eastAsianLanguage = value;
        OnPropertiesChanged();
    }

    public void SetStandardSwashes(int value)
    {
        _standardSwashes = value;
        OnPropertiesChanged();
    }

    public void SetContextualSwashes(int value)
    {
        _contextualSwashes = value;
        OnPropertiesChanged();
    }

    public void SetStylisticAlternates(int value)
    {
        _stylisticAlternates = value;
        OnPropertiesChanged();
    }

    public void SetAnnotationAlternates(int value)
    {
        _annotationAlternates = value;
        OnPropertiesChanged();
    }


    public override bool Equals(object other)
    {
        if (other == null) return false;

        if (GetType() != other.GetType()) return false;

        var genericOther = (TypographyProperties)other;

        return //This will cover all boolean properties
            _idPropertySetFlags == genericOther._idPropertySetFlags &&
            //And this will cover the rest
            _variant == genericOther._variant &&
            _capitals == genericOther._capitals &&
            _fraction == genericOther._fraction &&
            _numeralStyle == genericOther._numeralStyle &&
            _numeralAlignment == genericOther._numeralAlignment &&
            _eastAsianWidths == genericOther._eastAsianWidths &&
            _eastAsianLanguage == genericOther._eastAsianLanguage &&
            _standardSwashes == genericOther._standardSwashes &&
            _contextualSwashes == genericOther._contextualSwashes &&
            _stylisticAlternates == genericOther._stylisticAlternates &&
            _annotationAlternates == genericOther._annotationAlternates;
    }

    public override int GetHashCode()
    {
        return (int)(_idPropertySetFlags >> 32) ^
               (int)(_idPropertySetFlags & 0xFFFFFFFF) ^
               ((int)_variant << 28) ^
               ((int)_capitals << 24) ^
               ((int)_numeralStyle << 20) ^
               ((int)_numeralAlignment << 18) ^
               ((int)_eastAsianWidths << 14) ^
               ((int)_eastAsianLanguage << 10) ^
               (_standardSwashes << 6) ^
               (_contextualSwashes << 2) ^
               _stylisticAlternates ^
               ((int)_fraction << 16) ^
               (_annotationAlternates << 12);
    }

    public static bool operator ==(TypographyProperties first, TypographyProperties second)
    {
        //Need to cast to object to do null comparision.
        if ((object)first == null) return (object)second == null;

        return first.Equals(second);
    }

    public static bool operator !=(TypographyProperties first, TypographyProperties second)
    {
        return !(first == second);
    }

    private void ResetProperties()
    {
        //clean flags
        _idPropertySetFlags = 0;

        //assign non-trivial(not bolean) values
        _standardSwashes = 0;
        _contextualSwashes = 0;
        _stylisticAlternates = 0;
        _annotationAlternates = 0;
        _variant = FontVariants.Normal;
        _capitals = FontCapitals.Normal;
        _numeralStyle = FontNumeralStyle.Normal;
        _numeralAlignment = FontNumeralAlignment.Normal;
        _eastAsianWidths = FontEastAsianWidths.Normal;
        _eastAsianLanguage = FontEastAsianLanguage.Normal;
        _fraction = FontFraction.Normal;
        OnPropertiesChanged();
    }

    private bool IsBooleanPropertySet(PropertyId propertyId)
    {
        Debug.Assert((uint)propertyId < (uint)PropertyId.PropertyCount, "Invalid typography property id");

        var flagMask = (uint)1 << (int)propertyId;

        return (_idPropertySetFlags & flagMask) != 0;
    }

    private void SetBooleanProperty(PropertyId propertyId, bool flagValue)
    {
        Debug.Assert((uint)propertyId < (uint)PropertyId.PropertyCount, "Invalid typography property id");

        var flagMask = (uint)1 << (int)propertyId;

        if (flagValue)
            _idPropertySetFlags |= flagMask;
        else
            _idPropertySetFlags &= ~flagMask;

        OnPropertiesChanged();
    }

    private enum PropertyId
    {
        StandardLigatures = 0,
        ContextualLigatures = 1,
        DiscretionaryLigatures = 2,
        HistoricalLigatures = 3,
        CaseSensitiveForms = 4,
        ContextualAlternates = 5,
        HistoricalForms = 6,
        Kerning = 7,
        CapitalSpacing = 8,
        StylisticSet1 = 9,
        StylisticSet2 = 10,
        StylisticSet3 = 11,
        StylisticSet4 = 12,
        StylisticSet5 = 13,
        StylisticSet6 = 14,
        StylisticSet7 = 15,
        StylisticSet8 = 16,
        StylisticSet9 = 17,
        StylisticSet10 = 18,
        StylisticSet11 = 19,
        StylisticSet12 = 20,
        StylisticSet13 = 21,
        StylisticSet14 = 22,
        StylisticSet15 = 23,
        StylisticSet16 = 24,
        StylisticSet17 = 25,
        StylisticSet18 = 26,
        StylisticSet19 = 27,
        StylisticSet20 = 28,
        SlashedZero = 29,
        MathematicalGreek = 30,
        EastAsianExpertForms = 31,
        PropertyCount = 32
    }
}