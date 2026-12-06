using System.Buffers;
using System.Text;
using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Text;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerTextBackend : ITextBackend
{
    private readonly ImpellerPlatformHost _host;

    public ImpellerTextBackend(ImpellerPlatformHost host)
    {
        _host = host;
    }

    public FontFaceId ResolveFont(in FontRequest request)
    {
        ArgumentNullException.ThrowIfNull(request.FamilyName);

        NativeMethods.TextResolveFont(
            _host.HostHandle,
            request.FamilyName,
            request.Weight,
            (uint)request.Style,
            out var fontFaceId).ThrowIfFailed(nameof(ResolveFont));

        return new FontFaceId(fontFaceId);
    }

    public void ReleaseFont(FontFaceId fontFace)
    {
        NativeMethods.TextReleaseFont(_host.HostHandle, fontFace.Value)
            .ThrowIfFailed(nameof(ReleaseFont));
    }

    public FontMetrics GetFontMetrics(FontFaceId fontFace)
    {
        NativeMethods.TextGetMetrics(_host.HostHandle, fontFace.Value, out var native)
            .ThrowIfFailed(nameof(GetFontMetrics));

        return new FontMetrics(
            native.Ascent,
            native.Descent,
            native.LineGap,
            native.CapHeight,
            native.XHeight,
            native.UnitsPerEm);
    }

    public unsafe PositionedGlyph[] ShapeText(FontFaceId fontFace, float fontSize, ReadOnlySpan<char> text)
    {
        var hostHandle = _host.HostHandle;
        if (text.IsEmpty)
        {
            NativeMethods.TextShape(hostHandle, fontFace.Value, fontSize, null, 0, null, 0, out _)
                .ThrowIfFailed(nameof(ShapeText));
            return [];
        }

        var maxUtf8Bytes = Encoding.UTF8.GetMaxByteCount(text.Length);
        byte[]? rentedUtf8 = null;
        var utf8Span = maxUtf8Bytes <= 256
            ? stackalloc byte[maxUtf8Bytes]
            : rentedUtf8 = ArrayPool<byte>.Shared.Rent(maxUtf8Bytes);

        NativePositionedGlyph[]? rentedGlyphs = null;
        try
        {
            var utf8Len = Encoding.UTF8.GetBytes(text, utf8Span);
            var capacity = Math.Max(text.Length, 16);
            rentedGlyphs = ArrayPool<NativePositionedGlyph>.Shared.Rent(capacity);

            fixed (byte* utf8Ptr = utf8Span)
            {
                nuint actualCount;
                WpfResult res;
                fixed (NativePositionedGlyph* glyphPtr = rentedGlyphs)
                {
                    res = NativeMethods.TextShape(
                        hostHandle,
                        fontFace.Value,
                        fontSize,
                        utf8Ptr,
                        (nuint)utf8Len,
                        glyphPtr,
                        (nuint)rentedGlyphs.Length,
                        out actualCount);
                }

                if (res == WpfResult.BufferTooSmall)
                {
                    var needed = checked((int)actualCount);
                    ArrayPool<NativePositionedGlyph>.Shared.Return(rentedGlyphs);
                    rentedGlyphs = ArrayPool<NativePositionedGlyph>.Shared.Rent(needed);
                    fixed (NativePositionedGlyph* glyphPtr = rentedGlyphs)
                    {
                        res = NativeMethods.TextShape(
                            hostHandle,
                            fontFace.Value,
                            fontSize,
                            utf8Ptr,
                            (nuint)utf8Len,
                            glyphPtr,
                            (nuint)rentedGlyphs.Length,
                            out actualCount);
                    }
                }

                res.ThrowIfFailed(nameof(ShapeText));

                var count = checked((int)actualCount);
                if (count == 0) return [];

                var result = new PositionedGlyph[count];
                for (var i = 0; i < count; i++)
                {
                    ref readonly var g = ref rentedGlyphs[i];
                    result[i] = new PositionedGlyph(g.GlyphId, g.AdvanceX, g.OffsetX, g.OffsetY);
                }

                return result;
            }
        }
        finally
        {
            if (rentedUtf8 is not null) ArrayPool<byte>.Shared.Return(rentedUtf8);
            if (rentedGlyphs is not null) ArrayPool<NativePositionedGlyph>.Shared.Return(rentedGlyphs);
        }
    }

    public unsafe ShapedTextRun[] ShapeTextRuns(FontFaceId primaryFontFace, float fontSize, ReadOnlySpan<char> text)
    {
        var hostHandle = _host.HostHandle;
        if (text.IsEmpty)
        {
            NativeMethods.TextShapeRuns(hostHandle, primaryFontFace.Value, fontSize, null, 0, null, 0, out _)
                .ThrowIfFailed(nameof(ShapeTextRuns));
            return [];
        }

        var maxUtf8Bytes = Encoding.UTF8.GetMaxByteCount(text.Length);
        byte[]? rentedUtf8 = null;
        var utf8Span = maxUtf8Bytes <= 256
            ? stackalloc byte[maxUtf8Bytes]
            : rentedUtf8 = ArrayPool<byte>.Shared.Rent(maxUtf8Bytes);

        NativeShapedGlyph[]? rentedGlyphs = null;
        try
        {
            var utf8Len = Encoding.UTF8.GetBytes(text, utf8Span);
            var capacity = Math.Max(text.Length, 16);
            rentedGlyphs = ArrayPool<NativeShapedGlyph>.Shared.Rent(capacity);

            fixed (byte* utf8Ptr = utf8Span)
            {
                nuint actualCount;
                WpfResult res;
                fixed (NativeShapedGlyph* glyphPtr = rentedGlyphs)
                {
                    res = NativeMethods.TextShapeRuns(
                        hostHandle,
                        primaryFontFace.Value,
                        fontSize,
                        utf8Ptr,
                        (nuint)utf8Len,
                        glyphPtr,
                        (nuint)rentedGlyphs.Length,
                        out actualCount);
                }

                if (res == WpfResult.BufferTooSmall)
                {
                    var needed = checked((int)actualCount);
                    ArrayPool<NativeShapedGlyph>.Shared.Return(rentedGlyphs);
                    rentedGlyphs = ArrayPool<NativeShapedGlyph>.Shared.Rent(needed);
                    fixed (NativeShapedGlyph* glyphPtr = rentedGlyphs)
                    {
                        res = NativeMethods.TextShapeRuns(
                            hostHandle,
                            primaryFontFace.Value,
                            fontSize,
                            utf8Ptr,
                            (nuint)utf8Len,
                            glyphPtr,
                            (nuint)rentedGlyphs.Length,
                            out actualCount);
                    }
                }

                res.ThrowIfFailed(nameof(ShapeTextRuns));

                var count = checked((int)actualCount);
                if (count == 0) return [];

                var runs = new List<ShapedTextRun>();
                var start = 0;
                while (start < count)
                {
                    var faceId = rentedGlyphs[start].FontFaceId;
                    var end = start + 1;
                    while (end < count && rentedGlyphs[end].FontFaceId == faceId) end++;

                    var runLen = end - start;
                    var glyphs = new PositionedGlyph[runLen];
                    for (var i = 0; i < runLen; i++)
                    {
                        ref readonly var g = ref rentedGlyphs[start + i];
                        glyphs[i] = new PositionedGlyph(g.GlyphId, g.AdvanceX, g.OffsetX, g.OffsetY);
                    }

                    runs.Add(new ShapedTextRun(new FontFaceId(faceId), glyphs));
                    start = end;
                }

                return [.. runs];
            }
        }
        finally
        {
            if (rentedUtf8 is not null) ArrayPool<byte>.Shared.Return(rentedUtf8);
            if (rentedGlyphs is not null) ArrayPool<NativeShapedGlyph>.Shared.Return(rentedGlyphs);
        }
    }
}