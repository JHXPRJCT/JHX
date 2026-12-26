//! Callbacks supplied by the local JHX process. Never call out while holding the lock.
use alloc::vec::Vec;
use crate::lock::Lock;
struct Session {
    root: Vec<u16>,
    paused: fn() -> bool,
    log: fn(&str),
}
static SESSION: Lock<Option<Session>> = Lock::new(None);
pub fn set(root: Vec<u16>, paused: fn() -> bool, log: fn(&str)) {
    *SESSION.lock() = Some(Session {root, paused, log});
}
pub(crate) fn folder() -> Option<Vec<u16>> {
    SESSION.lock().as_ref().map(|s| s.root.clone())
}
pub fn held_out() -> bool {
    let paused = SESSION.lock().as_ref().map(|s| s.paused);
    paused.is_some_and(|check| check())
}
pub fn says(message: &str) {
    let callback = SESSION.lock().as_ref().map(|s| s.log);
    if let Some(log) = callback { log(message); }
}
