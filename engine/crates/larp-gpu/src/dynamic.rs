//! JHX dynamic residency. Only the existing DXGI sampling path updates this state.
//! No change to LOD, requested mips, upload/fence ordering or the title pool.
use std::sync::{
    OnceLock,
    atomic::{AtomicU8, AtomicU64, Ordering::Relaxed},
};
const M: u64 = 1 << 20;
static LEVEL: AtomicU8 = AtomicU8::new(0);
static CHANGES: AtomicU64 = AtomicU64::new(0);
pub(crate) fn enabled() -> bool {
    static VALUE: OnceLock<bool> = OnceLock::new();
    *VALUE.get_or_init(|| std::env::var_os("LARP_JHX_DYNAMIC").is_some_and(|x| x == "1"))
}
pub(crate) fn level() -> u8 {
    LEVEL.load(Relaxed)
}
pub(crate) fn changes() -> u64 {
    CHANGES.load(Relaxed)
}

#[derive(Default)]
pub(crate) struct Controller {
    state: u8,
    hot: u8,
    over: u8,
    cool: u8,
    last: Option<u64>,
}
impl Controller {
    pub(crate) const fn new() -> Self {
        Self {
            state: 0,
            hot: 0,
            over: 0,
            cool: 0,
            last: None,
        }
    }
    pub(crate) fn update(&mut self, frame: u64, budget: u64, used: u64, target: u64, reserve: u64) {
        let prev = self.state;
        self.step(frame, budget, used, target, reserve);
        if prev != self.state {
            LEVEL.store(self.state, Relaxed);
            CHANGES.fetch_add(1, Relaxed);
        }
    }
    fn step(&mut self, frame: u64, budget: u64, used: u64, target: u64, reserve: u64) {
        if budget == 0 {
            *self = Self::new();
            return;
        }
        if self.last == Some(frame) {
            return;
        }
        if self.last.is_none_or(|last| frame != last.wrapping_add(1)) {
            self.over = 0;
            self.hot = 0;
            self.cool = 0;
        }
        self.last = Some(frame);
        self.over = if used >= target { self.over.saturating_add(1) } else { 0 };
        // Ignore short spikes. Recovery needs 30 consecutive frames per stage.
        // Give streaming a head start before the pager measures zero room.
        // Early trimming only affects idle entries, never the active title pool.
        let guard = target.saturating_sub(reserve / 4);
        if used >= guard {
            self.cool = 0;
            self.hot = self.hot.saturating_add(1);
            if self.hot >= 3 {
                self.state = self.state.max(1);
            }
            // Time in the warning band must not count as time above target.
            // Retain the fast path if half the safety margin is already gone.
            if self.over >= 3 || (self.hot >= 3 && urgent(budget, used, target)) {
                self.state = 2;
            }
        } else {
            self.hot = 0;
            let margin = if self.state == 2 {
                reserve / 8
            } else {
                reserve / 4
            };
            if self.state > 0 && guard - used >= margin {
                self.cool += 1;
                if self.cool >= 30 {
                    self.state -= 1;
                    self.cool = 0;
                }
            } else {
                self.cool = 0;
            }
        }
    }
}
fn urgent(budget: u64, used: u64, target: u64) -> bool {
    used >= target.saturating_add(budget.saturating_sub(target) / 2)
}

// Optional eviction only, after enforcing the actual cache limit.
// Count as well as bytes: a large group of tiny resources can be costly.
// The last indivisible resource can exceed the byte target by one item.
pub(crate) fn trim_window(stage: u8, budget: u64, used: u64, target: u64) -> (usize, u64) {
    if stage == 0 || urgent(budget, used, target) {
        (usize::MAX, u64::MAX)
    } else if stage == 1 {
        (12, 8 * M)
    } else {
        (24, 16 * M)
    }
}

