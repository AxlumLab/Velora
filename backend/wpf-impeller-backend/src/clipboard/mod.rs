//! Clipboard subsystem backed by `arboard`.

use std::sync::Mutex;

use crate::ffi::types::WpfResult;

pub struct ClipboardSubsystem {
    clipboard: Mutex<Option<arboard::Clipboard>>,
}

impl Default for ClipboardSubsystem {
    fn default() -> Self {
        Self::new()
    }
}

impl ClipboardSubsystem {
    pub fn new() -> Self {
        Self {
            clipboard: Mutex::new(None),
        }
    }

    fn with_clipboard<T>(
        &self,
        f: impl FnOnce(&mut arboard::Clipboard) -> Result<T, WpfResult>,
    ) -> Result<T, WpfResult> {
        let mut guard = self.clipboard.lock().unwrap_or_else(|e| e.into_inner());
        if guard.is_none() {
            match arboard::Clipboard::new() {
                Ok(cb) => *guard = Some(cb),
                Err(err) => {
                    tracing::warn!("Failed to initialize arboard clipboard: {err}");
                    return Err(WpfResult::BackendError);
                }
            }
        }
        let cb = guard.as_mut().expect("clipboard initialized");
        f(cb)
    }

    pub fn get_text(&self) -> Result<Option<String>, WpfResult> {
        self.with_clipboard(|cb| match cb.get_text() {
            Ok(text) => Ok(Some(text)),
            Err(arboard::Error::ContentNotAvailable) => Ok(None),
            Err(err) => {
                tracing::warn!("arboard get_text failed: {err}");
                Err(WpfResult::BackendError)
            }
        })
    }

    pub fn set_text(&self, text: &str) -> WpfResult {
        match self.with_clipboard(|cb| match cb.set_text(text.to_owned()) {
            Ok(()) => Ok(()),
            Err(err) => {
                tracing::warn!("arboard set_text failed: {err}");
                Err(WpfResult::BackendError)
            }
        }) {
            Ok(()) => WpfResult::Ok,
            Err(err) => err,
        }
    }

    pub fn clear(&self) -> WpfResult {
        match self.with_clipboard(|cb| match cb.clear() {
            Ok(()) => Ok(()),
            Err(err) => {
                tracing::warn!("arboard clear failed: {err}");
                Err(WpfResult::BackendError)
            }
        }) {
            Ok(()) => WpfResult::Ok,
            Err(err) => err,
        }
    }
}
