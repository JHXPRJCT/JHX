// JHX adaptation of Loom C55 and VODKA 0.7.1. See CREDITS.md.
use std::collections::BTreeSet;
use std::sync::{
    Mutex, OnceLock, RwLock,
    atomic::{AtomicU64, Ordering::Relaxed},
};

pub(crate) fn loom() -> bool {
    static ON: OnceLock<bool> = OnceLock::new();
    *ON.get_or_init(|| std::env::var_os("LARP_JHX_LOOM").is_some_and(|v| v == "1"))
}
pub(crate) fn streaming() -> bool {
    static ON: OnceLock<bool> = OnceLock::new();
    *ON.get_or_init(|| std::env::var_os("LARP_JHX_STREAM").is_some_and(|v| v == "1"))
}
pub(crate) fn placement(budget: u64, enabled: bool) -> u64 {
    let share = if enabled && budget < (6500u64 << 20) {
        7
    } else {
        8
    };
    budget / 10 * share
}

static REJECTED: AtomicU64 = AtomicU64::new(0);
static RECOVERED: AtomicU64 = AtomicU64::new(0);
pub(crate) fn rejected() {
    REJECTED.fetch_add(1, Relaxed);
}
pub(crate) fn recovered() {
    RECOVERED.fetch_add(1, Relaxed);
}
pub(crate) fn counts() -> (u64, u64) {
    (REJECTED.load(Relaxed), RECOVERED.load(Relaxed))
}

// Mode is fixed for the lifetime of the worker. The shared path never
// upgrades in place. Revalidate under the writer after releasing the reader.
pub(crate) struct Index<T>(Box<[Notes<T>]>);
impl<T: Default> Index<T> {
    pub(crate) fn new(fast: bool) -> Self {
        Self(
            (0..if fast { 16 } else { 1 })
                .map(|_| Notes::new(T::default(), fast))
                .collect(),
        )
    }
    pub(crate) fn shard(&self, a: u64) -> &Notes<T> {
        let mixed = (a ^ (a >> 32)).wrapping_mul(0x9e3779b97f4a7c15);
        &self.0[((mixed >> 60) as usize) & (self.0.len() - 1)]
    }
    pub(crate) fn all(&self) -> &[Notes<T>] {
        &self.0
    }
}
#[repr(align(64))]
pub(crate) enum Notes<T> {
    Original(Mutex<T>),
    Shared(RwLock<T>),
}
impl<T> Notes<T> {
    pub(crate) fn new(value: T, fast: bool) -> Self {
        if fast {
            Self::Shared(RwLock::new(value))
        } else {
            Self::Original(Mutex::new(value))
        }
    }
    pub(crate) fn read<R>(&self, f: impl FnOnce(&T) -> R) -> R {
        match self {
            Self::Original(m) => f(&*m.lock().unwrap_or_else(|e| e.into_inner())),
            Self::Shared(m) => f(&*m.read().unwrap_or_else(|e| e.into_inner())),
        }
    }
    pub(crate) fn write<R>(&self, f: impl FnOnce(&mut T) -> R) -> R {
        match self {
            Self::Original(m) => f(&mut *m.lock().unwrap_or_else(|e| e.into_inner())),
            Self::Shared(m) => f(&mut *m.write().unwrap_or_else(|e| e.into_inner())),
        }
    }
    pub(crate) fn insert_if(&self, seen: impl Fn(&T) -> bool, put: impl FnOnce(&mut T)) -> bool {
        if matches!(self, Self::Shared(_)) && self.read(&seen) {
            return false;
        }
        self.write(|map| {
            if seen(map) {
                return false;
            }
            put(map);
            true
        })
    }
}

