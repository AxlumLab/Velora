// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Runtime.CompilerServices;
using Wpf.Platform;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;

namespace System.Windows.Media.Velora;

public sealed class VeloraTextLine
{
    internal VeloraTextLine(
        int startIndex,
        int length,
        string text,
        double width,
        double height,
        double topY,
        double baselineY,
        double offsetX,
        ShapedTextRun[] runs,
        PositionedGlyph[] glyphs,
        double[] charOffsets)
    {
        StartIndex = startIndex;
        Length = length;
        Text = text;
        Width = width;
        Height = height;
        TopY = topY;
        BaselineY = baselineY;
        OffsetX = offsetX;
        Runs = runs;
        Glyphs = glyphs;
        CharOffsets = charOffsets;
    }

    public int StartIndex { get; }
    public int Length { get; }
    public int EndIndex => StartIndex + Length;
    public string Text { get; }
    public double Width { get; }
    public double Height { get; }
    public double TopY { get; }
    public double BaselineY { get; }
    public double OffsetX { get; internal set; }
    public IReadOnlyList<ShapedTextRun> Runs { get; }
    public PositionedGlyph[] Glyphs { get; }
    public double[] CharOffsets { get; }
}

public sealed class VeloraTextLayout
{
    private const double CaretWidth = 1.5;

    // Reuse FontFaceId per (backend, family, weight, style) so layouts do not leak native font handles.
    private static readonly ConditionalWeakTable<ITextBackend, Dictionary<FontRequest, (FontFaceId, FontMetrics)>>
        s_fontCache = new();

    private readonly Rect[] _caretPositions;

    private readonly GlyphTypeface _glyphTypeface;
    private readonly VeloraTextLine[] _lines;
    private readonly Dictionary<ulong, GlyphTypeface> _runGlyphTypefaces = new();

