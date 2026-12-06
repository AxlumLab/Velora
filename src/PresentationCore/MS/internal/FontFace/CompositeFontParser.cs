// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Contents:  The XML Composite font parsing

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;
using MS.Internal.TextFormatting;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;

namespace MS.Internal.FontFace
{
    internal class CompositeFontParser
    {
        private const NumberStyles UnsignedDecimalPointStyle =
            NumberStyles.AllowTrailingWhite |
            NumberStyles.AllowLeadingWhite |
            NumberStyles.AllowDecimalPoint;

        private const NumberStyles SignedDecimalPointStyle = UnsignedDecimalPointStyle | NumberStyles.AllowLeadingSign;

        private const string SystemClrNamespace = "System";

        private const string CompositeFontNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/composite-font";
        private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
        private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";
        private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

        // DevDiv:1158540
        // Adding new collection element to hold multiple FontFamilyElements
        private const string FontFamilyCollectionElement = "FontFamilyCollection";
        private const string FontFamilyElement = "FontFamily";
        private const string BaselineAttribute = "Baseline";
        private const string LineSpacingAttribute = "LineSpacing";
        private const string FamilyNamesPropertyElement = "FontFamily.FamilyNames";
        private const string StringElement = "String";
        private const string FamilyTypefacesPropertyElement = "FontFamily.FamilyTypefaces";
        private const string FamilyTypefaceElement = "FamilyTypeface";
        private const string FamilyMapsPropertyElement = "FontFamily.FamilyMaps";
        private const string FamilyMapElement = "FontFamilyMap";
        private const string KeyAttribute = "Key";
        private const string LanguageAttribute = "Language";
        private const string NameAttribute = "Name";
        private const string StyleAttribute = "Style";
        private const string WeightAttribute = "Weight";
        private const string StretchAttribute = "Stretch";
        private const string UnderlinePositionAttribute = "UnderlinePosition";
        private const string UnderlineThicknessAttribute = "UnderlineThickness";
        private const string StrikethroughPositionAttribute = "StrikethroughPosition";
        private const string StrikethroughThicknessAttribute = "StrikethroughThickness";
        private const string CapsHeightAttribute = "CapsHeight";
        private const string XHeightAttribute = "XHeight";
        private const string UnicodeAttribute = "Unicode";
        private const string TargetAttribute = "Target";
        private const string ScaleAttribute = "Scale";
        private const string DeviceFontNameAttribute = "DeviceFontName";
        private const string DeviceFontCharacterMetricsPropertyElement = "FamilyTypeface.DeviceFontCharacterMetrics";
        private const string CharacterMetricsElement = "CharacterMetrics";
        private const string MetricsAttribute = "Metrics";

        // DevDiv:1158540
        // FontFamilyElements can now have OS specific attributes
        private const string OsAttribute = "OS";

        private readonly CompositeFontInfo _compositeFontInfo;

        // Type converters for double and XmlLanguage types.
        private readonly TypeConverter _doubleTypeConverter;

        // XML namespaces for which Mapping processing instructions have been read. For each entry,
        // the key is the XML namespace, and the value is either SystemClrNamespace (if the the 
        // Mapping PI specifies "System" and "MSCORLIB") or String.Empty (any other Mapping).
        private readonly Hashtable _namespaceMap;

        private readonly XmlReader _reader;
        private readonly TypeConverter _xmlLanguageTypeConverter;

