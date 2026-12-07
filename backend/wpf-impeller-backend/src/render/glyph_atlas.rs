use std::collections::HashMap;

pub type GlyphKey = (u64, u32, u16);

#[derive(Debug, Clone, Copy)]
pub struct AtlasSlot {
    pub x: u32,
    pub y: u32,
    pub width: u32,
    pub height: u32,
    pub left: i32,
    pub top: i32,
}

pub struct GlyphAtlas {
    width: u32,
    height: u32,
    max_size: u32,
    pixels: Vec<u8>,
    slots: HashMap<GlyphKey, AtlasSlot>,
    cursor_x: u32,
    cursor_y: u32,
    shelf_height: u32,
    dirty: bool,
}

impl Default for GlyphAtlas {
    fn default() -> Self {
        Self::new(1024, 1024, 2048)
    }
}

impl GlyphAtlas {
    pub fn new(initial_width: u32, initial_height: u32, max_size: u32) -> Self {
        let w = initial_width.max(64);
        let h = initial_height.max(64);
        Self {
            width: w,
            height: h,
            max_size: max_size.max(w).max(h),
            pixels: vec![0u8; (w as usize) * (h as usize) * 4],
            slots: HashMap::with_capacity(512),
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

    pub fn get(&self, key: &GlyphKey) -> Option<AtlasSlot> {
        self.slots.get(key).copied()
    }

    pub fn clear(&mut self) {
        self.pixels.fill(0);
        self.slots.clear();
        self.cursor_x = 1;
        self.cursor_y = 1;
        self.shelf_height = 0;
        self.dirty = true;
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

        const PAD: u32 = 1;
        if gw + PAD * 2 > self.max_size || gh + PAD * 2 > self.max_size {
            return None;
        }

        // Try placing on current shelf; if it doesn't fit, advance shelf.
        if self.cursor_x + gw + PAD > self.width {
            self.cursor_x = 1;
            self.cursor_y += self.shelf_height + PAD;
            self.shelf_height = 0;
        }

        // If we ran out of vertical space, try growing to 2048x2048 or clearing.
        if self.cursor_y + gh + PAD > self.height {
            if self.width < self.max_size || self.height < self.max_size {
                let next_w = (self.width * 2).min(self.max_size);
                let next_h = (self.height * 2).min(self.max_size);
                self.grow(next_w, next_h);
            } else {
                self.clear();
            }
            if self.cursor_x + gw + PAD > self.width {
                self.cursor_x = 1;
                self.cursor_y += self.shelf_height + PAD;
                self.shelf_height = 0;
            }
            if self.cursor_y + gh + PAD > self.height {
                return None;
            }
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

        let slot = AtlasSlot {
            x: sx,
            y: sy,
            width: gw,
            height: gh,
            left,
            top,
        };
        self.slots.insert(key, slot);
        self.dirty = true;
        Some(slot)
    }

    fn grow(&mut self, new_width: u32, new_height: u32) {
        let mut new_pixels = vec![0u8; (new_width as usize) * (new_height as usize) * 4];
        let old_stride = (self.width as usize) * 4;
        let new_stride = (new_width as usize) * 4;
        for row in 0..self.height as usize {
            let src = &self.pixels[row * old_stride..(row + 1) * old_stride];
            let dst = &mut new_pixels[row * new_stride..row * new_stride + old_stride];
            dst.copy_from_slice(src);
        }
        self.pixels = new_pixels;
        self.width = new_width;
        self.height = new_height;
        self.dirty = true;
    }
}