    public VeloraTextLayout(
        string? text,
        Typeface? typeface,
        double fontSize,
        double maxWidth = double.PositiveInfinity,
        TextWrapping wrapping = TextWrapping.NoWrap,
        TextAlignment alignment = TextAlignment.Left,
        double lineHeightOverride = 0,
        ITextBackend? textBackend = null)
    {
        Text = text ?? string.Empty;
        FontSize = fontSize > 0 ? fontSize : 12.0;
        MaxWidth = maxWidth;
        Wrapping = wrapping;
        Alignment = alignment;

        typeface ??= new Typeface("sans-serif");

        var activeBackend = textBackend ?? (WpfPlatform.IsInitialized ? WpfPlatform.Current.Text : null);
        FontFaceId faceId = default;
        FontMetrics fontMetrics;

        if (textBackend is not null)
        {
            var family = typeface.FontFamily?.Source;
            if (string.IsNullOrWhiteSpace(family)) family = "sans-serif";

            var styleKind = typeface.Style == FontStyles.Italic
                ? FontStyleKind.Italic
                : typeface.Style == FontStyles.Oblique
                    ? FontStyleKind.Oblique
                    : FontStyleKind.Normal;

            var request = new FontRequest(
                family,
                checked((ushort)typeface.Weight.ToOpenTypeWeight()),
                styleKind);
            (faceId, fontMetrics) = ResolveFontCached(textBackend, request);
            _glyphTypeface = new GlyphTypeface(faceId, fontMetrics);
        }
        else if (WpfPlatform.IsInitialized)
        {
            var resolved = typeface.VeloraResolveGlyphTypeface();
            if (resolved is not null)
            {
                _glyphTypeface = resolved;
                faceId = _glyphTypeface.VeloraFontFaceId;
                fontMetrics = _glyphTypeface.VeloraFontMetrics;
            }
            else
            {
                fontMetrics = CreateFallbackMetrics(FontSize);
                _glyphTypeface = new GlyphTypeface(default, fontMetrics);
            }
        }
        else
        {
            fontMetrics = CreateFallbackMetrics(FontSize);
            _glyphTypeface = new GlyphTypeface(default, fontMetrics);
        }

        FontFace = faceId;
        Metrics = fontMetrics;
        if (faceId.Value != 0) _runGlyphTypefaces[faceId.Value] = _glyphTypeface;

        ComputeVerticalMetrics(fontMetrics, FontSize, lineHeightOverride, out var ascent, out var descent,
            out var lineHeight);
        Ascent = ascent;
        Descent = descent;
        LineHeight = lineHeight;

        var paragraphs = SplitParagraphs(Text);
        var linesList = new List<VeloraTextLine>(paragraphs.Count);
        double currentTopY = 0;
        double maxLineWidth = 0;

        for (var p = 0; p < paragraphs.Count; p++)
        {
            var (paraStart, paraLength) = paragraphs[p];
            if (paraLength == 0)
            {
                linesList.Add(new VeloraTextLine(
                    paraStart,
                    0,
                    string.Empty,
                    0,
                    lineHeight,
                    currentTopY,
                    currentTopY + ascent,
                    0,
                    [],
                    [],
                    [0]));
                currentTopY += lineHeight;
                continue;
            }

            var paraText = Text.Substring(paraStart, paraLength);
            var paraRuns = ShapeSegmentRuns(activeBackend, faceId, (float)FontSize, paraText);
            var paraGlyphs = FlattenRuns(paraRuns);
            var paraCharOffsets = BuildCharOffsets(paraText, paraGlyphs, FontSize);

            var canWrap = wrapping != TextWrapping.NoWrap && !double.IsPositiveInfinity(maxWidth);
            var paraWidth = paraCharOffsets[paraLength];

            if (!canWrap || paraWidth <= maxWidth)
            {
                linesList.Add(new VeloraTextLine(
                    paraStart,
                    paraLength,
                    paraText,
                    paraWidth,
                    lineHeight,
                    currentTopY,
                    currentTopY + ascent,
                    0,
                    paraRuns,
                    paraGlyphs,
                    paraCharOffsets));
                if (paraWidth > maxLineWidth) maxLineWidth = paraWidth;
                currentTopY += lineHeight;
                continue;
            }

            var wrapLimit = Math.Max(1.0, maxWidth);
            var pos = 0;
            while (pos < paraLength)
            {
                var startX = paraCharOffsets[pos];
                var fitEnd = pos + 1;
                while (fitEnd < paraLength && paraCharOffsets[fitEnd + 1] - startX <= wrapLimit + 1e-4) fitEnd++;

                int nextPos;
                int renderEnd;
                if (fitEnd >= paraLength)
                {
                    renderEnd = paraLength;
                    nextPos = paraLength;
                }
                else if (char.IsWhiteSpace(paraText[fitEnd]))
                {
                    renderEnd = fitEnd;
                    nextPos = fitEnd + 1;
                }
                else
                {
                    FindBreakPoint(paraText, pos, fitEnd, wrapping, out renderEnd, out nextPos);
                }

                var subLength = Math.Max(0, renderEnd - pos);
                var subText = subLength > 0 ? paraText.Substring(pos, subLength) : string.Empty;
                var subRuns = subLength > 0
                    ? ShapeSegmentRuns(activeBackend, faceId, (float)FontSize, subText)
                    : [];
                var subGlyphs = FlattenRuns(subRuns);
                var subOffsets = BuildCharOffsets(subText, subGlyphs, FontSize);
                var subWidth = subOffsets[subLength];

                linesList.Add(new VeloraTextLine(
                    paraStart + pos,
                    subLength,
                    subText,
                    subWidth,
                    lineHeight,
                    currentTopY,
                    currentTopY + ascent,
                    0,
                    subRuns,
                    subGlyphs,
                    subOffsets));

                if (subWidth > maxLineWidth) maxLineWidth = subWidth;

                currentTopY += lineHeight;
                pos = Math.Max(pos + 1, nextPos);
            }
        }

        _lines = [.. linesList];

        var refWidth = !double.IsPositiveInfinity(maxWidth) && maxWidth > 0
            ? Math.Max(maxWidth, maxLineWidth)
            : maxLineWidth;

        if (alignment != TextAlignment.Left)
            for (var i = 0; i < _lines.Length; i++)
            {
                var delta = Math.Max(0, refWidth - _lines[i].Width);
                _lines[i].OffsetX = alignment == TextAlignment.Center ? delta * 0.5 : delta;
            }

        var totalHeight = _lines.Length * lineHeight;
        Bounds = new Rect(0, 0, maxLineWidth, totalHeight);
        _caretPositions = BuildCaretPositions(Text.Length, _lines, lineHeight);
    }

