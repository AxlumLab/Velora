//! Windowing & event loop subsystem backed by `winit 0.30`.

pub mod input;
pub mod timer;

use std::collections::HashMap;
use std::ffi::c_void;
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex};
use std::time::Instant;

use winit::application::ApplicationHandler;
use winit::dpi::{LogicalSize, PhysicalPosition};
use winit::event::{ElementState, MouseScrollDelta, WindowEvent};
use winit::event_loop::{ActiveEventLoop, ControlFlow, EventLoop, EventLoopProxy};
use winit::window::{CursorIcon, Window, WindowAttributes, WindowId as WinitWindowId};

use crate::ffi::types::{NativeWindowCallbacks, NativeWindowMetrics, WpfResult};
use crate::handle_table::HandleTable;
use input::{
    POINTER_BUTTON_NONE, POINTER_KIND_BUTTON_DOWN, POINTER_KIND_BUTTON_UP, POINTER_KIND_ENTERED,
    POINTER_KIND_EXITED, POINTER_KIND_MOVED, POINTER_KIND_WHEEL, make_pointer_event,
    modifiers_to_bitmask, mouse_button_to_native, translate_keyboard_input,
};
use timer::{TimerCallback, TimerEntry, TimerQueue};

pub type TickCallback = extern "C" fn(*mut c_void);

#[derive(Debug, Clone)]
pub struct WindowSpec {
    pub title: String,
    pub logical_width: i32,
    pub logical_height: i32,
    pub resizable: bool,
    pub visible: bool,
    pub cursor_kind: u32,
}

struct WindowRecord {
    spec: WindowSpec,
    window: Option<Arc<Window>>,
    occluded: bool,
    render_suspended: bool,
}

#[derive(Copy, Clone)]
struct SendCallbacks(NativeWindowCallbacks);

// SAFETY: `NativeWindowCallbacks::user_data` is an opaque C# GCHandle pointer owned by
// `ImpellerWindowBackend` and passed back exclusively to C# `[UnmanagedCallersOnly]` functions.
unsafe impl Send for SendCallbacks {}
unsafe impl Sync for SendCallbacks {}

#[derive(Copy, Clone)]
struct TickRegistration {
    on_tick: Option<TickCallback>,
    user_data: usize,
}

#[derive(Debug)]
pub enum UserEvent {
    WakeUp,
    RequestExit,
    CreateWindow(u64),
    DropWindow(Arc<Window>),
    SetTitle(u64, String),
    SetSize(u64, i32, i32),
    SetVisible(u64, bool),
    RequestRedraw(u64),
    SetCursor(u64, u32),
    ScheduleTimer,
    CancelTimer,
}

pub struct WindowSubsystem {
    windows: Mutex<HandleTable<WindowRecord>>,
    winit_to_id: Mutex<HashMap<WinitWindowId, u64>>,
    callbacks: Mutex<HashMap<u64, SendCallbacks>>,
    metrics: Mutex<HashMap<u64, NativeWindowMetrics>>,
    timers: Mutex<TimerQueue>,
    proxy: Mutex<Option<EventLoopProxy<UserEvent>>>,
    tick_callback: Mutex<Option<TickRegistration>>,
    modifiers: Mutex<u32>,
    cursor_positions: Mutex<HashMap<u64, (f32, f32)>>,
    loop_running: AtomicBool,
    exit_requested: AtomicBool,
    start_time: Instant,
}

impl Default for WindowSubsystem {
    fn default() -> Self {
        Self::new()
    }
}

impl WindowSubsystem {
    pub fn new() -> Self {
        Self {
            windows: Mutex::new(HandleTable::new()),
            winit_to_id: Mutex::new(HashMap::new()),
            callbacks: Mutex::new(HashMap::new()),
            metrics: Mutex::new(HashMap::new()),
            timers: Mutex::new(TimerQueue::new()),
            proxy: Mutex::new(None),
            tick_callback: Mutex::new(None),
            modifiers: Mutex::new(0),
            cursor_positions: Mutex::new(HashMap::new()),
            loop_running: AtomicBool::new(false),
            exit_requested: AtomicBool::new(false),
            start_time: Instant::now(),
        }
    }

