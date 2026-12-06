// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Text line formatter. 
//


using System.Globalization;
using System.Windows.Controls;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal sealed class SimpleLine : Line
{
    private readonly string _content;

    private readonly TextRunProperties _textProps;


    internal SimpleLine(TextBlock owner, string content, TextRunProperties textProps) : base(owner)
    {
        Debug.Assert(content != null);
        _content = content;
        _textProps = textProps;
    }


    public override TextRun GetTextRun(int dcp)
    {
        Debug.Assert(dcp >= 0, "Character index must be non-negative.");

        TextRun run;

        // There is only one run of text.
        if (dcp < _content.Length)
            // LineLayout may ask for dcp != 0. This case may only happen during partial 
            // validation of TextRunCache.
            // Example:
            //  1) TextRunCache and LineMetrics array were created during measure process.
            //  2) Before OnRender is called somebody invalidates render only property.
            //     This invalidates TextRunCache.
            //  3) Before OnRender is called InputHitTest is invoked. Because LineMetrics
            //     array is valid, we don't have to recreate all lines. There is only
            //     need to recreate the N-th line (line that has been hit).
            //     During line recreation LineLayout will not refetch all runs from the 
            //     beginning of TextBlock control - it will ask for the run at the beginning 
            //     of the current line.
            // For this reason set 'offsetToFirstChar' to 'dcp' value.
            run = new TextCharacters(_content, dcp, _content.Length - dcp, _textProps);
        else
            run = new TextEndOfParagraph(_syntheticCharacterLength);

        run.Properties?.PixelsPerDip = PixelsPerDip;

        return run;
    }

    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int dcp)
    {
        Debug.Assert(dcp >= 0, "Character index must be non-negative.");

        var charString = CharacterBufferRange.Empty;
        CultureInfo culture = null;

        if (dcp > 0)
        {
            charString = new CharacterBufferRange(
                _content,
                0,
                Math.Min(dcp, _content.Length)
            );
            culture = _textProps.CultureInfo;
        }

        return new TextSpan<CultureSpecificCharacterBufferRange>(
            dcp,
            new CultureSpecificCharacterBufferRange(culture, charString)
        );
    }


    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
        int textSourceCharacterIndex
    )
    {
        return textSourceCharacterIndex;
    }
}