// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace System.Windows.Media;

public class FontFamilyConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        return t == typeof(string);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(string))
        {
            if (context != null)
                // When serializing to XAML we want to write the FontFamily as an attribute if and
                // only if it's a named font family.
                return context.Instance is FontFamily fontFamily && fontFamily.Source != null &&
                       fontFamily.Source.Length != 0;

            // Some clients call typeConverter.CanConvertTo(typeof(string)), in which case we
            // don't have the FontFamily instance to convert. Most font families are named, and
            // we can always give some kind of name, so return true.
            return true;
        }

        if (destinationType == typeof(FontFamily)) return true;
        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo cultureInfo, object o)
    {
        if (o != null && o.GetType() == typeof(string))
        {
            var s = o as string;

            if (s == null || s.Length == 0) throw GetConvertFromException(s);

            // Logic below is similar to TypeConverterHelper.GetUriFromUriContext,
            // except that we cannot treat font family string as a Uri,
            // and that we handle cases when context is null.

            Uri baseUri = null;

            if (context != null)
            {
                var iuc = (IUriContext)context.GetService(typeof(IUriContext));
                if (iuc != null)
                {
                    if (iuc.BaseUri != null)
                    {
                        baseUri = iuc.BaseUri;

                        if (!baseUri.IsAbsoluteUri) baseUri = new Uri(BaseUriHelper.BaseUri, baseUri);
                    }
                    else
                    {
                        // If we reach here, the base uri we got from IUriContext is "".
                        // Here we resolve it to application's base
                        baseUri = BaseUriHelper.BaseUri;
                    }
                }
            }

            return new FontFamily(baseUri, s);
        }

        return base.ConvertFrom(context, cultureInfo, o);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not FontFamily fontFamily)
            throw new ArgumentException(SR.Format(SR.General_Expected_Type, "FontFamily"), nameof(value));

        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType == typeof(string))
        {
            if (fontFamily.Source != null)
                // Usual case: it's a named font family.
                return fontFamily.Source;
            // If client calls typeConverter.CanConvertTo(typeof(string)) then we'll return
            // true always, even though we don't have access to the FontFamily instance; so
            // we need to be able to return some kind of family name even if Source==null.

            CultureInfo parentCulture = null;
            if (culture != null)
            {
                if (culture.Equals(CultureInfo.InvariantCulture))
                {
                    culture = null;
                }
                else
                {
                    parentCulture = culture.Parent;
                    if (parentCulture != null &&
                        (parentCulture.Equals(CultureInfo.InvariantCulture) || parentCulture == culture))
                        parentCulture = null;
                }
            }

            // Try looking up the name in the FamilyNames dictionary.
            var names = fontFamily.FamilyNames;

            if (culture != null && names.TryGetValue(XmlLanguage.GetLanguage(culture.IetfLanguageTag), out var name))
            {
                // LanguageSpecificStringDictionary does not allow null string to be added.
                Debug.Assert(name != null);
            }
            else if (parentCulture != null &&
                     names.TryGetValue(XmlLanguage.GetLanguage(parentCulture.IetfLanguageTag), out name))
            {
                // LanguageSpecificStringDictionary does not allow null string to be added.
                Debug.Assert(name != null);
            }
            else if (names.TryGetValue(XmlLanguage.Empty, out name))
            {
                // LanguageSpecificStringDictionary does not allow null string to be added.
                Debug.Assert(name != null);
            }
            else
            {
                // Try the first target font compatible with the culture.
                foreach (var familyMap in fontFamily.FamilyMaps)
                    if (FontFamilyMap.MatchCulture(familyMap.Language, culture))
                    {
                        name = familyMap.Target;
                        break;
                    }

                // Use global ui as a last resort.
                name ??= FontFamily.GlobalUI;
            }

            return name;
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}