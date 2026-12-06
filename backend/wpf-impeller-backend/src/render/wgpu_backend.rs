//! GPU-accelerated 2D batch renderer built on `wgpu` (Vulkan / Metal / DX12 / GL).
//!
//! The whole display list is translated into instanced quads drawn by a single SDF shader:
//! rounded rects (fill/stroke), lines, glyph-atlas quads and image quads. `ClipRect` maps to
//! hardware scissor rects. Paths are rasterized on the CPU into a transient texture.
//! Known approximations vs. the software rasterizer: rounded clips use their bounding
//! rectangle, difference clips are ignored, `SaveLayer` is approximated by multiplying the
//! layer opacity into its draw colors, and non-`SourceOver` blend modes are drawn as SourceOver.

use std::collections::HashMap;
use std::sync::Arc;

use bytemuck::{Pod, Zeroable};
use wgpu::util::DeviceExt;
use winit::window::Window;

use crate::ffi::types::{NativeMatrix3x2F, NativePaintDesc, NativeRectF, WpfResult};
use crate::render::display_list::{DisplayList, DisplayListCommand, PathOp};
use crate::render::software::SoftwareSurface;
use crate::render::{RenderResources, RenderSurfaceBackend};

const ATLAS_SIZE: u32 = 4096;
const IMAGE_EVICT_FRAMES: u64 = 600;
const PAINT_STYLE_STROKE: u32 = 1;
const CLIP_OP_DIFFERENCE: u32 = 1;

const KIND_FILL: f32 = 0.0;
const KIND_STROKE: f32 = 1.0;
const KIND_GLYPH: f32 = 2.0;
const KIND_IMAGE: f32 = 3.0;
const KIND_LINE: f32 = 4.0;

const SHADER: &str = r#"
struct U { viewport: vec2<f32>, pad: vec2<f32> };
@group(0) @binding(0) var<uniform> u: U;
@group(1) @binding(0) var tex: texture_2d<f32>;
@group(1) @binding(1) var samp: sampler;

struct VIn {
    @builtin(vertex_index) vi: u32,
    @location(0) rect: vec4<f32>,
    @location(1) radii: vec4<f32>,
    @location(2) color: vec4<f32>,
    @location(3) uv: vec4<f32>,
    @location(4) m0: vec4<f32>,
    @location(5) m1: vec4<f32>,
};
struct VOut {
    @builtin(position) pos: vec4<f32>,
    @location(0) lp: vec2<f32>,
    @location(1) uvv: vec2<f32>,
    @location(2) color: vec4<f32>,
    @location(3) @interpolate(flat) rect: vec4<f32>,
    @location(4) @interpolate(flat) radii: vec4<f32>,
    @location(5) @interpolate(flat) params: vec4<f32>,
};

@vertex
fn vs_main(i: VIn) -> VOut {
    var corners = array<vec2<f32>, 6>(
        vec2<f32>(0.0, 0.0), vec2<f32>(1.0, 0.0), vec2<f32>(0.0, 1.0),
        vec2<f32>(0.0, 1.0), vec2<f32>(1.0, 0.0), vec2<f32>(1.0, 1.0));
    let c = corners[i.vi];
    let kind = i.m1.w;
    let sw = i.m1.z;
    var world = vec2<f32>(0.0);
    var lp = vec2<f32>(0.0);
    var scale = 1.0;
    if (kind > 3.5) {
        let p0 = i.rect.xy;
        let p1 = i.rect.zw;
        let d = p1 - p0;
        let len = max(length(d), 0.0001);
        let dir = d / len;
        let nrm = vec2<f32>(-dir.y, dir.x);
        let along = c.x * (len + 2.0) - 1.0;
        let across = (c.y - 0.5) * (sw + 2.0);
        world = p0 + dir * along + nrm * across;
        lp = world;
    } else {
        var e = 0.0;
        if (kind < 0.5) { e = 1.0; } else if (kind < 1.5) { e = sw * 0.5 + 1.0; }
        scale = sqrt(abs(i.m0.x * i.m0.w - i.m0.y * i.m0.z));
        let em = e / max(scale, 0.0001);
        lp = i.rect.xy - vec2<f32>(em) + c * (i.rect.zw + vec2<f32>(2.0 * em));
        world = vec2<f32>(i.m0.x * lp.x + i.m0.z * lp.y + i.m1.x,
                          i.m0.y * lp.x + i.m0.w * lp.y + i.m1.y);
    }
    var o: VOut;
    o.pos = vec4<f32>(world.x / u.viewport.x * 2.0 - 1.0, 1.0 - world.y / u.viewport.y * 2.0, 0.0, 1.0);
    o.lp = lp;
    o.uvv = mix(i.uv.xy, i.uv.zw, c);
    o.color = i.color;
    o.rect = i.rect;
    o.radii = i.radii;
    o.params = vec4<f32>(kind, sw, scale, 0.0);
    return o;
}

