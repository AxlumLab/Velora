use crate::ffi::types::{
    NativeColorF, NativeMatrix3x2F, NativePaintDesc, NativePointF, NativePositionedGlyph,
    NativeRectF, NativeRoundedRectF, WpfResult,
};

pub const BATCH_MAGIC: [u8; 4] = *b"VDLB";
pub const BATCH_VERSION: u16 = 1;
pub const BATCH_HEADER_LEN: usize = 8;

pub const OP_SAVE: u8 = 1;
pub const OP_SAVE_LAYER: u8 = 2;
pub const OP_RESTORE: u8 = 3;
pub const OP_TRANSLATE: u8 = 4;
pub const OP_SCALE: u8 = 5;
pub const OP_TRANSFORM: u8 = 6;
pub const OP_CLIP_RECT: u8 = 7;
pub const OP_CLIP_ROUNDED_RECT: u8 = 8;
pub const OP_CLEAR: u8 = 9;
pub const OP_DRAW_RECT: u8 = 10;
pub const OP_DRAW_ROUNDED_RECT: u8 = 11;
pub const OP_DRAW_LINE: u8 = 12;
pub const OP_DRAW_PATH: u8 = 13;
pub const OP_DRAW_IMAGE: u8 = 14;
pub const OP_DRAW_GLYPH_RUN: u8 = 15;
pub const OP_DRAW_INLINE_PATH: u8 = 16;
pub const OP_CLIP_PATH: u8 = 17;
pub const OP_SAVE_LAYER_FILTERED: u8 = 18;
pub const MAX_SAVE_DEPTH: usize = 512;

pub const PATH_VERB_MOVE_TO: u8 = 0;
pub const PATH_VERB_LINE_TO: u8 = 1;
pub const PATH_VERB_QUAD_TO: u8 = 2;
pub const PATH_VERB_CUBIC_TO: u8 = 3;
pub const PATH_VERB_CLOSE: u8 = 4;

#[derive(Debug, Clone, Copy, PartialEq)]
pub enum PathOp {
    MoveTo {
        x: f32,
        y: f32,
    },
    LineTo {
        x: f32,
        y: f32,
    },
    QuadTo {
        cp_x: f32,
        cp_y: f32,
        x: f32,
        y: f32,
    },
    CubicTo {
        cp1_x: f32,
        cp1_y: f32,
        cp2_x: f32,
        cp2_y: f32,
        x: f32,
        y: f32,
    },
    Close,
}

#[derive(Debug, Clone, Default)]
pub struct PathData {
    pub ops: Vec<PathOp>,
}

#[derive(Debug, Clone)]
pub struct GradientStop {
    pub offset: f32,
    pub color: NativeColorF,
}

#[derive(Debug, Clone)]
pub struct GradientDesc {
    pub kind: u32, // 1 = Linear, 2 = Radial
    pub start_or_center: NativePointF,
    pub end_point: NativePointF,
    pub radius: f32,
    pub spread: u32, // 0 = Pad, 1 = Reflect, 2 = Repeat
    pub stops: Vec<GradientStop>,
}

#[derive(Debug, Clone)]
pub enum DisplayListCommand {
    Save,
    SaveLayer {
        bounds: NativeRectF,
        opacity: f32,
    },
    SaveLayerFiltered {
        bounds: NativeRectF,
        opacity: f32,
        blur_radius: f32,
        blend_mode: u32,
        tint: Option<NativeColorF>,
    },
    Restore,
    Translate {
        dx: f32,
        dy: f32,
    },
    Scale {
        sx: f32,
        sy: f32,
    },
    Transform(NativeMatrix3x2F),
    ClipRect {
        rect: NativeRectF,
        clip_op: u32,
    },
    ClipRoundedRect {
        rrect: NativeRoundedRectF,
        clip_op: u32,
    },
    Clear(NativeColorF),
    DrawRect {
        rect: NativeRectF,
        paint: NativePaintDesc,
        gradient: Option<GradientDesc>,
    },
    DrawRoundedRect {
        rrect: NativeRoundedRectF,
        paint: NativePaintDesc,
        gradient: Option<GradientDesc>,
    },
    DrawLine {
        p0: NativePointF,
        p1: NativePointF,
        paint: NativePaintDesc,
        gradient: Option<GradientDesc>,
    },
    DrawPath {
        path_id: u64,
        ops: Vec<PathOp>,
        fill_rule: u32,
        paint: NativePaintDesc,
        gradient: Option<GradientDesc>,
    },
    ClipPath {
        ops: Vec<PathOp>,
        fill_rule: u32,
        clip_op: u32,
    },
    DrawImage {
        image_id: u64,
        src_rect: NativeRectF,
        dst_rect: NativeRectF,
        opacity: f32,
    },
    DrawGlyphRun {
        font_face_id: u64,
        font_size: f32,
        origin_x: f32,
        origin_y: f32,
        glyphs: Vec<NativePositionedGlyph>,
        paint: NativePaintDesc,
        gradient: Option<GradientDesc>,
    },
}

#[derive(Debug, Default)]
pub struct DisplayListBuilderState {
    pub commands: Vec<DisplayListCommand>,
}

impl DisplayListBuilderState {
    pub fn push(&mut self, cmd: DisplayListCommand) {
        self.commands.push(cmd);
    }

