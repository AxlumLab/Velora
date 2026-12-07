use std::collections::HashMap;

pub type GlyphKey = (u64, u32, u16);

#[derive(Debug, Clone, Copy)]
pub struct AtlasSlot {
    pub page: usize,
    pub x: u32,
    pub y: u32,
    pub width: u32,
    pub height: u32,
    pub left: i32,
    pub top: i32,
}

pub struct AtlasPage {
    width: u32,
    height: u32,
    pixels: Vec<u8>,
    cursor_x: u32,
    cursor_y: u32,
    shelf_height: u32,
    dirty: bool,
}

impl AtlasPage {
    fn new(width: u32, height: u32) -> Self {
        Self {
            width,
            height,
            pixels: vec![0u8; (width as usize) * (height as usize) * 4],
            cursor_x: 1,
            cursor_y: 1,
            shelf_height: 0,
            dirty: false,
        }
    }

    pub fn width(&self) -> u32 {
        self.width
    }

    pub fn height(&self) -> u32 {
        self.height
    }

    pub fn is_dirty(&self) -> bool {
        self.dirty
    }

    pub fn clear_dirty(&mut self) {
        self.dirty = false;
    }

    pub fn pixels(&self) -> &[u8] {
        &self.pixels
    }

    fn try_insert(
        &mut self,
        page_index: usize,
        gw: u32,
        gh: u32,
        left: i32,
        top: i32,
        alpha: &[u8],
        gamma_lut: &[u8; 256],
    ) -> Option<AtlasSlot> {
        const PAD: u32 = 1;
        if gw + PAD * 2 > self.width || gh + PAD * 2 > self.height {
            return None;
        }

        if self.cursor_x + gw + PAD > self.width {
            self.cursor_x = 1;
            self.cursor_y += self.shelf_height + PAD;
            self.shelf_height = 0;
        }

        if self.cursor_y + gh + PAD > self.height {
            return None;
        }

        let sx = self.cursor_x;
        let sy = self.cursor_y;
        self.cursor_x += gw + PAD;
        self.shelf_height = self.shelf_height.max(gh);

        let stride = self.width as usize * 4;
        for row in 0..gh as usize {
            let src_row = &alpha[row * (gw as usize)..(row + 1) * (gw as usize)];
            let dst_off = ((sy as usize + row) * stride) + (sx as usize) * 4;
            for (col, &cov) in src_row.iter().enumerate() {
                let c = gamma_lut[cov as usize];
                let p = dst_off + col * 4;
                self.pixels[p] = c;
                self.pixels[p + 1] = c;
                self.pixels[p + 2] = c;
                self.pixels[p + 3] = c;
            }
        }

        self.dirty = true;
        Some(AtlasSlot {
            page: page_index,
            x: sx,
            y: sy,
            width: gw,
            height: gh,
            left,
            top,
        })
    }
}

/// Paged shelf-packed glyph atlas using compact 256x256 (256 KB) tiles.
/// Adding a new glyph only marks its active 256 KB tile dirty instead of re-uploading a 4-16 MB texture.
pub struct GlyphAtlas {
    page_size: u32,
    max_pages: usize,
    pages: Vec<AtlasPage>,
    slots: HashMap<GlyphKey, AtlasSlot>,
}

impl Default for GlyphAtlas {
    fn default() -> Self {
        Self::new(256, 32)
    }
}

impl GlyphAtlas {
    pub fn new(page_size: u32, max_pages: usize) -> Self {
        let size = page_size.max(128);
        let max_p = max_pages.max(1);
        Self {
            page_size: size,
            max_pages: max_p,
            pages: vec![AtlasPage::new(size, size)],
            slots: HashMap::with_capacity(512),
        }
    }

    pub fn page_count(&self) -> usize {
        self.pages.len()
    }

    pub fn pages(&self) -> &[AtlasPage] {
        &self.pages
    }

    pub fn pages_mut(&mut self) -> &mut [AtlasPage] {
        &mut self.pages
    }

    pub fn get(&self, key: &GlyphKey) -> Option<AtlasSlot> {
        self.slots.get(key).copied()
    }

    pub fn clear(&mut self) {
        self.pages.clear();
        self.pages.push(AtlasPage::new(self.page_size, self.page_size));
        self.slots.clear();
    }

    pub fn insert_alpha(
        &mut self,
        key: GlyphKey,
        gw: u32,
        gh: u32,
        left: i32,
        top: i32,
        alpha: &[u8],
        gamma_lut: &[u8; 256],
    ) -> Option<AtlasSlot> {
        if let Some(&existing) = self.slots.get(&key) {
            return Some(existing);
        }
        if gw == 0 || gh == 0 || alpha.len() < (gw as usize) * (gh as usize) {
            return None;
        }
        if gw + 2 > self.page_size || gh + 2 > self.page_size {
            return None;
        }

        let last_idx = self.pages.len() - 1;
        if let Some(slot) = self.pages[last_idx].try_insert(last_idx, gw, gh, left, top, alpha, gamma_lut) {
            self.slots.insert(key, slot);
            return Some(slot);
        }

        // Current 256x256 tile is full: allocate a new tile (old tiles stay untouched on GPU).
        if self.pages.len() >= self.max_pages {
            self.clear();
        } else {
            self.pages.push(AtlasPage::new(self.page_size, self.page_size));
        }

        let new_idx = self.pages.len() - 1;
        let slot = self.pages[new_idx].try_insert(new_idx, gw, gh, left, top, alpha, gamma_lut)?;
        self.slots.insert(key, slot);
        Some(slot)
    }
}
