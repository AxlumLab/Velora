use winit::event::{ElementState, KeyEvent, MouseButton};
use winit::keyboard::{KeyCode, ModifiersState, PhysicalKey};

use crate::ffi::types::{NativeKeyInputEvent, NativePointerInputEvent};

pub const POINTER_KIND_MOVED: u32 = 0;
pub const POINTER_KIND_BUTTON_DOWN: u32 = 1;
pub const POINTER_KIND_BUTTON_UP: u32 = 2;
pub const POINTER_KIND_WHEEL: u32 = 3;
pub const POINTER_KIND_ENTERED: u32 = 4;
pub const POINTER_KIND_EXITED: u32 = 5;

pub const POINTER_BUTTON_NONE: u32 = 0;
pub const POINTER_BUTTON_LEFT: u32 = 1;
pub const POINTER_BUTTON_RIGHT: u32 = 2;
pub const POINTER_BUTTON_MIDDLE: u32 = 3;
pub const POINTER_BUTTON_X1: u32 = 4;
pub const POINTER_BUTTON_X2: u32 = 5;

pub const MODIFIER_SHIFT: u32 = 1 << 0;
pub const MODIFIER_CONTROL: u32 = 1 << 1;
pub const MODIFIER_ALT: u32 = 1 << 2;
pub const MODIFIER_SUPER: u32 = 1 << 3;

pub const KEY_KIND_DOWN: u32 = 0;
pub const KEY_KIND_UP: u32 = 1;

pub fn modifiers_to_bitmask(mods: ModifiersState) -> u32 {
    let mut mask = 0u32;
    if mods.shift_key() {
        mask |= MODIFIER_SHIFT;
    }
    if mods.control_key() {
        mask |= MODIFIER_CONTROL;
    }
    if mods.alt_key() {
        mask |= MODIFIER_ALT;
    }
    if mods.super_key() {
        mask |= MODIFIER_SUPER;
    }
    mask
}

pub fn mouse_button_to_native(button: MouseButton) -> u32 {
    match button {
        MouseButton::Left => POINTER_BUTTON_LEFT,
        MouseButton::Right => POINTER_BUTTON_RIGHT,
        MouseButton::Middle => POINTER_BUTTON_MIDDLE,
        MouseButton::Back => POINTER_BUTTON_X1,
        MouseButton::Forward => POINTER_BUTTON_X2,
        MouseButton::Other(_) => POINTER_BUTTON_NONE,
    }
}