    pub fn create_window(
        &self,
        title: String,
        width: i32,
        height: i32,
        resizable: bool,
    ) -> Result<u64, WpfResult> {
        if width <= 0 || height <= 0 {
            return Err(WpfResult::InvalidArgument);
        }

        let spec = WindowSpec {
            title,
            logical_width: width,
            logical_height: height,
            resizable,
            visible: true,
            cursor_kind: 0,
        };

        let window_id = {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            windows.insert(WindowRecord {
                spec,
                window: None,
                occluded: false,
                render_suspended: false,
            })
        };

        {
            let mut metrics = self.metrics.lock().unwrap_or_else(|e| e.into_inner());
            metrics.insert(
                window_id,
                NativeWindowMetrics {
                    physical_width: width,
                    physical_height: height,
                    dpi_scale_x: 1.0,
                    dpi_scale_y: 1.0,
                },
            );
        }

        self.send_user_event(UserEvent::CreateWindow(window_id));
        Ok(window_id)
    }

    pub fn destroy_window(&self, window_id: u64) -> WpfResult {
        let removed = {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            windows.remove(window_id)
        };

        let Some(record) = removed else {
            return WpfResult::InvalidHandle;
        };

        {
            let mut callbacks = self.callbacks.lock().unwrap_or_else(|e| e.into_inner());
            callbacks.remove(&window_id);
        }
        {
            let mut metrics = self.metrics.lock().unwrap_or_else(|e| e.into_inner());
            metrics.remove(&window_id);
        }
        {
            let mut cursor_positions = self
                .cursor_positions
                .lock()
                .unwrap_or_else(|e| e.into_inner());
            cursor_positions.remove(&window_id);
        }

        if let Some(win) = record.window {
            let winit_id = win.id();
            {
                let mut map = self.winit_to_id.lock().unwrap_or_else(|e| e.into_inner());
                map.remove(&winit_id);
            }
            let proxy = self.proxy.lock().unwrap_or_else(|e| e.into_inner()).clone();
            if let Some(proxy) = proxy {
                let _ = proxy.send_event(UserEvent::DropWindow(win));
            } else {
                drop(win);
            }
        }

        WpfResult::Ok
    }

    pub fn set_callbacks(&self, window_id: u64, callbacks: NativeWindowCallbacks) -> WpfResult {
        let exists = {
            let windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            windows.get(window_id).is_some()
        };
        if !exists {
            return WpfResult::InvalidHandle;
        }

        let mut map = self.callbacks.lock().unwrap_or_else(|e| e.into_inner());
        map.insert(window_id, SendCallbacks(callbacks));
        WpfResult::Ok
    }

    pub fn set_title(&self, window_id: u64, title: String) -> WpfResult {
        {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let Some(record) = windows.get_mut(window_id) else {
                return WpfResult::InvalidHandle;
            };
            record.spec.title = title.clone();
        }
        self.send_user_event(UserEvent::SetTitle(window_id, title));
        WpfResult::Ok
    }

    pub fn set_size(&self, window_id: u64, logical_width: i32, logical_height: i32) -> WpfResult {
        if logical_width <= 0 || logical_height <= 0 {
            return WpfResult::InvalidArgument;
        }
        {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let Some(record) = windows.get_mut(window_id) else {
                return WpfResult::InvalidHandle;
            };
            record.spec.logical_width = logical_width;
            record.spec.logical_height = logical_height;
        }
        self.send_user_event(UserEvent::SetSize(window_id, logical_width, logical_height));
        WpfResult::Ok
    }

    pub fn set_visible(&self, window_id: u64, visible: bool) -> WpfResult {
        {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let Some(record) = windows.get_mut(window_id) else {
                return WpfResult::InvalidHandle;
            };
            record.spec.visible = visible;
        }
        self.send_user_event(UserEvent::SetVisible(window_id, visible));
        WpfResult::Ok
    }

