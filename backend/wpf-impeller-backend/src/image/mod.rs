//! Image decoding subsystem backed by the `image` crate (replaces WIC).

use std::sync::{Arc, Mutex};

use crate::ffi::types::{NativeImageInfo, WpfResult};
use crate::handle_table::HandleTable;

#[derive(Clone)]
pub struct DecodedImage {
    pub width: u32,
    pub height: u32,
    pub stride: u32,
    pub rgba8: Arc<Vec<u8>>,
}

pub struct ImageSubsystem {
    images: Mutex<HandleTable<DecodedImage>>,
}

impl Default for ImageSubsystem {
    fn default() -> Self {
        Self::new()
    }
}

impl ImageSubsystem {
    pub fn new() -> Self {
        Self {
            images: Mutex::new(HandleTable::new()),
        }
    }

    pub fn decode_from_memory(
        &self,
        encoded_bytes: &[u8],
    ) -> Result<(u64, NativeImageInfo), WpfResult> {
        if encoded_bytes.is_empty() {
            return Err(WpfResult::InvalidArgument);
        }

        let dyn_img =
            image::load_from_memory(encoded_bytes).map_err(|_| WpfResult::InvalidArgument)?;
        let rgba = dyn_img.to_rgba8();
        let width = rgba.width();
        let height = rgba.height();
        if width == 0 || height == 0 {
            return Err(WpfResult::InvalidArgument);
        }
        let stride = width.checked_mul(4).ok_or(WpfResult::InvalidArgument)?;
        let pixel_width = i32::try_from(width).map_err(|_| WpfResult::InvalidArgument)?;
        let pixel_height = i32::try_from(height).map_err(|_| WpfResult::InvalidArgument)?;

        let decoded = DecodedImage {
            width,
            height,
            stride,
            rgba8: Arc::new(rgba.into_raw()),
        };

        let id = {
            let mut images = self.images.lock().unwrap_or_else(|e| e.into_inner());
            images.insert(decoded)
        };

        Ok((
            id,
            NativeImageInfo {
                pixel_width,
                pixel_height,
                stride_bytes: stride,
            },
        ))
    }

    pub fn create_from_rgba8(
        &self,
        rgba_pixels: &[u8],
        width: i32,
        height: i32,
    ) -> Result<u64, WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }
        let w = width as usize;
        let h = height as usize;
        let expected_len = w
            .checked_mul(h)
            .and_then(|px| px.checked_mul(4))
            .ok_or(WpfResult::InvalidArgument)?;

        if rgba_pixels.len() != expected_len {
            return Err(WpfResult::InvalidArgument);
        }

        let stride = u32::try_from(w * 4).map_err(|_| WpfResult::InvalidArgument)?;
        let decoded = DecodedImage {
            width: width as u32,
            height: height as u32,
            stride,
            rgba8: Arc::new(rgba_pixels.to_vec()),
        };

        let mut images = self.images.lock().unwrap_or_else(|e| e.into_inner());
        Ok(images.insert(decoded))
    }

    pub fn destroy_image(&self, image_id: u64) -> WpfResult {
        let mut images = self.images.lock().unwrap_or_else(|e| e.into_inner());
        if images.remove(image_id).is_some() {
            WpfResult::Ok
        } else {
            WpfResult::InvalidHandle
        }
    }

    pub fn get_image(&self, image_id: u64) -> Option<DecodedImage> {
        let images = self.images.lock().unwrap_or_else(|e| e.into_inner());
        images.get(image_id).cloned()
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::io::Cursor;

    #[test]
    fn create_rgba8_and_decode_png_work_and_validate_inputs() {
        let sub = ImageSubsystem::new();

        // 2x2 RGBA8 image
        let pixels = vec![
            255, 0, 0, 255, // red
            0, 255, 0, 255, // green
            0, 0, 255, 255, // blue
            255, 255, 255, 255, // white
        ];
        let id = sub.create_from_rgba8(&pixels, 2, 2).expect("create rgba8");
        let img = sub.get_image(id).expect("get image");
        assert_eq!(img.width, 2);
        assert_eq!(img.height, 2);
        assert_eq!(img.stride, 8);
        assert_eq!(sub.destroy_image(id), WpfResult::Ok);
        assert_eq!(sub.destroy_image(id), WpfResult::InvalidHandle);

        // Wrong length / invalid dimensions
        assert_eq!(
            sub.create_from_rgba8(&pixels[..4], 2, 2).unwrap_err(),
            WpfResult::InvalidArgument
        );
        assert_eq!(
            sub.create_from_rgba8(&pixels, 0, 2).unwrap_err(),
            WpfResult::InvalidArgument
        );

        // Encode a 1x1 PNG in memory and decode it back
        let mut png_bytes = Vec::new();
        let raw = image::RgbaImage::from_raw(1, 1, vec![12, 34, 56, 255]).unwrap();
        image::DynamicImage::ImageRgba8(raw)
            .write_to(&mut Cursor::new(&mut png_bytes), image::ImageFormat::Png)
            .unwrap();

        let (png_id, info) = sub.decode_from_memory(&png_bytes).expect("decode png");
        assert_eq!(info.pixel_width, 1);
        assert_eq!(info.pixel_height, 1);
        assert_eq!(info.stride_bytes, 4);
        let decoded = sub.get_image(png_id).unwrap();
        assert_eq!(&*decoded.rgba8, &[12, 34, 56, 255]);
        assert_eq!(sub.destroy_image(png_id), WpfResult::Ok);

        // Corrupt bytes
        assert_eq!(
            sub.decode_from_memory(b"not-a-valid-image").unwrap_err(),
            WpfResult::InvalidArgument
        );
    }
}