pub(crate) fn recover_range(
    delta: (u32, u32),
    levels: u32,
    full_2d: bool,
    shown: Option<u32>,
    queued: bool,
) -> (u32, u32) {
    if full_2d
        && delta.0 < delta.1
        && delta.1 < levels
        && (queued || shown.is_none_or(|base| base > delta.1))
    {
        (delta.0, levels)
    } else {
        delta
    }
}
pub(crate) fn covered(range: (u32, u32), slices: u32, done: &BTreeSet<(u32, u32)>) -> bool {
    range.0 < range.1
        && slices > 0
        && (range.0..range.1).all(|m| (0..slices).all(|i| done.contains(&(m, i))))
}
pub(crate) fn reject(
    first: u32,
    levels: u32,
    end: u32,
    shown: Option<u32>,
    protect: bool,
    missing: usize,
    has_new: bool,
) -> bool {
    first >= levels
        || (end < levels && shown.is_none_or(|base| base > end))
        || (protect && missing != 0)
        || (first < end && !has_new)
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn tight_budget_only() {
        for mb in [3500u64, 4096, 6000, 6499, 6500, 8192, 12000] {
            let b = mb << 20;
            assert_eq!(placement(b, false), b / 10 * 8);
            assert_eq!(placement(b, true), b / 10 * if mb < 6500 { 7 } else { 8 });
        }
    }
    #[test]
    fn aligned_addresses_spread() {
        let map = Index::<usize>::new(true);
        for i in 1..4097 {
            map.shard(i * 65536).write(|v| *v += 1);
        }
        assert!(map.all().iter().all(|s| s.read(|v| *v) > 200));
        assert_eq!(Index::<usize>::new(false).all().len(), 1);
    }
    #[test]
    fn concurrent_duplicates() {
        for fast in [false, true] {
            let map = Notes::new(std::collections::BTreeMap::<u64, u64>::new(), fast);
            let gate = std::sync::Barrier::new(8);
            let accepted = AtomicU64::new(0);
            std::thread::scope(|scope| {
                for _ in 0..8 {
                    scope.spawn(|| {
                        gate.wait();
                        for _ in 0..1000 {
                            if map.insert_if(
                                |m| m.get(&9) == Some(&20),
                                |m| {
                                    m.insert(9, 20);
                                },
                            ) {
                                accepted.fetch_add(1, Relaxed);
                            }
                        }
                    });
                }
            });
            assert_eq!(accepted.load(Relaxed), 1);
            assert!(map.insert_if(
                |m| m.get(&9) == Some(&22),
                |m| {
                    m.insert(9, 22);
                }
            ));
            assert_eq!(map.read(|m| m[&9]), 22);
        }
    }
    #[test]
    fn retry_only_full_reads() {
        assert_eq!(recover_range((1, 3), 6, true, Some(4), false), (1, 6));
        assert_eq!(recover_range((1, 3), 6, false, None, true), (1, 3));
        assert_eq!(recover_range((1, 3), 6, true, Some(3), false), (1, 3));
        assert_eq!(recover_range((3, 3), 6, true, None, true), (3, 3));
        assert_eq!(recover_range((1, 3), 6, true, Some(3), true), (1, 6));
    }
    #[test]
    fn array_and_volume_coverage() {
        let mut parts = BTreeSet::from([(1, 0), (2, 0), (1, 1)]);
        assert!(!covered((1, 3), 2, &parts));
        assert!(covered((1, 3), 1, &parts));
        parts.insert((2, 1));
        assert!(covered((1, 3), 2, &parts));
        assert!(!covered((1, 3), 0, &parts));
    }
    #[test]
    fn failed_growth_and_recovery() {
        assert!(reject(1, 6, 3, Some(3), true, 1, true));
        assert!(reject(0, 6, 1, Some(3), true, 0, true));
        assert!(!reject(0, 6, 6, Some(3), true, 0, true));
        assert!(reject(1, 6, 6, None, true, 1, true));
        assert!(!reject(1, 6, 6, None, false, 1, true));
        assert!(reject(1, 6, 6, None, false, 1, false));
        assert!(!reject(3, 6, 3, Some(1), true, 0, false));
    }
}

// Frontier RC12.8 inspired opt-in. Require measured headroom above the difference.
pub(crate) fn preserve_title(asked: u64, own: u64, physical: u64, process: u64, room: u64) -> bool {
    asked > 0
        && asked < own
        && physical >= 8 << 30
        && own <= physical.min(process) / 5 * 3
        && room >= (own - asked).saturating_add(256 << 20)
}

#[test]
fn frontier_keeps_small_cards_and_tight_budgets_capped() {
    let m = 1u64 << 20;
    let check = |gb: u64, process: u64, room: u64| {
        preserve_title(3500 * m, 3977 * m, gb << 30, process * m, room * m)
    };
    assert!(check(10, 9000, 733));
    assert!(!check(10, 9000, 732));
    assert!(!check(10, 0, 9000));
    assert!(!check(8, 6000, 4000));
    assert!(!preserve_title(
        2000 * m,
        2200 * m,
        4 << 30,
        4000 * m,
        1000 * m
    ));
    assert!(!preserve_title(0, 2200 * m, 8 << 30, 7000 * m, 4000 * m));
}
