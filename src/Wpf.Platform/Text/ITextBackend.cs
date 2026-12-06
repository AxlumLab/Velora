namespace Wpf.Platform.Text;

public readonly record struct FontFaceId(ulong Value);

public enum FontStyleKind : uint
{
    Normal = 0,
    Italic = 1,
    Oblique = 2
}

public readonly record struct FontRequest(
    string FamilyName,
    ushort Weight = 400,
    FontStyleKind Style = FontStyleKind.Normal);

public readonly record struct FontMetrics(
    float Ascent,
    float Descent,
    float LineGap,
    float CapHeight,
    float XHeight,
    ushort UnitsPerEm);

public readonly record struct PositionedGlyph(
    uint GlyphId,
    float AdvanceX,
    float OffsetX,
    float OffsetY);

public readonly record struct GlyphRunDesc(
    FontFaceId FontFace,
    float FontSize,
    float OriginX,
    float OriginY,
    ReadOnlyMemory<PositionedGlyph> Glyphs);

public readonly record struct ShapedTextRun(
    FontFaceId FontFace,
    PositionedGlyph[] Glyphs);

public interface ITextBackend
{
    FontFaceId ResolveFont(in FontRequest request);
    void ReleaseFont(FontFaceId fontFace);
    FontMetrics GetFontMetrics(FontFaceId fontFace);
    PositionedGlyph[] ShapeText(FontFaceId fontFace, float fontSize, ReadOnlySpan<char> text);

    ShapedTextRun[] ShapeTextRuns(FontFaceId primaryFontFace, float fontSize, ReadOnlySpan<char> text)
    {
        return text.IsEmpty ? [] : [new ShapedTextRun(primaryFontFace, ShapeText(primaryFontFace, fontSize, text))];
    }
}