/// Maps a `winit::keyboard::KeyCode` to a Win32-compatible virtual key code (`VK_*`).
pub fn key_code_to_vk(code: KeyCode) -> u32 {
    match code {
        KeyCode::KeyA => 0x41,
        KeyCode::KeyB => 0x42,
        KeyCode::KeyC => 0x43,
        KeyCode::KeyD => 0x44,
        KeyCode::KeyE => 0x45,
        KeyCode::KeyF => 0x46,
        KeyCode::KeyG => 0x47,
        KeyCode::KeyH => 0x48,
        KeyCode::KeyI => 0x49,
        KeyCode::KeyJ => 0x4A,
        KeyCode::KeyK => 0x4B,
        KeyCode::KeyL => 0x4C,
        KeyCode::KeyM => 0x4D,
        KeyCode::KeyN => 0x4E,
        KeyCode::KeyO => 0x4F,
        KeyCode::KeyP => 0x50,
        KeyCode::KeyQ => 0x51,
        KeyCode::KeyR => 0x52,
        KeyCode::KeyS => 0x53,
        KeyCode::KeyT => 0x54,
        KeyCode::KeyU => 0x55,
        KeyCode::KeyV => 0x56,
        KeyCode::KeyW => 0x57,
        KeyCode::KeyX => 0x58,
        KeyCode::KeyY => 0x59,
        KeyCode::KeyZ => 0x5A,

        KeyCode::Digit0 => 0x30,
        KeyCode::Digit1 => 0x31,
        KeyCode::Digit2 => 0x32,
        KeyCode::Digit3 => 0x33,
        KeyCode::Digit4 => 0x34,
        KeyCode::Digit5 => 0x35,
        KeyCode::Digit6 => 0x36,
        KeyCode::Digit7 => 0x37,
        KeyCode::Digit8 => 0x38,
        KeyCode::Digit9 => 0x39,

        KeyCode::Numpad0 => 0x60,
        KeyCode::Numpad1 => 0x61,
        KeyCode::Numpad2 => 0x62,
        KeyCode::Numpad3 => 0x63,
        KeyCode::Numpad4 => 0x64,
        KeyCode::Numpad5 => 0x65,
        KeyCode::Numpad6 => 0x66,
        KeyCode::Numpad7 => 0x67,
        KeyCode::Numpad8 => 0x68,
        KeyCode::Numpad9 => 0x69,
        KeyCode::NumpadMultiply => 0x6A,
        KeyCode::NumpadAdd => 0x6B,
        KeyCode::NumpadSubtract => 0x6D,
        KeyCode::NumpadDecimal => 0x6E,
        KeyCode::NumpadDivide => 0x6F,

        KeyCode::F1 => 0x70,
        KeyCode::F2 => 0x71,
        KeyCode::F3 => 0x72,
        KeyCode::F4 => 0x73,
        KeyCode::F5 => 0x74,
        KeyCode::F6 => 0x75,
        KeyCode::F7 => 0x76,
        KeyCode::F8 => 0x77,
        KeyCode::F9 => 0x78,
        KeyCode::F10 => 0x79,
        KeyCode::F11 => 0x7A,
        KeyCode::F12 => 0x7B,

        KeyCode::Backspace => 0x08,
        KeyCode::Tab => 0x09,
        KeyCode::Enter | KeyCode::NumpadEnter => 0x0D,
        KeyCode::Pause => 0x13,
        KeyCode::CapsLock => 0x14,
        KeyCode::Escape => 0x1B,
        KeyCode::Space => 0x20,
        KeyCode::PageUp => 0x21,
        KeyCode::PageDown => 0x22,
        KeyCode::End => 0x23,
        KeyCode::Home => 0x24,
        KeyCode::ArrowLeft => 0x25,
        KeyCode::ArrowUp => 0x26,
        KeyCode::ArrowRight => 0x27,
        KeyCode::ArrowDown => 0x28,
        KeyCode::PrintScreen => 0x2C,
        KeyCode::Insert => 0x2D,
        KeyCode::Delete => 0x2E,

        KeyCode::SuperLeft => 0x5B,
        KeyCode::SuperRight => 0x5C,
        KeyCode::NumLock => 0x90,
        KeyCode::ScrollLock => 0x91,
        KeyCode::ShiftLeft => 0xA0,
        KeyCode::ShiftRight => 0xA1,
        KeyCode::ControlLeft => 0xA2,
        KeyCode::ControlRight => 0xA3,
        KeyCode::AltLeft => 0xA4,
        KeyCode::AltRight => 0xA5,

        KeyCode::Semicolon => 0xBA,
        KeyCode::Equal => 0xBB,
        KeyCode::Comma => 0xBC,
        KeyCode::Minus => 0xBD,
        KeyCode::Period => 0xBE,
        KeyCode::Slash => 0xBF,
        KeyCode::Backquote => 0xC0,
        KeyCode::BracketLeft => 0xDB,
        KeyCode::Backslash => 0xDC,
        KeyCode::BracketRight => 0xDD,
        KeyCode::Quote => 0xDE,

        _ => 0,
    }
}

