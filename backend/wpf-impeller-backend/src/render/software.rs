use std::cell::RefCell;
use std::collections::HashMap;
use std::num::NonZeroU32;
use std::sync::Arc;

use winit::window::Window;

use crate::ffi::types::{
    NativeColorF, NativeMatrix3x2F, NativePaintDesc, NativePointF, NativePositionedGlyph,
    NativeRectF, NativeRoundedRectF, WpfResult,
};
use crate::image::ImageSubsystem;
use crate::render::display_list::{DisplayList, DisplayListCommand, GradientDesc, PathOp};
use crate::render::{RenderResources, RenderSurfaceBackend};
use crate::text::TextSubsystem;

#[allow(dead_code)]
const PAINT_STYLE_FILL: u32 = 0;
const PAINT_STYLE_STROKE: u32 = 1;

const BLEND_SOURCE_OVER: u32 = 0;
const BLEND_CLEAR: u32 = 1;
const BLEND_SOURCE: u32 = 2;
const BLEND_MULTIPLY: u32 = 3;
const BLEND_SCREEN: u32 = 4;

#[allow(dead_code)]
const CLIP_OP_INTERSECT: u32 = 0;
const CLIP_OP_DIFFERENCE: u32 = 1;

struct SoftbufferEntry {
    _context: softbuffer::Context<Arc<Window>>,
    surface: softbuffer::Surface<Arc<Window>, Arc<Window>>,
    width: u32,
    height: u32,
}

thread_local! {
    // Keep `softbuffer::Surface` on the presenting UI thread to avoid `!Send` X11/Wayland constraints.
    static SOFTBUFFER_CACHE: RefCell<HashMap<usize, SoftbufferEntry>> = RefCell::new(HashMap::new());
}

#[derive(Debug, Clone, Copy)]
struct ClipRectBounds {
    x0: f32,
    y0: f32,
    x1: f32,
    y1: f32,
}

impl ClipRectBounds {
    fn from_size(width: i32, height: i32) -> Self {
        Self {
            x0: 0.0,
            y0: 0.0,
            x1: width.max(0) as f32,
            y1: height.max(0) as f32,
        }
    }

    fn intersect(self, other: Self) -> Self {
        Self {
            x0: self.x0.max(other.x0),
            y0: self.y0.max(other.y0),
            x1: self.x1.min(other.x1),
            y1: self.y1.min(other.y1),
        }
    }

    fn is_empty(self) -> bool {
        self.x1 <= self.x0 || self.y1 <= self.y0
    }
}

#[derive(Debug, Clone)]
enum ClipShape {
    Rect(ClipRectBounds),
    RoundedRect(NativeRoundedRectF),
}

impl ClipShape {
    fn contains(&self, px: f32, py: f32) -> bool {
        match self {
            ClipShape::Rect(b) => px >= b.x0 && px < b.x1 && py >= b.y0 && py < b.y1,
            ClipShape::RoundedRect(rr) => point_in_rounded_rect(px, py, rr),
        }
    }
}

#[derive(Debug, Clone)]
struct ClipState {
    bounds: ClipRectBounds,
    includes: Vec<ClipShape>,
    excludes: Vec<ClipShape>,
}

impl ClipState {
    fn full(width: i32, height: i32) -> Self {
        Self {
            bounds: ClipRectBounds::from_size(width, height),
            includes: Vec::new(),
            excludes: Vec::new(),
        }
    }

    fn contains(&self, px: f32, py: f32) -> bool {
        if !ClipShape::Rect(self.bounds).contains(px, py) {
            return false;
        }
        for shape in &self.includes {
            if !shape.contains(px, py) {
                return false;
            }
        }
        for shape in &self.excludes {
            if shape.contains(px, py) {
                return false;
            }
        }
        true
    }
}

#[derive(Debug, Clone)]
struct LayerTarget {
    origin_x: i32,
    origin_y: i32,
    width: i32,
    height: i32,
    opacity: f32,
    pixels: Vec<u8>,
}

#[derive(Debug, Clone)]
struct CanvasState {
    matrix: NativeMatrix3x2F,
    clip: ClipState,
    layer: Option<LayerTarget>,
}

pub struct SoftwareSurface {
    width: i32,
    height: i32,
    pixels: Vec<u8>,
    window: Option<Arc<Window>>,
}

impl SoftwareSurface {
    pub fn new(width: i32, height: i32, window: Option<Arc<Window>>) -> Self {
        let w = width.max(1);
        let h = height.max(1);
        Self {
            width: w,
            height: h,
            pixels: vec![0u8; (w as usize) * (h as usize) * 4],
            window,
        }
    }

    pub fn set_window(&mut self, window: Arc<Window>) {
        self.window = Some(window);
    }

    pub fn get_pixel(&self, x: i32, y: i32) -> Option<[u8; 4]> {
        if x < 0 || y < 0 || x >= self.width || y >= self.height {
            return None;
        }
        let idx = ((y as usize) * (self.width as usize) + (x as usize)) * 4;
        Some([
            self.pixels[idx],
            self.pixels[idx + 1],
            self.pixels[idx + 2],
            self.pixels[idx + 3],
        ])
    }

    fn present_to_window(&self) {
        let Some(window) = &self.window else {
            return;
        };
        let key = Arc::as_ptr(window) as usize;
        let Some(w_nz) = NonZeroU32::new(self.width.max(1) as u32) else {
            return;
        };
        let Some(h_nz) = NonZeroU32::new(self.height.max(1) as u32) else {
            return;
        };

        SOFTBUFFER_CACHE.with(|cache| {
            let mut map = cache.borrow_mut();
            if !map.contains_key(&key) {
                let Ok(context) = softbuffer::Context::new(Arc::clone(window)) else {
                    return;
                };
                let Ok(surface) = softbuffer::Surface::new(&context, Arc::clone(window)) else {
                    return;
                };
                map.insert(
                    key,
                    SoftbufferEntry {
                        _context: context,
                        surface,
                        width: 0,
                        height: 0,
                    },
                );
            }

            if let Some(entry) = map.get_mut(&key) {
                // Only touch the platform buffer pool when the size really changed.
                if entry.width != w_nz.get() || entry.height != h_nz.get() {
                    if entry.surface.resize(w_nz, h_nz).is_err() {
                        return;
                    }
                    entry.width = w_nz.get();
                    entry.height = h_nz.get();
                }
                if let Ok(mut buffer) = entry.surface.buffer_mut() {
                    let pixel_count = (self.width as usize) * (self.height as usize);
                    let copy_len = buffer.len().min(pixel_count);
                    for (dst, px) in buffer[..copy_len]
                        .iter_mut()
                        .zip(self.pixels.chunks_exact(4))
                    {
                        *dst = ((px[0] as u32) << 16) | ((px[1] as u32) << 8) | (px[2] as u32);
                    }
                    let _ = buffer.present();
                }
            }
        });
    }
}

impl Drop for SoftwareSurface {
    fn drop(&mut self) {
        if let Some(window) = &self.window {
            let key = Arc::as_ptr(window) as usize;
            SOFTBUFFER_CACHE.with(|cache| {
                cache.borrow_mut().remove(&key);
            });
        }
    }
}