    pub fn build(self) -> DisplayList {
        DisplayList {
            commands: self.commands,
            ..Default::default()
        }
    }
}

#[derive(Debug, Clone, Default)]
pub struct DisplayList {
    pub commands: Vec<DisplayListCommand>,
    pub raw_batch: Vec<u8>,
    // Handle paths must retain snapshot semantics after the caller destroys/mutates them.
    pub batch_paths: std::collections::HashMap<u64, Vec<PathOp>>,
}

struct BatchCursor<'a> {
    data: &'a [u8],
    pos: usize,
}

impl<'a> BatchCursor<'a> {
    fn new(data: &'a [u8]) -> Self {
        Self { data, pos: 0 }
    }

    fn remaining(&self) -> usize {
        self.data.len().saturating_sub(self.pos)
    }

    fn take(&mut self, n: usize) -> Result<&'a [u8], WpfResult> {
        let end = self.pos.checked_add(n).ok_or(WpfResult::InvalidArgument)?;
        if end > self.data.len() {
            return Err(WpfResult::InvalidArgument);
        }
        let slice = &self.data[self.pos..end];
        self.pos = end;
        Ok(slice)
    }

    fn read_u8(&mut self) -> Result<u8, WpfResult> {
        Ok(self.take(1)?[0])
    }

    fn read_u16(&mut self) -> Result<u16, WpfResult> {
        let b: [u8; 2] = self
            .take(2)?
            .try_into()
            .map_err(|_| WpfResult::InvalidArgument)?;
        Ok(u16::from_le_bytes(b))
    }

    fn read_u32(&mut self) -> Result<u32, WpfResult> {
        let b: [u8; 4] = self
            .take(4)?
            .try_into()
            .map_err(|_| WpfResult::InvalidArgument)?;
        Ok(u32::from_le_bytes(b))
    }

    fn read_u64(&mut self) -> Result<u64, WpfResult> {
        let b: [u8; 8] = self
            .take(8)?
            .try_into()
            .map_err(|_| WpfResult::InvalidArgument)?;
        Ok(u64::from_le_bytes(b))
    }

    fn read_f32(&mut self) -> Result<f32, WpfResult> {
        let b: [u8; 4] = self
            .take(4)?
            .try_into()
            .map_err(|_| WpfResult::InvalidArgument)?;
        Ok(f32::from_le_bytes(b))
    }

    fn read_color(&mut self) -> Result<NativeColorF, WpfResult> {
        Ok(NativeColorF {
            r: self.read_f32()?,
            g: self.read_f32()?,
            b: self.read_f32()?,
            a: self.read_f32()?,
        })
    }

    fn read_point(&mut self) -> Result<NativePointF, WpfResult> {
        Ok(NativePointF {
            x: self.read_f32()?,
            y: self.read_f32()?,
        })
    }

    fn read_rect(&mut self) -> Result<NativeRectF, WpfResult> {
        Ok(NativeRectF {
            x: self.read_f32()?,
            y: self.read_f32()?,
            width: self.read_f32()?,
            height: self.read_f32()?,
        })
    }

    fn read_rrect(&mut self) -> Result<NativeRoundedRectF, WpfResult> {
        Ok(NativeRoundedRectF {
            rect: self.read_rect()?,
            top_left_x: self.read_f32()?,
            top_left_y: self.read_f32()?,
            top_right_x: self.read_f32()?,
            top_right_y: self.read_f32()?,
            bottom_right_x: self.read_f32()?,
            bottom_right_y: self.read_f32()?,
            bottom_left_x: self.read_f32()?,
            bottom_left_y: self.read_f32()?,
        })
    }

    fn read_matrix(&mut self) -> Result<NativeMatrix3x2F, WpfResult> {
        Ok(NativeMatrix3x2F {
            m11: self.read_f32()?,
            m12: self.read_f32()?,
            m21: self.read_f32()?,
            m22: self.read_f32()?,
            m31: self.read_f32()?,
            m32: self.read_f32()?,
        })
    }

    fn read_paint(&mut self) -> Result<NativePaintDesc, WpfResult> {
        Ok(NativePaintDesc {
            color: self.read_color()?,
            style: self.read_u32()?,
            stroke_width: self.read_f32()?,
            blend_mode: self.read_u32()?,
            anti_alias: self.read_u8()?,
            _pad0: self.read_u8()?,
            _pad1: self.read_u8()?,
            _pad2: self.read_u8()?,
            stroke_cap: self.read_u32()?,
            stroke_join: self.read_u32()?,
            miter_limit: self.read_f32()?,
        })
    }

    fn read_paint_with_gradient(
        &mut self,
    ) -> Result<(NativePaintDesc, Option<GradientDesc>), WpfResult> {
        let paint = self.read_paint()?;
        let kind = self.read_u8()? as u32;
        if kind == 0 {
            return Ok((paint, None));
        }
        if kind != 1 && kind != 2 {
            return Err(WpfResult::InvalidArgument);
        }
        let start_or_center = self.read_point()?;
        let end_point = self.read_point()?;
        let radius = self.read_f32()?;
        let spread = self.read_u32()?;
        let stop_count = self.read_u32()? as usize;
        let stop_bytes = stop_count
            .checked_mul(20)
            .ok_or(WpfResult::InvalidArgument)?;
        if self.remaining() < stop_bytes {
            return Err(WpfResult::InvalidArgument);
        }
        let mut stops = Vec::with_capacity(stop_count);
        for _ in 0..stop_count {
            let offset = self.read_f32()?;
            let color = self.read_color()?;
            stops.push(GradientStop { offset, color });
        }
        Ok((
            paint,
            Some(GradientDesc {
                kind,
                start_or_center,
                end_point,
                radius,
                spread,
                stops,
            }),
        ))
    }

    fn read_path_ops(&mut self, count: usize) -> Result<Vec<PathOp>, WpfResult> {
        let mut ops = Vec::with_capacity(count.min(1024));
        for _ in 0..count {
            let kind = self.read_u8()?;
            let op = match kind {
                PATH_VERB_MOVE_TO => PathOp::MoveTo {
                    x: self.read_f32()?,
                    y: self.read_f32()?,
                },
                PATH_VERB_LINE_TO => PathOp::LineTo {
                    x: self.read_f32()?,
                    y: self.read_f32()?,
                },
                PATH_VERB_QUAD_TO => PathOp::QuadTo {
                    cp_x: self.read_f32()?,
                    cp_y: self.read_f32()?,
                    x: self.read_f32()?,
                    y: self.read_f32()?,
                },
                PATH_VERB_CUBIC_TO => PathOp::CubicTo {
                    cp1_x: self.read_f32()?,
                    cp1_y: self.read_f32()?,
                    cp2_x: self.read_f32()?,
                    cp2_y: self.read_f32()?,
                    x: self.read_f32()?,
                    y: self.read_f32()?,
                },
                PATH_VERB_CLOSE => PathOp::Close,
                _ => return Err(WpfResult::InvalidArgument),
            };
            ops.push(op);
        }
        Ok(ops)
    }

    fn read_glyph(&mut self) -> Result<NativePositionedGlyph, WpfResult> {
        Ok(NativePositionedGlyph {
            glyph_id: self.read_u32()?,
            advance_x: self.read_f32()?,
            offset_x: self.read_f32()?,
            offset_y: self.read_f32()?,
        })
    }
}

