use std::collections::HashMap;

/// Monotonic `u64`-keyed handle table for native backend objects.
///
/// Handle `0` is permanently reserved as the invalid/null handle.
pub struct HandleTable<T> {
    next_id: u64,
    entries: HashMap<u64, T>,
}

impl<T> HandleTable<T> {
    pub fn new() -> Self {
        Self {
            next_id: 1,
            entries: HashMap::new(),
        }
    }

    pub fn insert(&mut self, value: T) -> u64 {
        let mut id = self.next_id;
        loop {
            if id == 0 {
                id = 1;
            }
            if !self.entries.contains_key(&id) {
                self.next_id = id.wrapping_add(1);
                if self.next_id == 0 {
                    self.next_id = 1;
                }
                self.entries.insert(id, value);
                return id;
            }
            id = id.wrapping_add(1);
        }
    }

    pub fn get(&self, id: u64) -> Option<&T> {
        if id == 0 {
            return None;
        }
        self.entries.get(&id)
    }

    pub fn get_mut(&mut self, id: u64) -> Option<&mut T> {
        if id == 0 {
            return None;
        }
        self.entries.get_mut(&id)
    }

    pub fn remove(&mut self, id: u64) -> Option<T> {
        if id == 0 {
            return None;
        }
        self.entries.remove(&id)
    }

    pub fn len(&self) -> usize {
        self.entries.len()
    }

    pub fn is_empty(&self) -> bool {
        self.entries.is_empty()
    }
}

impl<T> Default for HandleTable<T> {
    fn default() -> Self {
        Self::new()
    }
}

#[cfg(test)]
mod tests {
    use super::HandleTable;

    #[test]
    fn insert_assigns_monotonic_nonzero_ids() {
        let mut table = HandleTable::new();
        assert!(table.is_empty());
        assert_eq!(table.len(), 0);

        let id1 = table.insert("first");
        let id2 = table.insert("second");
        let id3 = table.insert("third");

        assert_eq!(id1, 1);
        assert_eq!(id2, 2);
        assert_eq!(id3, 3);
        assert_eq!(table.len(), 3);
        assert!(!table.is_empty());
    }

    #[test]
    fn zero_handle_is_always_invalid() {
        let mut table = HandleTable::new();
        table.insert(42);

        assert!(table.get(0).is_none());
        assert!(table.get_mut(0).is_none());
        assert!(table.remove(0).is_none());
        assert_eq!(table.len(), 1);
    }

    #[test]
    fn get_get_mut_and_remove_work() {
        let mut table = HandleTable::new();
        let id = table.insert(10);

        assert_eq!(table.get(id), Some(&10));
        if let Some(val) = table.get_mut(id) {
            *val = 99;
        }
        assert_eq!(table.get(id), Some(&99));
        assert_eq!(table.remove(id), Some(99));
        assert!(table.get(id).is_none());
        assert!(table.remove(id).is_none());
        assert!(table.is_empty());
    }
}
