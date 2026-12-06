// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using MS.Internal.FontCache;

namespace System.Windows.Media;

public class NumberSubstitution
{
    public static readonly DependencyProperty CultureSourceProperty =
        DependencyProperty.RegisterAttached(
            "CultureSource",
            typeof(NumberCultureSource),
            typeof(NumberSubstitution));

    public static readonly DependencyProperty CultureOverrideProperty =
        DependencyProperty.RegisterAttached(
            "CultureOverride",
            typeof(CultureInfo),
            typeof(NumberSubstitution),
            null, // default property metadata
            IsValidCultureOverrideValue
        );

    public static readonly DependencyProperty SubstitutionProperty =
        DependencyProperty.RegisterAttached(
            "Substitution",
            typeof(NumberSubstitutionMethod),
            typeof(NumberSubstitution));

    private CultureInfo _cultureOverride;

    private NumberCultureSource _source;
    private NumberSubstitutionMethod _substitution;

    public NumberSubstitution()
    {
        _source = NumberCultureSource.Text;
        _cultureOverride = null;
        _substitution = NumberSubstitutionMethod.AsCulture;
    }

    public NumberSubstitution(
        NumberCultureSource source,
        CultureInfo cultureOverride,
        NumberSubstitutionMethod substitution)
    {
        _source = source;
        _cultureOverride = ThrowIfInvalidCultureOverride(cultureOverride);
        _substitution = substitution;
    }

    public NumberCultureSource CultureSource
    {
        get => _source;

        set
        {
            if ((uint)value > (uint)NumberCultureSource.Override)
                throw new InvalidEnumArgumentException("CultureSource", (int)value, typeof(NumberCultureSource));

            _source = value;
        }
    }

    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo CultureOverride
    {
        get => _cultureOverride;
        set => _cultureOverride = ThrowIfInvalidCultureOverride(value);
    }

    public NumberSubstitutionMethod Substitution
    {
        get => _substitution;

        set
        {
            if ((uint)value > (uint)NumberSubstitutionMethod.Traditional)
                throw new InvalidEnumArgumentException("Substitution", (int)value, typeof(NumberSubstitutionMethod));

            _substitution = value;
        }
    }

    private static CultureInfo ThrowIfInvalidCultureOverride(CultureInfo culture)
    {
        if (!IsValidCultureOverride(culture)) throw new ArgumentException(SR.SpecificNumberCultureRequired);
        return culture;
    }

    private static bool IsValidCultureOverride(CultureInfo culture)
    {
        // Null culture override is OK, but otherwise it must be a specific culture.
        return
            culture == null ||
            !(culture.IsNeutralCulture || culture.Equals(CultureInfo.InvariantCulture));
    }

    private static bool IsValidCultureOverrideValue(object value)
    {
        return IsValidCultureOverride((CultureInfo)value);
    }

    public static void SetCultureSource(DependencyObject target, NumberCultureSource value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(CultureSourceProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static NumberCultureSource GetCultureSource(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (NumberCultureSource)target.GetValue(CultureSourceProperty);
    }

    public static void SetCultureOverride(DependencyObject target, CultureInfo value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(CultureOverrideProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public static CultureInfo GetCultureOverride(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (CultureInfo)target.GetValue(CultureOverrideProperty);
    }

    public static void SetSubstitution(DependencyObject target, NumberSubstitutionMethod value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(SubstitutionProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static NumberSubstitutionMethod GetSubstitution(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (NumberSubstitutionMethod)target.GetValue(SubstitutionProperty);
    }

    public override int GetHashCode()
    {
        var hash = HashFn.HashMultiply((int)_source) + (int)_substitution;

        if (_cultureOverride != null)
            hash = HashFn.HashMultiply(hash) + _cultureOverride.GetHashCode();

        return HashFn.HashScramble(hash);
    }

    public override bool Equals(object obj)
    {
        return obj is NumberSubstitution sub &&
               _source == sub._source &&
               _substitution == sub._substitution &&
               (_cultureOverride == null
                   ? sub._cultureOverride == null
                   : _cultureOverride.Equals(sub._cultureOverride));
    }
}

public enum NumberCultureSource
{
    Text = 0,

    User = 1,

    Override = 2
}

// Compatibility warning:
// If we are ever to change the values of this enum we should revisit
// wpf\src\Native\DWriteWrapper\TextAnalysisSource.h::ConvertNumberSubstitutionMethod()
// Which assumes knowledge of the values and order of this enum.
public enum NumberSubstitutionMethod
{
    AsCulture = 0,

    Context = 1,

    European = 2,

    NativeNational = 3,

    Traditional = 4
}