impl RenderSurfaceBackend for SoftwareSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }
        if self.width == width && self.height == height {
            return Ok(());
        }
        self.width = width;
        self.height = height;
        // Reuse existing capacity; every frame starts with a Clear that overwrites the buffer.
        self.pixels
            .resize((width as usize) * (height as usize) * 4, 0);
        Ok(())
    }

    fn present(
        &mut self,
        display_list: &DisplayList,
        resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult> {
        let mut stack = vec![CanvasState {
            matrix: identity_matrix(),
            clip: ClipState::full(self.width, self.height),
            layer: None,
        }];

        for cmd in &display_list.commands {
            match cmd {
                DisplayListCommand::Save => {
                    if let Some(top) = stack.last() {
                        stack.push(CanvasState {
                            matrix: top.matrix,
                            clip: top.clip.clone(),
                            layer: None,
                        });
                    }
                }
                DisplayListCommand::SaveLayer { bounds, opacity } => {
                    let top = stack.last().unwrap();
                    let transformed = transform_rect_bounds(top.matrix, *bounds);
                    let clipped = top.clip.bounds.intersect(transformed);
                    let ox = clipped.x0.floor().max(0.0) as i32;
                    let oy = clipped.y0.floor().max(0.0) as i32;
                    let ex = clipped.x1.ceil().min(self.width as f32) as i32;
                    let ey = clipped.y1.ceil().min(self.height as f32) as i32;
                    let lw = (ex - ox).max(0);
                    let lh = (ey - oy).max(0);
                    let layer = LayerTarget {
                        origin_x: ox,
                        origin_y: oy,
                        width: lw,
                        height: lh,
                        opacity: opacity.clamp(0.0, 1.0),
                        pixels: vec![0u8; (lw as usize) * (lh as usize) * 4],
                    };
                    stack.push(CanvasState {
                        matrix: top.matrix,
                        clip: top.clip.clone(),
                        layer: Some(layer),
                    });
                }
                DisplayListCommand::Restore => {
                    if stack.len() > 1 {
                        let popped = stack.pop().unwrap();
                        if let Some(layer) = popped.layer {
                            let (dst_pixels, dst_w, dst_h, dst_ox, dst_oy, dst_clip) =
                                active_target_mut(
                                    &mut self.pixels,
                                    self.width,
                                    self.height,
                                    &mut stack,
                                );
                            composite_layer(
                                dst_pixels, dst_w, dst_h, dst_ox, dst_oy, dst_clip, &layer,
                            );
                        }
                    }
                }
                DisplayListCommand::Translate { dx, dy } => {
                    if let Some(top) = stack.last_mut() {
                        let t = NativeMatrix3x2F {
                            m11: 1.0,
                            m12: 0.0,
                            m21: 0.0,
                            m22: 1.0,
                            m31: *dx,
                            m32: *dy,
                        };
                        top.matrix = mul_matrix(t, top.matrix);
                    }
                }
                DisplayListCommand::Scale { sx, sy } => {
                    if let Some(top) = stack.last_mut() {
                        let s = NativeMatrix3x2F {
                            m11: *sx,
                            m12: 0.0,
                            m21: 0.0,
                            m22: *sy,
                            m31: 0.0,
                            m32: 0.0,
                        };
                        top.matrix = mul_matrix(s, top.matrix);
                    }
                }
                DisplayListCommand::Transform(m) => {
                    if let Some(top) = stack.last_mut() {
                        top.matrix = mul_matrix(*m, top.matrix);
                    }
                }
                DisplayListCommand::ClipRect { rect, clip_op } => {
                    if let Some(top) = stack.last_mut() {
                        let b = transform_rect_bounds(top.matrix, *rect);
                        if *clip_op == CLIP_OP_DIFFERENCE {
                            top.clip.excludes.push(ClipShape::Rect(b));
                        } else {
                            top.clip.bounds = top.clip.bounds.intersect(b);
                        }
                    }
                }
                DisplayListCommand::ClipRoundedRect { rrect, clip_op } => {
                    if let Some(top) = stack.last_mut() {
                        let transformed = transform_rrect(top.matrix, *rrect);
                        let b = ClipRectBounds {
                            x0: transformed.rect.x,
                            y0: transformed.rect.y,
                            x1: transformed.rect.x + transformed.rect.width,
                            y1: transformed.rect.y + transformed.rect.height,
                        };
                        if *clip_op == CLIP_OP_DIFFERENCE {
                            top.clip.excludes.push(ClipShape::RoundedRect(transformed));
                        } else {
                            top.clip.bounds = top.clip.bounds.intersect(b);
                            top.clip.includes.push(ClipShape::RoundedRect(transformed));
                        }
                    }
                }
                DisplayListCommand::ClipPath { ops, clip_op, .. } => {
                    if let Some(top) = stack.last_mut() {
                        let mut min_x = f32::INFINITY;
                        let mut min_y = f32::INFINITY;
                        let mut max_x = f32::NEG_INFINITY;
                        let mut max_y = f32::NEG_INFINITY;
                        for op in ops {
                            let pts: &[(f32, f32)] = match *op {
                                PathOp::MoveTo { x, y } | PathOp::LineTo { x, y } => &[(x, y)],
                                PathOp::QuadTo { cp_x, cp_y, x, y } => &[(cp_x, cp_y), (x, y)],
                                PathOp::CubicTo {
                                    cp1_x,
                                    cp1_y,
                                    cp2_x,
                                    cp2_y,
                                    x,
                                    y,
                                } => &[(cp1_x, cp1_y), (cp2_x, cp2_y), (x, y)],
                                PathOp::Close => &[],
                            };
                            for &(px, py) in pts {
                                let tp = transform_point(top.matrix, px, py);
                                min_x = min_x.min(tp.0);
                                min_y = min_y.min(tp.1);
                                max_x = max_x.max(tp.0);
                                max_y = max_y.max(tp.1);
                            }
                        }
                        if min_x.is_finite() && *clip_op != CLIP_OP_DIFFERENCE {
                            let b = ClipRectBounds {
                                x0: min_x,
                                y0: min_y,
                                x1: max_x,
                                y1: max_y,
                            };
                            top.clip.bounds = top.clip.bounds.intersect(b);
                        }
                    }
                }
                DisplayListCommand::Clear(color) => {
                    let rgba = color_to_rgba8(*color);
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    fill_clear(dst, dw, dh, ox, oy, clip, rgba);
                }
                DisplayListCommand::DrawRect {
                    rect,
                    paint,
                    gradient,
                } => {
                    let m = stack.last().unwrap().matrix;
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    draw_rect_cmd(
                        dst,
                        dw,
                        dh,
                        ox,
                        oy,
                        clip,
                        m,
                        *rect,
                        *paint,
                        gradient.as_ref(),
                    );
                }
                DisplayListCommand::DrawRoundedRect {
                    rrect,
                    paint,
                    gradient,
                } => {
                    let m = stack.last().unwrap().matrix;
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    draw_rrect_cmd(
                        dst,
                        dw,
                        dh,
                        ox,
                        oy,
                        clip,
                        m,
                        *rrect,
                        *paint,
                        gradient.as_ref(),
                    );
                }
                DisplayListCommand::DrawLine { p0, p1, paint, .. } => {
                    let m = stack.last().unwrap().matrix;
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    draw_line_cmd(dst, dw, dh, ox, oy, clip, m, *p0, *p1, *paint);
                }
                DisplayListCommand::DrawPath {
                    ops,
                    paint,
                    gradient,
                    ..
                } => {
                    let m = stack.last().unwrap().matrix;
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    draw_path_cmd(dst, dw, dh, ox, oy, clip, m, ops, *paint, gradient.as_ref());
                }
                DisplayListCommand::DrawGlyphRun {
                    font_face_id,
                    font_size,
                    origin_x,
                    origin_y,
                    glyphs,
                    paint,
                    ..
                } => {
                    let m = stack.last().unwrap().matrix;
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    draw_glyph_run_cmd(
                        dst,
                        dw,
                        dh,
                        ox,
                        oy,
                        clip,
                        m,
                        resources.text,
                        *font_face_id,
                        *font_size,
                        *origin_x,
                        *origin_y,
                        glyphs,
                        *paint,
                    );
                }
                DisplayListCommand::DrawImage {
                    image_id,
                    src_rect,
                    dst_rect,
                    opacity,
                } => {
                    let m = stack.last().unwrap().matrix;
                    let (dst, dw, dh, ox, oy, clip) =
                        active_target_mut(&mut self.pixels, self.width, self.height, &mut stack);
                    draw_image_cmd(
                        dst,
                        dw,
                        dh,
                        ox,
                        oy,
                        clip,
                        m,
                        resources.image,
                        *image_id,
                        *src_rect,
                        *dst_rect,
                        *opacity,
                    );
                }
            }
        }

        self.present_to_window();
        Ok(())
    }

    fn width(&self) -> i32 {
        self.width
    }

    fn height(&self) -> i32 {
        self.height
    }

    fn read_rgba8(&self) -> Option<&[u8]> {
        Some(&self.pixels)
    }

    fn backend_name(&self) -> String {
        "Software".to_string()
    }
}

