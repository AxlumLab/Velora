// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
//  Contents:  Base definition of typeface metrics and properties.
//
//


using System.Windows.Markup;
using System.Windows.Media;

// for XmlLanguage


namespace MS.Internal.FontFace;

internal interface ITypefaceMetrics
{
    double XHeight { get; }


    double CapsHeight { get; }


    double UnderlinePosition { get; }


    double UnderlineThickness { get; }


    double StrikethroughPosition { get; }


    double StrikethroughThickness { get; }


    bool Symbol { get; }

    StyleSimulations StyleSimulations { get; }

    IDictionary<XmlLanguage, string> AdjustedFaceNames { get; }
}