    pub fn set_cursor(&self, window_id: u64, cursor_kind: u32) -> WpfResult {
        if cursor_kind > 12 {
            return WpfResult::InvalidArgument;
        }
        {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let Some(record) = windows.get_mut(window_id) else {
                return WpfResult::InvalidHandle;
            };
            record.spec.cursor_kind = cursor_kind;
        }
        self.send_user_event(UserEvent::SetCursor(window_id, cursor_kind));
        WpfResult::Ok
    }

    pub fn request_redraw(&self, window_id: u64) -> WpfResult {
        let window = {
            let windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let Some(record) = windows.get(window_id) else {
                return WpfResult::InvalidHandle;
            };
            record.window.clone()
        };

        if let Some(win) = window {
            win.request_redraw();
        } else {
            self.send_user_event(UserEvent::RequestRedraw(window_id));
        }
        WpfResult::Ok
    }

    pub fn get_metrics(&self, window_id: u64) -> Result<NativeWindowMetrics, WpfResult> {
        let windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
        if windows.get(window_id).is_none() {
            return Err(WpfResult::InvalidHandle);
        }
        drop(windows);

        let metrics = self.metrics.lock().unwrap_or_else(|e| e.into_inner());
        metrics
            .get(&window_id)
            .copied()
            .ok_or(WpfResult::InvalidHandle)
    }

    /// Exposes the underlying `Arc<winit::window::Window>` for `render` surface creation (`T03`).
    pub fn get_winit_window(&self, window_id: u64) -> Option<Arc<Window>> {
        let windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
        windows
            .get(window_id)
            .and_then(|record| record.window.clone())
    }

    pub fn wake(&self) -> WpfResult {
        self.send_user_event(UserEvent::WakeUp);
        WpfResult::Ok
    }

    pub fn request_exit(&self) -> WpfResult {
        self.exit_requested.store(true, Ordering::Release);
        self.send_user_event(UserEvent::RequestExit);
        WpfResult::Ok
    }

    pub fn schedule_timer(
        &self,
        delay_ms: u64,
        on_timer: Option<TimerCallback>,
        user_data: *mut c_void,
    ) -> u64 {
        let timer_id = {
            let mut timers = self.timers.lock().unwrap_or_else(|e| e.into_inner());
            timers.schedule_at(Instant::now(), delay_ms, on_timer, user_data)
        };
        self.send_user_event(UserEvent::ScheduleTimer);
        timer_id
    }

    pub fn cancel_timer(&self, timer_id: u64) -> WpfResult {
        let removed = {
            let mut timers = self.timers.lock().unwrap_or_else(|e| e.into_inner());
            timers.cancel(timer_id)
        };
        if !removed {
            return WpfResult::InvalidHandle;
        }
        self.send_user_event(UserEvent::CancelTimer);
        WpfResult::Ok
    }