pub fn decode_batch_commands<F>(
    data: &[u8],
    mut resolve_path_ops: F,
) -> Result<Vec<DisplayListCommand>, WpfResult>
where
    F: FnMut(u64) -> Result<Vec<PathOp>, WpfResult>,
{
    if data.len() < BATCH_HEADER_LEN {
        return Err(WpfResult::InvalidArgument);
    }

    let mut cursor = BatchCursor::new(data);
    let magic = cursor.take(4)?;
    if magic != BATCH_MAGIC {
        return Err(WpfResult::InvalidArgument);
    }
    let version = cursor.read_u16()?;
    if version != BATCH_VERSION {
        return Err(WpfResult::InvalidArgument);
    }
    let _reserved = cursor.read_u16()?;

    let mut commands = Vec::new();
    while cursor.remaining() > 0 {
        let opcode = cursor.read_u8()?;
        match opcode {
            OP_SAVE => commands.push(DisplayListCommand::Save),
            OP_SAVE_LAYER => {
                let bounds = cursor.read_rect()?;
                let opacity = cursor.read_f32()?;
                commands.push(DisplayListCommand::SaveLayer { bounds, opacity });
            }
            OP_SAVE_LAYER_FILTERED => {
                let bounds = cursor.read_rect()?;
                let opacity = cursor.read_f32()?;
                let blur_radius = cursor.read_f32()?;
                let blend_mode = cursor.read_u32()?;
                let has_tint = cursor.read_u8()?;
                let tint = if has_tint == 1 {
                    Some(cursor.read_color()?)
                } else if has_tint == 0 {
                    None
                } else {
                    return Err(WpfResult::InvalidArgument);
                };
                commands.push(DisplayListCommand::SaveLayerFiltered {
                    bounds,
                    opacity,
                    blur_radius,
                    blend_mode,
                    tint,
                });
            }
            OP_RESTORE => commands.push(DisplayListCommand::Restore),
            OP_TRANSLATE => {
                let dx = cursor.read_f32()?;
                let dy = cursor.read_f32()?;
                commands.push(DisplayListCommand::Translate { dx, dy });
            }
            OP_SCALE => {
                let sx = cursor.read_f32()?;
                let sy = cursor.read_f32()?;
                commands.push(DisplayListCommand::Scale { sx, sy });
            }
            OP_TRANSFORM => {
                let matrix = cursor.read_matrix()?;
                commands.push(DisplayListCommand::Transform(matrix));
            }
            OP_CLIP_RECT => {
                let rect = cursor.read_rect()?;
                let clip_op = cursor.read_u32()?;
                commands.push(DisplayListCommand::ClipRect { rect, clip_op });
            }
            OP_CLIP_ROUNDED_RECT => {
                let rrect = cursor.read_rrect()?;
                let clip_op = cursor.read_u32()?;
                commands.push(DisplayListCommand::ClipRoundedRect { rrect, clip_op });
            }
            OP_CLEAR => {
                let color = cursor.read_color()?;
                commands.push(DisplayListCommand::Clear(color));
            }
            OP_DRAW_RECT => {
                let rect = cursor.read_rect()?;
                let (paint, gradient) = cursor.read_paint_with_gradient()?;
                commands.push(DisplayListCommand::DrawRect {
                    rect,
                    paint,
                    gradient,
                });
            }
            OP_DRAW_ROUNDED_RECT => {
                let rrect = cursor.read_rrect()?;
                let (paint, gradient) = cursor.read_paint_with_gradient()?;
                commands.push(DisplayListCommand::DrawRoundedRect {
                    rrect,
                    paint,
                    gradient,
                });
            }
            OP_DRAW_LINE => {
                let p0 = cursor.read_point()?;
                let p1 = cursor.read_point()?;
                let (paint, gradient) = cursor.read_paint_with_gradient()?;
                commands.push(DisplayListCommand::DrawLine {
                    p0,
                    p1,
                    paint,
                    gradient,
                });
            }
            OP_DRAW_PATH => {
                let path_id = cursor.read_u64()?;
                let (paint, gradient) = cursor.read_paint_with_gradient()?;
                let ops = resolve_path_ops(path_id)?;
                commands.push(DisplayListCommand::DrawPath {
                    path_id,
                    ops,
                    fill_rule: 0,
                    paint,
                    gradient,
                });
            }
            OP_DRAW_INLINE_PATH => {
                let fill_rule = cursor.read_u32()?;
                let (paint, gradient) = cursor.read_paint_with_gradient()?;
                let verb_count = cursor.read_u32()? as usize;
                let ops = cursor.read_path_ops(verb_count)?;
                commands.push(DisplayListCommand::DrawPath {
                    path_id: 0,
                    ops,
                    fill_rule,
                    paint,
                    gradient,
                });
            }
            OP_CLIP_PATH => {
                let fill_rule = cursor.read_u32()?;
                let clip_op = cursor.read_u32()?;
                let verb_count = cursor.read_u32()? as usize;
                let ops = cursor.read_path_ops(verb_count)?;
                commands.push(DisplayListCommand::ClipPath {
                    ops,
                    fill_rule,
                    clip_op,
                });
            }
            OP_DRAW_IMAGE => {
                let image_id = cursor.read_u64()?;
                let src_rect = cursor.read_rect()?;
                let dst_rect = cursor.read_rect()?;
                let opacity = cursor.read_f32()?;
                commands.push(DisplayListCommand::DrawImage {
                    image_id,
                    src_rect,
                    dst_rect,
                    opacity,
                });
            }
            OP_DRAW_GLYPH_RUN => {
                let font_face_id = cursor.read_u64()?;
                let font_size = cursor.read_f32()?;
                let origin_x = cursor.read_f32()?;
                let origin_y = cursor.read_f32()?;
                let (paint, gradient) = cursor.read_paint_with_gradient()?;
                let glyph_count = cursor.read_u32()? as usize;
                let glyph_bytes = glyph_count
                    .checked_mul(16)
                    .ok_or(WpfResult::InvalidArgument)?;
                if cursor.remaining() < glyph_bytes {
                    return Err(WpfResult::InvalidArgument);
                }
                let mut glyphs = Vec::with_capacity(glyph_count);
                for _ in 0..glyph_count {
                    glyphs.push(cursor.read_glyph()?);
                }
                commands.push(DisplayListCommand::DrawGlyphRun {
                    font_face_id,
                    font_size,
                    origin_x,
                    origin_y,
                    glyphs,
                    paint,
                    gradient,
                });
            }
            _ => return Err(WpfResult::InvalidArgument),
        }
    }

    Ok(commands)
}