@fragment
fn fs_main(in: VOut) -> @location(0) vec4<f32> {
    let kind = in.params.x;
    if (kind > 3.5) {
        let p0 = in.rect.xy;
        let p1 = in.rect.zw;
        let pa = in.lp - p0;
        let ba = p1 - p0;
        let h = clamp(dot(pa, ba) / max(dot(ba, ba), 0.00000001), 0.0, 1.0);
        let d = length(pa - ba * h) - in.params.y * 0.5;
        return vec4<f32>(in.color.rgb, in.color.a * clamp(0.5 - d, 0.0, 1.0));
    }
    if (kind > 2.5) {
        let t = textureSampleLevel(tex, samp, in.uvv, 0.0);
        return vec4<f32>(t.rgb, t.a * in.color.a);
    }
    if (kind > 1.5) {
        let cov = textureSampleLevel(tex, samp, in.uvv, 0.0).r;
        return vec4<f32>(in.color.rgb, in.color.a * cov);
    }
    let half = in.rect.zw * 0.5;
    let p = in.lp - (in.rect.xy + half);
    var r = in.radii.x;
    if (p.x >= 0.0) {
        if (p.y < 0.0) { r = in.radii.y; } else { r = in.radii.z; }
    } else if (p.y >= 0.0) {
        r = in.radii.w;
    }
    r = min(r, min(half.x, half.y));
    let q = abs(p) - half + vec2<f32>(r);
    var d = length(max(q, vec2<f32>(0.0))) + min(max(q.x, q.y), 0.0) - r;
    if (kind > 0.5) { d = abs(d) - in.params.y * 0.5 / max(in.params.z, 0.0001); }
    let a = clamp(0.5 - d * in.params.z, 0.0, 1.0);
    return vec4<f32>(in.color.rgb, in.color.a * a);
}
"#;

#[repr(C)]
#[derive(Clone, Copy, Pod, Zeroable)]
struct Instance {
    rect: [f32; 4],
    radii: [f32; 4],
    color: [f32; 4],
    uv: [f32; 4],
    m0: [f32; 4],
    m1: [f32; 4],
}

#[derive(Clone, Copy, PartialEq, Eq, Hash)]
enum TexKey {
    Atlas,
    Image(u64),
    Temp(usize),
}

struct Batch {
    scissor: [u32; 4],
    tex: TexKey,
    start: u32,
    end: u32,
}

#[derive(Clone, Copy)]
struct AtlasEntry {
    x: u32,
    y: u32,
    w: u32,
    h: u32,
    left: i32,
    top: i32,
}

struct GpuImage {
    _texture: wgpu::Texture,
    bind_group: wgpu::BindGroup,
    last_used: u64,
}

struct ClipFrame {
    matrix: NativeMatrix3x2F,
    scissor: [i32; 4],
    opacity: f32,
}

pub struct WgpuSurface {
    surface: wgpu::Surface<'static>,
    device: wgpu::Device,
    queue: wgpu::Queue,
    config: wgpu::SurfaceConfiguration,
    pipeline: wgpu::RenderPipeline,
    uniform_buf: wgpu::Buffer,
    uniform_bg: wgpu::BindGroup,
    tex_layout: wgpu::BindGroupLayout,
    nearest: wgpu::Sampler,
    linear: wgpu::Sampler,
    atlas_tex: wgpu::Texture,
    atlas_bg: wgpu::BindGroup,
    atlas_map: HashMap<(u64, u32, u16), Option<AtlasEntry>>,
    atlas_cursor: (u32, u32, u32),
    atlas_full: bool,
    images: HashMap<u64, GpuImage>,
    instance_buf: wgpu::Buffer,
    instance_cap: usize,
    frame_counter: u64,
    backend_name: String,
    // Per-frame state.
    instances: Vec<Instance>,
    batches: Vec<Batch>,
    temp_bgs: Vec<(wgpu::Texture, wgpu::BindGroup)>,
}

fn is_perf_log() -> bool {
    std::env::var("VELORA_PERF_LOG")
        .map(|v| v == "1")
        .unwrap_or(false)
}

