//! `#[repr(C)]` types mirroring `src/Wpf.Backend.Impeller/Interop/NativeTypes.cs`.

use std::ffi::c_void;

#[repr(i32)]
#[derive(Debug, Copy, Clone, Eq, PartialEq)]
pub enum WpfResult {
    Ok = 0,
    NotImplemented = 1,
    InvalidArgument = 2,
    InvalidHandle = 3,
    BackendError = 4,
    BufferTooSmall = 5,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeColorF {
    pub r: f32,
    pub g: f32,
    pub b: f32,
    pub a: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativePointF {
    pub x: f32,
    pub y: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeRectF {
    pub x: f32,
    pub y: f32,
    pub width: f32,
    pub height: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeRoundedRectF {
    pub rect: NativeRectF,
    pub top_left_x: f32,
    pub top_left_y: f32,
    pub top_right_x: f32,
    pub top_right_y: f32,
    pub bottom_right_x: f32,
    pub bottom_right_y: f32,
    pub bottom_left_x: f32,
    pub bottom_left_y: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeMatrix3x2F {
    pub m11: f32,
    pub m12: f32,
    pub m21: f32,
    pub m22: f32,
    pub m31: f32,
    pub m32: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone)]
pub struct NativePaintDesc {
    pub color: NativeColorF,
    pub style: u32,
    pub stroke_width: f32,
    pub blend_mode: u32,
    pub anti_alias: u8,
    pub _pad0: u8,
    pub _pad1: u8,
    pub _pad2: u8,
    pub stroke_cap: u32,
    pub stroke_join: u32,
    pub miter_limit: f32,
}

impl Default for NativePaintDesc {
    fn default() -> Self {
        Self {
            color: NativeColorF::default(),
            style: 0,
            stroke_width: 1.0,
            blend_mode: 0,
            anti_alias: 1,
            _pad0: 0,
            _pad1: 0,
            _pad2: 0,
            stroke_cap: 0,
            stroke_join: 0,
            miter_limit: 10.0,
        }
    }
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeWindowMetrics {
    pub physical_width: i32,
    pub physical_height: i32,
    pub dpi_scale_x: f32,
    pub dpi_scale_y: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeFontMetrics {
    pub ascent: f32,
    pub descent: f32,
    pub line_gap: f32,
    pub cap_height: f32,
    pub x_height: f32,
    pub units_per_em: u16,
    pub _pad0: u16,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativePositionedGlyph {
    pub glyph_id: u32,
    pub advance_x: f32,
    pub offset_x: f32,
    pub offset_y: f32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeShapedGlyph {
    pub font_face_id: u64,
    pub glyph_id: u32,
    pub _pad0: u32,
    pub advance_x: f32,
    pub offset_x: f32,
    pub offset_y: f32,
    pub _pad1: u32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeImageInfo {
    pub pixel_width: i32,
    pub pixel_height: i32,
    pub stride_bytes: u32,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativePointerInputEvent {
    pub kind: u32,
    pub button: u32,
    pub x: f32,
    pub y: f32,
    pub wheel_delta_x: f32,
    pub wheel_delta_y: f32,
    pub modifiers: u32,
    pub _pad0: u32,
    pub timestamp_ms: u64,
}

#[repr(C)]
#[derive(Debug, Copy, Clone, Default)]
pub struct NativeKeyInputEvent {
    pub kind: u32,
    pub virtual_key_code: u32,
    pub scan_code: u32,
    pub is_repeat: u8,
    pub _pad0: u8,
    pub _pad1: u8,
    pub _pad2: u8,
    pub modifiers: u32,
    pub _pad3: u32,
    pub timestamp_ms: u64,
}

#[repr(C)]
#[derive(Copy, Clone)]
pub struct NativeWindowCallbacks {
    pub user_data: *mut c_void,
    pub on_resized:
        Option<extern "C" fn(user_data: *mut c_void, window_id: u64, metrics: NativeWindowMetrics)>,
    pub on_close_requested: Option<extern "C" fn(user_data: *mut c_void, window_id: u64)>,
    pub on_focus_changed:
        Option<extern "C" fn(user_data: *mut c_void, window_id: u64, focused: u8)>,
    pub on_pointer_event: Option<
        extern "C" fn(user_data: *mut c_void, window_id: u64, event: NativePointerInputEvent),
    >,
    pub on_key_event:
        Option<extern "C" fn(user_data: *mut c_void, window_id: u64, event: NativeKeyInputEvent)>,
    pub on_text_input: Option<
        extern "C" fn(user_data: *mut c_void, window_id: u64, utf8_ptr: *const u8, utf8_len: usize),
    >,
    pub on_redraw_requested: Option<extern "C" fn(user_data: *mut c_void, window_id: u64)>,
}

impl Default for NativeWindowCallbacks {
    fn default() -> Self {
        Self {
            user_data: std::ptr::null_mut(),
            on_resized: None,
            on_close_requested: None,
            on_focus_changed: None,
            on_pointer_event: None,
            on_key_event: None,
            on_text_input: None,
            on_redraw_requested: None,
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::mem::{align_of, offset_of, size_of};

    #[test]
    fn c_abi_struct_sizes_and_alignments() {
        assert_eq!(size_of::<WpfResult>(), 4);
        assert_eq!(align_of::<WpfResult>(), 4);

        assert_eq!(size_of::<NativeColorF>(), 16);
        assert_eq!(align_of::<NativeColorF>(), 4);

        assert_eq!(size_of::<NativePointF>(), 8);
        assert_eq!(align_of::<NativePointF>(), 4);

        assert_eq!(size_of::<NativeRectF>(), 16);
        assert_eq!(align_of::<NativeRectF>(), 4);

        assert_eq!(size_of::<NativeRoundedRectF>(), 48);
        assert_eq!(align_of::<NativeRoundedRectF>(), 4);
        assert_eq!(offset_of!(NativeRoundedRectF, rect), 0);
        assert_eq!(offset_of!(NativeRoundedRectF, top_left_x), 16);
        assert_eq!(offset_of!(NativeRoundedRectF, bottom_left_y), 44);

        assert_eq!(size_of::<NativeMatrix3x2F>(), 24);
        assert_eq!(align_of::<NativeMatrix3x2F>(), 4);

        assert_eq!(size_of::<NativePaintDesc>(), 44);
        assert_eq!(align_of::<NativePaintDesc>(), 4);
        assert_eq!(offset_of!(NativePaintDesc, color), 0);
        assert_eq!(offset_of!(NativePaintDesc, style), 16);
        assert_eq!(offset_of!(NativePaintDesc, anti_alias), 28);
        assert_eq!(offset_of!(NativePaintDesc, stroke_cap), 32);
        assert_eq!(offset_of!(NativePaintDesc, stroke_join), 36);
        assert_eq!(offset_of!(NativePaintDesc, miter_limit), 40);

        assert_eq!(size_of::<NativeWindowMetrics>(), 16);
        assert_eq!(align_of::<NativeWindowMetrics>(), 4);

        assert_eq!(size_of::<NativeFontMetrics>(), 24);
        assert_eq!(align_of::<NativeFontMetrics>(), 4);
        assert_eq!(offset_of!(NativeFontMetrics, units_per_em), 20);

        assert_eq!(size_of::<NativePositionedGlyph>(), 16);
        assert_eq!(align_of::<NativePositionedGlyph>(), 4);

        assert_eq!(size_of::<NativeShapedGlyph>(), 32);
        assert_eq!(align_of::<NativeShapedGlyph>(), 8);
        assert_eq!(offset_of!(NativeShapedGlyph, font_face_id), 0);
        assert_eq!(offset_of!(NativeShapedGlyph, glyph_id), 8);
        assert_eq!(offset_of!(NativeShapedGlyph, advance_x), 16);

        assert_eq!(size_of::<NativeImageInfo>(), 12);
        assert_eq!(align_of::<NativeImageInfo>(), 4);

        assert_eq!(size_of::<NativePointerInputEvent>(), 40);
        assert_eq!(align_of::<NativePointerInputEvent>(), 8);
        assert_eq!(offset_of!(NativePointerInputEvent, kind), 0);
        assert_eq!(offset_of!(NativePointerInputEvent, modifiers), 24);
        assert_eq!(offset_of!(NativePointerInputEvent, timestamp_ms), 32);

        assert_eq!(size_of::<NativeKeyInputEvent>(), 32);
        assert_eq!(align_of::<NativeKeyInputEvent>(), 8);
        assert_eq!(offset_of!(NativeKeyInputEvent, is_repeat), 12);
        assert_eq!(offset_of!(NativeKeyInputEvent, modifiers), 16);
        assert_eq!(offset_of!(NativeKeyInputEvent, timestamp_ms), 24);

        assert_eq!(
            size_of::<NativeWindowCallbacks>(),
            8 * size_of::<*mut c_void>()
        );
        assert_eq!(
            align_of::<NativeWindowCallbacks>(),
            align_of::<*mut c_void>()
        );
    }
}