// Borrowed, alignment-independent views. Batch buffers come from managed byte arrays;
// do not cast them to native struct slices (alignment and endianness are not guaranteed).
#[derive(Clone, Copy)]
pub enum Glyphs<'a> {
    Slice(&'a [NativePositionedGlyph]),
    Encoded(&'a [u8]),
}
impl<'a> Glyphs<'a> {
    pub fn is_empty(self) -> bool {
        self.len() == 0
    }
    pub fn len(self) -> usize {
        match self {
            Self::Slice(s) => s.len(),
            Self::Encoded(s) => s.len() / 16,
        }
    }
    pub fn iter(self) -> impl Iterator<Item = NativePositionedGlyph> + 'a {
        (0..self.len()).map(move |i| match self {
            Self::Slice(s) => s[i],
            Self::Encoded(s) => BatchCursor::new(&s[i * 16..i * 16 + 16])
                .read_glyph()
                .expect("validated glyph"),
        })
    }
}
#[derive(Clone, Copy)]
pub enum PathOps<'a> {
    Slice(&'a [PathOp]),
    Encoded(&'a [u8], usize),
}
impl<'a> PathOps<'a> {
    pub fn is_empty(self) -> bool {
        match self {
            Self::Slice(s) => s.is_empty(),
            Self::Encoded(_, n) => n == 0,
        }
    }
    pub fn iter(self) -> impl Iterator<Item = PathOp> + 'a {
        let (slice, bytes, count) = match self {
            Self::Slice(s) => (s, &[][..], s.len()),
            Self::Encoded(s, n) => (&[][..], s, n),
        };
        let mut cursor = BatchCursor::new(bytes);
        (0..count).map(move |i| {
            if !slice.is_empty() {
                slice[i]
            } else {
                cursor.read_path_op().expect("validated path verb")
            }
        })
    }
}
#[derive(Clone, Copy)]
pub enum GradientStops<'a> {
    Slice(&'a [GradientStop]),
    Encoded(&'a [u8]),
}
impl<'a> GradientStops<'a> {
    pub fn len(self) -> usize {
        match self {
            Self::Slice(s) => s.len(),
            Self::Encoded(s) => s.len() / 20,
        }
    }
    pub fn is_empty(self) -> bool {
        self.len() == 0
    }
    pub fn iter(self) -> impl Iterator<Item = GradientStop> + 'a {
        (0..self.len()).map(move |i| match self {
            Self::Slice(s) => s[i].clone(),
            Self::Encoded(s) => {
                let mut cursor = BatchCursor::new(&s[i * 20..i * 20 + 20]);
                GradientStop {
                    offset: cursor.read_f32().unwrap(),
                    color: cursor.read_color().unwrap(),
                }
            }
        })
    }
}
#[derive(Clone, Copy)]
pub struct GradientView<'a> {
    pub kind: u32,
    pub start_or_center: NativePointF,
    pub end_point: NativePointF,
    pub radius: f32,
    pub spread: u32,
    pub stops: GradientStops<'a>,
}
impl<'a> From<&'a GradientDesc> for GradientView<'a> {
    fn from(g: &'a GradientDesc) -> Self {
        Self {
            kind: g.kind,
            start_or_center: g.start_or_center,
            end_point: g.end_point,
            radius: g.radius,
            spread: g.spread,
            stops: GradientStops::Slice(&g.stops),
        }
    }
}
#[derive(Clone, Copy)]
pub enum CommandView<'a> {
    Save,
    SaveLayer {
        bounds: NativeRectF,
        opacity: f32,
    },
    SaveLayerFiltered {
        bounds: NativeRectF,
        opacity: f32,
        blur_radius: f32,
        blend_mode: u32,
        tint: Option<NativeColorF>,
    },
    Restore,
    Translate {
        dx: f32,
        dy: f32,
    },
    Scale {
        sx: f32,
        sy: f32,
    },
    Transform(NativeMatrix3x2F),
    ClipRect {
        rect: NativeRectF,
        clip_op: u32,
    },
    ClipRoundedRect {
        rrect: NativeRoundedRectF,
        clip_op: u32,
    },
    Clear(NativeColorF),
    DrawRect {
        rect: NativeRectF,
        paint: NativePaintDesc,
        gradient: Option<GradientView<'a>>,
    },
    DrawRoundedRect {
        rrect: NativeRoundedRectF,
        paint: NativePaintDesc,
        gradient: Option<GradientView<'a>>,
    },
    DrawLine {
        p0: NativePointF,
        p1: NativePointF,
        paint: NativePaintDesc,
        gradient: Option<GradientView<'a>>,
    },
    DrawPath {
        path_id: u64,
        ops: PathOps<'a>,
        fill_rule: u32,
        paint: NativePaintDesc,
        gradient: Option<GradientView<'a>>,
    },
    ClipPath {
        ops: PathOps<'a>,
        fill_rule: u32,
        clip_op: u32,
    },
    DrawImage {
        image_id: u64,
        src_rect: NativeRectF,
        dst_rect: NativeRectF,
        opacity: f32,
    },
    DrawGlyphRun {
        font_face_id: u64,
        font_size: f32,
        origin_x: f32,
        origin_y: f32,
        glyphs: Glyphs<'a>,
        paint: NativePaintDesc,
        gradient: Option<GradientView<'a>>,
    },
}
impl DisplayListCommand {
    pub fn view(&self) -> CommandView<'_> {
        match self {
            DisplayListCommand::Save => CommandView::Save,
            DisplayListCommand::SaveLayer { bounds, opacity } => CommandView::SaveLayer {
                bounds: *bounds,
                opacity: *opacity,
            },
            DisplayListCommand::SaveLayerFiltered {
                bounds,
                opacity,
                blur_radius,
                blend_mode,
                tint,
            } => CommandView::SaveLayerFiltered {
                bounds: *bounds,
                opacity: *opacity,
                blur_radius: *blur_radius,
                blend_mode: *blend_mode,
                tint: *tint,
            },
            DisplayListCommand::Restore => CommandView::Restore,
            DisplayListCommand::Translate { dx, dy } => CommandView::Translate { dx: *dx, dy: *dy },
            DisplayListCommand::Scale { sx, sy } => CommandView::Scale { sx: *sx, sy: *sy },
            DisplayListCommand::Transform(v) => CommandView::Transform(*v),
            DisplayListCommand::ClipRect { rect, clip_op } => CommandView::ClipRect {
                rect: *rect,
                clip_op: *clip_op,
            },
            DisplayListCommand::ClipRoundedRect { rrect, clip_op } => {
                CommandView::ClipRoundedRect {
                    rrect: *rrect,
                    clip_op: *clip_op,
                }
            }
            DisplayListCommand::Clear(v) => CommandView::Clear(*v),
            DisplayListCommand::DrawRect {
                rect,
                paint,
                gradient,
            } => CommandView::DrawRect {
                rect: *rect,
                paint: *paint,
                gradient: gradient.as_ref().map(GradientView::from),
            },
            DisplayListCommand::DrawRoundedRect {
                rrect,
                paint,
                gradient,
            } => CommandView::DrawRoundedRect {
                rrect: *rrect,
                paint: *paint,
                gradient: gradient.as_ref().map(GradientView::from),
            },
            DisplayListCommand::DrawLine {
                p0,
                p1,
                paint,
                gradient,
            } => CommandView::DrawLine {
                p0: *p0,
                p1: *p1,
                paint: *paint,
                gradient: gradient.as_ref().map(GradientView::from),
            },
            DisplayListCommand::DrawPath {
                path_id,
                ops,
                fill_rule,
                paint,
                gradient,
            } => CommandView::DrawPath {
                path_id: *path_id,
                ops: PathOps::Slice(ops),
                fill_rule: *fill_rule,
                paint: *paint,
                gradient: gradient.as_ref().map(GradientView::from),
            },
            DisplayListCommand::ClipPath {
                ops,
                fill_rule,
                clip_op,
            } => CommandView::ClipPath {
                ops: PathOps::Slice(ops),
                fill_rule: *fill_rule,
                clip_op: *clip_op,
            },
            DisplayListCommand::DrawImage {
                image_id,
                src_rect,
                dst_rect,
                opacity,
            } => CommandView::DrawImage {
                image_id: *image_id,
                src_rect: *src_rect,
                dst_rect: *dst_rect,
                opacity: *opacity,
            },
            DisplayListCommand::DrawGlyphRun {
                font_face_id,
                font_size,
                origin_x,
                origin_y,
                glyphs,
                paint,
                gradient,
            } => CommandView::DrawGlyphRun {
                font_face_id: *font_face_id,
                font_size: *font_size,
                origin_x: *origin_x,
                origin_y: *origin_y,
                glyphs: Glyphs::Slice(glyphs),
                paint: *paint,
                gradient: gradient.as_ref().map(GradientView::from),
            },
        }
    }
}

