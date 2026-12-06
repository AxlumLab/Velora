// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//              Given a DOM node for a fixed page, enumerates its text content.
//

using System.Xml;

namespace MS.Internal.IO.Packaging
{
    internal class FixedPageContentExtractor
    {

        internal FixedPageContentExtractor(XmlNode fixedPage)
        {
            _fixedPageInfo = new XmlFixedPageInfo(fixedPage);
            _nextGlyphRun = 0;
        }


        internal string NextGlyphContent(out bool inline, out uint lcid)
        {
            // Right now, we use the simplest possible heuristic for
            // spacing glyph runs: All pairs of adjacent glyph runs are assumed
            // to be separated by a word break.
            inline = false;
            lcid = 0;

            // End of page?
            if (_nextGlyphRun >= _fixedPageInfo.GlyphRunCount)
            {
                return null;
            }

            // Retrieve inline, lcid and return value from the next glyph run info.
            GlyphRunInfo glyphRunInfo = _fixedPageInfo.GlyphRunAtPosition(_nextGlyphRun);
            lcid = glyphRunInfo.LanguageID;

            // Point to the next glyph run for the next call and return.
            ++_nextGlyphRun;
            return glyphRunInfo.UnicodeString;
        }


        internal bool AtEndOfPage
        {
            get
            {
                return _nextGlyphRun >= _fixedPageInfo.GlyphRunCount;
            }
        }

 
        private XmlFixedPageInfo _fixedPageInfo;
        private int _nextGlyphRun;
    }
}