impl WgpuSurface {
    /// Creates a GPU surface for `window`; returns `None` when no suitable hardware adapter exists.
    pub fn try_new(window: Arc<Window>, width: i32, height: i32) -> Option<Self> {
        let instance = wgpu::Instance::new(wgpu::InstanceDescriptor::new_without_display_handle());
        let surface = instance.create_surface(Arc::clone(&window)).ok()?;
        let adapter = pollster::block_on(instance.request_adapter(&wgpu::RequestAdapterOptions {
            power_preference: wgpu::PowerPreference::HighPerformance,
            compatible_surface: Some(&surface),
            force_fallback_adapter: false,
            apply_limit_buckets: false,
        }))
        .ok()?;
        let info = adapter.get_info();
        if info.device_type == wgpu::DeviceType::Cpu {
            // Software Vulkan/GL (llvmpipe etc.) is slower than our own optimized raster path.
            return None;
        }
        let (device, queue) = pollster::block_on(adapter.request_device(&wgpu::DeviceDescriptor {
            label: Some("velora-device"),
            ..Default::default()
        }))
        .ok()?;

        let caps = surface.get_capabilities(&adapter);
        let format = caps
            .formats
            .iter()
            .copied()
            .find(|f| !f.is_srgb())
            .or_else(|| caps.formats.first().copied())?;
        let present_mode = if caps.present_modes.contains(&wgpu::PresentMode::Fifo) {
            wgpu::PresentMode::Fifo
        } else {
            caps.present_modes.first().copied()?
        };
        let alpha_mode = caps
            .alpha_modes
            .iter()
            .copied()
            .find(|m| *m == wgpu::CompositeAlphaMode::Opaque)
            .unwrap_or(caps.alpha_modes[0]);
        let config = wgpu::SurfaceConfiguration {
            usage: wgpu::TextureUsages::RENDER_ATTACHMENT,
            format,
            width: width.max(1) as u32,
            height: height.max(1) as u32,
            present_mode,
            desired_maximum_frame_latency: 2,
            alpha_mode,
            view_formats: vec![],
            color_space: Default::default(),
        };
        surface.configure(&device, &config);

        let shader = device.create_shader_module(wgpu::ShaderModuleDescriptor {
            label: Some("velora-2d"),
            source: wgpu::ShaderSource::Wgsl(SHADER.into()),
        });
        let uniform_layout = device.create_bind_group_layout(&wgpu::BindGroupLayoutDescriptor {
            label: None,
            entries: &[wgpu::BindGroupLayoutEntry {
                binding: 0,
                visibility: wgpu::ShaderStages::VERTEX,
                ty: wgpu::BindingType::Buffer {
                    ty: wgpu::BufferBindingType::Uniform,
                    has_dynamic_offset: false,
                    min_binding_size: None,
                },
                count: None,
            }],
        });
        let tex_layout = device.create_bind_group_layout(&wgpu::BindGroupLayoutDescriptor {
            label: None,
            entries: &[
                wgpu::BindGroupLayoutEntry {
                    binding: 0,
                    visibility: wgpu::ShaderStages::FRAGMENT,
                    ty: wgpu::BindingType::Texture {
                        sample_type: wgpu::TextureSampleType::Float { filterable: true },
                        view_dimension: wgpu::TextureViewDimension::D2,
                        multisampled: false,
                    },
                    count: None,
                },
                wgpu::BindGroupLayoutEntry {
                    binding: 1,
                    visibility: wgpu::ShaderStages::FRAGMENT,
                    ty: wgpu::BindingType::Sampler(wgpu::SamplerBindingType::Filtering),
                    count: None,
                },
            ],
        });
        let pl_layout = device.create_pipeline_layout(&wgpu::PipelineLayoutDescriptor {
            label: None,
            bind_group_layouts: &[Some(&uniform_layout), Some(&tex_layout)],
            immediate_size: 0,
        });
        let attrs = wgpu::vertex_attr_array![
            0 => Float32x4, 1 => Float32x4, 2 => Float32x4,
            3 => Float32x4, 4 => Float32x4, 5 => Float32x4
        ];
        let pipeline = device.create_render_pipeline(&wgpu::RenderPipelineDescriptor {
            label: Some("velora-2d-pipeline"),
            layout: Some(&pl_layout),
            vertex: wgpu::VertexState {
                module: &shader,
                entry_point: Some("vs_main"),
                compilation_options: Default::default(),
                buffers: &[Some(wgpu::VertexBufferLayout {
                    array_stride: std::mem::size_of::<Instance>() as u64,
                    step_mode: wgpu::VertexStepMode::Instance,
                    attributes: &attrs,
                })],
            },
            fragment: Some(wgpu::FragmentState {
                module: &shader,
                entry_point: Some("fs_main"),
                compilation_options: Default::default(),
                targets: &[Some(wgpu::ColorTargetState {
                    format,
                    blend: Some(wgpu::BlendState::ALPHA_BLENDING),
                    write_mask: wgpu::ColorWrites::ALL,
                })],
            }),
            primitive: wgpu::PrimitiveState::default(),
            depth_stencil: None,
            multisample: wgpu::MultisampleState::default(),
            multiview_mask: None,
            cache: None,
        });

        let uniform_buf = device.create_buffer_init(&wgpu::util::BufferInitDescriptor {
            label: Some("viewport"),
            contents: bytemuck::cast_slice(&[config.width as f32, config.height as f32, 0.0, 0.0]),
            usage: wgpu::BufferUsages::UNIFORM | wgpu::BufferUsages::COPY_DST,
        });
        let uniform_bg = device.create_bind_group(&wgpu::BindGroupDescriptor {
            label: None,
            layout: &uniform_layout,
            entries: &[wgpu::BindGroupEntry {
                binding: 0,
                resource: uniform_buf.as_entire_binding(),
            }],
        });
        let nearest = device.create_sampler(&wgpu::SamplerDescriptor {
            mag_filter: wgpu::FilterMode::Nearest,
            min_filter: wgpu::FilterMode::Nearest,
            ..Default::default()
        });
        let linear = device.create_sampler(&wgpu::SamplerDescriptor {
            mag_filter: wgpu::FilterMode::Linear,
            min_filter: wgpu::FilterMode::Linear,
            ..Default::default()
        });
        let atlas_tex = device.create_texture(&wgpu::TextureDescriptor {
            label: Some("glyph-atlas"),
            size: wgpu::Extent3d {
                width: ATLAS_SIZE,
                height: ATLAS_SIZE,
                depth_or_array_layers: 1,
            },
            mip_level_count: 1,
            sample_count: 1,
            dimension: wgpu::TextureDimension::D2,
            format: wgpu::TextureFormat::R8Unorm,
            usage: wgpu::TextureUsages::TEXTURE_BINDING | wgpu::TextureUsages::COPY_DST,
            view_formats: &[],
        });
        let atlas_bg = make_tex_bg(&device, &tex_layout, &atlas_tex, &nearest);
        let instance_cap = 1024;
        let instance_buf = make_instance_buf(&device, instance_cap);

        let backend_name = format!("wgpu ({:?}, {})", info.backend, info.name);
        if is_perf_log() {
            eprintln!("[velora:perf] render backend: {backend_name}");
        }

        Some(Self {
            surface,
            device,
            queue,
            config,
            pipeline,
            uniform_buf,
            uniform_bg,
            tex_layout,
            nearest,
            linear,
            atlas_tex,
            atlas_bg,
            atlas_map: HashMap::new(),
            atlas_cursor: (0, 0, 0),
            atlas_full: false,
            images: HashMap::new(),
            instance_buf,
            instance_cap,
            frame_counter: 0,
            backend_name,
            instances: Vec::new(),
            batches: Vec::new(),
            temp_bgs: Vec::new(),
        })
    }