        private CompositeFontParser(Stream fileStream)
        {
            _compositeFontInfo = new CompositeFontInfo();

            _namespaceMap = new Hashtable();
            _doubleTypeConverter = TypeDescriptor.GetConverter(typeof(double));
            _xmlLanguageTypeConverter = new XmlLanguageConverter();

            _reader = CreateXmlReader(fileStream);

            try
            {
                if (IsStartElement(FontFamilyElement, CompositeFontNamespace))
                    ParseFontFamilyElement();
                // DevDiv:1158540
                // CompositeFont files have been modified to allow a family collection in order to select
                // a family based on OS versions.
                else if (IsStartElement(FontFamilyCollectionElement, CompositeFontNamespace))
                    ParseFontFamilyCollectionElement();
                else
                    FailUnknownElement();
            }
            catch (XmlException x)
            {
                FailNotWellFormed(x);
            }
            catch (Exception x) when (string.Equals(x.GetType().FullName, "System.Security.XmlSyntaxException",
                                          StringComparison.OrdinalIgnoreCase))
            {
                FailNotWellFormed(x);
            }
            catch (FormatException x)
            {
                if (_reader.NodeType == XmlNodeType.Attribute)
                    FailAttributeValue(x);
                else
                    Fail(x.Message, x);
            }
            catch (ArgumentException x)
            {
                if (_reader.NodeType == XmlNodeType.Attribute)
                    FailAttributeValue(x);
                else
                    Fail(x.Message, x);
            }
            finally
            {
                _reader.Close();
                _reader = null;
            }
        }

        internal static void VerifyMultiplierOfEm(string propertyName, ref double value)
        {
            if (double.IsNaN(value)) throw new ArgumentException(SR.Format(SR.PropertyValueCannotBeNaN, propertyName));

            if (value > Constants.GreatestMutiplierOfEm)
                value = Constants.GreatestMutiplierOfEm;
            else if (value < -Constants.GreatestMutiplierOfEm) value = -Constants.GreatestMutiplierOfEm;
        }

        internal static void VerifyPositiveMultiplierOfEm(string propertyName, ref double value)
        {
            if (double.IsNaN(value)) throw new ArgumentException(SR.Format(SR.PropertyValueCannotBeNaN, propertyName));

            if (value > Constants.GreatestMutiplierOfEm)
                value = Constants.GreatestMutiplierOfEm;
            else if (value <= 0) throw new ArgumentException(SR.Format(SR.PropertyMustBeGreaterThanZero, propertyName));
        }

        internal static void VerifyNonNegativeMultiplierOfEm(string propertyName, ref double value)
        {
            if (double.IsNaN(value)) throw new ArgumentException(SR.Format(SR.PropertyValueCannotBeNaN, propertyName));

            if (value > Constants.GreatestMutiplierOfEm)
                value = Constants.GreatestMutiplierOfEm;
            else if (value < 0) throw new ArgumentException(SR.Format(SR.PropertyCannotBeNegative, propertyName));
        }

        private double GetAttributeAsDouble()
        {
            object value = null;

            try
            {
                value = _doubleTypeConverter.ConvertFromString(
                    null, // type converter context
                    TypeConverterHelper.InvariantEnglishUS,
                    GetAttributeValue()
                );
            }
            catch (NotSupportedException)
            {
                FailAttributeValue();
            }

            if (value == null)
                FailAttributeValue();

            return (double)value;
        }

        private XmlLanguage GetAttributeAsXmlLanguage()
        {
            object value = null;

            try
            {
                value = _xmlLanguageTypeConverter.ConvertFromString(
                    null, // type converter context
                    TypeConverterHelper.InvariantEnglishUS,
                    GetAttributeValue()
                );
            }
            catch (NotSupportedException)
            {
                FailAttributeValue();
            }

            if (value == null)
                FailAttributeValue();

            return (XmlLanguage)value;
        }

        private string GetAttributeValue()
        {
            var s = _reader.Value;
            if (string.IsNullOrEmpty(s))
                return string.Empty;

            if (s[0] == '{')
            {
                if (s.Length > 1 && s[1] == '}')
                    s = s[2..];
                else
                    FailAttributeValue();
            }

            return s;
        }

        internal static CompositeFontInfo LoadXml(Stream fileStream)
        {
            CompositeFontParser parser = new(fileStream);
            return parser._compositeFontInfo;
        }