// Drop unused entries gradually. Never exceed a smaller user ceiling.
// Pending releases must not cause a second batch of evictions.
pub(crate) fn floor(stage: u8, base: u64, kept: u64, going: u64) -> u64 {
    let want = match stage {
        2 => 0,
        1 => base / 2,
        _ => return base,
    };
    let batch: u64 = if stage == 2 { 64 * M } else { 32 * M };
    base.min(want.max(kept.saturating_sub(batch.saturating_sub(going))))
}
// Fragmented slack in active heaps is reusable but not necessarily
// returnable to DXGI. Under sustained pressure, count up to one heap
// of it. Always count all pending releases before retiring more.
pub(crate) fn reusable(stage: u8, slack: u64, going: u64) -> u64 {
    let credit = if stage >= 2 { slack.min(crate::texheap::BLOCK) } else { slack };
    credit.saturating_add(going)
}
// Near the DXGI target, a zero idle floor can repeatedly discard the
// very same textures. Retain at most one block, funded by real headroom.
// The budget, active resources and user's own ceiling are unchanged.
pub(crate) fn local_floor(floor:u64, base:u64, budget:u64, used:u64) -> u64 {
    let slack = budget.saturating_sub(used);
    floor.max(base.min(64*M).min(slack/4))
}
#[test]
fn jhx_local_floor_obeys_budget_and_ceiling() {
    assert_eq!(local_floor(0,256*M,6680*M,6320*M),64*M);
    assert_eq!(local_floor(0,256*M,6680*M,6700*M),0);
    assert_eq!(local_floor(0,256*M,6680*M,6600*M),20*M);
    assert_eq!(local_floor(0,0,6680*M,6200*M),0);
    assert_eq!(local_floor(90*M,256*M,6680*M,6200*M),90*M);
}
pub(crate) fn spare(stage: u8, baseline: u64, block: u64) -> u64 {
    match stage {
        2 => baseline.min(block),
        1 => baseline.min(2 * block),
        _ => baseline,
    }
}
pub(crate) fn ahead(stage: u8, mb: u64, n: u64) -> (u64, u64) {
    match stage {
        2 => (0, 0),
        1 => (mb / 2, n / 2),
        _ => (mb, n),
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    fn tick(c: &mut Controller, i: u64, used: u64) {
        c.step(i, 5834, used, 5470, 364)
    }
    #[test]
    fn spike_and_duplicates() {
        let mut c = Controller::new();
        for _ in 0..99 {
            tick(&mut c, 0, 6694);
        }
        tick(&mut c, 1, 6500);
        tick(&mut c, 2, 5000);
        assert_eq!(c.state, 0);
    }
    #[test]
    fn sustained_recovery() {
        let mut c = Controller::new();
        for i in 0..3 {
            tick(&mut c, i, 6600);
        }
        assert_eq!(c.state, 2);
        for i in 3..32 {
            tick(&mut c, i, 5000);
        }
        assert_eq!(c.state, 2);
        tick(&mut c, 32, 5000);
        assert_eq!(c.state, 1);
        for i in 33..63 {
            tick(&mut c, i, 5000);
        }
        assert_eq!(c.state, 0);
    }
    #[test]
    fn neutral_band_and_missing_budget() {
        let mut c = Controller::new();
        for i in 0..5 {
            tick(&mut c, i, 5500);
        }
        for i in 5..200 {
            tick(&mut c, i, 5410);
        }
        assert_eq!(c.state, 2);
        c.step(202, 0, 0, 0, 0);
        assert_eq!(c.state, 0);
    }
    #[test]
    fn jhx_reclaim_before_zero_room() {
        let mut c = Controller::new();
        for f in 0..3 { tick(&mut c, f, 5400); }
        assert_eq!(c.state, 1);
        tick(&mut c, 3, 5470);
        assert_eq!(c.state, 1);
        tick(&mut c, 4, 5470);
        tick(&mut c, 5, 5470);
        assert_eq!(c.state, 2);
        for f in 6..66 { tick(&mut c, f, 4900); }
        assert_eq!(c.state, 0);
    }
    #[test]
    fn jhx_warning_does_not_prime_critical_pressure() {
        let mut c = Controller::new();
        for f in 0..30 { tick(&mut c, f, 5420); }
        for f in 30..120 {
            tick(&mut c, f, if f % 3 == 0 { 5430 } else { 5490 });
            tick(&mut c, f, 5600);
            assert_eq!(c.state, 1);
        }
        tick(&mut c, 130, 5490);
        assert_eq!(c.state, 1);
        tick(&mut c, 131, 5700);
        assert_eq!(c.state, 1);
        tick(&mut c, 132, 5700);
        assert_eq!(c.state, 2);
    }
    #[test]
    fn jhx_disjoint_samples_do_not_accumulate() {
        let mut c = Controller::new();
        for i in [0,1,7,8] { tick(&mut c, i, 6600); }
        assert_eq!(c.state, 0);
        tick(&mut c, 9, 6600);
        assert_eq!(c.state, 2);
        for i in 10..39 { tick(&mut c, i, 4900); }
        for i in 41..70 { tick(&mut c, i, 4900); }
        assert_eq!(c.state, 2);
        tick(&mut c, 70, 4900);
        assert_eq!(c.state, 1);
    }
    #[test]
    fn jhx_trim_window_respects_emergency_and_soft_limits() {
        for (stage, n, mb) in [(1, 12, 8), (2, 24, 16)] {
            let (items, bytes) = trim_window(stage, 7021*M, 6612*M, 6582*M);
            assert_eq!((items, bytes), (n, mb*M));
            assert_eq!(trim_window(stage, 7021*M, 6950*M, 6582*M), (usize::MAX, u64::MAX));
        }
        assert_eq!(trim_window(0, 7021*M, 6000*M, 6582*M), (usize::MAX, u64::MAX));
    }
    #[test]
    fn fragmented_credit() {
        assert_eq!(reusable(0,512*M,32*M),544*M);
        assert_eq!(reusable(1,512*M,32*M),544*M);
        assert_eq!(reusable(2,512*M,32*M),96*M);
        assert_eq!(reusable(2,0,96*M),96*M);
    }
    #[test]
    fn bounded_reclaim() {
        assert_eq!(floor(2, 160 * M, 160 * M, 0), 96 * M);
        assert_eq!(floor(2, 160 * M, 96 * M, 64 * M), 96 * M);
        assert_eq!(floor(1, 160 * M, 160 * M, 0), 128 * M);
        assert_eq!(floor(2, 0, 64 * M, 0), 0);
        assert_eq!(floor(0, 64 * M, 0, 0), 64 * M);
        assert_eq!(spare(2, 128 * M, 64 * M), 64 * M);
        assert_eq!(ahead(0, 32, 24), (32, 24));
        assert_eq!(ahead(2, 32, 24), (0, 0));
    }
}
