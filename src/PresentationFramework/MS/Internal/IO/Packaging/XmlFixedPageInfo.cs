// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//              Implements a DOM-based subclass of the FixedPageInfo abstract class.
//              The class functions as an array of XmlGlyphRunInfo's in markup order.
//

using System.Xml;
using System;
using SR = System.Windows.SR;
// For ExceptionStringTable

// For DOM objects

namespace MS.Internal.IO.Packaging;

internal class XmlFixedPageInfo : FixedPageInfo
{
    private const string _fixedPageName = "FixedPage";
    private const string _glyphRunName = "Glyphs";

    private readonly XmlNode _pageNode;
    private XmlGlyphRunInfo[] _glyphRunList;
    private XmlNodeList _nodeList;

    internal XmlFixedPageInfo(XmlNode fixedPageNode)
    {
        _pageNode = fixedPageNode;
        Debug.Assert(_pageNode != null);
        if (_pageNode.LocalName != _fixedPageName || _pageNode.NamespaceURI != ElementTableKey.FixedMarkupNamespace)
            throw new ArgumentException(SR.Format(SR.UnexpectedXmlNodeInXmlFixedPageInfoConstructor,
                _pageNode.NamespaceURI, _pageNode.LocalName,
                ElementTableKey.FixedMarkupNamespace, _fixedPageName));
    }


    internal override int GlyphRunCount => GlyphRunList.Length;


    private XmlGlyphRunInfo[] GlyphRunList
    {
        get
        {
            _glyphRunList ??= new XmlGlyphRunInfo[NodeList.Count];
            return _glyphRunList;
        }
    }

    private XmlNodeList NodeList
    {
        get
        {
            if (_nodeList == null)
            {
                var glyphRunQuery =
                    $".//*[namespace-uri()='{ElementTableKey.FixedMarkupNamespace}' and local-name()='{_glyphRunName}']";
                _nodeList = _pageNode.SelectNodes(glyphRunQuery);
            }

            return _nodeList;
        }
    }


    internal override GlyphRunInfo GlyphRunAtPosition(int position)
    {
        if (position < 0 || position >= GlyphRunList.Length) return null;
        if (GlyphRunList[position] == null) GlyphRunList[position] = new XmlGlyphRunInfo(NodeList[position]);
        return GlyphRunList[position];
    }
}