    pub fn run_event_loop(
        &self,
        on_tick: Option<TickCallback>,
        user_data: *mut c_void,
    ) -> WpfResult {
        if self
            .loop_running
            .compare_exchange(false, true, Ordering::AcqRel, Ordering::Acquire)
            .is_err()
        {
            tracing::error!("wpf_dispatcher_run called while event loop is already running");
            return WpfResult::BackendError;
        }

        self.exit_requested.store(false, Ordering::Release);
        {
            let mut tick = self.tick_callback.lock().unwrap_or_else(|e| e.into_inner());
            *tick = Some(TickRegistration {
                on_tick,
                user_data: user_data as usize,
            });
        }

        let mut builder = EventLoop::<UserEvent>::with_user_event();
        #[cfg(target_os = "linux")]
        {
            use winit::platform::wayland::EventLoopBuilderExtWayland;
            use winit::platform::x11::EventLoopBuilderExtX11;
            EventLoopBuilderExtWayland::with_any_thread(&mut builder, true);
            EventLoopBuilderExtX11::with_any_thread(&mut builder, true);
        }
        #[cfg(target_os = "windows")]
        {
            use winit::platform::windows::EventLoopBuilderExtWindows;
            EventLoopBuilderExtWindows::with_any_thread(&mut builder, true);
        }

        let event_loop = match builder.build() {
            Ok(el) => el,
            Err(err) => {
                tracing::error!("Failed to initialize winit EventLoop: {err}");
                let mut tick = self.tick_callback.lock().unwrap_or_else(|e| e.into_inner());
                *tick = None;
                self.loop_running.store(false, Ordering::Release);
                return WpfResult::BackendError;
            }
        };

        let proxy = event_loop.create_proxy();
        {
            let mut guard = self.proxy.lock().unwrap_or_else(|e| e.into_inner());
            *guard = Some(proxy);
        }

        let mut app = WpfAppHandler { subsystem: self };
        let run_result = event_loop.run_app(&mut app);

        {
            let mut guard = self.proxy.lock().unwrap_or_else(|e| e.into_inner());
            *guard = None;
        }
        {
            let mut tick = self.tick_callback.lock().unwrap_or_else(|e| e.into_inner());
            *tick = None;
        }
        self.exit_requested.store(false, Ordering::Release);
        self.loop_running.store(false, Ordering::Release);

        match run_result {
            Ok(()) => WpfResult::Ok,
            Err(err) => {
                tracing::error!("winit EventLoop exited with error: {err}");
                WpfResult::BackendError
            }
        }
    }

    fn send_user_event(&self, event: UserEvent) {
        let proxy = self.proxy.lock().unwrap_or_else(|e| e.into_inner()).clone();
        if let Some(proxy) = proxy {
            let _ = proxy.send_event(event);
        }
    }

    fn timestamp_ms(&self) -> u64 {
        self.start_time.elapsed().as_millis() as u64
    }

    fn get_callbacks(&self, window_id: u64) -> Option<NativeWindowCallbacks> {
        let guard = self.callbacks.lock().unwrap_or_else(|e| e.into_inner());
        guard.get(&window_id).map(|c| c.0)
    }

    // Zero-size resize notifications mean temporarily not drawable. Keep actual
    // metrics intact so hiding/minimizing never loses the restore dimensions.
    fn notify_renderability(&self, window_id: u64, force: bool) -> bool {
        let (suspended, changed) = {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let Some(record) = windows.get_mut(window_id) else {
                return false;
            };
            let suspended = record.occluded
                || !record.spec.visible
                || record
                    .window
                    .as_ref()
                    .map(|w| {
                        let size = w.inner_size();
                        w.is_minimized().unwrap_or(false) || size.width == 0 || size.height == 0
                    })
                    .unwrap_or(false);
            let changed = record.render_suspended != suspended;
            record.render_suspended = suspended;
            (suspended, changed)
        };
        if force || changed {
            if let Ok(mut metrics) = self.get_metrics(window_id) {
                if suspended {
                    metrics.physical_width = 0;
                    metrics.physical_height = 0;
                }
                if let Some(cb) = self.get_callbacks(window_id) {
                    if let Some(resized) = cb.on_resized {
                        resized(cb.user_data, window_id, metrics);
                    }
                }
            }
        }
        !suspended
    }

    fn realize_window(&self, event_loop: &ActiveEventLoop, window_id: u64) {
        let spec = {
            let windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            match windows.get(window_id) {
                Some(record) if record.window.is_none() => record.spec.clone(),
                _ => return,
            }
        };

        let attrs = WindowAttributes::default()
            .with_title(spec.title)
            .with_inner_size(LogicalSize::new(spec.logical_width, spec.logical_height))
            .with_resizable(spec.resizable)
            .with_visible(spec.visible);

        let win = match event_loop.create_window(attrs) {
            Ok(w) => Arc::new(w),
            Err(err) => {
                tracing::error!("Failed to create winit window {window_id}: {err}");
                return;
            }
        };
        apply_window_cursor(&win, spec.cursor_kind);

        let size = win.inner_size();
        let scale = win.scale_factor() as f32;
        let winit_id = win.id();
        let initial_metrics = NativeWindowMetrics {
            physical_width: size.width as i32,
            physical_height: size.height as i32,
            dpi_scale_x: scale,
            dpi_scale_y: scale,
        };

        let mut attached = false;
        {
            let mut windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            if let Some(record) = windows.get_mut(window_id) {
                if record.window.is_none() {
                    record.window = Some(Arc::clone(&win));
                    attached = true;
                }
            }
        }

        if attached {
            {
                let mut map = self.winit_to_id.lock().unwrap_or_else(|e| e.into_inner());
                map.insert(winit_id, window_id);
            }
            {
                let mut metrics = self.metrics.lock().unwrap_or_else(|e| e.into_inner());
                metrics.insert(window_id, initial_metrics);
            }
            if let Some(cb) = self.get_callbacks(window_id) {
                if let Some(on_resized) = cb.on_resized {
                    on_resized(cb.user_data, window_id, initial_metrics);
                }
            }
            if spec.visible {
                win.request_redraw();
            }
        }
    }

