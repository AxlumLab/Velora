// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//              Implements a DOM-based subclass of the FixedPageInfo abstract class.
//              The class functions as an array of XmlGlyphRunInfo's in markup order.
//

using System.Globalization;
using System.Windows.Markup;
using System.Xml;
// For DOM objects
// For CultureInfo
// For ExceptionStringTable
using WindowsPoint = System.Windows.Point; // For Windows.Point (as distinct from System.Drawing.Point)
using System;
using SR = System.Windows.SR;

// For XmlLanguage

namespace MS.Internal.IO.Packaging;

internal class XmlGlyphRunInfo : GlyphRunInfo
{
    private const string _glyphRunName = "Glyphs";
    private const string _xmlLangAttribute = "xml:lang";
    private const string _unicodeStringAttribute = "UnicodeString";

    // The undetermined language string can be "und" or "UND". We always convert strings
    // to uppercase for case-insensitive comparison, so we store an uppercase version here.
    private const string _undeterminedLanguageStringUpper = "UND";

    private readonly XmlElement _glyphsNode;
    private uint? _languageID;
    private string _unicodeString;

    internal XmlGlyphRunInfo(XmlNode glyphsNode)
    {
        _glyphsNode = glyphsNode as XmlElement;
        // Assert that XmlFixedPageInfo (only caller) has correctly identified glyph runs
        // prior to invoking this constructor.
        Debug.Assert(_glyphsNode != null
                     && string.Equals(_glyphsNode.LocalName, _glyphRunName, StringComparison.Ordinal)
                     && string.Equals(_glyphsNode.NamespaceURI, ElementTableKey.FixedMarkupNamespace,
                         StringComparison.Ordinal));
    }


    internal override WindowsPoint StartPosition => throw new NotSupportedException(SR.XmlGlyphRunInfoIsNonGraphic);

    internal override WindowsPoint EndPosition => throw new NotSupportedException(SR.XmlGlyphRunInfoIsNonGraphic);


    internal override double WidthEmFontSize => throw new NotSupportedException(SR.XmlGlyphRunInfoIsNonGraphic);

    internal override double HeightEmFontSize => throw new NotSupportedException(SR.XmlGlyphRunInfoIsNonGraphic);

    internal override bool GlyphsHaveSidewaysOrientation =>
        throw new NotSupportedException(SR.XmlGlyphRunInfoIsNonGraphic);

    internal override int BidiLevel => throw new NotSupportedException(SR.XmlGlyphRunInfoIsNonGraphic);

    internal override uint LanguageID
    {
        get
        {
            if (_languageID == null)
            {
                for (var currentNode = _glyphsNode;
                     currentNode != null && _languageID == null;
                     currentNode = currentNode.ParentNode as XmlElement)
                {
                    var languageString = currentNode.GetAttribute(_xmlLangAttribute);
                    if (languageString != null && languageString.Length > 0)
                    {
                        // We need to handle languageString "und" specially. 
                        // we should set language ID to zero. 
                        // That's what the Indexing Search team told us to do.
                        // There's no CultureInfo for "und". 
                        // CultureInfo("und") will cause an error.
                        if (string.Equals(languageString.ToUpperInvariant(), _undeterminedLanguageStringUpper,
                                StringComparison.Ordinal))
                        {
                            _languageID = 0;
                        }
                        else
                        {
                            // Here we use XmlLanguage class to help us get the most 
                            // compatible culture from the languageString.
                            //
                            // In the case that languageString and its variants do not match 
                            // any known language string in the table, we will get InvariantCulture
                            // from GetCompatibleCulture().
                            // 
                            // In the case that languageString is invalid (e.g. non-ascii string),
                            // the GetLanguage() method will throw an exception and we will give 
                            // up filtering this part.
                            var lang = XmlLanguage.GetLanguage(languageString);
                            var cultureInfo = lang.GetCompatibleCulture();
                            _languageID = checked((uint)cultureInfo.LCID);
                        }
                    }
                }

                // If we cannot set the language ID in the previous logic, that means the 
                // language string is missing and we should default the culture to be 
                // InvariantCulture.
                // Note: XamlFilter.GetCurrentLcid is a private method that also has
                // similar logic and will default to CultureInfo.InvariantCulture.LCID
                // CultureInfo.InvariantCulture will never be null
                _languageID ??= checked((uint)CultureInfo.InvariantCulture.LCID);
            }

            // Cast Nullable<> into value type.
            return (uint)_languageID;
        }
    }

    internal override string UnicodeString
    {
        get
        {
            _unicodeString ??= _glyphsNode.GetAttribute(_unicodeStringAttribute);
            return _unicodeString;
        }
    }
}