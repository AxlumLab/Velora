using System.Buffers;
using System.Buffers.Binary;
using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerDisplayListBuilder : IDisplayListBuilder
{
    private const int InitialBufferSize = 4096;
    private const int HeaderSize = 8;
    private const ushort BatchVersion = 1;

    private const byte OpSave = 1;
    private const byte OpSaveLayer = 2;
    private const byte OpRestore = 3;
    private const byte OpTranslate = 4;
    private const byte OpScale = 5;
    private const byte OpTransform = 6;
    private const byte OpClipRect = 7;
    private const byte OpClipRoundedRect = 8;
    private const byte OpClear = 9;
    private const byte OpDrawRect = 10;
    private const byte OpDrawRoundedRect = 11;
    private const byte OpDrawLine = 12;
    private const byte OpDrawPath = 13;
    private const byte OpDrawImage = 14;
    private const byte OpDrawGlyphRun = 15;
    private const byte OpDrawInlinePath = 16;
    private const byte OpClipPath = 17;
    private const byte OpSaveLayerFiltered = 18;
    private const int PaintByteSize = 44;

    private readonly ImpellerPlatformHost _host;
    private byte[]? _buffer;
    private bool _built;
    private bool _disposed;
    private int _pos;

    public ImpellerDisplayListBuilder(ImpellerPlatformHost host)
    {
        _host = host;
        _buffer = ArrayPool<byte>.Shared.Rent(InitialBufferSize);
        _buffer[0] = (byte)'V';
        _buffer[1] = (byte)'D';
        _buffer[2] = (byte)'L';
        _buffer[3] = (byte)'B';
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(4, 2), BatchVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(6, 2), 0);
        _pos = HeaderSize;
    }

    public void Save()
    {
        EnsureActive();
        WriteByte(OpSave);
    }

    public void SaveLayer(in RectF bounds, float opacity)
    {
        EnsureActive();
        EnsureCapacity(1 + 16 + 4);
        WriteByteUnsafe(OpSaveLayer);
        WriteRectUnsafe(in bounds);
        WriteSingleUnsafe(opacity);
    }

    public void SaveLayer(in RectF bounds, float opacity, float blurRadius,
        BlendMode blendMode = BlendMode.SourceOver, ColorF? tint = null)
    {
        EnsureActive();
        if (!float.IsFinite(blurRadius) || blurRadius < 0) throw new ArgumentOutOfRangeException(nameof(blurRadius));
        EnsureCapacity(1 + 16 + 4 + 4 + 4 + 1 + (tint.HasValue ? 16 : 0));
        WriteByteUnsafe(OpSaveLayerFiltered);
        WriteRectUnsafe(in bounds);
        WriteSingleUnsafe(opacity);
        WriteSingleUnsafe(blurRadius);
        WriteUInt32Unsafe((uint)blendMode);
        WriteByteUnsafe(tint.HasValue ? (byte)1 : (byte)0);
        if (tint.HasValue) WriteColorUnsafe(tint.Value);
    }

    public void Restore()
    {
        EnsureActive();
        WriteByte(OpRestore);
    }

    public void Translate(float dx, float dy)
    {
        EnsureActive();
        EnsureCapacity(1 + 8);
        WriteByteUnsafe(OpTranslate);
        WriteSingleUnsafe(dx);
        WriteSingleUnsafe(dy);
    }

    public void Scale(float sx, float sy)
    {
        EnsureActive();
        EnsureCapacity(1 + 8);
        WriteByteUnsafe(OpScale);
        WriteSingleUnsafe(sx);
        WriteSingleUnsafe(sy);
    }

    public void Transform(in Matrix3x2F matrix)
    {
        EnsureActive();
        EnsureCapacity(1 + 24);
        WriteByteUnsafe(OpTransform);
        WriteSingleUnsafe(matrix.M11);
        WriteSingleUnsafe(matrix.M12);
        WriteSingleUnsafe(matrix.M21);
        WriteSingleUnsafe(matrix.M22);
        WriteSingleUnsafe(matrix.M31);
        WriteSingleUnsafe(matrix.M32);
    }

    public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect)
    {
        EnsureActive();
        EnsureCapacity(1 + 16 + 4);
        WriteByteUnsafe(OpClipRect);
        WriteRectUnsafe(in rect);
        WriteUInt32Unsafe((uint)op);
    }

    public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect)
    {
        EnsureActive();
        EnsureCapacity(1 + 48 + 4);
        WriteByteUnsafe(OpClipRoundedRect);
        WriteRoundedRectUnsafe(in rrect);
        WriteUInt32Unsafe((uint)op);
    }

    public void ClipPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, ClipOp op = ClipOp.Intersect)
    {
        EnsureActive();
        if (verbs.IsEmpty) return;

        var maxBytes = checked(1 + 4 + 4 + 4 + verbs.Length * 25);
        EnsureCapacity(maxBytes);
        WriteByteUnsafe(OpClipPath);
        WriteUInt32Unsafe((uint)fillRule);
        WriteUInt32Unsafe((uint)op);
        WriteUInt32Unsafe((uint)verbs.Length);
        WritePathVerbsUnsafe(verbs);
    }

    public void Clear(in ColorF color)
    {
        EnsureActive();
        EnsureCapacity(1 + 16);
        WriteByteUnsafe(OpClear);
        WriteColorUnsafe(in color);
    }

    public void DrawRect(in RectF rect, in PaintDesc paint)
    {
        EnsureActive();
        EnsureCapacity(1 + 16 + GetPaintByteSize(in paint));
        WriteByteUnsafe(OpDrawRect);
        WriteRectUnsafe(in rect);
        WritePaintUnsafe(in paint);
    }

    public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint)
    {
        EnsureActive();
        EnsureCapacity(1 + 48 + GetPaintByteSize(in paint));
        WriteByteUnsafe(OpDrawRoundedRect);
        WriteRoundedRectUnsafe(in rrect);
        WritePaintUnsafe(in paint);
    }

    public void DrawLine(in PointF p0, in PointF p1, in PaintDesc paint)
    {
        EnsureActive();
        EnsureCapacity(1 + 8 + 8 + GetPaintByteSize(in paint));
        WriteByteUnsafe(OpDrawLine);
        WriteSingleUnsafe(p0.X);
        WriteSingleUnsafe(p0.Y);
        WriteSingleUnsafe(p1.X);
        WriteSingleUnsafe(p1.Y);
        WritePaintUnsafe(in paint);
    }

    public void DrawPath(PathId path, in PaintDesc paint)
    {
        EnsureActive();
        EnsureCapacity(1 + 8 + GetPaintByteSize(in paint));
        WriteByteUnsafe(OpDrawPath);
        WriteUInt64Unsafe(path.Value);
        WritePaintUnsafe(in paint);
    }

    public void DrawPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, in PaintDesc paint)
    {
        EnsureActive();
        if (verbs.IsEmpty) return;

        var maxBytes = checked(1 + 4 + GetPaintByteSize(in paint) + 4 + verbs.Length * 25);
        EnsureCapacity(maxBytes);
        WriteByteUnsafe(OpDrawInlinePath);
        WriteUInt32Unsafe((uint)fillRule);
        WritePaintUnsafe(in paint);
        WriteUInt32Unsafe((uint)verbs.Length);
        WritePathVerbsUnsafe(verbs);
    }

    public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity)
    {
        EnsureActive();
        EnsureCapacity(1 + 8 + 16 + 16 + 4);
        WriteByteUnsafe(OpDrawImage);
        WriteUInt64Unsafe(image.Value);
        WriteRectUnsafe(in srcRect);
        WriteRectUnsafe(in dstRect);
        WriteSingleUnsafe(opacity);
    }

    public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint)
    {
        EnsureActive();
        var glyphs = glyphRun.Glyphs.Span;
        var count = glyphs.Length;
        var glyphBytes = checked(count * 16);
        EnsureCapacity(checked(1 + 8 + 4 + 4 + 4 + GetPaintByteSize(in paint) + 4 + glyphBytes));

        WriteByteUnsafe(OpDrawGlyphRun);
        WriteUInt64Unsafe(glyphRun.FontFace.Value);
        WriteSingleUnsafe(glyphRun.FontSize);
        WriteSingleUnsafe(glyphRun.OriginX);
        WriteSingleUnsafe(glyphRun.OriginY);
        WritePaintUnsafe(in paint);
        WriteUInt32Unsafe(checked((uint)count));

        for (var i = 0; i < count; i++)
        {
            ref readonly var g = ref glyphs[i];
            WriteUInt32Unsafe(g.GlyphId);
            WriteSingleUnsafe(g.AdvanceX);
            WriteSingleUnsafe(g.OffsetX);
            WriteSingleUnsafe(g.OffsetY);
        }
    }

    public unsafe DisplayListId Build()
    {
        EnsureActive();
        var buf = _buffer!;
        fixed (byte* ptr = buf)
        {
            NativeMethods.DisplayListBuildBatch(_host.HostHandle, ptr, (nuint)_pos, out var displayListId)
                .ThrowIfFailed(nameof(Build));
            _built = true;
            return new DisplayListId(displayListId);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        var buf = _buffer;
        _buffer = null;
        if (buf is not null) ArrayPool<byte>.Shared.Return(buf);
    }

    private void EnsureActive()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_built) throw new InvalidOperationException("DisplayListBuilder has already been built.");
    }

    private void EnsureCapacity(int additionalBytes)
    {
        var buf = _buffer!;
        var required = checked(_pos + additionalBytes);
        if (required <= buf.Length) return;

        var nextSize = Math.Max(buf.Length * 2, required);
        var grown = ArrayPool<byte>.Shared.Rent(nextSize);
        Buffer.BlockCopy(buf, 0, grown, 0, _pos);
        _buffer = grown;
        ArrayPool<byte>.Shared.Return(buf);
    }

    private void WriteByte(byte value)
    {
        EnsureCapacity(1);
        _buffer![_pos++] = value;
    }

    private void WriteByteUnsafe(byte value)
    {
        _buffer![_pos++] = value;
    }

    private void WriteUInt32Unsafe(uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_pos, 4), value);
        _pos += 4;
    }

    private void WriteUInt64Unsafe(ulong value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(_buffer.AsSpan(_pos, 8), value);
        _pos += 8;
    }

    private void WriteSingleUnsafe(float value)
    {
        BinaryPrimitives.WriteSingleLittleEndian(_buffer.AsSpan(_pos, 4), value);
        _pos += 4;
    }

    private void WriteColorUnsafe(in ColorF c)
    {
        WriteSingleUnsafe(c.R);
        WriteSingleUnsafe(c.G);
        WriteSingleUnsafe(c.B);
        WriteSingleUnsafe(c.A);
    }

    private void WriteRectUnsafe(in RectF r)
    {
        WriteSingleUnsafe(r.X);
        WriteSingleUnsafe(r.Y);
        WriteSingleUnsafe(r.Width);
        WriteSingleUnsafe(r.Height);
    }

    private void WriteRoundedRectUnsafe(in RoundedRectF rr)
    {
        var rect = rr.Rect;
        WriteRectUnsafe(in rect);
        WriteSingleUnsafe(rr.TopLeftX);
        WriteSingleUnsafe(rr.TopLeftY);
        WriteSingleUnsafe(rr.TopRightX);
        WriteSingleUnsafe(rr.TopRightY);
        WriteSingleUnsafe(rr.BottomRightX);
        WriteSingleUnsafe(rr.BottomRightY);
        WriteSingleUnsafe(rr.BottomLeftX);
        WriteSingleUnsafe(rr.BottomLeftY);
    }

    private static int GetPaintByteSize(in PaintDesc p)
    {
        if (p.Gradient is not { } g || g.Kind == BrushKind.Solid || g.Stops.IsEmpty)
            return PaintByteSize + 1;

        return checked(PaintByteSize + 1 + 8 + 8 + 4 + 4 + 4 + g.Stops.Length * 20);
    }

    private void WritePaintUnsafe(in PaintDesc p)
    {
        var color = p.Color;
        WriteColorUnsafe(in color);
        WriteUInt32Unsafe((uint)p.Style);
        WriteSingleUnsafe(p.StrokeWidth);
        WriteUInt32Unsafe((uint)p.BlendMode);
        WriteByteUnsafe(p.AntiAlias ? (byte)1 : (byte)0);
        WriteByteUnsafe(0);
        WriteByteUnsafe(0);
        WriteByteUnsafe(0);
        WriteUInt32Unsafe((uint)p.StrokeCap);
        WriteUInt32Unsafe((uint)p.StrokeJoin);
        WriteSingleUnsafe(p.MiterLimit);

        if (p.Gradient is { } g && g.Kind != BrushKind.Solid && !g.Stops.IsEmpty)
        {
            WriteByteUnsafe((byte)g.Kind);
            WriteSingleUnsafe(g.StartOrCenter.X);
            WriteSingleUnsafe(g.StartOrCenter.Y);
            WriteSingleUnsafe(g.EndPoint.X);
            WriteSingleUnsafe(g.EndPoint.Y);
            WriteSingleUnsafe(g.Radius);
            WriteUInt32Unsafe((uint)g.Spread);
            var stops = g.Stops.Span;
            WriteUInt32Unsafe((uint)stops.Length);
            for (var i = 0; i < stops.Length; i++)
            {
                ref readonly var s = ref stops[i];
                WriteSingleUnsafe(s.Offset);
                var sc = s.Color;
                WriteColorUnsafe(in sc);
            }
        }
        else
        {
            WriteByteUnsafe(0);
        }
    }

    private void WritePathVerbsUnsafe(ReadOnlySpan<PathVerb> verbs)
    {
        for (var i = 0; i < verbs.Length; i++)
        {
            ref readonly var v = ref verbs[i];
            WriteByteUnsafe((byte)v.Kind);
            switch (v.Kind)
            {
                case PathVerbKind.MoveTo:
                case PathVerbKind.LineTo:
                    WriteSingleUnsafe(v.X0);
                    WriteSingleUnsafe(v.Y0);
                    break;
                case PathVerbKind.QuadTo:
                    WriteSingleUnsafe(v.X0);
                    WriteSingleUnsafe(v.Y0);
                    WriteSingleUnsafe(v.X1);
                    WriteSingleUnsafe(v.Y1);
                    break;
                case PathVerbKind.CubicTo:
                    WriteSingleUnsafe(v.X0);
                    WriteSingleUnsafe(v.Y0);
                    WriteSingleUnsafe(v.X1);
                    WriteSingleUnsafe(v.Y1);
                    WriteSingleUnsafe(v.X2);
                    WriteSingleUnsafe(v.Y2);
                    break;
                case PathVerbKind.Close:
                    break;
            }
        }
    }
}