        private XmlReader CreateXmlReader(Stream fileStream)
        {
            XmlReaderSettings settings = new()
            {
                CloseInput = true,
                IgnoreComments = true,
                IgnoreWhitespace = false,
                ProhibitDtd = true
            };

            var baseReader = XmlReader.Create(fileStream, settings);

            return new XmlCompatibilityReader(baseReader, IsXmlNamespaceSupported);
        }


        private bool IsXmlNamespaceSupported(string xmlNamespace, out string newXmlNamespace)
        {
            newXmlNamespace = null;
            return xmlNamespace == CompositeFontNamespace ||
                   xmlNamespace == XamlNamespace ||
                   IsMappedNamespace(xmlNamespace);
        }

        private bool IsStartElement(string localName, string namespaceURI)
        {
            MoveToContent();
            return _reader.IsStartElement(localName, namespaceURI);
        }

        private XmlNodeType MoveToContent()
        {
            var contentNode = false;

            do
            {
                switch (_reader.NodeType)
                {
                    case XmlNodeType.CDATA:
                    case XmlNodeType.Element:
                    case XmlNodeType.EndElement:
                    case XmlNodeType.EntityReference:
                    case XmlNodeType.EndEntity:
                        contentNode = true;
                        break;
                }
            } while (!contentNode && _reader.Read());

            return _reader.NodeType;
        }


        private bool IsMappedNamespace(string xmlNamespace)
        {
            return _namespaceMap.ContainsKey(xmlNamespace);
        }

        private bool IsSystemNamespace(string xmlNamespace)
        {
            return xmlNamespace == "clr-namespace:System;assembly=mscorlib";
        }


        private void ParseFontFamilyCollectionElement()
        {
            var foundOsSection = false;


            while (_reader.Read())
                // Once we find a FontFamilyElement with the proper OS attribute, parse it
                if (Enum.TryParse(_reader.GetAttribute("OS"), out OperatingSystemVersion fontFamilyOsVersion)
                    && OSVersionHelper.IsOsVersionOrGreater(fontFamilyOsVersion))
                {
                    foundOsSection = true;
                    ParseFontFamilyElement();
                    return;
                }

            if (!foundOsSection)
                Fail(string.Format(
                    "No FontFamily element found in FontFamilyCollection that matches current OS or greater: {0}",
                    OSVersionHelper.GetOsVersion().ToString()));
        }