pub fn make_pointer_event(
    kind: u32,
    button: u32,
    x: f32,
    y: f32,
    wheel_delta_x: f32,
    wheel_delta_y: f32,
    modifiers: u32,
    timestamp_ms: u64,
) -> NativePointerInputEvent {
    NativePointerInputEvent {
        kind,
        button,
        x,
        y,
        wheel_delta_x,
        wheel_delta_y,
        modifiers,
        _pad0: 0,
        timestamp_ms,
    }
}

pub fn translate_keyboard_input(
    event: &KeyEvent,
    modifiers: u32,
    timestamp_ms: u64,
) -> (NativeKeyInputEvent, Option<String>) {
    let kind = match event.state {
        ElementState::Pressed => KEY_KIND_DOWN,
        ElementState::Released => KEY_KIND_UP,
    };

    let virtual_key_code = match event.physical_key {
        PhysicalKey::Code(code) => key_code_to_vk(code),
        PhysicalKey::Unidentified(_) => 0,
    };

    #[cfg(any(target_os = "linux", target_os = "windows", target_os = "macos"))]
    let scan_code = {
        use winit::platform::scancode::PhysicalKeyExtScancode;
        event.physical_key.to_scancode().unwrap_or(0)
    };
    #[cfg(not(any(target_os = "linux", target_os = "windows", target_os = "macos")))]
    let scan_code = 0;

    let native_key = NativeKeyInputEvent {
        kind,
        virtual_key_code,
        scan_code,
        is_repeat: u8::from(event.repeat),
        _pad0: 0,
        _pad1: 0,
        _pad2: 0,
        modifiers,
        _pad3: 0,
        timestamp_ms,
    };

    let text = if event.state == ElementState::Pressed {
        event.text.as_ref().and_then(|s| {
            let str_val = s.as_str();
            if str_val.is_empty() || str_val.chars().all(char::is_control) {
                None
            } else {
                Some(str_val.to_owned())
            }
        })
    } else {
        None
    };

    (native_key, text)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn modifier_bitmask_maps_expected_bits() {
        let all = ModifiersState::SHIFT
            | ModifiersState::CONTROL
            | ModifiersState::ALT
            | ModifiersState::SUPER;
        assert_eq!(
            modifiers_to_bitmask(all),
            MODIFIER_SHIFT | MODIFIER_CONTROL | MODIFIER_ALT | MODIFIER_SUPER
        );
        assert_eq!(modifiers_to_bitmask(ModifiersState::empty()), 0);
    }

    #[test]
    fn key_codes_map_to_expected_virtual_keys() {
        assert_eq!(key_code_to_vk(KeyCode::KeyA), 0x41);
        assert_eq!(key_code_to_vk(KeyCode::KeyZ), 0x5A);
        assert_eq!(key_code_to_vk(KeyCode::Digit0), 0x30);
        assert_eq!(key_code_to_vk(KeyCode::Enter), 0x0D);
        assert_eq!(key_code_to_vk(KeyCode::Escape), 0x1B);
        assert_eq!(key_code_to_vk(KeyCode::Space), 0x20);
        assert_eq!(key_code_to_vk(KeyCode::ArrowLeft), 0x25);
        assert_eq!(key_code_to_vk(KeyCode::F12), 0x7B);
    }

    #[test]
    fn mouse_buttons_map_to_expected_codes() {
        assert_eq!(
            mouse_button_to_native(MouseButton::Left),
            POINTER_BUTTON_LEFT
        );
        assert_eq!(
            mouse_button_to_native(MouseButton::Right),
            POINTER_BUTTON_RIGHT
        );
        assert_eq!(
            mouse_button_to_native(MouseButton::Middle),
            POINTER_BUTTON_MIDDLE
        );
        assert_eq!(mouse_button_to_native(MouseButton::Back), POINTER_BUTTON_X1);
        assert_eq!(
            mouse_button_to_native(MouseButton::Forward),
            POINTER_BUTTON_X2
        );
        assert_eq!(
            mouse_button_to_native(MouseButton::Other(9)),
            POINTER_BUTTON_NONE
        );
    }
}