    pub fn name(&self) -> &str {
        &self.backend_name
    }

    fn push(&mut self, inst: Instance, scissor: [i32; 4], tex: TexKey) {
        if scissor[2] <= scissor[0] || scissor[3] <= scissor[1] {
            return;
        }
        let sc = [
            scissor[0] as u32,
            scissor[1] as u32,
            scissor[2] as u32,
            scissor[3] as u32,
        ];
        let idx = self.instances.len() as u32;
        self.instances.push(inst);
        match self.batches.last_mut() {
            Some(b) if b.scissor == sc && b.tex == tex && b.end == idx => b.end = idx + 1,
            _ => self.batches.push(Batch {
                scissor: sc,
                tex,
                start: idx,
                end: idx + 1,
            }),
        }
    }

    fn atlas_alloc(&mut self, w: u32, h: u32) -> Option<(u32, u32)> {
        let (mut x, mut y, mut row_h) = self.atlas_cursor;
        if x + w + 1 > ATLAS_SIZE {
            x = 0;
            y += row_h + 1;
            row_h = 0;
        }
        if y + h + 1 > ATLAS_SIZE {
            return None;
        }
        let pos = (x, y);
        self.atlas_cursor = (x + w + 1, y, row_h.max(h));
        Some(pos)
    }

    fn glyph_entry(
        &mut self,
        res: &RenderResources<'_>,
        face: u64,
        size: f32,
        glyph_id: u16,
    ) -> Option<AtlasEntry> {
        let size_q = (size * 64.0).round().max(1.0) as u32;
        let key = (face, size_q, glyph_id);
        if let Some(e) = self.atlas_map.get(&key) {
            return *e;
        }
        let raster = res.text?.rasterize_glyph(face, size, glyph_id)?;
        if raster.width == 0 || raster.height == 0 {
            self.atlas_map.insert(key, None);
            return None;
        }
        let Some((x, y)) = self.atlas_alloc(raster.width, raster.height) else {
            self.atlas_full = true; // reset at the start of the next frame
            return None;
        };
        self.queue.write_texture(
            wgpu::TexelCopyTextureInfo {
                texture: &self.atlas_tex,
                mip_level: 0,
                origin: wgpu::Origin3d { x, y, z: 0 },
                aspect: wgpu::TextureAspect::All,
            },
            &raster.alpha,
            wgpu::TexelCopyBufferLayout {
                offset: 0,
                bytes_per_row: Some(raster.width),
                rows_per_image: Some(raster.height),
            },
            wgpu::Extent3d {
                width: raster.width,
                height: raster.height,
                depth_or_array_layers: 1,
            },
        );
        let entry = AtlasEntry {
            x,
            y,
            w: raster.width,
            h: raster.height,
            left: raster.left,
            top: raster.top,
        };
        self.atlas_map.insert(key, Some(entry));
        Some(entry)
    }

    fn ensure_image(&mut self, res: &RenderResources<'_>, image_id: u64) -> Option<(u32, u32)> {
        let frame = self.frame_counter;
        if let Some(g) = self.images.get_mut(&image_id) {
            g.last_used = frame;
            let size = g._texture.size();
            return Some((size.width, size.height));
        }
        let img = res.image?.get_image(image_id)?;
        let tex = self.upload_rgba(&img.rgba8, img.width, img.height);
        let bg = make_tex_bg(&self.device, &self.tex_layout, &tex, &self.linear);
        self.images.insert(
            image_id,
            GpuImage {
                _texture: tex,
                bind_group: bg,
                last_used: frame,
            },
        );
        Some((img.width, img.height))
    }