        private void ParseFontFamilyElement()
        {
            // Iterate over the attributes.
            if (_reader.MoveToFirstAttribute())
            {
                do
                {
                    // Process attributes in the composite font namespace
                    if (IsCompositeFontAttribute())
                    {
                        var name = _reader.LocalName;

                        if (name == BaselineAttribute)
                            _compositeFontInfo.Baseline = GetAttributeAsDouble();
                        else if (name == LineSpacingAttribute)
                            _compositeFontInfo.LineSpacing = GetAttributeAsDouble();
                        // DevDiv:1158540
                        // We have to ignore the newly added OS attribute since it is just
                        // used in FontFamilyElement selection, not for anything else.
                        else if (name != OsAttribute) FailUnknownAttribute();
                    }
                    else if (!IsIgnorableAttribute())
                    {
                        FailUnknownAttribute();
                    }
                } while (_reader.MoveToNextAttribute());

                _reader.MoveToElement();
            }

            // Empty element?
            if (_reader.IsEmptyElement)
            {
                VerifyCompositeFontInfo();
                _reader.Read();
                return;
            }

            // Advance past the start tag.
            _reader.Read();

            // Iterate over children.
            while (MoveToContent() != XmlNodeType.EndElement)
                if (_reader.NodeType == XmlNodeType.Element && _reader.NamespaceURI == CompositeFontNamespace)
                {
                    var isEmpty = _reader.IsEmptyElement;

                    // It's an element in the composite font namespace; branch depending on the name.
                    switch (_reader.LocalName)
                    {
                        case FamilyNamesPropertyElement:
                            VerifyNoAttributes();
                            _reader.Read();
                            if (!isEmpty)
                            {
                                // Process all child elements.
                                while (MoveToContent() == XmlNodeType.Element)
                                    if (_reader.LocalName == StringElement && IsSystemNamespace(_reader.NamespaceURI))
                                        // It's a System.String.
                                        ParseFamilyNameElement();
                                    else
                                        // Only System.String is valid in this context.
                                        FailUnknownElement();

                                // Advance past the </FontFamily.FamilyNames> end element, or throw
                                // an exception if we're not at an end element.
                                _reader.ReadEndElement();
                            }

                            break;

                        case FamilyTypefacesPropertyElement:
                            VerifyNoAttributes();
                            _reader.Read();
                            if (!isEmpty)
                            {
                                // Process child elements, of which the only one we recognize in this
                                // context is FamilyTypeface.
                                while (IsStartElement(FamilyTypefaceElement, CompositeFontNamespace))
                                    ParseFamilyTypefaceElement();

                                // Advance past the </FontFamily.FamilyTypefaces> end element, or throw
                                // an exception if we're not at an end element.
                                _reader.ReadEndElement();
                            }

                            break;

                        case FamilyMapsPropertyElement:
                            VerifyNoAttributes();
                            _reader.Read();
                            if (!isEmpty)
                            {
                                // Process child elements, of which the only one we recognize in this
                                // context is FontFamilyMap.
                                while (IsStartElement(FamilyMapElement, CompositeFontNamespace))
                                    ParseFamilyMapElement();

                                // Advance past the </FontFamily.FamilyTypefaces> end element, or throw
                                // an exception if we're not at an end element.
                                _reader.ReadEndElement();
                            }

                            break;

                        default:
                            // It's some other element.
                            FailUnknownElement();
                            break;
                    }
                }
                else
                {
                    // It's some other content besides an element in the composite font namespace; skip it.
                    _reader.Skip();
                }

            // We should now have read right up to the </FontFamily> end tag.
            VerifyCompositeFontInfo();
            _reader.ReadEndElement();
        }

        private void VerifyNoAttributes()
        {
            if (_reader.MoveToFirstAttribute())
            {
                do
                {
                    if (!IsIgnorableAttribute())
                        FailUnknownAttribute();
                } while (_reader.MoveToNextAttribute());

                _reader.MoveToElement();
            }
        }

        private void ParseFamilyNameElement()
        {
            XmlLanguage language = null;

            // Iterate over the attributes.
            if (_reader.MoveToFirstAttribute())
            {
                do
                {
                    if (_reader.NamespaceURI == XamlNamespace && _reader.LocalName == KeyAttribute)
                        language = GetAttributeAsXmlLanguage();
                    else if (!IsIgnorableAttribute()) FailUnknownAttribute();
                } while (_reader.MoveToNextAttribute());

                _reader.MoveToElement();
            }

            // XAML requires x:Key so we should, too.
            if (language == null) FailMissingAttribute(LanguageAttribute);

            // The family name is the element content.
            var familyName = _reader.ReadElementString();
            if (string.IsNullOrEmpty(familyName)) FailMissingAttribute(NameAttribute);

            _compositeFontInfo.FamilyNames.Add(language, familyName);
        }

        private void ParseFamilyTypefaceElement()
        {
            FamilyTypeface face = new();

            ParseFamilyTypefaceAttributes(face);

            if (_reader.IsEmptyElement)
            {
                _reader.Read();
            }
            else
            {
                _reader.Read();

                while (MoveToContent() != XmlNodeType.EndElement)
                    if (_reader.NodeType == XmlNodeType.Element && _reader.NamespaceURI == CompositeFontNamespace)
                    {
                        if (_reader.LocalName == DeviceFontCharacterMetricsPropertyElement)
                        {
                            VerifyNoAttributes();

                            if (_reader.IsEmptyElement)
                            {
                                _reader.Read();
                            }
                            else
                            {
                                _reader.Read();

                                // Process all child elements.
                                while (MoveToContent() == XmlNodeType.Element)
                                    if (_reader.LocalName == CharacterMetricsElement)
                                        ParseCharacterMetricsElement(face);
                                    else
                                        // Only CharacterMetricsElement is valid in this context.
                                        FailUnknownElement();

                                // Process the end element for the collection.
                                _reader.ReadEndElement();
                            }
                        }
                        else
                        {
                            FailUnknownElement();
                        }
                    }
                    else
                    {
                        _reader.Skip();
                    }

                _reader.ReadEndElement();
            }

            // Add the typeface.
            _compositeFontInfo.GetFamilyTypefaceList().Add(face);
        }

