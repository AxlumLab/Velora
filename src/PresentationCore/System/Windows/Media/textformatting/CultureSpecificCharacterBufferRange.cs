// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: CultureSpecificCharacterBufferRange class
//

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

public class CultureSpecificCharacterBufferRange
{
    public CultureSpecificCharacterBufferRange(CultureInfo culture, CharacterBufferRange characterBufferRange)
    {
        CultureInfo = culture;
        CharacterBufferRange = characterBufferRange;
    }

    public CultureInfo CultureInfo { get; }

    public CharacterBufferRange CharacterBufferRange { get; }
}