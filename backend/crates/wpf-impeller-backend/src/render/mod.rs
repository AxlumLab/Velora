//! Rendering & compositing subsystem (recording DisplayList + Impeller surfaces).

pub mod display_list;
pub(crate) mod egl;
pub mod glyph_atlas;
pub mod impeller;
pub mod impeller_ffi;
#[cfg(target_os = "macos")]
mod metal;
pub mod vulkan_wsi;

use std::sync::{Arc, Mutex};

use crate::ffi::types::{
    NativeColorF, NativeMatrix3x2F, NativePaintDesc, NativePointF, NativePositionedGlyph,
    NativeRectF, NativeRoundedRectF, WpfResult,
};
use crate::handle_table::HandleTable;
use crate::image::ImageSubsystem;
use crate::text::TextSubsystem;
use crate::window::WindowSubsystem;
use display_list::{DisplayList, DisplayListBuilderState, DisplayListCommand, PathData, PathOp};

#[derive(Default)]
pub struct RenderResources<'a> {
    pub text: Option<&'a TextSubsystem>,
    pub image: Option<&'a ImageSubsystem>,
}

pub trait RenderSurfaceBackend: Send {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult>;
    fn present(
        &mut self,
        display_list: &DisplayList,
        resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult>;
    fn read_rgba8(&self) -> Option<&[u8]> {
        None
    }
    fn backend_name(&self) -> String;
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum RenderBackendPreference {
    Auto,
    Gles,
    Vulkan,
    Metal,
}

fn parse_render_backend_preference(
    value: Option<&str>,
) -> Result<RenderBackendPreference, WpfResult> {
    match value
        .unwrap_or_default()
        .trim()
        .to_ascii_lowercase()
        .as_str()
    {
        "" | "auto" | "impeller" => Ok(RenderBackendPreference::Auto),
        "gles" | "impeller-gles" => Ok(RenderBackendPreference::Gles),
        "vulkan" | "impeller-vulkan" => Ok(RenderBackendPreference::Vulkan),
        "metal" | "impeller-metal" => Ok(RenderBackendPreference::Metal),
        other => {
            tracing::error!(backend = other, "Unsupported VELORA_RENDER_BACKEND");
            Err(WpfResult::InvalidArgument)
        }
    }
}

fn create_gles_surface(
    width: i32,
    height: i32,
    window: Arc<winit::window::Window>,
) -> Result<Box<dyn RenderSurfaceBackend>, WpfResult> {
    #[cfg(target_os = "macos")]
    let surface = egl::EglSurface::try_new_window(width, height, window)?;
    #[cfg(not(target_os = "macos"))]
    let surface = impeller::ImpellerSurface::try_new(width, height, window)?;
    Ok(Box::new(surface))
}

fn create_preferred_surface(
    width: i32,
    height: i32,
    window: Arc<winit::window::Window>,
    preference: RenderBackendPreference,
) -> Result<Box<dyn RenderSurfaceBackend>, WpfResult> {
    match preference {
        RenderBackendPreference::Auto => {
            #[cfg(target_os = "macos")]
            let preferred = RenderBackendPreference::Metal;
            #[cfg(not(target_os = "macos"))]
            let preferred = RenderBackendPreference::Vulkan;
            match create_preferred_surface(width, height, Arc::clone(&window), preferred) {
                Ok(surface) => Ok(surface),
                Err(error) => {
                    tracing::warn!(
                        ?preferred,
                        ?error,
                        "Impeller initialization failed, trying GLES"
                    );
                    create_gles_surface(width, height, window)
                }
            }
        }
        RenderBackendPreference::Gles => create_gles_surface(width, height, window),
        RenderBackendPreference::Vulkan => Ok(Box::new(
            vulkan_wsi::ImpellerVulkanSurface::try_new(width, height, window)?,
        )),
        RenderBackendPreference::Metal => {
            #[cfg(target_os = "macos")]
            {
                Ok(Box::new(metal::MetalSurface::try_new(
                    width, height, window,
                )?))
            }
            #[cfg(not(target_os = "macos"))]
            {
                Err(WpfResult::NotImplemented)
            }
        }
    }
}

fn create_window_backend(
    width: i32,
    height: i32,
    window: Arc<winit::window::Window>,
) -> Result<Box<dyn RenderSurfaceBackend>, WpfResult> {
    let setting = std::env::var("VELORA_RENDER_BACKEND").ok();
    let preference = parse_render_backend_preference(setting.as_deref())?;
    let backend =
        create_preferred_surface(width, height, window, preference).inspect_err(|error| {
            tracing::error!(
                ?preference,
                ?error,
                "Could not initialize Impeller window surface"
            );
        })?;
    if std::env::var("VELORA_PERF_LOG").as_deref() == Ok("1") {
        eprintln!("[velora:perf] render backend: {}", backend.backend_name());
    }
    Ok(backend)
}

struct SurfaceSlot {
    window_id: u64,
    width: i32,
    height: i32,
    backend: Option<Box<dyn RenderSurfaceBackend>>,
}

pub struct RenderSubsystem {
    surfaces: Mutex<HandleTable<SurfaceSlot>>,
    builders: Mutex<HandleTable<DisplayListBuilderState>>,
    display_lists: Mutex<HandleTable<Arc<DisplayList>>>,
    paths: Mutex<HandleTable<PathData>>,
}

impl Default for RenderSubsystem {
    fn default() -> Self {
        Self::new()
    }
}

impl RenderSubsystem {
    pub fn new() -> Self {
        Self {
            surfaces: Mutex::new(HandleTable::new()),
            builders: Mutex::new(HandleTable::new()),
            display_lists: Mutex::new(HandleTable::new()),
            paths: Mutex::new(HandleTable::new()),
        }
    }

    pub fn create_surface(
        &self,
        window: &WindowSubsystem,
        window_id: u64,
    ) -> Result<u64, WpfResult> {
        let (width, height, winit_win) = if window_id == 0 {
            (800, 600, None)
        } else {
            let metrics = window.get_metrics(window_id)?;
            let win = window.get_winit_window(window_id);
            (
                metrics.physical_width.max(1),
                metrics.physical_height.max(1),
                win,
            )
        };

        let backend = match winit_win {
            Some(win) => Some(create_window_backend(width, height, win)?),
            None if window_id == 0 => {
                Some(Box::new(egl::EglSurface::try_new_offscreen(width, height)?)
                    as Box<dyn RenderSurfaceBackend>)
            }
            // WPF can create its presentation source before winit realizes the window.
            None => None,
        };
        let slot = SurfaceSlot {
            window_id,
            width,
            height,
            backend,
        };

        let mut surfaces = self.surfaces.lock().unwrap_or_else(|e| e.into_inner());
        Ok(surfaces.insert(slot))
    }

    pub fn resize_surface(&self, surface_id: u64, width: i32, height: i32) -> WpfResult {
        if width <= 0 || height <= 0 {
            return WpfResult::InvalidArgument;
        }
        let mut surfaces = self.surfaces.lock().unwrap_or_else(|e| e.into_inner());
        let Some(slot) = surfaces.get_mut(surface_id) else {
            return WpfResult::InvalidHandle;
        };
        if let Some(backend) = &mut slot.backend {
            if let Err(error) = backend.resize(width, height) {
                return error;
            }
        }
        slot.width = width;
        slot.height = height;
        WpfResult::Ok
    }

    pub fn destroy_surface(&self, surface_id: u64) -> WpfResult {
        let mut surfaces = self.surfaces.lock().unwrap_or_else(|e| e.into_inner());
        if surfaces.remove(surface_id).is_some() {
            WpfResult::Ok
        } else {
            WpfResult::InvalidHandle
        }
    }

    pub fn create_builder(&self) -> u64 {
        let mut builders = self.builders.lock().unwrap_or_else(|e| e.into_inner());
        builders.insert(DisplayListBuilderState::default())
    }

    pub fn destroy_builder(&self, builder_id: u64) -> WpfResult {
        let mut builders = self.builders.lock().unwrap_or_else(|e| e.into_inner());
        if builders.remove(builder_id).is_some() {
            WpfResult::Ok
        } else {
            WpfResult::InvalidHandle
        }
    }

    pub fn push_command(&self, builder_id: u64, cmd: DisplayListCommand) -> WpfResult {
        let mut builders = self.builders.lock().unwrap_or_else(|e| e.into_inner());
        let Some(builder) = builders.get_mut(builder_id) else {
            return WpfResult::InvalidHandle;
        };
        builder.push(cmd);
        WpfResult::Ok
    }

    pub fn push_draw_path(
        &self,
        builder_id: u64,
        path_id: u64,
        paint: NativePaintDesc,
    ) -> WpfResult {
        let ops = {
            let paths = self.paths.lock().unwrap_or_else(|e| e.into_inner());
            let Some(path) = paths.get(path_id) else {
                return WpfResult::InvalidHandle;
            };
            path.ops.clone()
        };
        self.push_command(
            builder_id,
            DisplayListCommand::DrawPath {
                path_id,
                ops,
                fill_rule: 0,
                paint,
                gradient: None,
            },
        )
    }

    pub fn build_display_list(&self, builder_id: u64) -> Result<u64, WpfResult> {
        let builder = {
            let mut builders = self.builders.lock().unwrap_or_else(|e| e.into_inner());
            builders
                .remove(builder_id)
                .ok_or(WpfResult::InvalidHandle)?
        };
        let dl = Arc::new(builder.build());
        let mut dls = self.display_lists.lock().unwrap_or_else(|e| e.into_inner());
        Ok(dls.insert(dl))
    }

    pub fn build_display_list_from_batch(&self, data: &[u8]) -> Result<u64, WpfResult> {
        let mut batch_paths = std::collections::HashMap::new();
        let mut depth = 0usize;
        for command in display_list::BatchIter::new(data)? {
            match command? {
                display_list::CommandView::Save
                | display_list::CommandView::SaveLayer { .. }
                | display_list::CommandView::SaveLayerFiltered { .. } => {
                    depth += 1;
                    if depth >= display_list::MAX_SAVE_DEPTH {
                        return Err(WpfResult::InvalidArgument);
                    }
                }
                display_list::CommandView::Restore => {
                    depth = depth.checked_sub(1).ok_or(WpfResult::InvalidArgument)?;
                }
                display_list::CommandView::DrawPath { path_id, .. } if path_id != 0 => {
                    if let std::collections::hash_map::Entry::Vacant(entry) =
                        batch_paths.entry(path_id)
                    {
                        let paths = self.paths.lock().unwrap_or_else(|e| e.into_inner());
                        let path = paths.get(path_id).ok_or(WpfResult::InvalidHandle)?;
                        entry.insert(path.ops.clone());
                    }
                }
                _ => {}
            }
        }
        if depth != 0 {
            return Err(WpfResult::InvalidArgument);
        }
        let dl = Arc::new(DisplayList {
            commands: Vec::new(),
            raw_batch: data.to_vec(),
            batch_paths,
        });
        let mut dls = self.display_lists.lock().unwrap_or_else(|e| e.into_inner());
        Ok(dls.insert(dl))
    }

    pub fn destroy_display_list(&self, display_list_id: u64) -> WpfResult {
        let mut dls = self.display_lists.lock().unwrap_or_else(|e| e.into_inner());
        if dls.remove(display_list_id).is_some() {
            WpfResult::Ok
        } else {
            WpfResult::InvalidHandle
        }
    }

    pub fn create_path(&self) -> u64 {
        let mut paths = self.paths.lock().unwrap_or_else(|e| e.into_inner());
        paths.insert(PathData::default())
    }

    pub fn destroy_path(&self, path_id: u64) -> WpfResult {
        let mut paths = self.paths.lock().unwrap_or_else(|e| e.into_inner());
        if paths.remove(path_id).is_some() {
            WpfResult::Ok
        } else {
            WpfResult::InvalidHandle
        }
    }

    pub fn push_path_op(&self, path_id: u64, op: PathOp) -> WpfResult {
        let mut paths = self.paths.lock().unwrap_or_else(|e| e.into_inner());
        let Some(path) = paths.get_mut(path_id) else {
            return WpfResult::InvalidHandle;
        };
        path.ops.push(op);
        WpfResult::Ok
    }

    pub fn present(
        &self,
        window: &WindowSubsystem,
        resources: &RenderResources<'_>,
        surface_id: u64,
        display_list_id: u64,
    ) -> WpfResult {
        let dl = {
            let dls = self.display_lists.lock().unwrap_or_else(|e| e.into_inner());
            let Some(dl) = dls.get(display_list_id) else {
                return WpfResult::InvalidHandle;
            };
            Arc::clone(dl)
        };

        let pending_window = {
            let surfaces = self.surfaces.lock().unwrap_or_else(|e| e.into_inner());
            let Some(slot) = surfaces.get(surface_id) else {
                return WpfResult::InvalidHandle;
            };
            slot.backend.is_none().then_some(slot.window_id)
        };
        let native_window = pending_window.and_then(|id| window.get_winit_window(id));

        let mut surfaces = self.surfaces.lock().unwrap_or_else(|e| e.into_inner());
        let Some(slot) = surfaces.get_mut(surface_id) else {
            return WpfResult::InvalidHandle;
        };
        if slot.backend.is_none() {
            let Some(native_window) = native_window else {
                // winit requests a redraw when it realizes the window.
                return WpfResult::Ok;
            };
            match create_window_backend(slot.width, slot.height, native_window) {
                Ok(backend) => slot.backend = Some(backend),
                Err(error) => return error,
            }
        }
        match slot.backend.as_mut().unwrap().present(&dl, resources) {
            Ok(()) => WpfResult::Ok,
            Err(error) => error,
        }
    }

    /// Reads an RGBA8 pixel from an offscreen Impeller surface for testing/diagnostics.
    pub fn read_surface_pixel(&self, surface_id: u64, x: i32, y: i32) -> Option<[u8; 4]> {
        let surfaces = self.surfaces.lock().unwrap_or_else(|e| e.into_inner());
        let slot = surfaces.get(surface_id)?;
        let rgba = slot.backend.as_ref()?.read_rgba8()?;
        let w = slot.width;
        let h = slot.height;
        if x < 0 || y < 0 || x >= w || y >= h {
            return None;
        }
        let idx = ((y as usize) * (w as usize) + (x as usize)) * 4;
        rgba.get(idx..idx + 4)?.try_into().ok()
    }
}

#[allow(dead_code)]
fn _assert_types_used(
    _: NativeColorF,
    _: NativeMatrix3x2F,
    _: NativePointF,
    _: NativePositionedGlyph,
    _: NativeRectF,
    _: NativeRoundedRectF,
) {
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn offscreen_impeller_surface_renders_clear_translate_clip_and_rect() {
        let windows = WindowSubsystem::new();
        let render = RenderSubsystem::new();

        let surface_id = render
            .create_surface(&windows, 0)
            .expect("create offscreen surface");
        assert_eq!(render.resize_surface(surface_id, 100, 100), WpfResult::Ok);

        let builder_id = render.create_builder();
        let blue = NativeColorF {
            r: 0.0,
            g: 0.0,
            b: 1.0,
            a: 1.0,
        };
        let red_paint = NativePaintDesc {
            color: NativeColorF {
                r: 1.0,
                g: 0.0,
                b: 0.0,
                a: 1.0,
            },
            style: 0,
            stroke_width: 1.0,
            blend_mode: 0,
            anti_alias: 1,
            _pad0: 0,
            _pad1: 0,
            _pad2: 0,
            ..Default::default()
        };

        assert_eq!(
            render.push_command(builder_id, DisplayListCommand::Clear(blue)),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_command(builder_id, DisplayListCommand::Save),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_command(
                builder_id,
                DisplayListCommand::Translate { dx: 10.0, dy: 20.0 }
            ),
            WpfResult::Ok
        );
        // Clip to local [0, 0, 30, 30] -> device [10..40, 20..50]
        assert_eq!(
            render.push_command(
                builder_id,
                DisplayListCommand::ClipRect {
                    rect: NativeRectF {
                        x: 0.0,
                        y: 0.0,
                        width: 30.0,
                        height: 30.0,
                    },
                    clip_op: 0,
                }
            ),
            WpfResult::Ok
        );
        // Draw local [0, 0, 50, 50] -> clipped to [10..40, 20..50]
        assert_eq!(
            render.push_command(
                builder_id,
                DisplayListCommand::DrawRect {
                    rect: NativeRectF {
                        x: 0.0,
                        y: 0.0,
                        width: 50.0,
                        height: 50.0,
                    },
                    paint: red_paint,
                    gradient: None,
                }
            ),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_command(builder_id, DisplayListCommand::Restore),
            WpfResult::Ok
        );

        let dl_id = render.build_display_list(builder_id).expect("build dl");
        // Builder is consumed on build.
        assert_eq!(render.destroy_builder(builder_id), WpfResult::InvalidHandle);

        assert_eq!(
            render.present(&windows, &RenderResources::default(), surface_id, dl_id),
            WpfResult::Ok
        );

        // Inside translated + clipped rect: red
        assert_eq!(
            render.read_surface_pixel(surface_id, 20, 30),
            Some([255, 0, 0, 255])
        );
        // Outside clip rect (45, 30 would be inside [10..60, 20..70] if unclipped): still blue
        assert_eq!(
            render.read_surface_pixel(surface_id, 45, 30),
            Some([0, 0, 255, 255])
        );
        // Background outside rect: blue
        assert_eq!(
            render.read_surface_pixel(surface_id, 2, 2),
            Some([0, 0, 255, 255])
        );

        assert_eq!(render.destroy_display_list(dl_id), WpfResult::Ok);
        assert_eq!(render.destroy_surface(surface_id), WpfResult::Ok);
    }

    #[test]
    fn path_recording_and_rendering_works() {
        let windows = WindowSubsystem::new();
        let render = RenderSubsystem::new();

        let surface_id = render.create_surface(&windows, 0).unwrap();
        assert_eq!(render.resize_surface(surface_id, 64, 64), WpfResult::Ok);

        let path_id = render.create_path();
        assert_eq!(
            render.push_path_op(path_id, PathOp::MoveTo { x: 10.0, y: 10.0 }),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_path_op(path_id, PathOp::LineTo { x: 50.0, y: 10.0 }),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_path_op(path_id, PathOp::LineTo { x: 50.0, y: 50.0 }),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_path_op(path_id, PathOp::LineTo { x: 10.0, y: 50.0 }),
            WpfResult::Ok
        );
        assert_eq!(render.push_path_op(path_id, PathOp::Close), WpfResult::Ok);

        let builder_id = render.create_builder();
        let green = NativePaintDesc {
            color: NativeColorF {
                r: 0.0,
                g: 1.0,
                b: 0.0,
                a: 1.0,
            },
            style: 0,
            stroke_width: 1.0,
            blend_mode: 0,
            anti_alias: 1,
            _pad0: 0,
            _pad1: 0,
            _pad2: 0,
            ..Default::default()
        };
        assert_eq!(
            render.push_draw_path(builder_id, path_id, green),
            WpfResult::Ok
        );
        let dl_id = render.build_display_list(builder_id).unwrap();
        // Destroy path before present to verify command snapshot owns path ops.
        assert_eq!(render.destroy_path(path_id), WpfResult::Ok);
        assert_eq!(
            render.present(&windows, &RenderResources::default(), surface_id, dl_id),
            WpfResult::Ok
        );

        assert_eq!(
            render.read_surface_pixel(surface_id, 30, 30),
            Some([0, 255, 0, 255])
        );
        assert_eq!(
            render.read_surface_pixel(surface_id, 5, 5),
            Some([0, 0, 0, 0])
        );
    }

    #[test]
    fn draw_glyph_run_renders_visible_pixels_to_impeller_surface() {
        let windows = WindowSubsystem::new();
        let text = TextSubsystem::new();
        let Ok(face_id) = text.resolve_font("sans-serif", 400, 0) else {
            return;
        };
        let glyphs = text.shape_text(face_id, 24.0, "HI").expect("shape HI");
        if glyphs.is_empty() {
            return;
        }

        let render = RenderSubsystem::new();
        let surface_id = render.create_surface(&windows, 0).unwrap();
        assert_eq!(render.resize_surface(surface_id, 128, 64), WpfResult::Ok);

        let builder_id = render.create_builder();
        let black = NativeColorF {
            r: 0.0,
            g: 0.0,
            b: 0.0,
            a: 1.0,
        };
        let white_paint = NativePaintDesc {
            color: NativeColorF {
                r: 1.0,
                g: 1.0,
                b: 1.0,
                a: 1.0,
            },
            style: 0,
            stroke_width: 1.0,
            blend_mode: 0,
            anti_alias: 1,
            _pad0: 0,
            _pad1: 0,
            _pad2: 0,
            ..Default::default()
        };
        assert_eq!(
            render.push_command(builder_id, DisplayListCommand::Clear(black)),
            WpfResult::Ok
        );
        assert_eq!(
            render.push_command(
                builder_id,
                DisplayListCommand::DrawGlyphRun {
                    font_face_id: face_id,
                    font_size: 24.0,
                    origin_x: 10.0,
                    origin_y: 40.0,
                    glyphs,
                    paint: white_paint,
                    gradient: None,
                }
            ),
            WpfResult::Ok
        );

        let dl_id = render.build_display_list(builder_id).unwrap();
        let resources = RenderResources {
            text: Some(&text),
            image: None,
        };
        assert_eq!(
            render.present(&windows, &resources, surface_id, dl_id),
            WpfResult::Ok
        );

        let mut lit_pixels = 0usize;
        for y in 0..64 {
            for x in 0..128 {
                if let Some([r, g, b, _]) = render.read_surface_pixel(surface_id, x, y) {
                    if r > 0 && g > 0 && b > 0 {
                        lit_pixels += 1;
                    }
                }
            }
        }
        assert!(
            lit_pixels > 0,
            "Expected DrawGlyphRun to render visible pixels"
        );
    }

    #[test]
    fn draw_image_renders_rgba8_quadrants_to_impeller_surface() {
        let windows = WindowSubsystem::new();
        let images = ImageSubsystem::new();
        let rgba = [
            255, 0, 0, 255, // (0,0) red
            0, 255, 0, 255, // (1,0) green
            0, 0, 255, 255, // (0,1) blue
            255, 255, 255, 255, // (1,1) white
        ];
        let image_id = images
            .create_from_rgba8(&rgba, 2, 2)
            .expect("create 2x2 image");

        let render = RenderSubsystem::new();
        let surface_id = render.create_surface(&windows, 0).unwrap();
        assert_eq!(render.resize_surface(surface_id, 64, 64), WpfResult::Ok);

        let builder_id = render.create_builder();
        assert_eq!(
            render.push_command(
                builder_id,
                DisplayListCommand::DrawImage {
                    image_id,
                    src_rect: NativeRectF {
                        x: 0.0,
                        y: 0.0,
                        width: 2.0,
                        height: 2.0,
                    },
                    dst_rect: NativeRectF {
                        x: 10.0,
                        y: 10.0,
                        width: 20.0,
                        height: 20.0,
                    },
                    opacity: 1.0,
                }
            ),
            WpfResult::Ok
        );

        let dl_id = render.build_display_list(builder_id).unwrap();
        let resources = RenderResources {
            text: None,
            image: Some(&images),
        };
        assert_eq!(
            render.present(&windows, &resources, surface_id, dl_id),
            WpfResult::Ok
        );

        assert_eq!(
            render.read_surface_pixel(surface_id, 12, 12),
            Some([255, 0, 0, 255])
        );
        assert_eq!(
            render.read_surface_pixel(surface_id, 25, 12),
            Some([0, 255, 0, 255])
        );
        assert_eq!(
            render.read_surface_pixel(surface_id, 12, 25),
            Some([0, 0, 255, 255])
        );
        assert_eq!(
            render.read_surface_pixel(surface_id, 25, 25),
            Some([255, 255, 255, 255])
        );
        assert_eq!(
            render.read_surface_pixel(surface_id, 5, 5),
            Some([0, 0, 0, 0])
        );
    }

    #[test]
    fn backend_preference_parsing() {
        use RenderBackendPreference::*;
        assert_eq!(parse_render_backend_preference(None), Ok(Auto));
        assert_eq!(parse_render_backend_preference(Some("impeller")), Ok(Auto));
        assert_eq!(parse_render_backend_preference(Some(" GLES ")), Ok(Gles));
        assert_eq!(
            parse_render_backend_preference(Some("impeller-vulkan")),
            Ok(Vulkan)
        );
        assert_eq!(parse_render_backend_preference(Some("metal")), Ok(Metal));
        assert_eq!(
            parse_render_backend_preference(Some("software")),
            Err(WpfResult::InvalidArgument)
        );
    }
}