impl<'a> BatchCursor<'a> {
    fn read_path_op(&mut self) -> Result<PathOp, WpfResult> {
        Ok(match self.read_u8()? {
            PATH_VERB_MOVE_TO => PathOp::MoveTo {
                x: self.read_f32()?,
                y: self.read_f32()?,
            },
            PATH_VERB_LINE_TO => PathOp::LineTo {
                x: self.read_f32()?,
                y: self.read_f32()?,
            },
            PATH_VERB_QUAD_TO => PathOp::QuadTo {
                cp_x: self.read_f32()?,
                cp_y: self.read_f32()?,
                x: self.read_f32()?,
                y: self.read_f32()?,
            },
            PATH_VERB_CUBIC_TO => PathOp::CubicTo {
                cp1_x: self.read_f32()?,
                cp1_y: self.read_f32()?,
                cp2_x: self.read_f32()?,
                cp2_y: self.read_f32()?,
                x: self.read_f32()?,
                y: self.read_f32()?,
            },
            PATH_VERB_CLOSE => PathOp::Close,
            _ => return Err(WpfResult::InvalidArgument),
        })
    }
    fn path_view(&mut self) -> Result<PathOps<'a>, WpfResult> {
        let count = self.read_u32()? as usize;
        let start = self.pos;
        if count > self.remaining() {
            return Err(WpfResult::InvalidArgument);
        }
        for _ in 0..count {
            self.read_path_op()?;
        }
        Ok(PathOps::Encoded(&self.data[start..self.pos], count))
    }
    fn paint_view(&mut self) -> Result<(NativePaintDesc, Option<GradientView<'a>>), WpfResult> {
        let paint = self.read_paint()?;
        let kind = self.read_u8()? as u32;
        if kind == 0 {
            return Ok((paint, None));
        }
        if kind != 1 && kind != 2 {
            return Err(WpfResult::InvalidArgument);
        }
        let start_or_center = self.read_point()?;
        let end_point = self.read_point()?;
        let radius = self.read_f32()?;
        let spread = self.read_u32()?;
        let count = self.read_u32()? as usize;
        let stops = GradientStops::Encoded(
            self.take(count.checked_mul(20).ok_or(WpfResult::InvalidArgument)?)?,
        );
        Ok((
            paint,
            Some(GradientView {
                kind,
                start_or_center,
                end_point,
                radius,
                spread,
                stops,
            }),
        ))
    }
}