fn active_target_mut<'a>(
    root_pixels: &'a mut [u8],
    root_w: i32,
    root_h: i32,
    stack: &'a mut [CanvasState],
) -> (&'a mut [u8], i32, i32, i32, i32, ClipState) {
    let top_clip = stack.last().unwrap().clip.clone();
    for state in stack.iter_mut().rev() {
        if let Some(layer) = &mut state.layer {
            return (
                &mut layer.pixels,
                layer.width,
                layer.height,
                layer.origin_x,
                layer.origin_y,
                top_clip,
            );
        }
    }
    (root_pixels, root_w, root_h, 0, 0, top_clip)
}

fn identity_matrix() -> NativeMatrix3x2F {
    NativeMatrix3x2F {
        m11: 1.0,
        m12: 0.0,
        m21: 0.0,
        m22: 1.0,
        m31: 0.0,
        m32: 0.0,
    }
}

fn mul_matrix(a: NativeMatrix3x2F, b: NativeMatrix3x2F) -> NativeMatrix3x2F {
    NativeMatrix3x2F {
        m11: a.m11 * b.m11 + a.m12 * b.m21,
        m12: a.m11 * b.m12 + a.m12 * b.m22,
        m21: a.m21 * b.m11 + a.m22 * b.m21,
        m22: a.m21 * b.m12 + a.m22 * b.m22,
        m31: a.m31 * b.m11 + a.m32 * b.m21 + b.m31,
        m32: a.m31 * b.m12 + a.m32 * b.m22 + b.m32,
    }
}

fn transform_point(m: NativeMatrix3x2F, x: f32, y: f32) -> (f32, f32) {
    (x * m.m11 + y * m.m21 + m.m31, x * m.m12 + y * m.m22 + m.m32)
}

fn transform_rect_bounds(m: NativeMatrix3x2F, r: NativeRectF) -> ClipRectBounds {
    let corners = [
        transform_point(m, r.x, r.y),
        transform_point(m, r.x + r.width, r.y),
        transform_point(m, r.x + r.width, r.y + r.height),
        transform_point(m, r.x, r.y + r.height),
    ];
    let mut x0 = f32::INFINITY;
    let mut y0 = f32::INFINITY;
    let mut x1 = f32::NEG_INFINITY;
    let mut y1 = f32::NEG_INFINITY;
    for (cx, cy) in corners {
        x0 = x0.min(cx);
        y0 = y0.min(cy);
        x1 = x1.max(cx);
        y1 = y1.max(cy);
    }
    ClipRectBounds { x0, y0, x1, y1 }
}

fn transform_rrect(m: NativeMatrix3x2F, rr: NativeRoundedRectF) -> NativeRoundedRectF {
    let sx = (m.m11 * m.m11 + m.m12 * m.m12).sqrt();
    let sy = (m.m21 * m.m21 + m.m22 * m.m22).sqrt();
    let b = transform_rect_bounds(m, rr.rect);
    NativeRoundedRectF {
        rect: NativeRectF {
            x: b.x0,
            y: b.y0,
            width: (b.x1 - b.x0).max(0.0),
            height: (b.y1 - b.y0).max(0.0),
        },
        top_left_x: rr.top_left_x * sx,
        top_left_y: rr.top_left_y * sy,
        top_right_x: rr.top_right_x * sx,
        top_right_y: rr.top_right_y * sy,
        bottom_right_x: rr.bottom_right_x * sx,
        bottom_right_y: rr.bottom_right_y * sy,
        bottom_left_x: rr.bottom_left_x * sx,
        bottom_left_y: rr.bottom_left_y * sy,
    }
}

fn color_to_rgba8(c: NativeColorF) -> [u8; 4] {
    [
        (c.r.clamp(0.0, 1.0) * 255.0).round() as u8,
        (c.g.clamp(0.0, 1.0) * 255.0).round() as u8,
        (c.b.clamp(0.0, 1.0) * 255.0).round() as u8,
        (c.a.clamp(0.0, 1.0) * 255.0).round() as u8,
    ]
}

fn blend_pixel(dst: &mut [u8], src: [u8; 4], blend_mode: u32) {
    match blend_mode {
        BLEND_CLEAR => {
            dst[0] = 0;
            dst[1] = 0;
            dst[2] = 0;
            dst[3] = 0;
        }
        BLEND_SOURCE => {
            dst.copy_from_slice(&src);
        }
        BLEND_MULTIPLY => {
            let sa = src[3] as f32 / 255.0;
            let da = dst[3] as f32 / 255.0;
            let inv_sa = 1.0 - sa;
            for i in 0..3 {
                let sc = (src[i] as f32 / 255.0) * sa;
                let dc = (dst[i] as f32 / 255.0) * da;
                let out = (sc * dc) + sc * (1.0 - da) + dc * inv_sa;
                let oa = sa + da * inv_sa;
                let unprem = if oa > 0.0 { out / oa } else { 0.0 };
                dst[i] = (unprem.clamp(0.0, 1.0) * 255.0).round() as u8;
            }
            dst[3] = ((sa + da * inv_sa).clamp(0.0, 1.0) * 255.0).round() as u8;
        }
        BLEND_SCREEN => {
            let sa = src[3] as f32 / 255.0;
            let da = dst[3] as f32 / 255.0;
            let inv_sa = 1.0 - sa;
            for i in 0..3 {
                let sc = (src[i] as f32 / 255.0) * sa;
                let dc = (dst[i] as f32 / 255.0) * da;
                let out = sc + dc - sc * dc;
                let oa = sa + da * inv_sa;
                let unprem = if oa > 0.0 { out / oa } else { 0.0 };
                dst[i] = (unprem.clamp(0.0, 1.0) * 255.0).round() as u8;
            }
            dst[3] = ((sa + da * inv_sa).clamp(0.0, 1.0) * 255.0).round() as u8;
        }
        _ => {
            // SourceOver
            if src[3] == 255 {
                dst.copy_from_slice(&src);
                return;
            }
            if src[3] == 0 {
                return;
            }
            let sa = src[3] as f32 / 255.0;
            let da = dst[3] as f32 / 255.0;
            let out_a = sa + da * (1.0 - sa);
            if out_a <= 0.0 {
                dst.copy_from_slice(&[0, 0, 0, 0]);
                return;
            }
            for i in 0..3 {
                let sc = src[i] as f32 / 255.0;
                let dc = dst[i] as f32 / 255.0;
                let out_c = (sc * sa + dc * da * (1.0 - sa)) / out_a;
                dst[i] = (out_c.clamp(0.0, 1.0) * 255.0).round() as u8;
            }
            dst[3] = (out_a.clamp(0.0, 1.0) * 255.0).round() as u8;
        }
    }
}

