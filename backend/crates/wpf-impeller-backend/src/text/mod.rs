//! Font discovery, shaping & glyph rasterization subsystem backed by `fontdb` + `swash`.

use std::collections::HashMap;
use std::sync::{Arc, Mutex, OnceLock};

use swash::FontRef;
use swash::scale::{Render, ScaleContext, Source};
use swash::shape::ShapeContext;
use swash::zeno::Format;

use crate::ffi::types::{NativeFontMetrics, NativePositionedGlyph, NativeShapedGlyph, WpfResult};
use crate::handle_table::HandleTable;

/// Upper bound for cached rasterized glyph bitmaps.
const MAX_GLYPH_CACHE_ENTRIES: usize = 2048;
/// Upper bound for cached `(primary_face, char) -> fallback_face` lookups.
const MAX_FALLBACK_CHAR_CACHE_ENTRIES: usize = 16_384;

const BUILTIN_ICON_FAMILY: &str = "Velora Fluent Icons";
const BUILTIN_ICON_FONT: &[u8] = include_bytes!("fonts/VeloraFluentIcons.ttf");

struct LoadedFontFace {
    data: Arc<Vec<u8>>,
    face_index: u32,
    family_name: String,
}

#[derive(Debug, Clone)]
pub struct RasterizedGlyph {
    pub left: i32,
    pub top: i32,
    pub width: u32,
    pub height: u32,
    pub alpha: Vec<u8>,
}

pub struct TextSubsystem {
    db: OnceLock<fontdb::Database>,
    fallback_candidates: OnceLock<Vec<fontdb::ID>>,
    faces: Mutex<HandleTable<LoadedFontFace>>,
    shape_ctx: Mutex<ShapeContext>,
    scale_ctx: Mutex<ScaleContext>,
    glyph_cache: Mutex<HashMap<(u64, u32, u16), Arc<RasterizedGlyph>>>,
    /// One shared copy of each font file's bytes, keyed by fontdb face id.
    font_bytes_cache: Mutex<HashMap<fontdb::ID, Arc<Vec<u8>>>>,
    /// Reusable handle ids for fallback faces keyed by fontdb face id.
    fallback_faces_by_db_id: Mutex<HashMap<fontdb::ID, u64>>,
    /// Cache mapping `(primary_font_face_id, ch) -> resolved_font_face_id`.
    fallback_char_cache: Mutex<HashMap<(u64, char), u64>>,
}

impl Default for TextSubsystem {
    fn default() -> Self {
        Self::new()
    }
}

impl TextSubsystem {
    pub fn new() -> Self {
        Self {
            db: OnceLock::new(),
            fallback_candidates: OnceLock::new(),
            faces: Mutex::new(HandleTable::new()),
            shape_ctx: Mutex::new(ShapeContext::new()),
            scale_ctx: Mutex::new(ScaleContext::new()),
            glyph_cache: Mutex::new(HashMap::new()),
            font_bytes_cache: Mutex::new(HashMap::new()),
            fallback_faces_by_db_id: Mutex::new(HashMap::new()),
            fallback_char_cache: Mutex::new(HashMap::new()),
        }
    }

    fn database(&self) -> &fontdb::Database {
        self.db.get_or_init(|| {
            let mut db = fontdb::Database::new();
            db.load_system_fonts();
            db.load_font_data(BUILTIN_ICON_FONT.to_vec());
            db
        })
    }