    fn realize_all_pending_windows(&self, event_loop: &ActiveEventLoop) {
        let pending_ids: Vec<u64> = {
            let windows = self.windows.lock().unwrap_or_else(|e| e.into_inner());
            let mut ids = Vec::new();
            // Iterate active metrics keys to find pending windows without exposing HandleTable internals.
            drop(windows);
            let metrics = self.metrics.lock().unwrap_or_else(|e| e.into_inner());
            for &id in metrics.keys() {
                ids.push(id);
            }
            ids.sort_unstable();
            ids
        };

        for window_id in pending_ids {
            self.realize_window(event_loop, window_id);
        }
    }

    fn invoke_tick(&self) {
        let reg = *self.tick_callback.lock().unwrap_or_else(|e| e.into_inner());
        if let Some(TickRegistration {
            on_tick: Some(cb),
            user_data,
        }) = reg
        {
            cb(user_data as *mut c_void);
        }
    }

    fn fire_due_timers(&self) {
        let due: Vec<TimerEntry> = {
            let mut timers = self.timers.lock().unwrap_or_else(|e| e.into_inner());
            timers.pop_due(Instant::now())
        };
        for entry in due {
            if let Some(cb) = entry.callback {
                cb(entry.user_data as *mut c_void, entry.id);
            }
        }
    }

    fn next_timer_deadline(&self) -> Option<Instant> {
        let timers = self.timers.lock().unwrap_or_else(|e| e.into_inner());
        timers.next_deadline()
    }
}

struct WpfAppHandler<'a> {
    subsystem: &'a WindowSubsystem,
}