pub struct BatchIter<'a> {
    cursor: BatchCursor<'a>,
}
impl<'a> BatchIter<'a> {
    pub fn new(data: &'a [u8]) -> Result<Self, WpfResult> {
        let mut cursor = BatchCursor::new(data);
        if cursor.take(4)? != BATCH_MAGIC || cursor.read_u16()? != BATCH_VERSION {
            return Err(WpfResult::InvalidArgument);
        }
        cursor.read_u16()?;
        Ok(Self { cursor })
    }
    fn command(&mut self) -> Result<CommandView<'a>, WpfResult> {
        let c = &mut self.cursor;
        Ok(match c.read_u8()? {
            OP_SAVE => CommandView::Save,
            OP_SAVE_LAYER => CommandView::SaveLayer {
                bounds: c.read_rect()?,
                opacity: c.read_f32()?,
            },
            OP_SAVE_LAYER_FILTERED => {
                let bounds = c.read_rect()?;
                let opacity = c.read_f32()?;
                let blur_radius = c.read_f32()?;
                let blend_mode = c.read_u32()?;
                let tint = match c.read_u8()? {
                    0 => None,
                    1 => Some(c.read_color()?),
                    _ => return Err(WpfResult::InvalidArgument),
                };
                if !opacity.is_finite() || !blur_radius.is_finite() || blur_radius < 0.0 {
                    return Err(WpfResult::InvalidArgument);
                }
                CommandView::SaveLayerFiltered {
                    bounds,
                    opacity,
                    blur_radius,
                    blend_mode,
                    tint,
                }
            }
            OP_RESTORE => CommandView::Restore,
            OP_TRANSLATE => CommandView::Translate {
                dx: c.read_f32()?,
                dy: c.read_f32()?,
            },
            OP_SCALE => CommandView::Scale {
                sx: c.read_f32()?,
                sy: c.read_f32()?,
            },
            OP_TRANSFORM => CommandView::Transform(c.read_matrix()?),
            OP_CLIP_RECT => CommandView::ClipRect {
                rect: c.read_rect()?,
                clip_op: c.read_u32()?,
            },
            OP_CLIP_ROUNDED_RECT => CommandView::ClipRoundedRect {
                rrect: c.read_rrect()?,
                clip_op: c.read_u32()?,
            },
            OP_CLEAR => CommandView::Clear(c.read_color()?),
            OP_DRAW_RECT => {
                let rect = c.read_rect()?;
                let (paint, gradient) = c.paint_view()?;
                CommandView::DrawRect {
                    rect,
                    paint,
                    gradient,
                }
            }
            OP_DRAW_ROUNDED_RECT => {
                let rrect = c.read_rrect()?;
                let (paint, gradient) = c.paint_view()?;
                CommandView::DrawRoundedRect {
                    rrect,
                    paint,
                    gradient,
                }
            }
            OP_DRAW_LINE => {
                let p0 = c.read_point()?;
                let p1 = c.read_point()?;
                let (paint, gradient) = c.paint_view()?;
                CommandView::DrawLine {
                    p0,
                    p1,
                    paint,
                    gradient,
                }
            }
            OP_DRAW_PATH => {
                let path_id = c.read_u64()?;
                let (paint, gradient) = c.paint_view()?;
                CommandView::DrawPath {
                    path_id,
                    ops: PathOps::Slice(&[]),
                    fill_rule: 0,
                    paint,
                    gradient,
                }
            }
            OP_DRAW_INLINE_PATH => {
                let fill_rule = c.read_u32()?;
                let (paint, gradient) = c.paint_view()?;
                let ops = c.path_view()?;
                CommandView::DrawPath {
                    path_id: 0,
                    ops,
                    fill_rule,
                    paint,
                    gradient,
                }
            }
            OP_CLIP_PATH => {
                let fill_rule = c.read_u32()?;
                let clip_op = c.read_u32()?;
                let ops = c.path_view()?;
                CommandView::ClipPath {
                    ops,
                    fill_rule,
                    clip_op,
                }
            }
            OP_DRAW_IMAGE => CommandView::DrawImage {
                image_id: c.read_u64()?,
                src_rect: c.read_rect()?,
                dst_rect: c.read_rect()?,
                opacity: c.read_f32()?,
            },
            OP_DRAW_GLYPH_RUN => {
                let font_face_id = c.read_u64()?;
                let font_size = c.read_f32()?;
                let origin_x = c.read_f32()?;
                let origin_y = c.read_f32()?;
                let (paint, gradient) = c.paint_view()?;
                let count = c.read_u32()? as usize;
                let glyphs = Glyphs::Encoded(
                    c.take(count.checked_mul(16).ok_or(WpfResult::InvalidArgument)?)?,
                );
                CommandView::DrawGlyphRun {
                    font_face_id,
                    font_size,
                    origin_x,
                    origin_y,
                    glyphs,
                    paint,
                    gradient,
                }
            }
            _ => return Err(WpfResult::InvalidArgument),
        })
    }
}
impl<'a> Iterator for BatchIter<'a> {
    type Item = Result<CommandView<'a>, WpfResult>;
    fn next(&mut self) -> Option<Self::Item> {
        if self.cursor.remaining() == 0 {
            return None;
        }
        let cmd = self.command();
        if cmd.is_err() {
            self.cursor.pos = self.cursor.data.len();
        }
        Some(cmd)
    }
}
impl DisplayList {
    pub fn iter(&self) -> impl Iterator<Item = CommandView<'_>> {
        let batch = if self.raw_batch.is_empty() {
            None
        } else {
            Some(BatchIter::new(&self.raw_batch).expect("validated immutable VDLB header"))
        };
        self.commands
            .iter()
            .map(DisplayListCommand::view)
            .chain(batch.into_iter().flatten().map(|c| {
                let mut cmd = c.expect("validated immutable VDLB command");
                if let CommandView::DrawPath {
                    path_id,
                    ref mut ops,
                    ..
                } = cmd
                {
                    if path_id != 0 {
                        *ops = PathOps::Slice(&self.batch_paths[&path_id]);
                    }
                }
                cmd
            }))
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn push_u32(buf: &mut Vec<u8>, v: u32) {
        buf.extend_from_slice(&v.to_le_bytes());
    }