    pub fn resolve_font(
        &self,
        family_name: &str,
        weight: u16,
        style: u32,
    ) -> Result<u64, WpfResult> {
        let db = self.database();
        let font_style = match style {
            1 => fontdb::Style::Italic,
            2 => fontdb::Style::Oblique,
            _ => fontdb::Style::Normal,
        };
        let weight_val = fontdb::Weight(weight);

        let primary_family = match family_name.trim().to_ascii_lowercase().as_str() {
            "" | "sans-serif" => fontdb::Family::SansSerif,
            "serif" => fontdb::Family::Serif,
            "monospace" => fontdb::Family::Monospace,
            "cursive" => fontdb::Family::Cursive,
            "fantasy" => fontdb::Family::Fantasy,
            "segoe fluent icons" | "segoe mdl2 assets" | "velora fluent icons" => {
                fontdb::Family::Name(BUILTIN_ICON_FAMILY)
            }
            _ => fontdb::Family::Name(family_name),
        };

        let mut face_id = db.query(&fontdb::Query {
            families: &[primary_family],
            weight: weight_val,
            stretch: fontdb::Stretch::Normal,
            style: font_style,
        });

        if face_id.is_none() {
            face_id = db.query(&fontdb::Query {
                families: &[fontdb::Family::SansSerif],
                weight: weight_val,
                stretch: fontdb::Stretch::Normal,
                style: font_style,
            });
        }

        if face_id.is_none() {
            face_id = db.faces().next().map(|f| f.id);
        }

        let Some(id) = face_id else {
            tracing::error!("No system fonts available in fontdb database");
            return Err(WpfResult::BackendError);
        };

        let (face_index, resolved_family_name) = match db.face(id) {
            Some(info) => (
                info.index,
                info.families
                    .first()
                    .map(|(n, _)| n.clone())
                    .unwrap_or_else(|| family_name.to_string()),
            ),
            None => return Err(WpfResult::BackendError),
        };
        let data = self.load_shared_face_bytes(db, id)?;

        if FontRef::from_index(&data, face_index as usize).is_none() {
            return Err(WpfResult::BackendError);
        }

        let mut faces = self.faces.lock().unwrap_or_else(|e| e.into_inner());
        Ok(faces.insert(LoadedFontFace {
            data,
            face_index,
            family_name: resolved_family_name,
        }))
    }

    pub fn database_is_empty(&self) -> bool {
        self.database().is_empty()
    }

    /// Number of distinct font files whose bytes are held in memory (diagnostics/tests).
    pub fn shared_font_bytes_count(&self) -> usize {
        self.font_bytes_cache
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .len()
    }

    #[cfg(test)]
    fn glyph_cache_len(&self) -> usize {
        self.glyph_cache
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .len()
    }

    pub fn release_font(&self, font_face_id: u64) -> WpfResult {
        let removed = {
            let mut faces = self.faces.lock().unwrap_or_else(|e| e.into_inner());
            faces.remove(font_face_id).is_some()
        };
        if !removed {
            return WpfResult::InvalidHandle;
        }
        let mut cache = self.glyph_cache.lock().unwrap_or_else(|e| e.into_inner());
        cache.retain(|&(fid, _, _), _| fid != font_face_id);
        drop(cache);

        let mut fallback_cache = self
            .fallback_char_cache
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        fallback_cache.retain(|&(pid, _), _| pid != font_face_id);
        WpfResult::Ok
    }

    pub fn get_metrics(&self, font_face_id: u64) -> Result<NativeFontMetrics, WpfResult> {
        let (data, face_index) = self.get_face_data(font_face_id)?;
        let font_ref =
            FontRef::from_index(&data, face_index as usize).ok_or(WpfResult::BackendError)?;
        let m = font_ref.metrics(&[]);
        Ok(NativeFontMetrics {
            ascent: m.ascent,
            descent: m.descent,
            line_gap: m.leading,
            cap_height: m.cap_height,
            x_height: m.x_height,
            units_per_em: m.units_per_em,
            _pad0: 0,
        })
    }

