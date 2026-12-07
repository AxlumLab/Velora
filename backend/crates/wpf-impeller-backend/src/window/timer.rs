use std::collections::{BTreeMap, HashMap};
use std::ffi::c_void;
use std::time::{Duration, Instant};

/// Callback signature for one-shot dispatcher timers.
pub type TimerCallback = extern "C" fn(*mut c_void, u64);

#[derive(Debug, Clone)]
pub struct TimerEntry {
    pub id: u64,
    pub deadline: Instant,
    pub callback: Option<TimerCallback>,
    pub user_data: usize,
}

/// Priority-ordered one-shot timer queue keyed by `(deadline, timer_id)`.
pub struct TimerQueue {
    next_id: u64,
    entries: BTreeMap<(Instant, u64), TimerEntry>,
    id_to_deadline: HashMap<u64, Instant>,
}

impl TimerQueue {
    pub fn new() -> Self {
        Self {
            next_id: 1,
            entries: BTreeMap::new(),
            id_to_deadline: HashMap::new(),
        }
    }

    pub fn schedule_at(
        &mut self,
        now: Instant,
        delay_ms: u64,
        callback: Option<TimerCallback>,
        user_data: *mut c_void,
    ) -> u64 {
        let mut id = self.next_id;
        loop {
            if id == 0 {
                id = 1;
            }
            if !self.id_to_deadline.contains_key(&id) {
                self.next_id = id.wrapping_add(1);
                if self.next_id == 0 {
                    self.next_id = 1;
                }
                break;
            }
            id = id.wrapping_add(1);
        }

        let deadline = now
            .checked_add(Duration::from_millis(delay_ms))
            .unwrap_or_else(|| now + Duration::from_secs(60 * 60 * 24 * 365 * 10));

        let entry = TimerEntry {
            id,
            deadline,
            callback,
            user_data: user_data as usize,
        };
        self.entries.insert((deadline, id), entry);
        self.id_to_deadline.insert(id, deadline);
        id
    }

    pub fn cancel(&mut self, timer_id: u64) -> bool {
        if timer_id == 0 {
            return false;
        }
        if let Some(deadline) = self.id_to_deadline.remove(&timer_id) {
            self.entries.remove(&(deadline, timer_id));
            true
        } else {
            false
        }
    }

    pub fn next_deadline(&self) -> Option<Instant> {
        self.entries.keys().next().map(|(deadline, _)| *deadline)
    }

    pub fn pop_due(&mut self, now: Instant) -> Vec<TimerEntry> {
        let mut due = Vec::new();
        while let Some((&(deadline, id), _)) = self.entries.first_key_value() {
            if deadline > now {
                break;
            }
            if let Some(entry) = self.entries.remove(&(deadline, id)) {
                self.id_to_deadline.remove(&id);
                due.push(entry);
            }
        }
        due
    }

    pub fn len(&self) -> usize {
        self.entries.len()
    }

    pub fn is_empty(&self) -> bool {
        self.entries.is_empty()
    }
}

impl Default for TimerQueue {
    fn default() -> Self {
        Self::new()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn timers_fire_in_deadline_order_and_one_shot() {
        let base = Instant::now();
        let mut queue = TimerQueue::new();

        let id_late = queue.schedule_at(base, 50, None, std::ptr::null_mut());
        let id_early = queue.schedule_at(base, 10, None, std::ptr::null_mut());
        let id_mid = queue.schedule_at(base, 25, None, std::ptr::null_mut());

        assert_eq!(queue.len(), 3);
        assert_eq!(
            queue.next_deadline(),
            Some(base + Duration::from_millis(10))
        );

        let due_10 = queue.pop_due(base + Duration::from_millis(10));
        assert_eq!(due_10.len(), 1);
        assert_eq!(due_10[0].id, id_early);

        let due_50 = queue.pop_due(base + Duration::from_millis(50));
        assert_eq!(due_50.len(), 2);
        assert_eq!(due_50[0].id, id_mid);
        assert_eq!(due_50[1].id, id_late);
        assert!(queue.is_empty());
        assert_eq!(queue.next_deadline(), None);
    }

    #[test]
    fn cancel_removes_timer_and_rejects_invalid_ids() {
        let base = Instant::now();
        let mut queue = TimerQueue::new();

        let id1 = queue.schedule_at(base, 10, None, std::ptr::null_mut());
        let id2 = queue.schedule_at(base, 20, None, std::ptr::null_mut());

        assert!(!queue.cancel(0));
        assert!(!queue.cancel(9999));
        assert!(queue.cancel(id1));
        assert!(!queue.cancel(id1));

        assert_eq!(queue.len(), 1);
        let due = queue.pop_due(base + Duration::from_millis(30));
        assert_eq!(due.len(), 1);
        assert_eq!(due[0].id, id2);
    }
}
