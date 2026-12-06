using Wpf.Platform.Imaging;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;

namespace Wpf.Platform.Rendering;

public readonly record struct SurfaceId(ulong Value);

public readonly record struct DisplayListId(ulong Value);

public readonly record struct PathId(ulong Value);

public readonly record struct ColorF(float R, float G, float B, float A);

public readonly record struct PointF(float X, float Y);

public readonly record struct RectF(float X, float Y, float Width, float Height);

public readonly record struct RoundedRectF(
    RectF Rect,
    float TopLeftX,
    float TopLeftY,
    float TopRightX,
    float TopRightY,
    float BottomRightX,
    float BottomRightY,
    float BottomLeftX,
    float BottomLeftY);

public readonly record struct Matrix3x2F(
    float M11,
    float M12,
    float M21,
    float M22,
    float M31,
    float M32);

public enum PaintStyle : uint
{
    Fill = 0,
    Stroke = 1
}

public enum BlendMode : uint
{
    SourceOver = 0,
    Clear = 1,
    Source = 2,
    Multiply = 3,
    Screen = 4
}

public readonly record struct PaintDesc(
    ColorF Color,
    PaintStyle Style = PaintStyle.Fill,
    float StrokeWidth = 1.0f,
    BlendMode BlendMode = BlendMode.SourceOver,
    bool AntiAlias = true);

public enum ClipOp : uint
{
    Intersect = 0,
    Difference = 1
}

public interface IDisplayListBuilder : IDisposable
{
    void Save();
    void SaveLayer(in RectF bounds, float opacity);
    void Restore();
    void Translate(float dx, float dy);
    void Scale(float sx, float sy);
    void Transform(in Matrix3x2F matrix);
    void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect);
    void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect);

    void Clear(in ColorF color);
    void DrawRect(in RectF rect, in PaintDesc paint);
    void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint);
    void DrawLine(in PointF p0, in PointF p1, in PaintDesc paint);
    void DrawPath(PathId path, in PaintDesc paint);
    void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity);
    void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint);

    DisplayListId Build();
}

public interface IRenderBackend
{
    SurfaceId CreateSurfaceForWindow(WindowId window);
    void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight);
    void DestroySurface(SurfaceId surface);

    IDisplayListBuilder CreateDisplayListBuilder();
    void DestroyDisplayList(DisplayListId displayList);

    PathId CreatePath();
    void DestroyPath(PathId path);

    void Present(SurfaceId surface, DisplayListId displayList);
}