    pub fn shape_text(
        &self,
        font_face_id: u64,
        font_size: f32,
        text: &str,
    ) -> Result<Vec<NativePositionedGlyph>, WpfResult> {
        if !font_size.is_finite() || font_size <= 0.0 {
            return Err(WpfResult::InvalidArgument);
        }
        let (data, face_index) = self.get_face_data(font_face_id)?;
        if text.is_empty() {
            return Ok(Vec::new());
        }

        let font_ref =
            FontRef::from_index(&data, face_index as usize).ok_or(WpfResult::BackendError)?;
        let mut shape_ctx = self.shape_ctx.lock().unwrap_or_else(|e| e.into_inner());
        let mut shaper = shape_ctx.builder(font_ref).size(font_size).build();
        shaper.add_str(text);

        let mut glyphs = Vec::with_capacity(text.len());
        shaper.shape_with(|cluster| {
            for g in cluster.glyphs {
                glyphs.push(NativePositionedGlyph {
                    glyph_id: g.id as u32,
                    advance_x: g.advance,
                    offset_x: g.x,
                    offset_y: g.y,
                });
            }
        });
        Ok(glyphs)
    }

    pub fn shape_text_runs(
        &self,
        primary_font_face_id: u64,
        font_size: f32,
        text: &str,
    ) -> Result<Vec<NativeShapedGlyph>, WpfResult> {
        if !font_size.is_finite() || font_size <= 0.0 {
            return Err(WpfResult::InvalidArgument);
        }
        let (primary_data, primary_index) = self.get_face_data(primary_font_face_id)?;
        if text.is_empty() {
            return Ok(Vec::new());
        }

        let primary_ref = FontRef::from_index(&primary_data, primary_index as usize)
            .ok_or(WpfResult::BackendError)?;
        let primary_charmap = primary_ref.charmap();

        // Partition text into contiguous runs by resolved font_face_id.
        let mut runs: Vec<(u64, &str)> = Vec::new();
        let mut current_font_id = 0u64;
        let mut run_start = 0usize;

        for (idx, ch) in text.char_indices() {
            let char_font_id =
                if ch.is_control() || ch.is_whitespace() || primary_charmap.map(ch) != 0 {
                    primary_font_face_id
                } else {
                    self.resolve_fallback_font_for_char(primary_font_face_id, ch)
                        .unwrap_or(primary_font_face_id)
                };

            if current_font_id == 0 {
                current_font_id = char_font_id;
                run_start = idx;
            } else if char_font_id != current_font_id {
                runs.push((current_font_id, &text[run_start..idx]));
                current_font_id = char_font_id;
                run_start = idx;
            }
        }
        if current_font_id != 0 && run_start < text.len() {
            runs.push((current_font_id, &text[run_start..]));
        }

        let mut output = Vec::with_capacity(text.chars().count());
        let mut shape_ctx = self.shape_ctx.lock().unwrap_or_else(|e| e.into_inner());
        for (run_font_id, run_text) in runs {
            let (run_data, run_index) = if run_font_id == primary_font_face_id {
                (Arc::clone(&primary_data), primary_index)
            } else {
                self.get_face_data(run_font_id)?
            };
            let font_ref = FontRef::from_index(&run_data, run_index as usize)
                .ok_or(WpfResult::BackendError)?;
            let mut shaper = shape_ctx.builder(font_ref).size(font_size).build();
            shaper.add_str(run_text);
            shaper.shape_with(|cluster| {
                for g in cluster.glyphs {
                    output.push(NativeShapedGlyph {
                        font_face_id: run_font_id,
                        glyph_id: g.id as u32,
                        _pad0: 0,
                        advance_x: g.advance,
                        offset_x: g.x,
                        offset_y: g.y,
                        _pad1: 0,
                    });
                }
            });
        }

        Ok(output)
    }

    pub fn get_face_family_name(&self, font_face_id: u64) -> Option<String> {
        let faces = self.faces.lock().unwrap_or_else(|e| e.into_inner());
        faces.get(font_face_id).map(|f| f.family_name.clone())
    }

    fn load_shared_face_bytes(
        &self,
        db: &fontdb::Database,
        id: fontdb::ID,
    ) -> Result<Arc<Vec<u8>>, WpfResult> {
        if let Some(cached) = self
            .font_bytes_cache
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .get(&id)
            .cloned()
        {
            return Ok(cached);
        }

        let Some(bytes) = db.with_face_data(id, |bytes, _| Arc::new(bytes.to_vec())) else {
            return Err(WpfResult::BackendError);
        };
        let mut cache = self
            .font_bytes_cache
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        Ok(Arc::clone(cache.entry(id).or_insert(bytes)))
    }

