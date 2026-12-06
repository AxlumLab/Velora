// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of shapeable text object collector
//
//


using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Shaping;
using MS.Internal.Text.TextInterface;

namespace MS.Internal.TextFormatting;

internal interface IShapeableTextCollector
{
    void Add(
        IList<TextShapeableSymbols> shapeableList,
        CharacterBufferRange characterBufferRange,
        TextRunProperties textRunProperties,
        ItemProps textItem,
        ShapeTypeface shapeTypeface,
        double emScale,
        bool nullShape,
        TextFormattingMode textFormattingMode
    );
}