    fn upload_rgba(&self, data: &[u8], w: u32, h: u32) -> wgpu::Texture {
        let tex = self.device.create_texture(&wgpu::TextureDescriptor {
            label: None,
            size: wgpu::Extent3d {
                width: w,
                height: h,
                depth_or_array_layers: 1,
            },
            mip_level_count: 1,
            sample_count: 1,
            dimension: wgpu::TextureDimension::D2,
            format: wgpu::TextureFormat::Rgba8Unorm,
            usage: wgpu::TextureUsages::TEXTURE_BINDING | wgpu::TextureUsages::COPY_DST,
            view_formats: &[],
        });
        self.queue.write_texture(
            wgpu::TexelCopyTextureInfo {
                texture: &tex,
                mip_level: 0,
                origin: wgpu::Origin3d::ZERO,
                aspect: wgpu::TextureAspect::All,
            },
            data,
            wgpu::TexelCopyBufferLayout {
                offset: 0,
                bytes_per_row: Some(w * 4),
                rows_per_image: Some(h),
            },
            wgpu::Extent3d {
                width: w,
                height: h,
                depth_or_array_layers: 1,
            },
        );
        tex
    }

    fn draw_path(&mut self, ops: &[PathOp], paint: NativePaintDesc, frame: &ClipFrame) {
        let m = frame.matrix;
        let mut min = (f32::INFINITY, f32::INFINITY);
        let mut max = (f32::NEG_INFINITY, f32::NEG_INFINITY);
        let mut add = |x: f32, y: f32| {
            let (px, py) = apply(m, x, y);
            min = (min.0.min(px), min.1.min(py));
            max = (max.0.max(px), max.1.max(py));
        };
        for op in ops {
            match *op {
                PathOp::MoveTo { x, y } | PathOp::LineTo { x, y } => add(x, y),
                PathOp::CubicTo {
                    cp1_x,
                    cp1_y,
                    cp2_x,
                    cp2_y,
                    x,
                    y,
                } => {
                    add(cp1_x, cp1_y);
                    add(cp2_x, cp2_y);
                    add(x, y);
                }
                PathOp::Close => {}
            }
        }
        if !min.0.is_finite() || !max.0.is_finite() {
            return;
        }
        let pad = if paint.style == PAINT_STYLE_STROKE {
            paint.stroke_width.max(1.0) + 2.0
        } else {
            2.0
        };
        let vw = self.config.width as f32;
        let vh = self.config.height as f32;
        let bx = (min.0 - pad).floor().max(0.0);
        let by = (min.1 - pad).floor().max(0.0);
        let ex = (max.0 + pad).ceil().min(vw);
        let ey = (max.1 + pad).ceil().min(vh);
        let (w, h) = ((ex - bx) as i32, (ey - by) as i32);
        if w <= 0 || h <= 0 {
            return;
        }
        let mut sw = SoftwareSurface::new(w, h, None);
        let mt = NativeMatrix3x2F {
            m31: m.m31 - bx,
            m32: m.m32 - by,
            ..m
        };
        let dl = DisplayList {
            commands: vec![
                DisplayListCommand::Transform(mt),
                DisplayListCommand::DrawPath {
                    path_id: 0,
                    ops: ops.to_vec(),
                    paint,
                },
            ],
        };
        if sw.present(&dl, &RenderResources::default()).is_err() {
            return;
        }
        let Some(pixels) = sw.read_rgba8() else {
            return;
        };
        let tex = self.upload_rgba(pixels, w as u32, h as u32);
        let bg = make_tex_bg(&self.device, &self.tex_layout, &tex, &self.nearest);
        let idx = self.temp_bgs.len();
        self.temp_bgs.push((tex, bg));
        let inst = Instance {
            rect: [bx, by, w as f32, h as f32],
            radii: [0.0; 4],
            color: [1.0, 1.0, 1.0, frame.opacity],
            uv: [0.0, 0.0, 1.0, 1.0],
            m0: [1.0, 0.0, 0.0, 1.0],
            m1: [0.0, 0.0, 0.0, KIND_IMAGE],
        };
        self.push(inst, frame.scissor, TexKey::Temp(idx));
    }