#[inline]
fn put_pixel(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: &ClipState,
    px: i32,
    py: i32,
    src: [u8; 4],
    blend_mode: u32,
) {
    let lx = px - ox;
    let ly = py - oy;
    if lx < 0 || ly < 0 || lx >= dw || ly >= dh {
        return;
    }
    if !clip.contains(px as f32 + 0.5, py as f32 + 0.5) {
        return;
    }
    let idx = ((ly as usize) * (dw as usize) + (lx as usize)) * 4;
    blend_pixel(&mut dst[idx..idx + 4], src, blend_mode);
}

fn fill_clear(dst: &mut [u8], dw: i32, dh: i32, ox: i32, oy: i32, clip: ClipState, rgba: [u8; 4]) {
    if clip.bounds.is_empty() {
        return;
    }
    let x0 = (clip.bounds.x0.floor() as i32).max(ox);
    let y0 = (clip.bounds.y0.floor() as i32).max(oy);
    let x1 = (clip.bounds.x1.ceil() as i32).min(ox + dw);
    let y1 = (clip.bounds.y1.ceil() as i32).min(oy + dh);
    if clip.includes.is_empty() && clip.excludes.is_empty() {
        // Fast path: rectangular clip only. Pixel centers must lie inside the clip bounds.
        let (cx0, cy0, cx1, cy1) = center_span(&clip.bounds, x0, y0, x1, y1);
        if cx0 >= cx1 || cy0 >= cy1 {
            return;
        }
        if cx0 == ox && cx1 == ox + dw && cy0 == oy && cy1 == oy + dh {
            fill_span(dst, rgba);
            return;
        }
        for py in cy0..cy1 {
            fill_row(dst, dw, ox, oy, py, cx0, cx1, rgba);
        }
        return;
    }
    for py in y0..y1 {
        for px in x0..x1 {
            put_pixel(dst, dw, dh, ox, oy, &clip, px, py, rgba, BLEND_SOURCE);
        }
    }
}

/// Integer pixel span whose centers (px + 0.5) lie inside `b`, clamped to `[x0,x1) x [y0,y1)`.
#[inline]
fn center_span(b: &ClipRectBounds, x0: i32, y0: i32, x1: i32, y1: i32) -> (i32, i32, i32, i32) {
    let sx0 = ((b.x0 - 0.5).ceil() as i32).max(x0);
    let sx1 = ((b.x1 - 0.5).ceil() as i32).min(x1);
    let sy0 = ((b.y0 - 0.5).ceil() as i32).max(y0);
    let sy1 = ((b.y1 - 0.5).ceil() as i32).min(y1);
    (sx0, sy0, sx1, sy1)
}

#[inline]
fn fill_span(dst: &mut [u8], rgba: [u8; 4]) {
    for px in dst.chunks_exact_mut(4) {
        px.copy_from_slice(&rgba);
    }
}

#[inline]
fn fill_row(dst: &mut [u8], dw: i32, ox: i32, oy: i32, py: i32, x0: i32, x1: i32, rgba: [u8; 4]) {
    let row = ((py - oy) as usize) * (dw as usize);
    let start = (row + (x0 - ox) as usize) * 4;
    let end = (row + (x1 - ox) as usize) * 4;
    fill_span(&mut dst[start..end], rgba);
}

#[inline]
fn div255(x: u32) -> u32 {
    let t = x + 128;
    (t + (t >> 8)) >> 8
}

/// Fixed-point SourceOver blend of `rgba` over a row span (opaque destination pixels use the
/// integer path, others fall back to the generic blend).
#[inline]
fn blend_row_source_over(dst: &mut [u8], rgba: [u8; 4]) {
    let a = rgba[3] as u32;
    if a == 0 {
        return;
    }
    let ia = 255 - a;
    for px in dst.chunks_exact_mut(4) {
        if px[3] == 255 {
            px[0] = div255(rgba[0] as u32 * a + px[0] as u32 * ia) as u8;
            px[1] = div255(rgba[1] as u32 * a + px[1] as u32 * ia) as u8;
            px[2] = div255(rgba[2] as u32 * a + px[2] as u32 * ia) as u8;
        } else {
            blend_pixel(px, rgba, BLEND_SOURCE_OVER);
        }
    }
}

fn composite_layer(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    layer: &LayerTarget,
) {
    for ly in 0..layer.height {
        for lx in 0..layer.width {
            let lidx = ((ly as usize) * (layer.width as usize) + (lx as usize)) * 4;
            let mut src = [
                layer.pixels[lidx],
                layer.pixels[lidx + 1],
                layer.pixels[lidx + 2],
                layer.pixels[lidx + 3],
            ];
            src[3] = ((src[3] as f32) * layer.opacity).round() as u8;
            if src[3] > 0 {
                put_pixel(
                    dst,
                    dw,
                    dh,
                    ox,
                    oy,
                    &clip,
                    layer.origin_x + lx,
                    layer.origin_y + ly,
                    src,
                    BLEND_SOURCE_OVER,
                );
            }
        }
    }
}

fn sample_gradient(g: &GradientDesc, m: NativeMatrix3x2F, sx: f32, sy: f32) -> [u8; 4] {
    if g.stops.is_empty() {
        return [0, 0, 0, 0];
    }
    if g.stops.len() == 1 {
        return color_to_rgba8(g.stops[0].color);
    }
    let raw_t = if g.kind == 2 {
        let c = transform_point(m, g.start_or_center.x, g.start_or_center.y);
        let scale = ((m.m11 * m.m11 + m.m12 * m.m12).sqrt()
            + (m.m21 * m.m21 + m.m22 * m.m22).sqrt())
            * 0.5;
        let r = (g.radius * scale.max(1e-6)).max(1e-6);
        let dx = sx - c.0;
        let dy = sy - c.1;
        (dx * dx + dy * dy).sqrt() / r
    } else {
        let p0 = transform_point(m, g.start_or_center.x, g.start_or_center.y);
        let p1 = transform_point(m, g.end_point.x, g.end_point.y);
        let vx = p1.0 - p0.0;
        let vy = p1.1 - p0.1;
        let len2 = vx * vx + vy * vy;
        if len2 < 1e-8 {
            0.0
        } else {
            ((sx - p0.0) * vx + (sy - p0.1) * vy) / len2
        }
    };

    let t = match g.spread {
        1 => {
            let m2 = raw_t.rem_euclid(2.0);
            if m2 > 1.0 { 2.0 - m2 } else { m2 }
        }
        2 => raw_t.rem_euclid(1.0),
        _ => raw_t.clamp(0.0, 1.0),
    };

    let first = &g.stops[0];
    if t <= first.offset {
        return color_to_rgba8(first.color);
    }
    for win in g.stops.windows(2) {
        let a = &win[0];
        let b = &win[1];
        if t <= b.offset {
            let span = (b.offset - a.offset).max(1e-6);
            let f = ((t - a.offset) / span).clamp(0.0, 1.0);
            let c = NativeColorF {
                r: a.color.r + (b.color.r - a.color.r) * f,
                g: a.color.g + (b.color.g - a.color.g) * f,
                b: a.color.b + (b.color.b - a.color.b) * f,
                a: a.color.a + (b.color.a - a.color.a) * f,
            };
            return color_to_rgba8(c);
        }
    }
    color_to_rgba8(g.stops[g.stops.len() - 1].color)
}