    public VeloraTextLayout(
        string? text,
        string? fontFamily,
        double fontSize,
        double maxWidth = double.PositiveInfinity,
        TextWrapping wrapping = TextWrapping.NoWrap,
        TextAlignment alignment = TextAlignment.Left,
        double lineHeightOverride = 0,
        ITextBackend? textBackend = null)
        : this(
            text,
            new Typeface(string.IsNullOrWhiteSpace(fontFamily) ? "sans-serif" : fontFamily),
            fontSize,
            maxWidth,
            wrapping,
            alignment,
            lineHeightOverride,
            textBackend)
    {
    }

    public string Text { get; }
    public double FontSize { get; }
    public double MaxWidth { get; }
    public TextWrapping Wrapping { get; }
    public TextAlignment Alignment { get; }
    public FontFaceId FontFace { get; }
    public FontMetrics Metrics { get; }
    public double Ascent { get; }
    public double Descent { get; }
    public double LineHeight { get; }
    public Rect Bounds { get; }
    public IReadOnlyList<VeloraTextLine> Lines => _lines;
    public IReadOnlyList<Rect> CaretPositions => _caretPositions;

    private static (FontFaceId, FontMetrics) ResolveFontCached(ITextBackend backend, FontRequest request)
    {
        var table = s_fontCache.GetValue(backend, _ => new Dictionary<FontRequest, (FontFaceId, FontMetrics)>());
        lock (table)
        {
            if (!table.TryGetValue(request, out var entry))
            {
                var id = backend.ResolveFont(request);
                entry = (id, backend.GetFontMetrics(id));
                table[request] = entry;
            }

            return entry;
        }
    }

    public Rect GetCaretRect(int charIndex)
    {
        var clamped = Math.Clamp(charIndex, 0, _caretPositions.Length - 1);
        return _caretPositions[clamped];
    }

    public int HitTestPoint(Point pt)
    {
        if (_lines.Length == 0 || Text.Length == 0) return 0;

        int lineIndex;
        if (pt.Y <= 0)
            lineIndex = 0;
        else if (pt.Y >= Bounds.Height)
            lineIndex = _lines.Length - 1;
        else
            lineIndex = Math.Clamp((int)(pt.Y / Math.Max(1.0, LineHeight)), 0, _lines.Length - 1);

        var line = _lines[lineIndex];
        var localX = pt.X - line.OffsetX;
        if (line.Length == 0 || localX <= 0) return line.StartIndex;

        if (localX >= line.CharOffsets[line.Length]) return line.EndIndex;

        for (var i = 0; i < line.Length; i++)
        {
            var mid = (line.CharOffsets[i] + line.CharOffsets[i + 1]) * 0.5;
            if (localX < mid) return line.StartIndex + i;
        }

        return line.EndIndex;
    }

    public void Render(IDisplayListBuilder builder, Point origin, PaintDesc paint)
    {
        ArgumentNullException.ThrowIfNull(builder);

        for (var i = 0; i < _lines.Length; i++)
        {
            var line = _lines[i];
            if (line.Runs.Count == 0) continue;

            var runX = origin.X + line.OffsetX;
            var baselineY = (float)(origin.Y + line.BaselineY);
            for (var r = 0; r < line.Runs.Count; r++)
            {
                var run = line.Runs[r];
                if (run.Glyphs.Length == 0) continue;

                var desc = new GlyphRunDesc(
                    run.FontFace,
                    (float)FontSize,
                    (float)runX,
                    baselineY,
                    run.Glyphs);
                builder.DrawGlyphRun(desc, paint);

                for (var g = 0; g < run.Glyphs.Length; g++) runX += Math.Max(0, run.Glyphs[g].AdvanceX);
            }
        }
    }

