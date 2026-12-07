use super::types::{
    NativeColorF, NativeMatrix3x2F, NativePaintDesc, NativePointF, NativePositionedGlyph,
    NativeRectF, NativeRoundedRectF, WpfResult,
};
use crate::BackendHost;
use crate::render::RenderResources;
use crate::render::display_list::{DisplayListCommand, PathOp};

#[unsafe(no_mangle)]
pub extern "C" fn wpf_render_create_surface(
    host: *mut BackendHost,
    window_id: u64,
    out_surface_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_surface_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        match host.render.create_surface(&host.window, window_id) {
            Ok(id) => {
                unsafe {
                    *out_surface_id = id;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_render_resize_surface(
    host: *mut BackendHost,
    surface_id: u64,
    width: i32,
    height: i32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render.resize_surface(surface_id, width, height)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_render_destroy_surface(host: *mut BackendHost, surface_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.render.destroy_surface(surface_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_create(
    host: *mut BackendHost,
    out_builder_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_builder_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        let id = host.render.create_builder();
        unsafe {
            *out_builder_id = id;
        }
        WpfResult::Ok
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_destroy(host: *mut BackendHost, builder_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.render.destroy_builder(builder_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_save(host: *mut BackendHost, builder_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render
            .push_command(builder_id, DisplayListCommand::Save)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_save_layer(
    host: *mut BackendHost,
    builder_id: u64,
    bounds: *const NativeRectF,
    opacity: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if bounds.is_null() {
            return WpfResult::InvalidArgument;
        }
        let b = unsafe { *bounds };
        host.render.push_command(
            builder_id,
            DisplayListCommand::SaveLayer { bounds: b, opacity },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_restore(host: *mut BackendHost, builder_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render
            .push_command(builder_id, DisplayListCommand::Restore)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_translate(
    host: *mut BackendHost,
    builder_id: u64,
    dx: f32,
    dy: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render
            .push_command(builder_id, DisplayListCommand::Translate { dx, dy })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_scale(
    host: *mut BackendHost,
    builder_id: u64,
    sx: f32,
    sy: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render
            .push_command(builder_id, DisplayListCommand::Scale { sx, sy })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_transform(
    host: *mut BackendHost,
    builder_id: u64,
    matrix: *const NativeMatrix3x2F,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if matrix.is_null() {
            return WpfResult::InvalidArgument;
        }
        let m = unsafe { *matrix };
        host.render
            .push_command(builder_id, DisplayListCommand::Transform(m))
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_clip_rect(
    host: *mut BackendHost,
    builder_id: u64,
    rect: *const NativeRectF,
    clip_op: u32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if rect.is_null() {
            return WpfResult::InvalidArgument;
        }
        let r = unsafe { *rect };
        host.render.push_command(
            builder_id,
            DisplayListCommand::ClipRect { rect: r, clip_op },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_clip_rrect(
    host: *mut BackendHost,
    builder_id: u64,
    rrect: *const NativeRoundedRectF,
    clip_op: u32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if rrect.is_null() {
            return WpfResult::InvalidArgument;
        }
        let rr = unsafe { *rrect };
        host.render.push_command(
            builder_id,
            DisplayListCommand::ClipRoundedRect { rrect: rr, clip_op },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_clear(
    host: *mut BackendHost,
    builder_id: u64,
    color: *const NativeColorF,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if color.is_null() {
            return WpfResult::InvalidArgument;
        }
        let c = unsafe { *color };
        host.render
            .push_command(builder_id, DisplayListCommand::Clear(c))
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_draw_rect(
    host: *mut BackendHost,
    builder_id: u64,
    rect: *const NativeRectF,
    paint: *const NativePaintDesc,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if rect.is_null() || paint.is_null() {
            return WpfResult::InvalidArgument;
        }
        let r = unsafe { *rect };
        let p = unsafe { *paint };
        host.render.push_command(
            builder_id,
            DisplayListCommand::DrawRect {
                rect: r,
                paint: p,
                gradient: None,
            },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_draw_rrect(
    host: *mut BackendHost,
    builder_id: u64,
    rrect: *const NativeRoundedRectF,
    paint: *const NativePaintDesc,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if rrect.is_null() || paint.is_null() {
            return WpfResult::InvalidArgument;
        }
        let rr = unsafe { *rrect };
        let p = unsafe { *paint };
        host.render.push_command(
            builder_id,
            DisplayListCommand::DrawRoundedRect {
                rrect: rr,
                paint: p,
                gradient: None,
            },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_draw_line(
    host: *mut BackendHost,
    builder_id: u64,
    p0: *const NativePointF,
    p1: *const NativePointF,
    paint: *const NativePaintDesc,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if p0.is_null() || p1.is_null() || paint.is_null() {
            return WpfResult::InvalidArgument;
        }
        let pt0 = unsafe { *p0 };
        let pt1 = unsafe { *p1 };
        let p = unsafe { *paint };
        host.render.push_command(
            builder_id,
            DisplayListCommand::DrawLine {
                p0: pt0,
                p1: pt1,
                paint: p,
                gradient: None,
            },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_draw_path(
    host: *mut BackendHost,
    builder_id: u64,
    path_id: u64,
    paint: *const NativePaintDesc,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if paint.is_null() {
            return WpfResult::InvalidArgument;
        }
        let p = unsafe { *paint };
        host.render.push_draw_path(builder_id, path_id, p)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_draw_image(
    host: *mut BackendHost,
    builder_id: u64,
    image_id: u64,
    src_rect: *const NativeRectF,
    dst_rect: *const NativeRectF,
    opacity: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if src_rect.is_null() || dst_rect.is_null() {
            return WpfResult::InvalidArgument;
        }
        let src = unsafe { *src_rect };
        let dst = unsafe { *dst_rect };
        host.render.push_command(
            builder_id,
            DisplayListCommand::DrawImage {
                image_id,
                src_rect: src,
                dst_rect: dst,
                opacity,
            },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_draw_glyph_run(
    host: *mut BackendHost,
    builder_id: u64,
    font_face_id: u64,
    font_size: f32,
    origin_x: f32,
    origin_y: f32,
    glyphs: *const NativePositionedGlyph,
    glyph_count: usize,
    paint: *const NativePaintDesc,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if paint.is_null() || (glyph_count > 0 && glyphs.is_null()) {
            return WpfResult::InvalidArgument;
        }
        let p = unsafe { *paint };
        let slice = if glyph_count == 0 {
            &[]
        } else {
            unsafe { std::slice::from_raw_parts(glyphs, glyph_count) }
        };
        host.render.push_command(
            builder_id,
            DisplayListCommand::DrawGlyphRun {
                font_face_id,
                font_size,
                origin_x,
                origin_y,
                glyphs: slice.to_vec(),
                paint: p,
                gradient: None,
            },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_builder_build(
    host: *mut BackendHost,
    builder_id: u64,
    out_display_list_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_display_list_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        match host.render.build_display_list(builder_id) {
            Ok(id) => {
                unsafe {
                    *out_display_list_id = id;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_build_batch(
    host: *mut BackendHost,
    data: *const u8,
    len: usize,
    out_display_list_id: *mut u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_display_list_id.is_null() || data.is_null() || len == 0 {
            return WpfResult::InvalidArgument;
        }
        let slice = unsafe { std::slice::from_raw_parts(data, len) };
        match host.render.build_display_list_from_batch(slice) {
            Ok(id) => {
                unsafe {
                    *out_display_list_id = id;
                }
                WpfResult::Ok
            }
            Err(err) => err,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_dl_destroy(host: *mut BackendHost, display_list_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render.destroy_display_list(display_list_id)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_path_create(host: *mut BackendHost, out_path_id: *mut u64) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_path_id.is_null() {
            return WpfResult::InvalidArgument;
        }
        let id = host.render.create_path();
        unsafe {
            *out_path_id = id;
        }
        WpfResult::Ok
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_path_destroy(host: *mut BackendHost, path_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| { host.render.destroy_path(path_id) })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_path_move_to(
    host: *mut BackendHost,
    path_id: u64,
    x: f32,
    y: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render.push_path_op(path_id, PathOp::MoveTo { x, y })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_path_line_to(
    host: *mut BackendHost,
    path_id: u64,
    x: f32,
    y: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render.push_path_op(path_id, PathOp::LineTo { x, y })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_path_cubic_to(
    host: *mut BackendHost,
    path_id: u64,
    cp1_x: f32,
    cp1_y: f32,
    cp2_x: f32,
    cp2_y: f32,
    x: f32,
    y: f32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render.push_path_op(
            path_id,
            PathOp::CubicTo {
                cp1_x,
                cp1_y,
                cp2_x,
                cp2_y,
                x,
                y,
            },
        )
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_path_close(host: *mut BackendHost, path_id: u64) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        host.render.push_path_op(path_id, PathOp::Close)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_render_present(
    host: *mut BackendHost,
    surface_id: u64,
    display_list_id: u64,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        let resources = RenderResources {
            text: Some(&host.text),
            image: Some(&host.image),
        };
        host.render
            .present(&host.window, &resources, surface_id, display_list_id)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn wpf_surface_read_pixel(
    host: *mut BackendHost,
    surface_id: u64,
    x: i32,
    y: i32,
    out_rgba: *mut u32,
) -> WpfResult {
    crate::ffi_guard!(host, |host| {
        if out_rgba.is_null() {
            return WpfResult::InvalidArgument;
        }
        let Some(px) = host.render.read_surface_pixel(surface_id, x, y) else {
            return WpfResult::InvalidHandle;
        };
        unsafe {
            *out_rgba = u32::from_le_bytes(px);
        }
        WpfResult::Ok
    })
}