#[allow(clippy::too_many_arguments)]
fn draw_rect_cmd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    m: NativeMatrix3x2F,
    rect: NativeRectF,
    paint: NativePaintDesc,
    gradient: Option<&GradientDesc>,
) {
    let rgba = color_to_rgba8(paint.color);
    let p0 = transform_point(m, rect.x, rect.y);
    let p1 = transform_point(m, rect.x + rect.width, rect.y);
    let p2 = transform_point(m, rect.x + rect.width, rect.y + rect.height);
    let p3 = transform_point(m, rect.x, rect.y + rect.height);

    if paint.style == PAINT_STYLE_STROKE {
        let sw = paint.stroke_width.max(1.0);
        rasterize_thick_segment(
            dst,
            dw,
            dh,
            ox,
            oy,
            &clip,
            p0,
            p1,
            sw,
            rgba,
            paint.blend_mode,
        );
        rasterize_thick_segment(
            dst,
            dw,
            dh,
            ox,
            oy,
            &clip,
            p1,
            p2,
            sw,
            rgba,
            paint.blend_mode,
        );
        rasterize_thick_segment(
            dst,
            dw,
            dh,
            ox,
            oy,
            &clip,
            p2,
            p3,
            sw,
            rgba,
            paint.blend_mode,
        );
        rasterize_thick_segment(
            dst,
            dw,
            dh,
            ox,
            oy,
            &clip,
            p3,
            p0,
            sw,
            rgba,
            paint.blend_mode,
        );
        return;
    }

    // Fast path for axis-aligned matrices.
    if m.m12.abs() < 1e-6 && m.m21.abs() < 1e-6 {
        let b = transform_rect_bounds(m, rect);
        if gradient.is_none()
            && paint.blend_mode == BLEND_SOURCE_OVER
            && clip.includes.is_empty()
            && clip.excludes.is_empty()
        {
            let r = b.intersect(clip.bounds);
            if r.is_empty() {
                return;
            }
            let (sx0, sy0, sx1, sy1) = center_span(&r, ox, oy, ox + dw, oy + dh);
            if sx0 >= sx1 || sy0 >= sy1 {
                return;
            }
            for py in sy0..sy1 {
                if rgba[3] == 255 {
                    fill_row(dst, dw, ox, oy, py, sx0, sx1, rgba);
                } else {
                    let row = ((py - oy) as usize) * (dw as usize);
                    let start = (row + (sx0 - ox) as usize) * 4;
                    let end = (row + (sx1 - ox) as usize) * 4;
                    blend_row_source_over(&mut dst[start..end], rgba);
                }
            }
            return;
        }
        let x0 = (b.x0.floor() as i32).max(ox);
        let y0 = (b.y0.floor() as i32).max(oy);
        let x1 = (b.x1.ceil() as i32).min(ox + dw);
        let y1 = (b.y1.ceil() as i32).min(oy + dh);
        for py in y0..y1 {
            for px in x0..x1 {
                let cx = px as f32 + 0.5;
                let cy = py as f32 + 0.5;
                if cx >= b.x0 && cx < b.x1 && cy >= b.y0 && cy < b.y1 {
                    let px_rgba = gradient
                        .map(|g| sample_gradient(g, m, cx, cy))
                        .unwrap_or(rgba);
                    put_pixel(dst, dw, dh, ox, oy, &clip, px, py, px_rgba, paint.blend_mode);
                }
            }
        }
    } else {
        rasterize_polygon_even_odd(
            dst,
            dw,
            dh,
            ox,
            oy,
            &clip,
            &[p0, p1, p2, p3],
            rgba,
            paint.blend_mode,
        );
    }
}

fn point_in_rounded_rect(px: f32, py: f32, rr: &NativeRoundedRectF) -> bool {
    let x0 = rr.rect.x;
    let y0 = rr.rect.y;
    let x1 = rr.rect.x + rr.rect.width;
    let y1 = rr.rect.y + rr.rect.height;
    if px < x0 || px >= x1 || py < y0 || py >= y1 {
        return false;
    }
    let half_w = rr.rect.width * 0.5;
    let half_h = rr.rect.height * 0.5;

    let check_corner = |cx: f32, cy: f32, rx: f32, ry: f32| -> bool {
        let rx = rx.min(half_w).max(0.0);
        let ry = ry.min(half_h).max(0.0);
        if rx <= 0.0 || ry <= 0.0 {
            return true;
        }
        let dx = (px - cx) / rx;
        let dy = (py - cy) / ry;
        dx * dx + dy * dy <= 1.0
    };

    if px < x0 + rr.top_left_x && py < y0 + rr.top_left_y {
        return check_corner(
            x0 + rr.top_left_x,
            y0 + rr.top_left_y,
            rr.top_left_x,
            rr.top_left_y,
        );
    }
    if px > x1 - rr.top_right_x && py < y0 + rr.top_right_y {
        return check_corner(
            x1 - rr.top_right_x,
            y0 + rr.top_right_y,
            rr.top_right_x,
            rr.top_right_y,
        );
    }
    if px > x1 - rr.bottom_right_x && py > y1 - rr.bottom_right_y {
        return check_corner(
            x1 - rr.bottom_right_x,
            y1 - rr.bottom_right_y,
            rr.bottom_right_x,
            rr.bottom_right_y,
        );
    }
    if px < x0 + rr.bottom_left_x && py > y1 - rr.bottom_left_y {
        return check_corner(
            x0 + rr.bottom_left_x,
            y1 - rr.bottom_left_y,
            rr.bottom_left_x,
            rr.bottom_left_y,
        );
    }
    true
}