    fn fallback_candidate_ids(&self) -> &[fontdb::ID] {
        self.fallback_candidates.get_or_init(|| {
            let db = self.database();
            let mut scored: Vec<((u8, i32, u8), fontdb::ID)> = db
                .faces()
                .map(|face| {
                    let tier = fallback_family_tier(face);
                    let weight_diff = (face.weight.0 as i32 - 400).abs();
                    let style_penalty = if face.style == fontdb::Style::Normal {
                        0
                    } else {
                        1
                    };
                    ((tier, weight_diff, style_penalty), face.id)
                })
                .collect();
            scored.sort_by_key(|(score, _)| *score);
            scored.into_iter().map(|(_, id)| id).collect()
        })
    }

    fn resolve_fallback_font_for_char(&self, primary_font_id: u64, ch: char) -> Option<u64> {
        {
            let cache = self
                .fallback_char_cache
                .lock()
                .unwrap_or_else(|e| e.into_inner());
            if let Some(&cached_id) = cache.get(&(primary_font_id, ch)) {
                return Some(cached_id);
            }
        }

        let db = self.database();
        let candidates = self.fallback_candidate_ids();
        let mut matched_id: Option<u64> = None;

        for &candidate_db_id in candidates {
            let Some(face_info) = db.face(candidate_db_id) else {
                continue;
            };
            let Ok(data) = self.load_shared_face_bytes(db, candidate_db_id) else {
                continue;
            };
            let Some(font_ref) = FontRef::from_index(&data, face_info.index as usize) else {
                continue;
            };
            if font_ref.charmap().map(ch) == 0 {
                continue;
            }

            let family_name = face_info
                .families
                .first()
                .map(|(n, _)| n.clone())
                .unwrap_or_else(|| "fallback".to_string());

            // Reuse or register an internal handle for this fallback font face.
            let existing = {
                let map = self
                    .fallback_faces_by_db_id
                    .lock()
                    .unwrap_or_else(|e| e.into_inner());
                map.get(&candidate_db_id).copied()
            };

            let handle_id = match existing {
                Some(id) => id,
                None => {
                    let inserted = {
                        let mut faces = self.faces.lock().unwrap_or_else(|e| e.into_inner());
                        faces.insert(LoadedFontFace {
                            data,
                            face_index: face_info.index,
                            family_name,
                        })
                    };
                    let mut map = self
                        .fallback_faces_by_db_id
                        .lock()
                        .unwrap_or_else(|e| e.into_inner());
                    *map.entry(candidate_db_id).or_insert(inserted)
                }
            };

            matched_id = Some(handle_id);
            break;
        }

        let result = matched_id.unwrap_or(primary_font_id);
        let mut cache = self
            .fallback_char_cache
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        if cache.len() >= MAX_FALLBACK_CHAR_CACHE_ENTRIES {
            cache.clear();
        }
        cache.insert((primary_font_id, ch), result);
        Some(result)
    }

    pub fn rasterize_glyph(
        &self,
        font_face_id: u64,
        font_size: f32,
        glyph_id: u16,
    ) -> Option<Arc<RasterizedGlyph>> {
        if !font_size.is_finite() || font_size <= 0.0 {
            return None;
        }
        let size_q = (font_size * 64.0).round().max(1.0) as u32;
        let cache_key = (font_face_id, size_q, glyph_id);

        {
            let cache = self.glyph_cache.lock().unwrap_or_else(|e| e.into_inner());
            if let Some(cached) = cache.get(&cache_key) {
                return Some(Arc::clone(cached));
            }
        }

        let (data, face_index) = self.get_face_data(font_face_id).ok()?;
        let font_ref = FontRef::from_index(&data, face_index as usize)?;

        let image = {
            let mut scale_ctx = self.scale_ctx.lock().unwrap_or_else(|e| e.into_inner());
            let mut scaler = scale_ctx
                .builder(font_ref)
                .size(font_size)
                .hint(true)
                .build();
            Render::new(&[Source::Outline])
                .format(Format::Alpha)
                .render(&mut scaler, glyph_id)?
        };

        let rasterized = Arc::new(RasterizedGlyph {
            left: image.placement.left,
            top: image.placement.top,
            width: image.placement.width,
            height: image.placement.height,
            alpha: image.data,
        });

        let mut cache = self.glyph_cache.lock().unwrap_or_else(|e| e.into_inner());
        if cache.len() >= MAX_GLYPH_CACHE_ENTRIES {
            cache.clear();
        }
        cache.insert(cache_key, Arc::clone(&rasterized));
        Some(rasterized)
    }