    fn build_frame(&mut self, dl: &DisplayList, res: &RenderResources<'_>) -> Option<wgpu::Color> {
        let vw = self.config.width as i32;
        let vh = self.config.height as i32;
        let mut stack = vec![ClipFrame {
            matrix: IDENTITY,
            scissor: [0, 0, vw, vh],
            opacity: 1.0,
        }];
        let mut clear = None;

        for cmd in &dl.commands {
            match cmd {
                DisplayListCommand::Save => {
                    let t = stack.last().unwrap();
                    let f = ClipFrame {
                        matrix: t.matrix,
                        scissor: t.scissor,
                        opacity: t.opacity,
                    };
                    stack.push(f);
                }
                DisplayListCommand::SaveLayer { opacity, .. } => {
                    let t = stack.last().unwrap();
                    let f = ClipFrame {
                        matrix: t.matrix,
                        scissor: t.scissor,
                        opacity: t.opacity * opacity.clamp(0.0, 1.0),
                    };
                    stack.push(f);
                }
                DisplayListCommand::Restore => {
                    if stack.len() > 1 {
                        stack.pop();
                    }
                }
                DisplayListCommand::Translate { dx, dy } => {
                    let t = stack.last_mut().unwrap();
                    t.matrix = mul(
                        NativeMatrix3x2F {
                            m11: 1.0,
                            m12: 0.0,
                            m21: 0.0,
                            m22: 1.0,
                            m31: *dx,
                            m32: *dy,
                        },
                        t.matrix,
                    );
                }
                DisplayListCommand::Scale { sx, sy } => {
                    let t = stack.last_mut().unwrap();
                    t.matrix = mul(
                        NativeMatrix3x2F {
                            m11: *sx,
                            m12: 0.0,
                            m21: 0.0,
                            m22: *sy,
                            m31: 0.0,
                            m32: 0.0,
                        },
                        t.matrix,
                    );
                }
                DisplayListCommand::Transform(m) => {
                    let t = stack.last_mut().unwrap();
                    t.matrix = mul(*m, t.matrix);
                }
                DisplayListCommand::ClipRect { rect, clip_op } => {
                    if *clip_op != CLIP_OP_DIFFERENCE {
                        let t = stack.last_mut().unwrap();
                        t.scissor =
                            intersect_scissor(t.scissor, rect_scissor(t.matrix, *rect), vw, vh);
                    }
                }
                DisplayListCommand::ClipRoundedRect { rrect, clip_op } => {
                    if *clip_op != CLIP_OP_DIFFERENCE {
                        let t = stack.last_mut().unwrap();
                        t.scissor = intersect_scissor(
                            t.scissor,
                            rect_scissor(t.matrix, rrect.rect),
                            vw,
                            vh,
                        );
                    }
                }
                DisplayListCommand::Clear(c) => {
                    if self.instances.is_empty() && clear.is_none() {
                        clear = Some(wgpu::Color {
                            r: c.r.clamp(0.0, 1.0) as f64,
                            g: c.g.clamp(0.0, 1.0) as f64,
                            b: c.b.clamp(0.0, 1.0) as f64,
                            a: c.a.clamp(0.0, 1.0) as f64,
                        });
                    } else {
                        let t = stack.last().unwrap();
                        let inst = Instance {
                            rect: [0.0, 0.0, vw as f32, vh as f32],
                            radii: [0.0; 4],
                            color: [c.r, c.g, c.b, c.a],
                            uv: [0.0; 4],
                            m0: [1.0, 0.0, 0.0, 1.0],
                            m1: [0.0, 0.0, 0.0, KIND_FILL],
                        };
                        let sc = t.scissor;
                        self.push(inst, sc, TexKey::Atlas);
                    }
                }
                DisplayListCommand::DrawRect { rect, paint } => {
                    let t = stack.last().unwrap();
                    let inst = shape_instance(*rect, [0.0; 4], paint, t);
                    let sc = t.scissor;
                    self.push(inst, sc, TexKey::Atlas);
                }
                DisplayListCommand::DrawRoundedRect { rrect, paint } => {
                    let t = stack.last().unwrap();
                    let radii = [
                        rrect.top_left_x,
                        rrect.top_right_x,
                        rrect.bottom_right_x,
                        rrect.bottom_left_x,
                    ];
                    let inst = shape_instance(rrect.rect, radii, paint, t);
                    let sc = t.scissor;
                    self.push(inst, sc, TexKey::Atlas);
                }
                DisplayListCommand::DrawLine { p0, p1, paint } => {
                    let t = stack.last().unwrap();
                    let a = apply(t.matrix, p0.x, p0.y);
                    let b = apply(t.matrix, p1.x, p1.y);
                    let inst = Instance {
                        rect: [a.0, a.1, b.0, b.1],
                        radii: [0.0; 4],
                        color: color_of(paint, t.opacity),
                        uv: [0.0; 4],
                        m0: [1.0, 0.0, 0.0, 1.0],
                        m1: [0.0, 0.0, paint.stroke_width.max(1.0), KIND_LINE],
                    };
                    let sc = t.scissor;
                    self.push(inst, sc, TexKey::Atlas);
                }
                DisplayListCommand::DrawPath { ops, paint, .. } => {
                    let t = ClipFrame {
                        matrix: stack.last().unwrap().matrix,
                        scissor: stack.last().unwrap().scissor,
                        opacity: stack.last().unwrap().opacity,
                    };
                    let mut p = *paint;
                    p.color.a *= t.opacity;
                    self.draw_path(ops, p, &ClipFrame { opacity: 1.0, ..t });
                }
                DisplayListCommand::DrawGlyphRun {
                    font_face_id,
                    font_size,
                    origin_x,
                    origin_y,
                    glyphs,
                    paint,
                } => {
                    let (matrix, scissor, opacity) = {
                        let t = stack.last().unwrap();
                        (t.matrix, t.scissor, t.opacity)
                    };
                    let color = color_of(paint, opacity);
                    let mut pen_x = *origin_x;
                    for g in glyphs {
                        if let Some(e) =
                            self.glyph_entry(res, *font_face_id, *font_size, g.glyph_id as u16)
                        {
                            let gx = pen_x + g.offset_x + e.left as f32;
                            let gy = *origin_y - g.offset_y - e.top as f32;
                            let s = ATLAS_SIZE as f32;
                            let inst = Instance {
                                rect: [gx, gy, e.w as f32, e.h as f32],
                                radii: [0.0; 4],
                                color,
                                uv: [
                                    e.x as f32 / s,
                                    e.y as f32 / s,
                                    (e.x + e.w) as f32 / s,
                                    (e.y + e.h) as f32 / s,
                                ],
                                m0: [matrix.m11, matrix.m12, matrix.m21, matrix.m22],
                                m1: [matrix.m31, matrix.m32, 0.0, KIND_GLYPH],
                            };
                            self.push(inst, scissor, TexKey::Atlas);
                        }
                        pen_x += g.advance_x;
                    }
                }
                DisplayListCommand::DrawImage {
                    image_id,
                    src_rect,
                    dst_rect,
                    opacity,
                } => {
                    let (matrix, scissor, base_opacity) = {
                        let t = stack.last().unwrap();
                        (t.matrix, t.scissor, t.opacity)
                    };
                    if dst_rect.width <= 0.0
                        || dst_rect.height <= 0.0
                        || src_rect.width <= 0.0
                        || src_rect.height <= 0.0
                    {
                        continue;
                    }
                    let Some((iw, ih)) = self.ensure_image(res, *image_id) else {
                        continue;
                    };
                    let (iw, ih) = (iw as f32, ih as f32);
                    let inst = Instance {
                        rect: [dst_rect.x, dst_rect.y, dst_rect.width, dst_rect.height],
                        radii: [0.0; 4],
                        color: [1.0, 1.0, 1.0, opacity.clamp(0.0, 1.0) * base_opacity],
                        uv: [
                            src_rect.x / iw,
                            src_rect.y / ih,
                            (src_rect.x + src_rect.width) / iw,
                            (src_rect.y + src_rect.height) / ih,
                        ],
                        m0: [matrix.m11, matrix.m12, matrix.m21, matrix.m22],
                        m1: [matrix.m31, matrix.m32, 0.0, KIND_IMAGE],
                    };
                    self.push(inst, scissor, TexKey::Image(*image_id));
                }
            }
        }
        clear
    }
}