#[allow(clippy::too_many_arguments)]
fn draw_rrect_cmd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    m: NativeMatrix3x2F,
    rrect: NativeRoundedRectF,
    paint: NativePaintDesc,
    gradient: Option<&GradientDesc>,
) {
    let rgba = color_to_rgba8(paint.color);
    let tr = transform_rrect(m, rrect);
    let half_stroke = if paint.style == PAINT_STYLE_STROKE {
        paint.stroke_width.max(1.0) * 0.5
    } else {
        0.0
    };

    let outer = NativeRoundedRectF {
        rect: NativeRectF {
            x: tr.rect.x - half_stroke,
            y: tr.rect.y - half_stroke,
            width: tr.rect.width + 2.0 * half_stroke,
            height: tr.rect.height + 2.0 * half_stroke,
        },
        top_left_x: tr.top_left_x + half_stroke,
        top_left_y: tr.top_left_y + half_stroke,
        top_right_x: tr.top_right_x + half_stroke,
        top_right_y: tr.top_right_y + half_stroke,
        bottom_right_x: tr.bottom_right_x + half_stroke,
        bottom_right_y: tr.bottom_right_y + half_stroke,
        bottom_left_x: tr.bottom_left_x + half_stroke,
        bottom_left_y: tr.bottom_left_y + half_stroke,
    };

    let inner = NativeRoundedRectF {
        rect: NativeRectF {
            x: tr.rect.x + half_stroke,
            y: tr.rect.y + half_stroke,
            width: (tr.rect.width - 2.0 * half_stroke).max(0.0),
            height: (tr.rect.height - 2.0 * half_stroke).max(0.0),
        },
        top_left_x: (tr.top_left_x - half_stroke).max(0.0),
        top_left_y: (tr.top_left_y - half_stroke).max(0.0),
        top_right_x: (tr.top_right_x - half_stroke).max(0.0),
        top_right_y: (tr.top_right_y - half_stroke).max(0.0),
        bottom_right_x: (tr.bottom_right_x - half_stroke).max(0.0),
        bottom_right_y: (tr.bottom_right_y - half_stroke).max(0.0),
        bottom_left_x: (tr.bottom_left_x - half_stroke).max(0.0),
        bottom_left_y: (tr.bottom_left_y - half_stroke).max(0.0),
    };

    let x0 = (outer.rect.x.floor() as i32).max(ox);
    let y0 = (outer.rect.y.floor() as i32).max(oy);
    let x1 = ((outer.rect.x + outer.rect.width).ceil() as i32).min(ox + dw);
    let y1 = ((outer.rect.y + outer.rect.height).ceil() as i32).min(oy + dh);

    for py in y0..y1 {
        for px in x0..x1 {
            let cx = px as f32 + 0.5;
            let cy = py as f32 + 0.5;
            let inside = if paint.style == PAINT_STYLE_STROKE {
                point_in_rounded_rect(cx, cy, &outer) && !point_in_rounded_rect(cx, cy, &inner)
            } else {
                point_in_rounded_rect(cx, cy, &tr)
            };
            if inside {
                let px_rgba = gradient
                    .map(|g| sample_gradient(g, m, cx, cy))
                    .unwrap_or(rgba);
                put_pixel(dst, dw, dh, ox, oy, &clip, px, py, px_rgba, paint.blend_mode);
            }
        }
    }
}

fn draw_image_cmd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    m: NativeMatrix3x2F,
    images: Option<&ImageSubsystem>,
    image_id: u64,
    src_rect: NativeRectF,
    dst_rect: NativeRectF,
    opacity: f32,
) {
    let Some(images) = images else {
        return;
    };
    let Some(img) = images.get_image(image_id) else {
        return;
    };
    if dst_rect.width <= 0.0
        || dst_rect.height <= 0.0
        || src_rect.width <= 0.0
        || src_rect.height <= 0.0
    {
        return;
    }
    let alpha_scale = opacity.clamp(0.0, 1.0);
    if alpha_scale <= 0.0 {
        return;
    }

    let det = m.m11 * m.m22 - m.m12 * m.m21;
    if det.abs() < 1e-8 {
        return;
    }
    let inv_det = 1.0 / det;

    let bounds = transform_rect_bounds(m, dst_rect);
    let x0 = (bounds.x0.floor() as i32).max(ox);
    let y0 = (bounds.y0.floor() as i32).max(oy);
    let x1 = (bounds.x1.ceil() as i32).min(ox + dw);
    let y1 = (bounds.y1.ceil() as i32).min(oy + dh);

    let max_sx = (img.width as i32) - 1;
    let max_sy = (img.height as i32) - 1;
    if max_sx < 0 || max_sy < 0 {
        return;
    }

    for py in y0..y1 {
        for px in x0..x1 {
            let cx = px as f32 + 0.5;
            let cy = py as f32 + 0.5;
            let dx = cx - m.m31;
            let dy = cy - m.m32;
            let ux = (dx * m.m22 - dy * m.m21) * inv_det;
            let uy = (dy * m.m11 - dx * m.m12) * inv_det;

            if ux < dst_rect.x
                || ux >= dst_rect.x + dst_rect.width
                || uy < dst_rect.y
                || uy >= dst_rect.y + dst_rect.height
            {
                continue;
            }

            let u = (ux - dst_rect.x) / dst_rect.width;
            let v = (uy - dst_rect.y) / dst_rect.height;
            let sx = (src_rect.x + u * src_rect.width).floor() as i32;
            let sy = (src_rect.y + v * src_rect.height).floor() as i32;
            let sx = sx.clamp(0, max_sx) as usize;
            let sy = sy.clamp(0, max_sy) as usize;

            let idx = (sy * (img.width as usize) + sx) * 4;
            let mut src = [
                img.rgba8[idx],
                img.rgba8[idx + 1],
                img.rgba8[idx + 2],
                img.rgba8[idx + 3],
            ];
            src[3] = ((src[3] as f32) * alpha_scale).round() as u8;
            if src[3] > 0 {
                put_pixel(dst, dw, dh, ox, oy, &clip, px, py, src, BLEND_SOURCE_OVER);
            }
        }
    }
}

fn draw_glyph_run_cmd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    m: NativeMatrix3x2F,
    text: Option<&TextSubsystem>,
    font_face_id: u64,
    font_size: f32,
    origin_x: f32,
    origin_y: f32,
    glyphs: &[NativePositionedGlyph],
    paint: NativePaintDesc,
) {
    let Some(text) = text else {
        return;
    };
    let base_rgba = color_to_rgba8(paint.color);
    let mut pen_x = origin_x;
    let pen_y = origin_y;

    for glyph in glyphs {
        if let Some(raster) = text.rasterize_glyph(font_face_id, font_size, glyph.glyph_id as u16) {
            let gx = pen_x + glyph.offset_x + raster.left as f32;
            let gy = pen_y - glyph.offset_y - raster.top as f32;
            let w = raster.width as usize;
            let h = raster.height as usize;

            for row in 0..h {
                for col in 0..w {
                    let coverage = raster.alpha[row * w + col];
                    if coverage == 0 {
                        continue;
                    }
                    let mut src = base_rgba;
                    src[3] = ((src[3] as u16 * coverage as u16 + 127) / 255) as u8;
                    if src[3] == 0 {
                        continue;
                    }
                    let (px, py) = transform_point(m, gx + col as f32 + 0.5, gy + row as f32 + 0.5);
                    put_pixel(
                        dst,
                        dw,
                        dh,
                        ox,
                        oy,
                        &clip,
                        px.floor() as i32,
                        py.floor() as i32,
                        src,
                        paint.blend_mode,
                    );
                }
            }
        }
        pen_x += glyph.advance_x;
    }
}

fn draw_line_cmd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    m: NativeMatrix3x2F,
    p0: NativePointF,
    p1: NativePointF,
    paint: NativePaintDesc,
) {
    let rgba = color_to_rgba8(paint.color);
    let tp0 = transform_point(m, p0.x, p0.y);
    let tp1 = transform_point(m, p1.x, p1.y);
    let sw = paint.stroke_width.max(1.0);
    rasterize_thick_segment(
        dst,
        dw,
        dh,
        ox,
        oy,
        &clip,
        tp0,
        tp1,
        sw,
        rgba,
        paint.blend_mode,
    );
}

fn rasterize_thick_segment(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: &ClipState,
    p0: (f32, f32),
    p1: (f32, f32),
    width: f32,
    rgba: [u8; 4],
    blend_mode: u32,
) {
    let radius = (width * 0.5).max(0.5);
    let r2 = radius * radius;
    let x0 = (p0.0.min(p1.0) - radius).floor() as i32;
    let y0 = (p0.1.min(p1.1) - radius).floor() as i32;
    let x1 = (p0.0.max(p1.0) + radius).ceil() as i32;
    let y1 = (p0.1.max(p1.1) + radius).ceil() as i32;

    let vx = p1.0 - p0.0;
    let vy = p1.1 - p0.1;
    let len2 = vx * vx + vy * vy;

    for py in y0.max(oy)..=y1.min(oy + dh - 1) {
        for px in x0.max(ox)..=x1.min(ox + dw - 1) {
            let cx = px as f32 + 0.5;
            let cy = py as f32 + 0.5;
            let t = if len2 > 1e-6 {
                (((cx - p0.0) * vx + (cy - p0.1) * vy) / len2).clamp(0.0, 1.0)
            } else {
                0.0
            };
            let proj_x = p0.0 + t * vx;
            let proj_y = p0.1 + t * vy;
            let dx = cx - proj_x;
            let dy = cy - proj_y;
            if dx * dx + dy * dy <= r2 {
                put_pixel(dst, dw, dh, ox, oy, clip, px, py, rgba, blend_mode);
            }
        }
    }
}