    fn push_u64(buf: &mut Vec<u8>, v: u64) {
        buf.extend_from_slice(&v.to_le_bytes());
    }

    fn push_f32(buf: &mut Vec<u8>, v: f32) {
        buf.extend_from_slice(&v.to_le_bytes());
    }

    fn push_paint(buf: &mut Vec<u8>) {
        push_f32(buf, 0.25);
        push_f32(buf, 0.5);
        push_f32(buf, 0.75);
        push_f32(buf, 1.0);
        push_u32(buf, 0);
        push_f32(buf, 1.5);
        push_u32(buf, 0);
        buf.extend_from_slice(&[1, 0, 0, 0]);
        push_u32(buf, 0);
        push_u32(buf, 0);
        push_f32(buf, 10.0);
        buf.push(0);
    }

    #[test]
    fn decode_batch_covers_all_15_opcodes_and_rejects_malformed() {
        let mut buf = Vec::new();
        buf.extend_from_slice(&BATCH_MAGIC);
        buf.extend_from_slice(&BATCH_VERSION.to_le_bytes());
        buf.extend_from_slice(&0u16.to_le_bytes());

        buf.push(OP_SAVE);
        buf.push(OP_SAVE_LAYER);
        for v in [1.0, 2.0, 30.0, 40.0, 0.8] {
            push_f32(&mut buf, v);
        }
        buf.push(OP_RESTORE);
        buf.push(OP_TRANSLATE);
        push_f32(&mut buf, 5.0);
        push_f32(&mut buf, 6.0);
        buf.push(OP_SCALE);
        push_f32(&mut buf, 2.0);
        push_f32(&mut buf, 3.0);
        buf.push(OP_TRANSFORM);
        for v in [1.0, 0.0, 0.0, 1.0, 4.0, 5.0] {
            push_f32(&mut buf, v);
        }
        buf.push(OP_CLIP_RECT);
        for v in [0.0, 0.0, 100.0, 100.0] {
            push_f32(&mut buf, v);
        }
        push_u32(&mut buf, 0);
        buf.push(OP_CLIP_ROUNDED_RECT);
        for v in [0.0, 0.0, 50.0, 50.0, 4.0, 4.0, 4.0, 4.0, 4.0, 4.0, 4.0, 4.0] {
            push_f32(&mut buf, v);
        }
        push_u32(&mut buf, 1);
        buf.push(OP_CLEAR);
        for v in [0.1, 0.2, 0.3, 1.0] {
            push_f32(&mut buf, v);
        }
        buf.push(OP_DRAW_RECT);
        for v in [10.0, 10.0, 20.0, 30.0] {
            push_f32(&mut buf, v);
        }
        push_paint(&mut buf);
        buf.push(OP_DRAW_ROUNDED_RECT);
        for v in [
            12.0, 12.0, 20.0, 20.0, 3.0, 3.0, 3.0, 3.0, 3.0, 3.0, 3.0, 3.0,
        ] {
            push_f32(&mut buf, v);
        }
        push_paint(&mut buf);
        buf.push(OP_DRAW_LINE);
        for v in [0.0, 0.0, 10.0, 10.0] {
            push_f32(&mut buf, v);
        }
        push_paint(&mut buf);
        buf.push(OP_DRAW_PATH);
        push_u64(&mut buf, 7);
        push_paint(&mut buf);
        buf.push(OP_DRAW_IMAGE);
        push_u64(&mut buf, 9);
        for v in [0.0, 0.0, 8.0, 8.0, 1.0, 2.0, 8.0, 8.0, 0.9] {
            push_f32(&mut buf, v);
        }
        buf.push(OP_DRAW_GLYPH_RUN);
        push_u64(&mut buf, 3);
        push_f32(&mut buf, 16.0);
        push_f32(&mut buf, 10.0);
        push_f32(&mut buf, 22.0);
        push_paint(&mut buf);
        push_u32(&mut buf, 1);
        push_u32(&mut buf, 42);
        push_f32(&mut buf, 9.5);
        push_f32(&mut buf, 0.0);
        push_f32(&mut buf, 0.0);

        let cmds = decode_batch_commands(&buf, |pid| {
            assert_eq!(pid, 7);
            Ok(vec![PathOp::MoveTo { x: 0.0, y: 0.0 }, PathOp::Close])
        })
        .expect("decode all 15 commands");
        assert_eq!(cmds.len(), 15);
        assert!(matches!(cmds[0], DisplayListCommand::Save));
        assert!(matches!(
            cmds[14],
            DisplayListCommand::DrawGlyphRun {
                font_face_id: 3,
                ..
            }
        ));

        // Bad magic
        assert_eq!(
            decode_batch_commands(b"BAD!\x01\x00\x00\x00", |_| Ok(Vec::new())).unwrap_err(),
            WpfResult::InvalidArgument
        );
        // Truncated command
        assert_eq!(
            decode_batch_commands(&buf[..buf.len() - 4], |_| Ok(Vec::new())).unwrap_err(),
            WpfResult::InvalidArgument
        );
        // Unknown opcode
        let mut bad_op = buf[..8].to_vec();
        bad_op.push(99);
        assert_eq!(
            decode_batch_commands(&bad_op, |_| Ok(Vec::new())).unwrap_err(),
            WpfResult::InvalidArgument
        );
    }
}
