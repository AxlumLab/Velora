// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Marker properties. 
//


using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal sealed class MarkerProperties
{
    private readonly int _index;

    private readonly double _offset;

    private readonly TextMarkerStyle _style;

    internal MarkerProperties(List list, int index)
    {
        _offset = list.MarkerOffset;
        // Negative value for offset because it is required by TextFormatter line box model.
        // If offset is NaN - default value - set it as 0.5 * line height
        if (double.IsNaN(_offset))
        {
            // Obtain list's line height to set defualt marker offsert
            var lineHeight = DynamicPropertyReader.GetLineHeightValue(list);
            _offset = -0.5 * lineHeight;
        }
        else
        {
            _offset = -_offset;
        }

        _style = list.MarkerStyle;
        _index = index;
    }

    internal TextMarkerProperties GetTextMarkerProperties(TextParagraphProperties textParaProps)
    {
        return new TextSimpleMarkerProperties(_style, _offset, _index, textParaProps);
    }
}