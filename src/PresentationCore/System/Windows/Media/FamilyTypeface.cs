// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal.FontFace;

namespace System.Windows.Media;

public class FamilyTypeface : IDeviceFont, ITypefaceMetrics
{
    private readonly bool _readOnly;
    private double _capsHeight;
    private CharacterMetricsDictionary _characterMetrics;
    private string _deviceFontName;
    private FontStretch _stretch;
    private double _strikeThroughPosition;
    private double _strikeThroughThickness;
    private FontStyle _style;
    private double _underlinePosition;
    private double _underlineThickness;
    private FontWeight _weight;
    private double _xHeight;

    public FamilyTypeface()
    {
    }


    internal FamilyTypeface(Typeface face)
    {
        _style = face.Style;
        _weight = face.Weight;
        _stretch = face.Stretch;
        _underlinePosition = face.UnderlinePosition;
        _underlineThickness = face.UnderlineThickness;
        _strikeThroughPosition = face.StrikethroughPosition;
        _strikeThroughThickness = face.StrikethroughThickness;
        _capsHeight = face.CapsHeight;
        _xHeight = face.XHeight;
        _readOnly = true;
    }


    public FontStyle Style
    {
        get => _style;
        set
        {
            VerifyChangeable();
            _style = value;
        }
    }


    public FontWeight Weight
    {
        get => _weight;
        set
        {
            VerifyChangeable();
            _weight = value;
        }
    }


    public FontStretch Stretch
    {
        get => _stretch;
        set
        {
            VerifyChangeable();
            _stretch = value;
        }
    }


    public string DeviceFontName
    {
        get => _deviceFontName;
        set
        {
            VerifyChangeable();
            _deviceFontName = value;
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public CharacterMetricsDictionary DeviceFontCharacterMetrics
    {
        get
        {
            _characterMetrics ??= new CharacterMetricsDictionary();
            return _characterMetrics;
        }
    }

    string IDeviceFont.Name => _deviceFontName;

    bool IDeviceFont.ContainsCharacter(int unicodeScalar)
    {
        return _characterMetrics != null && _characterMetrics.GetValue(unicodeScalar) != null;
    }


    unsafe void IDeviceFont.GetAdvanceWidths(
        char* characterString,
        int characterLength,
        double emSize,
        int* pAdvances
    )
    {
        for (var i = 0; i < characterLength; ++i)
        {
            var metrics = _characterMetrics.GetValue(characterString[i]);
            if (metrics != null)
                // Side bearings are included in the advance width but are not used as offsets for glyph positioning.
                pAdvances[i] = Math.Max(0,
                    (int)((metrics.BlackBoxWidth + metrics.LeftSideBearing + metrics.RightSideBearing) * emSize));
            else
                pAdvances[i] = 0;
        }
    }


    public double UnderlinePosition
    {
        get => _underlinePosition;
        set
        {
            CompositeFontParser.VerifyMultiplierOfEm(nameof(UnderlinePosition), ref value);
            VerifyChangeable();
            _underlinePosition = value;
        }
    }


    public double UnderlineThickness
    {
        get => _underlineThickness;
        set
        {
            CompositeFontParser.VerifyPositiveMultiplierOfEm(nameof(UnderlineThickness), ref value);
            VerifyChangeable();
            _underlineThickness = value;
        }
    }


    public double StrikethroughPosition
    {
        get => _strikeThroughPosition;
        set
        {
            CompositeFontParser.VerifyMultiplierOfEm(nameof(StrikethroughPosition), ref value);
            VerifyChangeable();
            _strikeThroughPosition = value;
        }
    }


    public double StrikethroughThickness
    {
        get => _strikeThroughThickness;
        set
        {
            CompositeFontParser.VerifyPositiveMultiplierOfEm(nameof(StrikethroughThickness), ref value);
            VerifyChangeable();
            _strikeThroughThickness = value;
        }
    }


    public double CapsHeight
    {
        get => _capsHeight;
        set
        {
            CompositeFontParser.VerifyPositiveMultiplierOfEm(nameof(CapsHeight), ref value);
            VerifyChangeable();
            _capsHeight = value;
        }
    }

    public double XHeight
    {
        get => _xHeight;
        set
        {
            CompositeFontParser.VerifyPositiveMultiplierOfEm(nameof(XHeight), ref value);
            VerifyChangeable();
            _xHeight = value;
        }
    }

    bool ITypefaceMetrics.Symbol => false;

    StyleSimulations ITypefaceMetrics.StyleSimulations => StyleSimulations.None;

    public IDictionary<XmlLanguage, string> AdjustedFaceNames =>
        FontDifferentiator.ConstructFaceNamesByStyleWeightStretch(_style, _weight, _stretch);

    public bool Equals(FamilyTypeface typeface)
    {
        if (typeface == null)
            return false;

        return Style == typeface.Style
               && Weight == typeface.Weight
               && Stretch == typeface.Stretch;
    }


    public override bool Equals(object o)
    {
        return Equals(o as FamilyTypeface);
    }

    public override int GetHashCode()
    {
        return _style.GetHashCode()
               ^ _weight.GetHashCode()
               ^ _stretch.GetHashCode();
    }

    private void VerifyChangeable()
    {
        if (_readOnly)
            throw new NotSupportedException(SR.General_ObjectIsReadOnly);
    }
}