        private void ParseFamilyTypefaceAttributes(FamilyTypeface face)
        {
            // Iterate over the attributes.
            if (_reader.MoveToFirstAttribute())
            {
                do
                {
                    // Process attributes in the composite font namespace; ignore any others.
                    if (IsCompositeFontAttribute())
                    {
                        var name = _reader.LocalName;

                        if (name == StyleAttribute)
                        {
                            FontStyle fontStyle = new();
                            if (!FontStyles.FontStyleStringToKnownStyle(GetAttributeValue(),
                                    CultureInfo.InvariantCulture, ref fontStyle))
                                FailAttributeValue();

                            face.Style = fontStyle;
                        }
                        else if (name == WeightAttribute)
                        {
                            FontWeight fontWeight = new();
                            if (!FontWeights.FontWeightStringToKnownWeight(GetAttributeValue(),
                                    CultureInfo.InvariantCulture, ref fontWeight))
                                FailAttributeValue();

                            face.Weight = fontWeight;
                        }
                        else if (name == StretchAttribute)
                        {
                            FontStretch fontStretch = new();
                            if (!FontStretches.FontStretchStringToKnownStretch(GetAttributeValue(),
                                    CultureInfo.InvariantCulture, ref fontStretch))
                                FailAttributeValue();

                            face.Stretch = fontStretch;
                        }
                        else if (name == UnderlinePositionAttribute)
                        {
                            face.UnderlinePosition = GetAttributeAsDouble();
                        }
                        else if (name == UnderlineThicknessAttribute)
                        {
                            face.UnderlineThickness = GetAttributeAsDouble();
                        }
                        else if (name == StrikethroughPositionAttribute)
                        {
                            face.StrikethroughPosition = GetAttributeAsDouble();
                        }
                        else if (name == StrikethroughThicknessAttribute)
                        {
                            face.StrikethroughThickness = GetAttributeAsDouble();
                        }
                        else if (name == CapsHeightAttribute)
                        {
                            face.CapsHeight = GetAttributeAsDouble();
                        }
                        else if (name == XHeightAttribute)
                        {
                            face.XHeight = GetAttributeAsDouble();
                        }
                        else if (name == DeviceFontNameAttribute)
                        {
                            face.DeviceFontName = GetAttributeValue();
                        }
                        else
                        {
                            FailUnknownAttribute();
                        }
                    }
                    else if (!IsIgnorableAttribute())
                    {
                        FailUnknownAttribute();
                    }
                } while (_reader.MoveToNextAttribute());

                _reader.MoveToElement();
            }
        }

        private void ParseCharacterMetricsElement(FamilyTypeface face)
        {
            string key = null;
            string metrics = null;

            if (_reader.MoveToFirstAttribute())
            {
                do
                {
                    if (_reader.NamespaceURI == XamlNamespace && _reader.LocalName == KeyAttribute)
                        key = GetAttributeValue();
                    else if (IsCompositeFontAttribute() && _reader.LocalName == MetricsAttribute)
                        metrics = GetAttributeValue();
                    else if (!IsIgnorableAttribute()) FailUnknownAttribute();
                } while (_reader.MoveToNextAttribute());

                _reader.MoveToElement();
            }

            if (key == null)
                FailMissingAttribute(KeyAttribute);

            if (metrics == null)
                FailMissingAttribute(MetricsAttribute);

            face.DeviceFontCharacterMetrics.Add(
                CharacterMetricsDictionary.ConvertKey(key),
                new CharacterMetrics(metrics)
            );

            // There should be no child elements.
            ParseEmptyElement();
        }