#[allow(clippy::too_many_arguments)]
fn draw_path_cmd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: ClipState,
    m: NativeMatrix3x2F,
    ops: &[PathOp],
    paint: NativePaintDesc,
    _gradient: Option<&GradientDesc>,
) {
    let mut subpaths: Vec<(Vec<(f32, f32)>, bool)> = Vec::new();
    let mut current: Vec<(f32, f32)> = Vec::new();
    let mut cur_pt = (0.0f32, 0.0f32);

    for op in ops {
        match *op {
            PathOp::MoveTo { x, y } => {
                if !current.is_empty() {
                    subpaths.push((std::mem::take(&mut current), false));
                }
                let tp = transform_point(m, x, y);
                cur_pt = tp;
                current.push(tp);
            }
            PathOp::LineTo { x, y } => {
                let tp = transform_point(m, x, y);
                if current.is_empty() {
                    current.push(cur_pt);
                }
                cur_pt = tp;
                current.push(tp);
            }
            PathOp::QuadTo { cp_x, cp_y, x, y } => {
                let cp = transform_point(m, cp_x, cp_y);
                let end = transform_point(m, x, y);
                if current.is_empty() {
                    current.push(cur_pt);
                }
                const STEPS: usize = 16;
                for i in 1..=STEPS {
                    let t = i as f32 / STEPS as f32;
                    let mt = 1.0 - t;
                    let px = mt * mt * cur_pt.0 + 2.0 * mt * t * cp.0 + t * t * end.0;
                    let py = mt * mt * cur_pt.1 + 2.0 * mt * t * cp.1 + t * t * end.1;
                    current.push((px, py));
                }
                cur_pt = end;
            }
            PathOp::CubicTo {
                cp1_x,
                cp1_y,
                cp2_x,
                cp2_y,
                x,
                y,
            } => {
                let c1 = transform_point(m, cp1_x, cp1_y);
                let c2 = transform_point(m, cp2_x, cp2_y);
                let end = transform_point(m, x, y);
                if current.is_empty() {
                    current.push(cur_pt);
                }
                const STEPS: usize = 16;
                for i in 1..=STEPS {
                    let t = i as f32 / STEPS as f32;
                    let mt = 1.0 - t;
                    let px = mt * mt * mt * cur_pt.0
                        + 3.0 * mt * mt * t * c1.0
                        + 3.0 * mt * t * t * c2.0
                        + t * t * t * end.0;
                    let py = mt * mt * mt * cur_pt.1
                        + 3.0 * mt * mt * t * c1.1
                        + 3.0 * mt * t * t * c2.1
                        + t * t * t * end.1;
                    current.push((px, py));
                }
                cur_pt = end;
            }
            PathOp::Close => {
                if !current.is_empty() {
                    let first = current[0];
                    cur_pt = first;
                    subpaths.push((std::mem::take(&mut current), true));
                }
            }
        }
    }
    if !current.is_empty() {
        subpaths.push((current, false));
    }

    let rgba = color_to_rgba8(paint.color);
    if paint.style == PAINT_STYLE_STROKE {
        let sw = paint.stroke_width.max(1.0);
        for (pts, closed) in &subpaths {
            for win in pts.windows(2) {
                rasterize_thick_segment(
                    dst,
                    dw,
                    dh,
                    ox,
                    oy,
                    &clip,
                    win[0],
                    win[1],
                    sw,
                    rgba,
                    paint.blend_mode,
                );
            }
            if *closed && pts.len() >= 2 {
                rasterize_thick_segment(
                    dst,
                    dw,
                    dh,
                    ox,
                    oy,
                    &clip,
                    pts[pts.len() - 1],
                    pts[0],
                    sw,
                    rgba,
                    paint.blend_mode,
                );
            }
        }
    } else {
        for (pts, _) in &subpaths {
            if pts.len() >= 3 {
                rasterize_polygon_even_odd(dst, dw, dh, ox, oy, &clip, pts, rgba, paint.blend_mode);
            }
        }
    }
}