impl ApplicationHandler<UserEvent> for WpfAppHandler<'_> {
    fn resumed(&mut self, event_loop: &ActiveEventLoop) {
        self.subsystem.realize_all_pending_windows(event_loop);
    }

    fn user_event(&mut self, event_loop: &ActiveEventLoop, event: UserEvent) {
        match event {
            UserEvent::WakeUp => {
                self.subsystem.invoke_tick();
            }
            UserEvent::RequestExit => {
                event_loop.exit();
            }
            UserEvent::CreateWindow(window_id) => {
                self.subsystem.realize_window(event_loop, window_id);
            }
            UserEvent::DropWindow(win) => {
                drop(win);
            }
            UserEvent::SetTitle(window_id, title) => {
                if let Some(win) = self.subsystem.get_winit_window(window_id) {
                    win.set_title(&title);
                }
            }
            UserEvent::SetSize(window_id, width, height) => {
                if let Some(win) = self.subsystem.get_winit_window(window_id) {
                    let _ = win.request_inner_size(LogicalSize::new(width.max(1), height.max(1)));
                }
            }
            UserEvent::SetVisible(window_id, visible) => {
                if let Some(win) = self.subsystem.get_winit_window(window_id) {
                    win.set_visible(visible);
                }
                self.subsystem.notify_renderability(window_id, true);
            }
            UserEvent::RequestRedraw(window_id) => {
                if let Some(win) = self.subsystem.get_winit_window(window_id) {
                    win.request_redraw();
                }
            }
            UserEvent::SetCursor(window_id, cursor_kind) => {
                if let Some(win) = self.subsystem.get_winit_window(window_id) {
                    apply_window_cursor(&win, cursor_kind);
                }
            }
            UserEvent::ScheduleTimer | UserEvent::CancelTimer => {}
        }
    }

    fn window_event(
        &mut self,
        _event_loop: &ActiveEventLoop,
        winit_id: WinitWindowId,
        event: WindowEvent,
    ) {
        let Some(window_id) = ({
            let map = self
                .subsystem
                .winit_to_id
                .lock()
                .unwrap_or_else(|e| e.into_inner());
            map.get(&winit_id).copied()
        }) else {
            return;
        };

        let timestamp = self.subsystem.timestamp_ms();
        let mods = *self
            .subsystem
            .modifiers
            .lock()
            .unwrap_or_else(|e| e.into_inner());

        match event {
            WindowEvent::Resized(new_size) => {
                let scale = self
                    .subsystem
                    .get_winit_window(window_id)
                    .map(|w| w.scale_factor() as f32)
                    .unwrap_or(1.0);
                let updated = NativeWindowMetrics {
                    physical_width: new_size.width as i32,
                    physical_height: new_size.height as i32,
                    dpi_scale_x: scale,
                    dpi_scale_y: scale,
                };
                {
                    let mut metrics = self
                        .subsystem
                        .metrics
                        .lock()
                        .unwrap_or_else(|e| e.into_inner());
                    if updated.physical_width > 0 && updated.physical_height > 0 {
                        metrics.insert(window_id, updated);
                    }
                }
                self.subsystem.notify_renderability(window_id, true);
            }
            WindowEvent::ScaleFactorChanged { scale_factor, .. } => {
                let scale = scale_factor as f32;
                {
                    let size = self
                        .subsystem
                        .get_winit_window(window_id)
                        .map(|w| w.inner_size());
                    let mut metrics = self
                        .subsystem
                        .metrics
                        .lock()
                        .unwrap_or_else(|e| e.into_inner());
                    let entry = metrics.entry(window_id).or_default();
                    if let Some(sz) = size {
                        if sz.width > 0 && sz.height > 0 {
                            entry.physical_width = sz.width as i32;
                            entry.physical_height = sz.height as i32;
                        }
                    }
                    entry.dpi_scale_x = scale;
                    entry.dpi_scale_y = scale;
                }
                self.subsystem.notify_renderability(window_id, true);
            }
            WindowEvent::CloseRequested => {
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_close_requested) = cb.on_close_requested {
                        on_close_requested(cb.user_data, window_id);
                    }
                }
            }
            WindowEvent::Occluded(occluded) => {
                {
                    let mut windows = self
                        .subsystem
                        .windows
                        .lock()
                        .unwrap_or_else(|e| e.into_inner());
                    if let Some(record) = windows.get_mut(window_id) {
                        record.occluded = occluded;
                    }
                }
                self.subsystem.notify_renderability(window_id, true);
            }
            WindowEvent::Focused(focused) => {
                self.subsystem.notify_renderability(window_id, false);
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_focus_changed) = cb.on_focus_changed {
                        on_focus_changed(cb.user_data, window_id, u8::from(focused));
                    }
                }
            }
            WindowEvent::ModifiersChanged(new_mods) => {
                let mut guard = self
                    .subsystem
                    .modifiers
                    .lock()
                    .unwrap_or_else(|e| e.into_inner());
                *guard = modifiers_to_bitmask(new_mods.state());
            }
            WindowEvent::CursorMoved { position, .. } => {
                let scale = self
                    .subsystem
                    .get_winit_window(window_id)
                    .map(|w| w.scale_factor() as f32)
                    .filter(|s| *s > 0.0 && s.is_finite())
                    .unwrap_or(1.0);
                // PointerInputEvent X/Y are always logical DIPs.
                let x = position.x as f32 / scale;
                let y = position.y as f32 / scale;
                {
                    let mut pos_map = self
                        .subsystem
                        .cursor_positions
                        .lock()
                        .unwrap_or_else(|e| e.into_inner());
                    pos_map.insert(window_id, (x, y));
                }
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_pointer_event) = cb.on_pointer_event {
                        let ev = make_pointer_event(
                            POINTER_KIND_MOVED,
                            POINTER_BUTTON_NONE,
                            x,
                            y,
                            0.0,
                            0.0,
                            mods,
                            timestamp,
                        );
                        on_pointer_event(cb.user_data, window_id, ev);
                    }
                }
            }
            WindowEvent::CursorEntered { .. } => {
                let (x, y) = self.last_cursor(window_id);
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_pointer_event) = cb.on_pointer_event {
                        let ev = make_pointer_event(
                            POINTER_KIND_ENTERED,
                            POINTER_BUTTON_NONE,
                            x,
                            y,
                            0.0,
                            0.0,
                            mods,
                            timestamp,
                        );
                        on_pointer_event(cb.user_data, window_id, ev);
                    }
                }
            }
            WindowEvent::CursorLeft { .. } => {
                let (x, y) = self.last_cursor(window_id);
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_pointer_event) = cb.on_pointer_event {
                        let ev = make_pointer_event(
                            POINTER_KIND_EXITED,
                            POINTER_BUTTON_NONE,
                            x,
                            y,
                            0.0,
                            0.0,
                            mods,
                            timestamp,
                        );
                        on_pointer_event(cb.user_data, window_id, ev);
                    }
                }
            }
            WindowEvent::MouseInput { state, button, .. } => {
                let (x, y) = self.last_cursor(window_id);
                let kind = match state {
                    ElementState::Pressed => POINTER_KIND_BUTTON_DOWN,
                    ElementState::Released => POINTER_KIND_BUTTON_UP,
                };
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_pointer_event) = cb.on_pointer_event {
                        let ev = make_pointer_event(
                            kind,
                            mouse_button_to_native(button),
                            x,
                            y,
                            0.0,
                            0.0,
                            mods,
                            timestamp,
                        );
                        on_pointer_event(cb.user_data, window_id, ev);
                    }
                }
            }
            WindowEvent::MouseWheel { delta, .. } => {
                let (x, y) = self.last_cursor(window_id);
                let scale = self
                    .subsystem
                    .get_winit_window(window_id)
                    .map(|w| w.scale_factor() as f32)
                    .filter(|s| *s > 0.0 && s.is_finite())
                    .unwrap_or(1.0);
                // PointerInputEvent WheelDeltaX/Y are in scroll lines.
                let (dx, dy) = match delta {
                    MouseScrollDelta::LineDelta(lx, ly) => (lx, ly),
                    MouseScrollDelta::PixelDelta(PhysicalPosition { x, y }) => {
                        (x as f32 / (40.0 * scale), y as f32 / (40.0 * scale))
                    }
                };
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_pointer_event) = cb.on_pointer_event {
                        let ev = make_pointer_event(
                            POINTER_KIND_WHEEL,
                            POINTER_BUTTON_NONE,
                            x,
                            y,
                            dx,
                            dy,
                            mods,
                            timestamp,
                        );
                        on_pointer_event(cb.user_data, window_id, ev);
                    }
                }
            }
            WindowEvent::KeyboardInput { event, .. } => {
                let (native_key, text) = translate_keyboard_input(&event, mods, timestamp);
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_key_event) = cb.on_key_event {
                        on_key_event(cb.user_data, window_id, native_key);
                    }
                    if let Some(txt) = text {
                        if let Some(on_text_input) = cb.on_text_input {
                            let bytes = txt.as_bytes();
                            on_text_input(cb.user_data, window_id, bytes.as_ptr(), bytes.len());
                        }
                    }
                }
            }
            WindowEvent::RedrawRequested => {
                if !self.subsystem.notify_renderability(window_id, false) {
                    return;
                }
                if let Some(cb) = self.subsystem.get_callbacks(window_id) {
                    if let Some(on_redraw_requested) = cb.on_redraw_requested {
                        on_redraw_requested(cb.user_data, window_id);
                    }
                }
            }
            _ => {}
        }
    }

    fn about_to_wait(&mut self, event_loop: &ActiveEventLoop) {
        if self.subsystem.exit_requested.load(Ordering::Acquire) {
            event_loop.exit();
            return;
        }

        self.subsystem.fire_due_timers();

        if self.subsystem.exit_requested.load(Ordering::Acquire) {
            event_loop.exit();
            return;
        }

        match self.subsystem.next_timer_deadline() {
            Some(deadline) => event_loop.set_control_flow(ControlFlow::WaitUntil(deadline)),
            None => event_loop.set_control_flow(ControlFlow::Wait),
        }
    }
}