    fn get_face_data(&self, font_face_id: u64) -> Result<(Arc<Vec<u8>>, u32), WpfResult> {
        let faces = self.faces.lock().unwrap_or_else(|e| e.into_inner());
        let face = faces.get(font_face_id).ok_or(WpfResult::InvalidHandle)?;
        Ok((Arc::clone(&face.data), face.face_index))
    }
}

fn fallback_family_tier(face: &fontdb::FaceInfo) -> u8 {
    for (name, _) in &face.families {
        let lower = name.to_ascii_lowercase();
        if lower.contains("noto sans cjk")
            || lower.contains("noto sans mono cjk")
            || lower.contains("source han sans")
            || lower.contains("harmonyos sans sc")
            || lower.contains("harmonyos sans tc")
            || lower.contains("microsoft yahei")
            || lower.contains("pingfang")
            || lower.contains("wenquanyi")
            || lower.contains("wqy")
            || lower.contains("simhei")
            || lower.contains("hiragino")
            || lower.contains("malgun gothic")
            || lower.contains("droid sans fallback")
        {
            return 0;
        }
        if lower.contains("noto serif cjk")
            || lower.contains("source han serif")
            || lower.contains("simsun")
            || lower.contains("stfangsong")
            || lower.contains("stkaiti")
            || lower.contains("noto sans")
            || lower.contains("dejavu sans")
            || lower.contains("liberation sans")
        {
            return 1;
        }
    }
    2
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn resolve_metrics_shape_and_rasterize_system_font() {
        let text = TextSubsystem::new();
        if text.database().is_empty() {
            // Skip gracefully on minimal containers with zero system fonts.
            return;
        }

        let face_id = text
            .resolve_font("sans-serif", 400, 0)
            .expect("resolve fallback sans-serif font");
        assert!(face_id > 0);

        let metrics = text.get_metrics(face_id).expect("get font metrics");
        assert!(metrics.units_per_em > 0);
        assert!(metrics.ascent > 0.0);

        let glyphs = text
            .shape_text(face_id, 16.0, "Hello WPF")
            .expect("shape text");
        assert!(!glyphs.is_empty());
        let total_advance: f32 = glyphs.iter().map(|g| g.advance_x).sum();
        assert!(total_advance > 0.0);

        let first_glyph = glyphs[0].glyph_id as u16;
        let raster = text
            .rasterize_glyph(face_id, 16.0, first_glyph)
            .expect("rasterize glyph");
        assert!(raster.width > 0 && raster.height > 0);
        assert!(raster.alpha.iter().any(|&a| a > 0));

        // Resolving the same font again shares the same byte buffer (no second copy).
        let face_id2 = text.resolve_font("sans-serif", 400, 0).unwrap();
        let (d1, _) = text.get_face_data(face_id).unwrap();
        let (d2, _) = text.get_face_data(face_id2).unwrap();
        assert!(Arc::ptr_eq(&d1, &d2));
        assert_eq!(text.shared_font_bytes_count(), 1);
        assert_eq!(text.release_font(face_id2), WpfResult::Ok);

        assert_eq!(text.release_font(face_id), WpfResult::Ok);
        assert_eq!(text.release_font(face_id), WpfResult::InvalidHandle);
        assert_eq!(
            text.get_metrics(face_id).unwrap_err(),
            WpfResult::InvalidHandle
        );
    }

    #[test]
    fn glyph_cache_is_bounded() {
        let text = TextSubsystem::new();
        if text.database().is_empty() {
            return;
        }
        let face_id = text.resolve_font("sans-serif", 400, 0).unwrap();
        for i in 0..(MAX_GLYPH_CACHE_ENTRIES * 2) {
            let size = 8.0 + (i as f32) * 0.05;
            let _ = text.rasterize_glyph(face_id, size, 36);
            assert!(text.glyph_cache_len() <= MAX_GLYPH_CACHE_ENTRIES);
        }
    }

    #[test]
    fn mixed_cjk_latin_shape_runs_and_rasterize_produce_visible_pixels() {
        let text = TextSubsystem::new();
        if text.database().is_empty() {
            return;
        }

        let primary_id = text.resolve_font("DejaVu Sans", 400, 0).unwrap();
        let shaped = text
            .shape_text_runs(primary_id, 18.0, "你好 Velora 2026")
            .expect("shape mixed CJK + Latin runs");
        assert!(!shaped.is_empty());

        let has_cjk_glyph = shaped[0].glyph_id != 0;
        let has_distinct_fallback_run = shaped.iter().any(|g| g.font_face_id != primary_id);
        let has_primary_run = shaped.iter().any(|g| g.font_face_id == primary_id);
        assert!(
            has_primary_run,
            "Expected Latin segment to use primary font"
        );

        if has_distinct_fallback_run {
            assert!(
                has_cjk_glyph,
                "Expected resolved CJK fallback glyph_id != 0"
            );
            let cjk_face = shaped[0].font_face_id;
            let family = text.get_face_family_name(cjk_face).unwrap_or_default();
            assert!(!family.is_empty());
            eprintln!("resolved_cjk_fallback_family={family}");

            let mut surface = crate::render::egl::EglSurface::try_new_offscreen(240, 64)
                .expect("Impeller GLES offscreen surface");
            let mut dl = crate::render::display_list::DisplayList::default();
            dl.commands
                .push(crate::render::display_list::DisplayListCommand::Clear(
                    crate::ffi::types::NativeColorF {
                        r: 0.0,
                        g: 0.0,
                        b: 0.0,
                        a: 1.0,
                    },
                ));

            let mut run_x = 8.0f32;
            let mut idx = 0;
            while idx < shaped.len() {
                let run_face = shaped[idx].font_face_id;
                let start = idx;
                let mut run_advance = 0.0f32;
                let mut glyphs = Vec::new();
                while idx < shaped.len() && shaped[idx].font_face_id == run_face {
                    let g = shaped[idx];
                    run_advance += g.advance_x;
                    glyphs.push(NativePositionedGlyph {
                        glyph_id: g.glyph_id,
                        advance_x: g.advance_x,
                        offset_x: g.offset_x,
                        offset_y: g.offset_y,
                    });
                    idx += 1;
                }
                let _ = start;
                dl.commands.push(
                    crate::render::display_list::DisplayListCommand::DrawGlyphRun {
                        font_face_id: run_face,
                        font_size: 18.0,
                        origin_x: run_x,
                        origin_y: 40.0,
                        glyphs,
                        paint: crate::ffi::types::NativePaintDesc {
                            color: crate::ffi::types::NativeColorF {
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
                        },
                        gradient: None,
                    },
                );
                run_x += run_advance;
            }

            let res = crate::render::RenderResources {
                text: Some(&text),
                image: None,
            };
            crate::render::RenderSurfaceBackend::present(&mut surface, &dl, &res)
                .expect("offscreen render mixed CJK + Latin");
            let rgba = crate::render::RenderSurfaceBackend::read_rgba8(&surface).unwrap();
            let non_black = rgba
                .chunks_exact(4)
                .filter(|px| px[0] > 0 || px[1] > 0 || px[2] > 0)
                .count();
            assert!(
                non_black > 20,
                "Expected non-empty CJK + Latin rendered pixels, got {non_black}"
            );
        }
    }
}