const IDENTITY: NativeMatrix3x2F = NativeMatrix3x2F {
    m11: 1.0,
    m12: 0.0,
    m21: 0.0,
    m22: 1.0,
    m31: 0.0,
    m32: 0.0,
};

fn mul(a: NativeMatrix3x2F, b: NativeMatrix3x2F) -> NativeMatrix3x2F {
    NativeMatrix3x2F {
        m11: a.m11 * b.m11 + a.m12 * b.m21,
        m12: a.m11 * b.m12 + a.m12 * b.m22,
        m21: a.m21 * b.m11 + a.m22 * b.m21,
        m22: a.m21 * b.m12 + a.m22 * b.m22,
        m31: a.m31 * b.m11 + a.m32 * b.m21 + b.m31,
        m32: a.m31 * b.m12 + a.m32 * b.m22 + b.m32,
    }
}

fn apply(m: NativeMatrix3x2F, x: f32, y: f32) -> (f32, f32) {
    (x * m.m11 + y * m.m21 + m.m31, x * m.m12 + y * m.m22 + m.m32)
}

fn rect_scissor(m: NativeMatrix3x2F, r: NativeRectF) -> [i32; 4] {
    let c = [
        apply(m, r.x, r.y),
        apply(m, r.x + r.width, r.y),
        apply(m, r.x + r.width, r.y + r.height),
        apply(m, r.x, r.y + r.height),
    ];
    let x0 = c.iter().map(|p| p.0).fold(f32::INFINITY, f32::min);
    let y0 = c.iter().map(|p| p.1).fold(f32::INFINITY, f32::min);
    let x1 = c.iter().map(|p| p.0).fold(f32::NEG_INFINITY, f32::max);
    let y1 = c.iter().map(|p| p.1).fold(f32::NEG_INFINITY, f32::max);
    [
        x0.round() as i32,
        y0.round() as i32,
        x1.round() as i32,
        y1.round() as i32,
    ]
}

fn intersect_scissor(a: [i32; 4], b: [i32; 4], vw: i32, vh: i32) -> [i32; 4] {
    let x0 = a[0].max(b[0]).clamp(0, vw);
    let y0 = a[1].max(b[1]).clamp(0, vh);
    let x1 = a[2].min(b[2]).clamp(0, vw);
    let y1 = a[3].min(b[3]).clamp(0, vh);
    [x0, y0, x1.max(x0), y1.max(y0)]
}

fn color_of(p: &NativePaintDesc, opacity: f32) -> [f32; 4] {
    [p.color.r, p.color.g, p.color.b, p.color.a * opacity]
}

fn shape_instance(
    rect: NativeRectF,
    radii: [f32; 4],
    paint: &NativePaintDesc,
    t: &ClipFrame,
) -> Instance {
    let stroke = paint.style == PAINT_STYLE_STROKE;
    Instance {
        rect: [rect.x, rect.y, rect.width, rect.height],
        radii,
        color: color_of(paint, t.opacity),
        uv: [0.0; 4],
        m0: [t.matrix.m11, t.matrix.m12, t.matrix.m21, t.matrix.m22],
        m1: [
            t.matrix.m31,
            t.matrix.m32,
            if stroke {
                paint.stroke_width.max(1.0)
            } else {
                0.0
            },
            if stroke { KIND_STROKE } else { KIND_FILL },
        ],
    }
}