    public void Render(DrawingContext ctx, Point origin, Brush foreground)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        for (var i = 0; i < _lines.Length; i++)
        {
            var line = _lines[i];
            if (line.Runs.Count == 0) continue;

            var runX = origin.X + line.OffsetX;
            var baselineY = origin.Y + line.BaselineY;

            for (var r = 0; r < line.Runs.Count; r++)
            {
                var run = line.Runs[r];
                if (run.Glyphs.Length == 0) continue;

                var glyphs = run.Glyphs;
                var indices = new ushort[glyphs.Length];
                var advances = new double[glyphs.Length];
                var offsets = new Point[glyphs.Length];
                double runAdvance = 0;

                for (var g = 0; g < glyphs.Length; g++)
                {
                    var pg = glyphs[g];
                    indices[g] = (ushort)Math.Min(pg.GlyphId, ushort.MaxValue);
                    double adv = Math.Max(0, pg.AdvanceX);
                    advances[g] = adv;
                    offsets[g] = new Point(pg.OffsetX, pg.OffsetY);
                    runAdvance += adv;
                }

                var runTypeface = ResolveRunGlyphTypeface(run.FontFace);
                var baselineOrigin = new Point(runX, baselineY);
                var glyphRun = new GlyphRun(
                    runTypeface,
                    0,
                    false,
                    FontSize,
                    1.0f,
                    indices,
                    baselineOrigin,
                    advances,
                    offsets,
                    null,
                    null,
                    null,
                    null,
                    null)
                {
                    VeloraFontFaceId = run.FontFace,
                    VeloraPositionedGlyphs = glyphs
                };

                ctx.DrawGlyphRun(foreground, glyphRun);
                runX += runAdvance;
            }
        }
    }

    private GlyphTypeface ResolveRunGlyphTypeface(FontFaceId runFaceId)
    {
        if (runFaceId.Value == 0 || runFaceId == FontFace) return _glyphTypeface;

        if (_runGlyphTypefaces.TryGetValue(runFaceId.Value, out var existing)) return existing;

        var gt = new GlyphTypeface(runFaceId, Metrics);
        _runGlyphTypefaces[runFaceId.Value] = gt;
        return gt;
    }

    private static void FindBreakPoint(
        string paraText,
        int pos,
        int fitEnd,
        TextWrapping wrapping,
        out int renderEnd,
        out int nextPos)
    {
        for (var k = fitEnd; k > pos; k--)
        {
            if (char.IsWhiteSpace(paraText[k - 1]))
            {
                renderEnd = k - 1;
                while (renderEnd > pos && char.IsWhiteSpace(paraText[renderEnd - 1])) renderEnd--;
                nextPos = k;
                return;
            }

            // Allow breaking between/around CJK ideographs and Kana/Hangul characters.
            if (k < paraText.Length &&
                (IsCjkCodePoint(paraText[k - 1]) || IsCjkCodePoint(paraText[k])) &&
                !IsForbiddenLineStartPunctuation(paraText[k]))
            {
                renderEnd = k;
                nextPos = k;
                return;
            }
        }

        if (wrapping == TextWrapping.WrapWithOverflow)
        {
            var scan = fitEnd;
            while (scan < paraText.Length && !char.IsWhiteSpace(paraText[scan]) &&
                   !IsCjkCodePoint(paraText[scan])) scan++;
            renderEnd = scan;
            nextPos = scan;
            while (nextPos < paraText.Length && char.IsWhiteSpace(paraText[nextPos])) nextPos++;
            return;
        }

        renderEnd = fitEnd;
        nextPos = fitEnd;
    }

    private static bool IsCjkCodePoint(char ch)
    {
        return ch is >= '\u4E00' and <= '\u9FFF'
            or >= '\u3400' and <= '\u4DBF'
            or >= '\uF900' and <= '\uFAFF'
            or >= '\u3000' and <= '\u303F'
            or >= '\u3040' and <= '\u309F'
            or >= '\u30A0' and <= '\u30FF'
            or >= '\uFF00' and <= '\uFFEF'
            or >= '\uAC00' and <= '\uD7AF';
    }

    private static bool IsForbiddenLineStartPunctuation(char ch)
    {
        return ch is '，' or '。' or '！' or '？' or '、' or '；' or '：'
            or '）' or '】' or '》' or '”' or '’' or ',' or '.' or '!' or '?' or ';' or ':';
    }

    private static FontMetrics CreateFallbackMetrics(double fontSize)
    {
        return new FontMetrics(
            (float)(fontSize * 0.8),
            (float)(fontSize * 0.2),
            (float)(fontSize * 0.2),
            (float)(fontSize * 0.7),
            (float)(fontSize * 0.5),
            1000);
    }

    private static void ComputeVerticalMetrics(
        FontMetrics fm,
        double fontSize,
        double lineHeightOverride,
        out double ascent,
        out double descent,
        out double lineHeight)
    {
        ascent = fontSize * 0.8;
        descent = fontSize * 0.2;
        double gap = 0;

        if (fm.UnitsPerEm > 0)
        {
            var scale = fontSize / fm.UnitsPerEm;
            var rawAscent = Math.Abs(fm.Ascent) * scale;
            var rawDescent = Math.Abs(fm.Descent) * scale;
            var rawGap = Math.Max(0, fm.LineGap) * scale;
            if (rawAscent > 0) ascent = rawAscent;
            if (rawDescent >= 0) descent = rawDescent;
            gap = rawGap;
        }

        var natural = ascent + descent + gap;
        if (natural <= 0) natural = fontSize * 1.2;

        lineHeight = lineHeightOverride > 0 ? Math.Max(lineHeightOverride, natural) : natural;
    }

    private static List<(int Start, int Length)> SplitParagraphs(string text)
    {
        var result = new List<(int, int)>();
        if (text.Length == 0)
        {
            result.Add((0, 0));
            return result;
        }

        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch is '\r' or '\n')
            {
                result.Add((start, i - start));
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                start = i + 1;
            }
        }

        result.Add((start, text.Length - start));
        return result;
    }

    private static ShapedTextRun[] ShapeSegmentRuns(ITextBackend? backend, FontFaceId faceId, float fontSize,
        string text)
    {
        if (string.IsNullOrEmpty(text)) return [];

        if (backend is not null)
        {
            var runs = backend.ShapeTextRuns(faceId, fontSize, text.AsSpan());
            if (runs is { Length: > 0 }) return runs;
        }

        var fallback = new PositionedGlyph[text.Length];
        var fallbackAdvance = fontSize * 0.55f;
        for (var i = 0; i < text.Length; i++) fallback[i] = new PositionedGlyph(text[i], fallbackAdvance, 0f, 0f);
        return [new ShapedTextRun(faceId, fallback)];
    }

    private static PositionedGlyph[] FlattenRuns(ShapedTextRun[] runs)
    {
        if (runs.Length == 0) return [];
        if (runs.Length == 1) return runs[0].Glyphs ?? [];

        var total = 0;
        for (var i = 0; i < runs.Length; i++) total += runs[i].Glyphs?.Length ?? 0;

        var flat = new PositionedGlyph[total];
        var dst = 0;
        for (var i = 0; i < runs.Length; i++)
        {
            var src = runs[i].Glyphs;
            if (src != null && src.Length > 0)
            {
                Array.Copy(src, 0, flat, dst, src.Length);
                dst += src.Length;
            }
        }

        return flat;
    }

    private static double[] BuildCharOffsets(string text, PositionedGlyph[] glyphs, double fontSize)
    {
        var len = text.Length;
        var offsets = new double[len + 1];
        if (len == 0) return offsets;

        if (glyphs.Length == len)
        {
            double x = 0;
            for (var i = 0; i < len; i++)
            {
                offsets[i] = x;
                x += Math.Max(0, glyphs[i].AdvanceX);
            }

            offsets[len] = x;
            return offsets;
        }

        if (glyphs.Length > 0)
        {
            double totalWidth = 0;
            for (var g = 0; g < glyphs.Length; g++) totalWidth += Math.Max(0, glyphs[g].AdvanceX);
            var perChar = totalWidth / len;
            for (var i = 0; i <= len; i++) offsets[i] = i * perChar;
            return offsets;
        }

        var fallback = fontSize * 0.55;
        for (var i = 0; i <= len; i++) offsets[i] = i * fallback;
        return offsets;
    }

    private static Rect[] BuildCaretPositions(int textLength, VeloraTextLine[] lines, double lineHeight)
    {
        var carets = new Rect[textLength + 1];
        if (lines.Length == 0)
        {
            for (var i = 0; i < carets.Length; i++) carets[i] = new Rect(0, 0, CaretWidth, lineHeight);
            return carets;
        }

        var assigned = new bool[textLength + 1];
        for (var l = 0; l < lines.Length; l++)
        {
            var line = lines[l];
            for (var c = 0; c <= line.Length; c++)
            {
                var idx = line.StartIndex + c;
                if (idx < 0 || idx > textLength) continue;

                if (!assigned[idx] || c == 0)
                {
                    carets[idx] = new Rect(line.OffsetX + line.CharOffsets[c], line.TopY, CaretWidth, line.Height);
                    assigned[idx] = true;
                }
            }
        }

        Rect lastValid = new(0, 0, CaretWidth, lineHeight);
        for (var i = 0; i <= textLength; i++)
            if (assigned[i])
                lastValid = carets[i];
            else
                carets[i] = lastValid;

        return carets;
    }
}

#endif