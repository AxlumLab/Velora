using System.Runtime.InteropServices;

namespace Wpf.Backend.Impeller.Interop;

public static partial class NativeMethods
{
    public const string LibraryName = "velora";

    // --- Lifecycle & Memory ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_backend_abi_version")]
    public static partial uint AbiVersion();

    [LibraryImport(LibraryName, EntryPoint = "wpf_backend_init")]
    public static partial WpfResult Init(out nint hostHandle);

    [LibraryImport(LibraryName, EntryPoint = "wpf_backend_shutdown")]
    public static partial WpfResult Shutdown(nint hostHandle);

    [LibraryImport(LibraryName, EntryPoint = "wpf_string_free")]
    public static partial void StringFree(nint utf8Ptr);

    // --- Dispatcher / Event Loop ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_dispatcher_run")]
    public static unsafe partial WpfResult DispatcherRun(
        nint hostHandle,
        delegate* unmanaged[Cdecl]<nint, void> onTick,
        nint userData);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dispatcher_wake")]
    public static partial WpfResult DispatcherWake(nint hostHandle);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dispatcher_request_exit")]
    public static partial WpfResult DispatcherRequestExit(nint hostHandle);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dispatcher_schedule_timer")]
    public static unsafe partial WpfResult DispatcherScheduleTimer(
        nint hostHandle,
        ulong delayMs,
        delegate* unmanaged[Cdecl]<nint, ulong, void> onTimer,
        nint userData,
        out ulong timerId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dispatcher_cancel_timer")]
    public static partial WpfResult DispatcherCancelTimer(nint hostHandle, ulong timerId);

    // --- Windowing ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_create", StringMarshalling = StringMarshalling.Utf8)]
    public static partial WpfResult WindowCreate(
        nint hostHandle,
        string title,
        int width,
        int height,
        [MarshalAs(UnmanagedType.U1)] bool resizable,
        out ulong windowId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_destroy")]
    public static partial WpfResult WindowDestroy(nint hostHandle, ulong windowId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_set_callbacks")]
    public static unsafe partial WpfResult WindowSetCallbacks(
        nint hostHandle,
        ulong windowId,
        in NativeWindowCallbacks callbacks);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_set_title", StringMarshalling = StringMarshalling.Utf8)]
    public static partial WpfResult WindowSetTitle(nint hostHandle, ulong windowId, string title);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_set_size")]
    public static partial WpfResult WindowSetSize(
        nint hostHandle,
        ulong windowId,
        int logicalWidth,
        int logicalHeight);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_show")]
    public static partial WpfResult WindowShow(nint hostHandle, ulong windowId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_hide")]
    public static partial WpfResult WindowHide(nint hostHandle, ulong windowId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_request_redraw")]
    public static partial WpfResult WindowRequestRedraw(nint hostHandle, ulong windowId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_set_cursor")]
    public static partial WpfResult WindowSetCursor(nint hostHandle, ulong windowId, uint cursorKind);

    [LibraryImport(LibraryName, EntryPoint = "wpf_window_get_metrics")]
    public static partial WpfResult WindowGetMetrics(nint hostHandle, ulong windowId, out NativeWindowMetrics metrics);

    // --- Rendering (Impeller Surface, DisplayList & Path) ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_render_create_surface")]
    public static partial WpfResult RenderCreateSurface(nint hostHandle, ulong windowId, out ulong surfaceId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_render_resize_surface")]
    public static partial WpfResult RenderResizeSurface(nint hostHandle, ulong surfaceId, int width, int height);

    [LibraryImport(LibraryName, EntryPoint = "wpf_render_destroy_surface")]
    public static partial WpfResult RenderDestroySurface(nint hostHandle, ulong surfaceId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_create")]
    public static partial WpfResult DisplayListBuilderCreate(nint hostHandle, out ulong builderId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_destroy")]
    public static partial WpfResult DisplayListBuilderDestroy(nint hostHandle, ulong builderId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_save")]
    public static partial WpfResult DisplayListBuilderSave(nint hostHandle, ulong builderId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_save_layer")]
    public static partial WpfResult DisplayListBuilderSaveLayer(
        nint hostHandle,
        ulong builderId,
        in NativeRectF bounds,
        float opacity);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_restore")]
    public static partial WpfResult DisplayListBuilderRestore(nint hostHandle, ulong builderId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_translate")]
    public static partial WpfResult DisplayListBuilderTranslate(nint hostHandle, ulong builderId, float dx, float dy);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_scale")]
    public static partial WpfResult DisplayListBuilderScale(nint hostHandle, ulong builderId, float sx, float sy);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_transform")]
    public static partial WpfResult DisplayListBuilderTransform(nint hostHandle, ulong builderId,
        in NativeMatrix3x2F matrix);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_clip_rect")]
    public static partial WpfResult DisplayListBuilderClipRect(nint hostHandle, ulong builderId, in NativeRectF rect,
        uint clipOp);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_clip_rrect")]
    public static partial WpfResult DisplayListBuilderClipRoundedRect(nint hostHandle, ulong builderId,
        in NativeRoundedRectF rrect, uint clipOp);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_clear")]
    public static partial WpfResult DisplayListBuilderClear(nint hostHandle, ulong builderId, in NativeColorF color);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_draw_rect")]
    public static partial WpfResult DisplayListBuilderDrawRect(nint hostHandle, ulong builderId, in NativeRectF rect,
        in NativePaintDesc paint);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_draw_rrect")]
    public static partial WpfResult DisplayListBuilderDrawRoundedRect(nint hostHandle, ulong builderId,
        in NativeRoundedRectF rrect, in NativePaintDesc paint);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_draw_line")]
    public static partial WpfResult DisplayListBuilderDrawLine(nint hostHandle, ulong builderId, in NativePointF p0,
        in NativePointF p1, in NativePaintDesc paint);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_draw_path")]
    public static partial WpfResult DisplayListBuilderDrawPath(nint hostHandle, ulong builderId, ulong pathId,
        in NativePaintDesc paint);

    [LibraryImport(LibraryName, EntryPoint = "wpf_surface_read_pixel")]
    public static partial WpfResult SurfaceReadPixel(nint hostHandle, ulong surfaceId, int x, int y, out uint rgba);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_draw_image")]
    public static partial WpfResult DisplayListBuilderDrawImage(
        nint hostHandle,
        ulong builderId,
        ulong imageId,
        in NativeRectF srcRect,
        in NativeRectF dstRect,
        float opacity);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_draw_glyph_run")]
    public static unsafe partial WpfResult DisplayListBuilderDrawGlyphRun(
        nint hostHandle,
        ulong builderId,
        ulong fontFaceId,
        float fontSize,
        float originX,
        float originY,
        NativePositionedGlyph* glyphs,
        nuint glyphCount,
        in NativePaintDesc paint);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_builder_build")]
    public static partial WpfResult DisplayListBuilderBuild(nint hostHandle, ulong builderId, out ulong displayListId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_build_batch")]
    public static unsafe partial WpfResult DisplayListBuildBatch(
        nint hostHandle,
        byte* data,
        nuint length,
        out ulong displayListId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_dl_destroy")]
    public static partial WpfResult DisplayListDestroy(nint hostHandle, ulong displayListId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_path_create")]
    public static partial WpfResult PathCreate(nint hostHandle, out ulong pathId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_path_destroy")]
    public static partial WpfResult PathDestroy(nint hostHandle, ulong pathId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_path_move_to")]
    public static partial WpfResult PathMoveTo(nint hostHandle, ulong pathId, float x, float y);

    [LibraryImport(LibraryName, EntryPoint = "wpf_path_line_to")]
    public static partial WpfResult PathLineTo(nint hostHandle, ulong pathId, float x, float y);

    [LibraryImport(LibraryName, EntryPoint = "wpf_path_cubic_to")]
    public static partial WpfResult PathCubicTo(
        nint hostHandle,
        ulong pathId,
        float cp1X,
        float cp1Y,
        float cp2X,
        float cp2Y,
        float x,
        float y);

    [LibraryImport(LibraryName, EntryPoint = "wpf_path_close")]
    public static partial WpfResult PathClose(nint hostHandle, ulong pathId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_render_present")]
    public static partial WpfResult RenderPresent(nint hostHandle, ulong surfaceId, ulong displayListId);

    // --- Text & Fonts ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_text_resolve_font", StringMarshalling = StringMarshalling.Utf8)]
    public static partial WpfResult TextResolveFont(
        nint hostHandle,
        string familyName,
        ushort weight,
        uint style,
        out ulong fontFaceId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_text_release_font")]
    public static partial WpfResult TextReleaseFont(nint hostHandle, ulong fontFaceId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_text_get_metrics")]
    public static partial WpfResult TextGetMetrics(nint hostHandle, ulong fontFaceId, out NativeFontMetrics metrics);

    [LibraryImport(LibraryName, EntryPoint = "wpf_text_shape")]
    public static unsafe partial WpfResult TextShape(
        nint hostHandle,
        ulong fontFaceId,
        float fontSize,
        byte* utf8Ptr,
        nuint utf8Len,
        NativePositionedGlyph* outGlyphs,
        nuint capacity,
        out nuint outCount);

    [LibraryImport(LibraryName, EntryPoint = "wpf_text_shape_runs")]
    public static unsafe partial WpfResult TextShapeRuns(
        nint hostHandle,
        ulong fontFaceId,
        float fontSize,
        byte* utf8Ptr,
        nuint utf8Len,
        NativeShapedGlyph* outGlyphs,
        nuint capacity,
        out nuint outCount);

    // --- Imaging ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_image_decode_memory")]
    public static unsafe partial WpfResult ImageDecodeMemory(
        nint hostHandle,
        byte* data,
        nuint length,
        out ulong imageId,
        out NativeImageInfo info);

    [LibraryImport(LibraryName, EntryPoint = "wpf_image_create_rgba8")]
    public static unsafe partial WpfResult ImageCreateRgba8(
        nint hostHandle,
        byte* rgbaPixels,
        nuint length,
        int width,
        int height,
        out ulong imageId);

    [LibraryImport(LibraryName, EntryPoint = "wpf_image_destroy")]
    public static partial WpfResult ImageDestroy(nint hostHandle, ulong imageId);

    // --- Clipboard ---

    [LibraryImport(LibraryName, EntryPoint = "wpf_clipboard_get_text")]
    public static partial WpfResult ClipboardGetText(nint hostHandle, out nint outUtf8Ptr);

    [LibraryImport(LibraryName, EntryPoint = "wpf_clipboard_set_text", StringMarshalling = StringMarshalling.Utf8)]
    public static partial WpfResult ClipboardSetText(nint hostHandle, string text);

    [LibraryImport(LibraryName, EntryPoint = "wpf_clipboard_clear")]
    public static partial WpfResult ClipboardClear(nint hostHandle);
}