fn make_tex_bg(
    device: &wgpu::Device,
    layout: &wgpu::BindGroupLayout,
    tex: &wgpu::Texture,
    sampler: &wgpu::Sampler,
) -> wgpu::BindGroup {
    let view = tex.create_view(&wgpu::TextureViewDescriptor::default());
    device.create_bind_group(&wgpu::BindGroupDescriptor {
        label: None,
        layout,
        entries: &[
            wgpu::BindGroupEntry {
                binding: 0,
                resource: wgpu::BindingResource::TextureView(&view),
            },
            wgpu::BindGroupEntry {
                binding: 1,
                resource: wgpu::BindingResource::Sampler(sampler),
            },
        ],
    })
}

fn make_instance_buf(device: &wgpu::Device, cap: usize) -> wgpu::Buffer {
    device.create_buffer(&wgpu::BufferDescriptor {
        label: Some("instances"),
        size: (cap * std::mem::size_of::<Instance>()) as u64,
        usage: wgpu::BufferUsages::VERTEX | wgpu::BufferUsages::COPY_DST,
        mapped_at_creation: false,
    })
}

impl RenderSurfaceBackend for WgpuSurface {
    fn resize(&mut self, width: i32, height: i32) -> Result<(), WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }
        let (w, h) = (width as u32, height as u32);
        if self.config.width == w && self.config.height == h {
            return Ok(());
        }
        self.config.width = w;
        self.config.height = h;
        self.surface.configure(&self.device, &self.config);
        Ok(())
    }

    fn present(
        &mut self,
        display_list: &DisplayList,
        resources: &RenderResources<'_>,
    ) -> Result<(), WpfResult> {
        self.frame_counter += 1;
        if self.atlas_full {
            self.atlas_map.clear();
            self.atlas_cursor = (0, 0, 0);
            self.atlas_full = false;
        }
        self.instances.clear();
        self.batches.clear();
        self.temp_bgs.clear();
        let frame = self.frame_counter;
        self.images
            .retain(|_, g| frame - g.last_used < IMAGE_EVICT_FRAMES);

        let clear = self.build_frame(display_list, resources);

        let frame_tex = match self.surface.get_current_texture() {
            wgpu::CurrentSurfaceTexture::Success(t) => t,
            wgpu::CurrentSurfaceTexture::Suboptimal(t) => {
                drop(t);
                self.surface.configure(&self.device, &self.config);
                return Ok(());
            }
            wgpu::CurrentSurfaceTexture::Outdated | wgpu::CurrentSurfaceTexture::Lost => {
                self.surface.configure(&self.device, &self.config);
                return Ok(());
            }
            _ => return Ok(()),
        };

        self.queue.write_buffer(
            &self.uniform_buf,
            0,
            bytemuck::cast_slice(&[
                self.config.width as f32,
                self.config.height as f32,
                0.0,
                0.0,
            ]),
        );
        if self.instances.len() > self.instance_cap {
            self.instance_cap = self.instances.len().next_power_of_two();
            self.instance_buf = make_instance_buf(&self.device, self.instance_cap);
        }
        if !self.instances.is_empty() {
            self.queue
                .write_buffer(&self.instance_buf, 0, bytemuck::cast_slice(&self.instances));
        }

        let view = frame_tex
            .texture
            .create_view(&wgpu::TextureViewDescriptor::default());
        let mut encoder = self
            .device
            .create_command_encoder(&wgpu::CommandEncoderDescriptor { label: None });
        {
            let mut pass = encoder.begin_render_pass(&wgpu::RenderPassDescriptor {
                label: Some("velora-frame"),
                color_attachments: &[Some(wgpu::RenderPassColorAttachment {
                    view: &view,
                    depth_slice: None,
                    resolve_target: None,
                    ops: wgpu::Operations {
                        load: wgpu::LoadOp::Clear(clear.unwrap_or(wgpu::Color::BLACK)),
                        store: wgpu::StoreOp::Store,
                    },
                })],
                depth_stencil_attachment: None,
                timestamp_writes: None,
                occlusion_query_set: None,
                multiview_mask: None,
            });
            pass.set_pipeline(&self.pipeline);
            pass.set_bind_group(0, &self.uniform_bg, &[]);
            pass.set_vertex_buffer(0, self.instance_buf.slice(..));
            for b in &self.batches {
                let bg = match b.tex {
                    TexKey::Atlas => &self.atlas_bg,
                    TexKey::Image(id) => match self.images.get(&id) {
                        Some(g) => &g.bind_group,
                        None => continue,
                    },
                    TexKey::Temp(i) => &self.temp_bgs[i].1,
                };
                pass.set_bind_group(1, bg, &[]);
                pass.set_scissor_rect(
                    b.scissor[0],
                    b.scissor[1],
                    b.scissor[2] - b.scissor[0],
                    b.scissor[3] - b.scissor[1],
                );
                pass.draw(0..6, b.start..b.end);
            }
        }
        self.queue.submit(Some(encoder.finish()));
        self.queue.present(frame_tex);
        Ok(())
    }

    fn width(&self) -> i32 {
        self.config.width as i32
    }

    fn height(&self) -> i32 {
        self.config.height as i32
    }

    fn backend_name(&self) -> String {
        self.backend_name.clone()
    }
}