impl WpfAppHandler<'_> {
    fn last_cursor(&self, window_id: u64) -> (f32, f32) {
        let pos_map = self
            .subsystem
            .cursor_positions
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        pos_map.get(&window_id).copied().unwrap_or((0.0, 0.0))
    }
}

fn apply_window_cursor(window: &Window, cursor_kind: u32) {
    if cursor_kind == 12 {
        window.set_cursor_visible(false);
        return;
    }

    let icon = match cursor_kind {
        0 | 1 => CursorIcon::Default,
        2 => CursorIcon::Pointer,
        3 => CursorIcon::Text,
        4 => CursorIcon::Wait,
        5 => CursorIcon::Crosshair,
        6 => CursorIcon::NsResize,
        7 => CursorIcon::EwResize,
        8 => CursorIcon::NwseResize,
        9 => CursorIcon::NeswResize,
        10 => CursorIcon::Move,
        11 => CursorIcon::NotAllowed,
        _ => CursorIcon::Default,
    };
    window.set_cursor_visible(true);
    window.set_cursor(icon);
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn pending_window_lifecycle_without_display_server() {
        let sub = WindowSubsystem::new();

        assert_eq!(
            sub.create_window("bad".into(), 0, 100, true),
            Err(WpfResult::InvalidArgument)
        );

        let id = sub
            .create_window("Test".into(), 800, 600, true)
            .expect("create pending window");
        assert!(id >= 1);

        let metrics = sub.get_metrics(id).expect("metrics for pending window");
        assert_eq!(metrics.physical_width, 800);
        assert_eq!(metrics.physical_height, 600);
        assert_eq!(metrics.dpi_scale_x, 1.0);

        assert_eq!(sub.set_title(id, "Updated".into()), WpfResult::Ok);
        assert_eq!(sub.set_size(id, 1024, 768), WpfResult::Ok);
        assert_eq!(sub.set_size(id, -1, 768), WpfResult::InvalidArgument);
        assert_eq!(sub.set_visible(id, false), WpfResult::Ok);
        assert_eq!(sub.set_cursor(id, 2), WpfResult::Ok);
        assert_eq!(sub.set_cursor(id, 12), WpfResult::Ok);
        assert_eq!(sub.set_cursor(id, 99), WpfResult::InvalidArgument);
        assert_eq!(sub.set_cursor(999_999, 0), WpfResult::InvalidHandle);
        assert_eq!(
            sub.set_callbacks(id, NativeWindowCallbacks::default()),
            WpfResult::Ok
        );
        assert!(sub.get_winit_window(id).is_none());

        assert_eq!(sub.destroy_window(id), WpfResult::Ok);
        assert_eq!(sub.destroy_window(id), WpfResult::InvalidHandle);
        assert_eq!(sub.get_metrics(id).unwrap_err(), WpfResult::InvalidHandle);
    }

    #[test]
    fn schedule_and_cancel_timer_on_subsystem() {
        let sub = WindowSubsystem::new();
        let timer_id = sub.schedule_timer(50, None, std::ptr::null_mut());
        assert!(timer_id >= 1);
        assert_eq!(sub.cancel_timer(timer_id), WpfResult::Ok);
        assert_eq!(sub.cancel_timer(timer_id), WpfResult::InvalidHandle);
        assert_eq!(sub.cancel_timer(0), WpfResult::InvalidHandle);
    }
}