        private void ParseFamilyMapElement()
        {
            FontFamilyMap fmap = new();

            // Parse the family map attributes.
            if (_reader.MoveToFirstAttribute())
            {
                do
                {
                    // Process attributes in the composite font namespace; ignore any others.
                    if (IsCompositeFontAttribute())
                    {
                        var name = _reader.LocalName;

                        if (name == UnicodeAttribute)
                            fmap.Unicode = GetAttributeValue();
                        else if (name == TargetAttribute)
                            fmap.Target = GetAttributeValue();
                        else if (name == ScaleAttribute)
                            fmap.Scale = GetAttributeAsDouble();
                        else if (name == LanguageAttribute)
                            fmap.Language = GetAttributeAsXmlLanguage();
                        else
                            FailUnknownAttribute();
                    }
                    else if (!IsIgnorableAttribute())
                    {
                        FailUnknownAttribute();
                    }
                } while (_reader.MoveToNextAttribute());

                _reader.MoveToElement();
            }

            _compositeFontInfo.FamilyMaps.Add(fmap);

            // There should be no child elements.
            ParseEmptyElement();
        }

        private void ParseEmptyElement()
        {
            if (_reader.IsEmptyElement)
            {
                _reader.Read();
                return;
            }

            _reader.Read();

            while (MoveToContent() != XmlNodeType.EndElement)
                if (_reader.NodeType == XmlNodeType.Element && _reader.NamespaceURI == CompositeFontNamespace)
                    FailUnknownElement();
                else
                    _reader.Skip();

            _reader.ReadEndElement();
        }

        private bool IsCompositeFontAttribute()
        {
            var ns = _reader.NamespaceURI;
            return string.IsNullOrEmpty(ns) || ns == CompositeFontNamespace;
        }

        private bool IsIgnorableAttribute()
        {
            var ns = _reader.NamespaceURI;
            return ns is XmlNamespace or XmlnsNamespace;
        }


        private void VerifyCompositeFontInfo()
        {
            if (_compositeFontInfo.FamilyMaps.Count == 0)
                Fail(SR.Format(SR.CompositeFontMissingElement, FamilyMapElement));

            if (_compositeFontInfo.FamilyNames.Count == 0)
                Fail(SR.Format(SR.CompositeFontMissingElement, StringElement));
        }

        private void FailNotWellFormed(Exception x)
        {
            throw new FileFormatException(new Uri(_reader.BaseURI, UriKind.RelativeOrAbsolute), x);
        }

        private void FailAttributeValue()
        {
            Fail(SR.Format(
                SR.CompositeFontAttributeValue1,
                _reader.LocalName));
        }

        private void FailAttributeValue(Exception x)
        {
            Fail(SR.Format(
                    SR.CompositeFontAttributeValue2,
                    _reader.LocalName,
                    x.Message),
                x);
        }

        private void FailUnknownElement()
        {
            Fail(SR.Format(
                SR.CompositeFontUnknownElement,
                _reader.LocalName,
                _reader.NamespaceURI));
        }

        private void FailUnknownAttribute()
        {
            Fail(SR.Format(
                SR.CompositeFontUnknownAttribute,
                _reader.LocalName,
                _reader.NamespaceURI));
        }

        private void FailMissingAttribute(string name)
        {
            Fail(SR.Format(SR.CompositeFontMissingAttribute, name));
        }

        private void Fail(string message)
        {
            Fail(message, null);
        }

        private void Fail(string message, Exception innerException)
        {
            var fileName = _reader.BaseURI;
            throw new FileFormatException(new Uri(fileName, UriKind.RelativeOrAbsolute), message, innerException);
        }
    }
}


namespace MS.Internal.TextFormatting
{
    internal static partial class Constants
    {
        public const double GreatestMutiplierOfEm = 100;
    }
}