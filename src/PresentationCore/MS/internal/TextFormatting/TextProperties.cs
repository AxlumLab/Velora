// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Properties of text, text line and paragraph
//
//


using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class ParaProp
{
    private readonly TextParagraphProperties _paragraphProperties;

    private readonly StatusFlags _statusFlags;

    internal ParaProp(
        TextFormatterImp formatter,
        TextParagraphProperties paragraphProperties,
        bool optimalBreak
    )
    {
        _paragraphProperties = paragraphProperties;

        EmSize = TextFormatterImp.RealToIdeal(paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize);
        Indent = TextFormatterImp.RealToIdeal(paragraphProperties.Indent);
        ParagraphIndent = TextFormatterImp.RealToIdeal(paragraphProperties.ParagraphIndent);
        LineHeight = TextFormatterImp.RealToIdeal(paragraphProperties.LineHeight);

        if (_paragraphProperties.FlowDirection == FlowDirection.RightToLeft) _statusFlags |= StatusFlags.Rtl;

        if (optimalBreak) _statusFlags |= StatusFlags.OptimalBreak;
    }

    internal bool RightToLeft => (_statusFlags & StatusFlags.Rtl) != 0;

    internal bool OptimalBreak => (_statusFlags & StatusFlags.OptimalBreak) != 0;

    internal bool FirstLineInParagraph => _paragraphProperties.FirstLineInParagraph;

    internal bool AlwaysCollapsible => _paragraphProperties.AlwaysCollapsible;

    internal int Indent { get; }

    internal int ParagraphIndent { get; }

    internal double DefaultIncrementalTab => _paragraphProperties.DefaultIncrementalTab;

    internal IList<TextTabProperties> Tabs => _paragraphProperties.Tabs;

    internal TextAlignment Align => _paragraphProperties.TextAlignment;

    internal bool Justify => _paragraphProperties.TextAlignment == TextAlignment.Justify;

    internal bool EmergencyWrap => _paragraphProperties.TextWrapping == TextWrapping.Wrap;

    internal bool Wrap => _paragraphProperties.TextWrapping == TextWrapping.WrapWithOverflow || EmergencyWrap;

    internal Typeface DefaultTypeface => _paragraphProperties.DefaultTextRunProperties.Typeface;

    internal int EmSize { get; }

    internal int LineHeight { get; }

    internal TextMarkerProperties TextMarkerProperties => _paragraphProperties.TextMarkerProperties;

    internal TextLexicalService Hyphenator => _paragraphProperties.Hyphenator;

    internal TextDecorationCollection TextDecorations => _paragraphProperties.TextDecorations;

    internal Brush DefaultTextDecorationsBrush => _paragraphProperties.DefaultTextRunProperties.ForegroundBrush;


    [Flags]
    private enum StatusFlags
    {
        Rtl = 0x00000001, // right-to-left reading
        OptimalBreak = 0x00000002 // produce optimal break
    }
}

internal sealed class TextRunInfo
{
    private readonly ushort _runFlags;
    private CharacterBufferRange _charBufferRange;
    private TextRunProperties _properties;

    internal TextRunInfo(
        CharacterBufferRange charBufferRange,
        int textRunLength,
        int offsetToFirstCp,
        TextRun textRun,
        Plsrun lsRunType,
        ushort charFlags,
        CultureInfo digitCulture,
        bool contextualSubstitution,
        bool symbolTypeface,
        TextModifierScope modifierScope
    )
    {
        _charBufferRange = charBufferRange;
        Length = textRunLength;
        OffsetToFirstCp = offsetToFirstCp;
        TextRun = textRun;
        Plsrun = lsRunType;
        CharacterAttributeFlags = charFlags;
        DigitCulture = digitCulture;
        _runFlags = 0;
        TextModifierScope = modifierScope;

        if (contextualSubstitution) _runFlags |= (ushort)RunFlags.ContextualSubstitution;

        if (symbolTypeface) _runFlags |= (ushort)RunFlags.IsSymbol;
    }


    internal TextRun TextRun { get; }

    internal TextRunProperties Properties
    {
        get
        {
            // The non-null value is cached 
            if (_properties == null)
            {
                if (TextModifierScope != null)
                    _properties = TextModifierScope.ModifyProperties(TextRun.Properties);
                else
                    _properties = TextRun.Properties;
            }

            return _properties;
        }
    }

    internal CharacterBuffer CharacterBuffer => _charBufferRange.CharacterBuffer;


    internal int OffsetToFirstChar => _charBufferRange.OffsetToFirstChar;


    internal int OffsetToFirstCp { get; }


    internal int StringLength
    {
        get => _charBufferRange.Length;
        set => _charBufferRange = new CharacterBufferRange(_charBufferRange.CharacterBufferReference, value);
    }


    internal int Length { get; set; }


    internal ushort CharacterAttributeFlags { get; set; }


    internal CultureInfo DigitCulture { get; }


    internal bool ContextualSubstitution => (_runFlags & (ushort)RunFlags.ContextualSubstitution) != 0;


    internal bool IsSymbol => (_runFlags & (ushort)RunFlags.IsSymbol) != 0;


    internal Plsrun Plsrun { get; }


    internal bool IsEndOfLine => TextRun is TextEndOfLine;

    internal TextModifierScope TextModifierScope { get; }


    internal int GetRoughWidth(double realToIdeal)
    {
        var properties = TextRun.Properties;

        if (properties != null)
            // estimate rough width of each character in a run being 75% of Em.
            return (int)Math.Round(properties.FontRenderingEmSize * 0.75 * Length * realToIdeal);
        return 0;
    }


    internal static Plsrun GetRunType(TextRun textRun)
    {
        if (textRun is ITextSymbols or TextShapeableSymbols)
            return Plsrun.Text;

        if (textRun is TextEmbeddedObject)
            return Plsrun.InlineObject;

        if (textRun is TextEndOfParagraph)
            return Plsrun.ParaBreak;

        if (textRun is TextEndOfLine)
            return Plsrun.LineBreak;

        // Other text run type are all considered hidden by LS
        return Plsrun.Hidden;
    }


    [Flags]
    private enum RunFlags
    {
        ContextualSubstitution = 0x0001,
        IsSymbol = 0x0002
    }
}