fn rasterize_polygon_even_odd(
    dst: &mut [u8],
    dw: i32,
    dh: i32,
    ox: i32,
    oy: i32,
    clip: &ClipState,
    pts: &[(f32, f32)],
    rgba: [u8; 4],
    blend_mode: u32,
) {
    if pts.len() < 3 {
        return;
    }
    let mut min_y = f32::INFINITY;
    let mut max_y = f32::NEG_INFINITY;
    for &(_, y) in pts {
        min_y = min_y.min(y);
        max_y = max_y.max(y);
    }
    let y0 = (min_y.floor() as i32).max(oy);
    let y1 = (max_y.ceil() as i32).min(oy + dh);
    let mut xs = Vec::new();

    for py in y0..y1 {
        let sy = py as f32 + 0.5;
        xs.clear();
        for i in 0..pts.len() {
            let (ax, ay) = pts[i];
            let (bx, by) = pts[(i + 1) % pts.len()];
            if (ay <= sy && by > sy) || (by <= sy && ay > sy) {
                let x = ax + (sy - ay) * (bx - ax) / (by - ay);
                xs.push(x);
            }
        }
        xs.sort_by(|a, b| a.total_cmp(b));
        for pair in xs.chunks_exact(2) {
            let start_x = (pair[0].floor() as i32).max(ox);
            let end_x = (pair[1].ceil() as i32).min(ox + dw);
            for px in start_x..end_x {
                let sx = px as f32 + 0.5;
                if sx >= pair[0] && sx < pair[1] {
                    put_pixel(dst, dw, dh, ox, oy, clip, px, py, rgba, blend_mode);
                }
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::ffi::types::NativeRoundedRectF;
    use std::time::Instant;

    fn paint(r: f32, g: f32, b: f32, a: f32, style: u32) -> NativePaintDesc {
        NativePaintDesc {
            color: NativeColorF { r, g, b, a },
            style,
            stroke_width: 1.0,
            blend_mode: BLEND_SOURCE_OVER,
            anti_alias: 1,
            _pad0: 0,
            _pad1: 0,
            _pad2: 0,
            ..Default::default()
        }
    }

    fn rect(x: f32, y: f32, w: f32, h: f32) -> NativeRectF {
        NativeRectF {
            x,
            y,
            width: w,
            height: h,
        }
    }

    fn simulated_wpf_window(glyphs: Option<(u64, Vec<NativePositionedGlyph>)>) -> DisplayList {
        let mut cmds = vec![DisplayListCommand::Clear(NativeColorF {
            r: 1.0,
            g: 1.0,
            b: 1.0,
            a: 1.0,
        })];
        for i in 0..10 {
            let y = 20.0 + i as f32 * 60.0;
            cmds.push(DisplayListCommand::Save);
            cmds.push(DisplayListCommand::Translate { dx: 20.0, dy: y });
            cmds.push(DisplayListCommand::ClipRect {
                rect: rect(0.0, 0.0, 1240.0, 50.0),
                clip_op: CLIP_OP_INTERSECT,
            });
            cmds.push(DisplayListCommand::DrawRect {
                rect: rect(0.0, 0.0, 1240.0, 50.0),
                paint: paint(0.9, 0.92, 0.96, 1.0, PAINT_STYLE_FILL),
                gradient: None,
            });
            cmds.push(DisplayListCommand::DrawRect {
                rect: rect(0.5, 0.5, 1239.0, 49.0),
                paint: paint(0.3, 0.3, 0.3, 1.0, PAINT_STYLE_STROKE),
                gradient: None,
            });
            cmds.push(DisplayListCommand::DrawRect {
                rect: rect(10.0, 10.0, 300.0, 30.0),
                paint: paint(0.0, 0.4, 0.8, 0.5, PAINT_STYLE_FILL),
                gradient: None,
            });
            cmds.push(DisplayListCommand::Restore);
        }
        let rr = NativeRoundedRectF {
            rect: rect(900.0, 640.0, 160.0, 40.0),
            top_left_x: 6.0,
            top_left_y: 6.0,
            top_right_x: 6.0,
            top_right_y: 6.0,
            bottom_right_x: 6.0,
            bottom_right_y: 6.0,
            bottom_left_x: 6.0,
            bottom_left_y: 6.0,
        };
        cmds.push(DisplayListCommand::DrawRoundedRect {
            rrect: rr,
            paint: paint(0.2, 0.5, 0.9, 1.0, PAINT_STYLE_FILL),
            gradient: None,
        });
        if let Some((font_face_id, g)) = glyphs {
            for i in 0..10 {
                cmds.push(DisplayListCommand::DrawGlyphRun {
                    font_face_id,
                    font_size: 16.0,
                    origin_x: 40.0,
                    origin_y: 45.0 + i as f32 * 60.0,
                    glyphs: g.clone(),
                    paint: paint(0.0, 0.0, 0.0, 1.0, PAINT_STYLE_FILL),
                    gradient: None,
                });
            }
        }
        DisplayList { commands: cmds }
    }

    #[test]
    fn semi_transparent_rect_fast_path_blends_over_opaque_background() {
        let mut s = SoftwareSurface::new(32, 32, None);
        let dl = DisplayList {
            commands: vec![
                DisplayListCommand::Clear(NativeColorF {
                    r: 1.0,
                    g: 1.0,
                    b: 1.0,
                    a: 1.0,
                }),
                DisplayListCommand::DrawRect {
                    rect: rect(4.0, 4.0, 8.0, 8.0),
                    paint: paint(0.0, 0.0, 0.0, 0.5, PAINT_STYLE_FILL),
                    gradient: None,
                },
            ],
        };
        s.present(&dl, &RenderResources::default()).unwrap();
        assert_eq!(s.get_pixel(5, 5), Some([127, 127, 127, 255]));
        assert_eq!(s.get_pixel(3, 5), Some([255, 255, 255, 255]));
        assert_eq!(s.get_pixel(12, 5), Some([255, 255, 255, 255]));
        assert_eq!(s.get_pixel(11, 11), Some([127, 127, 127, 255]));
    }

    #[test]
    fn simulated_1280x720_frame_is_fast() {
        let text = TextSubsystem::new();
        let glyphs = if text.database_is_empty() {
            None
        } else {
            let id = text.resolve_font("sans-serif", 400, 0).unwrap();
            let g = text
                .shape_text(id, 16.0, "Velora WPF button text 你好")
                .unwrap();
            Some((id, g))
        };
        let dl = simulated_wpf_window(glyphs);
        let images = ImageSubsystem::new();
        let resources = RenderResources {
            text: Some(&text),
            image: Some(&images),
        };
        let mut s = SoftwareSurface::new(1280, 720, None);
        s.present(&dl, &resources).unwrap(); // warm up glyph cache

        let frames = 10;
        let start = Instant::now();
        for _ in 0..frames {
            s.present(&dl, &resources).unwrap();
        }
        let avg_ms = start.elapsed().as_secs_f64() * 1000.0 / frames as f64;
        println!("[perf] 1280x720 simulated WPF frame: avg {avg_ms:.3} ms over {frames} frames");
        assert!(avg_ms < 20.0, "avg frame {avg_ms:.3}ms exceeds 20ms");
    }

    #[test]
    fn gradient_and_path_visual_tests() {
        use crate::render::display_list::GradientStop;

        let mut s = SoftwareSurface::new(100, 40, None);
        let grad = GradientDesc {
            kind: 1, // Linear
            start_or_center: NativePointF { x: 0.0, y: 0.0 },
            end_point: NativePointF { x: 100.0, y: 0.0 },
            radius: 0.0,
            spread: 0,
            stops: vec![
                GradientStop {
                    offset: 0.0,
                    color: NativeColorF {
                        r: 1.0,
                        g: 0.0,
                        b: 0.0,
                        a: 1.0,
                    },
                },
                GradientStop {
                    offset: 1.0,
                    color: NativeColorF {
                        r: 0.0,
                        g: 0.0,
                        b: 1.0,
                        a: 1.0,
                    },
                },
            ],
        };
        let dl_grad = DisplayList {
            commands: vec![
                DisplayListCommand::Clear(NativeColorF {
                    r: 1.0,
                    g: 1.0,
                    b: 1.0,
                    a: 1.0,
                }),
                DisplayListCommand::DrawRect {
                    rect: rect(0.0, 0.0, 100.0, 40.0),
                    paint: paint(1.0, 0.0, 0.0, 1.0, PAINT_STYLE_FILL),
                    gradient: Some(grad),
                },
            ],
        };
        s.present(&dl_grad, &RenderResources::default()).unwrap();
        let left = s.get_pixel(2, 20).unwrap();
        let mid = s.get_pixel(50, 20).unwrap();
        let right = s.get_pixel(97, 20).unwrap();
        assert!(left[0] > 230 && left[2] < 25, "left={left:?}");
        assert!(mid[0] > 100 && mid[2] > 100 && mid[1] < 20, "mid={mid:?}");
        assert!(right[2] > 230 && right[0] < 25, "right={right:?}");

        // CheckBox checkmark path: verify empty corner stays white background.
        let mut stroke_paint = paint(0.0, 0.0, 0.0, 1.0, PAINT_STYLE_STROKE);
        stroke_paint.stroke_width = 2.0;
        let dl_check = DisplayList {
            commands: vec![
                DisplayListCommand::Clear(NativeColorF {
                    r: 1.0,
                    g: 1.0,
                    b: 1.0,
                    a: 1.0,
                }),
                DisplayListCommand::DrawPath {
                    path_id: 0,
                    ops: vec![
                        PathOp::MoveTo { x: 4.0, y: 12.0 },
                        PathOp::LineTo { x: 10.0, y: 18.0 },
                        PathOp::LineTo { x: 20.0, y: 6.0 },
                    ],
                    fill_rule: 0,
                    paint: stroke_paint,
                    gradient: None,
                },
            ],
        };
        s.present(&dl_check, &RenderResources::default()).unwrap();
        assert_eq!(s.get_pixel(4, 4), Some([255, 255, 255, 255]));
        assert_eq!(s.get_pixel(20, 18), Some([255, 255, 255, 255]));
        let vertex = s.get_pixel(10, 18).unwrap();
        assert!(vertex[0] < 50 && vertex[1] < 50 && vertex[2] < 50, "vertex={vertex:?}");
    }
}
