// JHX 1.3: bounded ATLAS Mid-Layer selection and VODKA-style maintenance.
// See notices and CREDITS.md. No changes to active textures, LOD or GPU barriers.
use std::collections::HashMap;
use std::sync::{
    Mutex, OnceLock, TryLockError,
    atomic::{AtomicU64, Ordering::Relaxed},
};

type Key = (u32, u32);
type Bounds = [i16; 4];
type Table = HashMap<Key, Bounds>;
static TABLE: OnceLock<Table> = OnceLock::new();
static CAMERA: AtomicU64 = AtomicU64::new(0);
const WINDOW: usize = 8;
static SPARED: AtomicU64 = AtomicU64::new(0);
static BUSY: AtomicU64 = AtomicU64::new(0);
static FALLBACK: AtomicU64 = AtomicU64::new(0);
pub(crate) fn counters() -> (u64, u64, u64) {
    (
        SPARED.load(Relaxed),
        BUSY.load(Relaxed),
        FALLBACK.load(Relaxed),
    )
}

// Conservative bounds. Skip general, ambiguous and malformed records.
fn parse(line: &str) -> Option<(Key, Bounds)> {
    let mut f = line.split('\t');
    let path = u32::from_str_radix(f.next()?, 16).ok()?;
    let id = f.next()?.parse().ok()?;
    let mut b = [i16::MAX, i16::MAX, i16::MIN, i16::MIN];
    for pair in f.next()?.split(';') {
        let (x, y) = pair.split_once(',')?;
        let (x, y) = (x.parse::<i16>().ok()?, y.parse::<i16>().ok()?);
        b = [b[0].min(x), b[1].min(y), b[2].max(x), b[3].max(y)];
    }
    if f.next().is_some() {
        return None;
    }
    Some(((path, id), b))
}

pub(crate) fn init_atlas() -> usize {
    TABLE
        .get_or_init(|| {
            include_str!("jhx13/atlas-textures.txt")
                .lines()
                .filter_map(parse)
                .collect()
        })
        .len()
}

pub(crate) fn active() -> bool {
    TABLE.get().is_some_and(|t| !t.is_empty())
}

fn sample(frame: u64, xy: Option<[f32; 2]>) -> u64 {
    let Some([x, y]) = xy else { return 0 };
    if !x.is_finite()
        || !y.is_finite()
        || x.abs() > 100000.0
        || y.abs() > 100000.0
        || (x == 0.0 && y == 0.0)
    {
        return 0;
    }
    let cell = |v: f32| ((v / 25.0).floor() as i16) as u16 as u64;
    (1 << 63) | ((frame & 0x7fff_ffff) << 32) | (cell(x) << 16) | cell(y)
}

pub(crate) fn publish(frame: u64, xy: Option<[f32; 2]>) {
    CAMERA.store(sample(frame, xy), Relaxed);
}

fn fresh(word: u64, frame: u64) -> Option<[i32; 2]> {
    if word == 0 || (frame.wrapping_sub(word >> 32) & 0x7fff_ffff) > 3 {
        return None;
    }
    Some([(word >> 16) as i16 as i32, word as i16 as i32])
}

fn distance2(b: Bounds, p: [i32; 2]) -> i64 {
    let delta = |i: usize| i64::from(p[i] - p[i].clamp(b[i] as i32, b[i + 2] as i32));
    delta(0).pow(2) + delta(1).pow(2)
}

static PREDICTED: AtomicU64 = AtomicU64::new(0);
static ANCHOR: AtomicU64 = AtomicU64::new(0);
static PREVIOUS_ANCHOR: AtomicU64 = AtomicU64::new(0);
static NEAR_READS: AtomicU64 = AtomicU64::new(0);
pub(crate) fn near_reads() -> u64 {
    NEAR_READS.load(Relaxed)
}

// Coordinates here are metres. Reject cuts, stale samples and stationary jitter.
// Project at most 75 metres; a turn can never demote an already near texture.
fn project(old: u64, frame: u64, xy: [f32; 2]) -> Option<[f32; 2]> {
    let dt = frame.wrapping_sub(old >> 32) & 0x7fff_ffff;
    if old == 0 || !(6..=24).contains(&dt) {
        return None;
    }
    let dx = xy[0] - (old >> 16) as i16 as f32;
    let dy = xy[1] - old as i16 as f32;
    let d2 = dx * dx + dy * dy;
    if !(9.0..=1600.0).contains(&d2) {
        return None;
    }
    let scale = (36.0 / dt as f32).min(75.0 / d2.sqrt());
    Some([xy[0] + dx * scale, xy[1] + dy * scale])
}
pub(crate) fn forecast(frame: u64, xy: Option<[f32; 2]>) {
    let Some(p) =
        xy.filter(|p| p.iter().all(|n| n.is_finite() && n.abs() < 32767.) && *p != [0., 0.])
    else {
        ANCHOR.store(0, Relaxed);
        PREVIOUS_ANCHOR.store(0, Relaxed);
        PREDICTED.store(0, Relaxed);
        return;
    };
    let a = ANCHOR.load(Relaxed);
    let b = PREVIOUS_ANCHOR.load(Relaxed);
    let (next, prev, predicted) = advance(a, b, frame, p);
    if a != next {
        PREVIOUS_ANCHOR.store(prev, Relaxed);
        ANCHOR.store(next, Relaxed);
    }
    PREDICTED.store(predicted, Relaxed);
}

// Overlap two six-frame samples. A single twelve-frame anchor left two
// uncovered frames after each rollover, and could retain a pre-cut hint.
fn advance(a: u64, b: u64, frame: u64, p: [f32; 2]) -> (u64, u64, u64) {
    let dt = frame.wrapping_sub(a >> 32) & 0x7fff_ffff;
    let pack = |n: f32| n.round() as i16 as u16 as u64;
    let here = || (1 << 63) | ((frame & 0x7fff_ffff) << 32) | (pack(p[0]) << 16) | pack(p[1]);
    let dx = p[0] - (a >> 16) as i16 as f32;
    let dy = p[1] - a as i16 as f32;
    if a == 0 || dt > 12 || dx * dx + dy * dy > 1600.0 {
        return (here(), 0, 0);
    }
    if dt >= 6 {
        return (here(), a, sample(frame, project(a, frame, p)));
    }
    (a, b, sample(frame, project(b, frame, p)))
}

#[test]
fn jhx_forecast_continuous_across_rollover_and_wrap() {
    let (mut a, mut b) = (0, 0);
    for f in 0..1800 {
        let frame = 0x7fff_fff0 + f;
        let p = [-2000.0 + f as f32, 100.0];
        let (x, y, predicted) = advance(a, b, frame, p);
        (a, b) = (x, y);
        if f >= 6 {
            assert_eq!(fresh(predicted, frame), fresh(sample(frame, Some([p[0] + 36., p[1]])), frame));
        } else {
            assert_eq!(predicted, 0);
        }
    }
}

#[test]
fn jhx_forecast_cut_stop_and_reversal() {
    let (mut a, mut b) = (0, 0);
    for f in 0..=24 {
        let x = if f < 12 { f } else { 24 - f };
        let (next, prev, pred) = advance(a, b, f, [100. + x as f32, 100.]);
        (a, b) = (next, prev);
        if f >= 18 { assert!(fresh(pred, f).unwrap()[0] < 4); }
    }
    for f in 25..=37 {
        let (next, prev, pred) = advance(a, b, f, [100., 100.]);
        (a,b) = (next, prev);
        if f >= 30 { assert_eq!(pred, 0); }
    }
    let (next, prev, pred) = advance(a, b, 38, [912., -40.]);
    assert_eq!((prev, pred), (0, 0));
    assert_eq!(advance(next, prev, 39, [913., -40.]).2, 0);
    assert_eq!(advance(a, b, 99, [110., 100.]).2, 0);
}
fn local(b: Bounds, p: [i32; 2], ahead: Option<[i32; 2]>) -> bool {
    i32::from(b[2]) - i32::from(b[0]) <= 24
        && i32::from(b[3]) - i32::from(b[1]) <= 24
        && (distance2(b, p) <= 12 * 12 || ahead.is_some_and(|q| distance2(b, q) <= 12 * 12))
}
// Tier 2 covers the current and projected 75 m neighbourhoods, tier 1
// is the wider ATLAS neighbourhood. Zero keeps ordinary FIFO priority.
static CLOSE_READS: AtomicU64 = AtomicU64::new(0);
pub(crate) fn close_reads() -> u64 { CLOSE_READS.load(Relaxed) }
pub(crate) fn corridor() -> bool {
    static ON: OnceLock<bool> = OnceLock::new();
    *ON.get_or_init(|| std::env::var_os("LARP_JHX_CORRIDOR").is_some_and(|x| x == "1"))
}
fn tier(b: Bounds, p: [i32; 2], ahead: Option<[i32; 2]>, enabled: bool) -> u8 {
    if !local(b,p,ahead) { return 0; }
    if enabled && (distance2(b,p) <= 9 || ahead.is_some_and(|a|distance2(b,a)<=9)) {2} else {1}
}
pub(crate) fn near_read(frame: u64, key: Key) -> u8 {
    let Some(p) = fresh(CAMERA.load(Relaxed), frame) else {return 0;};
    let Some(&b) = TABLE.get().and_then(|t| t.get(&key)) else {return 0;};
    let rank = tier(b,p,fresh(PREDICTED.load(Relaxed),frame),corridor());
    if rank > 0 {NEAR_READS.fetch_add(1, Relaxed);}
    if rank == 2 {CLOSE_READS.fetch_add(1,Relaxed);}
    rank
}

#[test]
fn jhx_corridor_priorities() {
    let p=[0,0];
    let a=Some([3,0]);
    assert_eq!(tier([6,0,6,0],p,a,true),2);
    assert_eq!(tier([-3,0,-3,0],p,a,true),2);
    assert_eq!(tier([6,0,6,0],p,None,true),1);
    assert_eq!(tier([6,0,6,0],p,a,false),1);
    assert_eq!(tier([22,0,22,0],p,a,true),0);
    assert_eq!(tier([-25,0,1,1],p,a,true),0);
}
#[test]
fn travel_rejects_cuts_and_protects_both_ends() {
    let a = (1u64 << 63) | (4u64 << 32) | (100u64 << 16) | 100;
    assert_eq!(project(a, 16, [110., 100.]), Some([140., 100.]));
    assert_eq!(project(a, 16, [101., 100.]), None);
    assert_eq!(project(a, 16, [500., 100.]), None);
    assert_eq!(project(a, 40, [110., 100.]), None);
    assert!(local([14, 0, 14, 0], [0, 0], Some([3, 0])));
    assert!(local([-12, 0, -12, 0], [0, 0], Some([3, 0])));
    assert!(!local([14, 0, 14, 0], [0, 0], None));
}
// Only spare a mapped near entry if a demonstrably distant substitute exists.
// No allocations, I/O, locks, change to capacity, or full-cache sorting.
fn select(
    table: &Table,
    p: [i32; 2],
    ahead: Option<[i32; 2]>,
    mut oldest: impl Iterator<Item = (u64, Key)>,
) -> Option<u64> {
    let (_, key) = oldest.next()?;
    let b = *table.get(&key)?;
    if !local(b, p, ahead) {
        return None;
    }
    oldest.take(WINDOW - 1).find_map(|(tick, key)| {
        let b = *table.get(&key)?;
        (distance2(b, p) > 24 * 24 && ahead.is_none_or(|q| distance2(b, q) > 24 * 24))
            .then_some(tick)
    })
}

pub(crate) fn alternate(frame: u64, oldest: impl Iterator<Item = (u64, Key)>) -> Option<u64> {
    let table = TABLE.get()?;
    let tick = select(
        table,
        fresh(CAMERA.load(Relaxed), frame)?,
        fresh(PREDICTED.load(Relaxed), frame),
        oldest,
    )?;
    SPARED.fetch_add(1, Relaxed);
    Some(tick)
}

pub(crate) fn nonblocking() -> bool {
    static ON: OnceLock<bool> = OnceLock::new();
    *ON.get_or_init(|| std::env::var_os("LARP_JHX_TRIM").is_some_and(|v| v == "1"))
}

// Mandatory uploads and Store::release retain their original lock and cap.
// Retry optional work on contention, falling back to normal locking after
// two frames of continuous misses to bound memory-pressure drift.
pub(crate) struct Maintenance {
    last: AtomicU64,
    missed: AtomicU64,
}
impl Maintenance {
    pub(crate) const fn new() -> Self {
        Self {
            last: AtomicU64::new(u64::MAX),
            missed: AtomicU64::new(u64::MAX),
        }
    }
    pub(crate) fn run<T>(
        &self,
        lock: &Mutex<Option<T>>,
        frame: u64,
        trim: impl FnOnce(&mut T),
    ) -> bool {
        if self.last.load(Relaxed) == frame {
            return false;
        }
        let mut guard = match lock.try_lock() {
            Ok(g) => g,
            Err(TryLockError::Poisoned(e)) => e.into_inner(),
            Err(TryLockError::WouldBlock) => {
                let first = self
                    .missed
                    .compare_exchange(u64::MAX, frame, Relaxed, Relaxed)
                    .unwrap_or_else(|n| n);
                if first == u64::MAX || frame.saturating_sub(first) < 2 {
                    BUSY.fetch_add(1, Relaxed);
                    return false;
                }
                FALLBACK.fetch_add(1, Relaxed);
                lock.lock().unwrap_or_else(|e| e.into_inner())
            }
        };
        self.missed.store(u64::MAX, Relaxed);
        let Some(state) = guard.as_mut() else {
            return false;
        };
        if self.last.swap(frame, Relaxed) == frame {
            return false;
        }
        trim(state);
        true
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn real_table_and_general() {
        assert!(init_atlas() > 100_000);
        assert!(active());
        assert_eq!(
            TABLE.get().unwrap().get(&(0x0424cb40, 72)),
            Some(&[21, 88, 21, 88])
        );
        assert!(parse("a\t1\tG").is_none());
        assert!(parse("b\t1\t4,5;broken").is_none());
    }
    #[test]
    fn camera_age_and_negative_cells() {
        assert_eq!(fresh(sample(3, Some([-0.1, 25.])), 6), Some([-1, 1]));
        assert_eq!(fresh(sample(3, Some([1., 2.])), 7), None);
        assert_eq!(sample(3, Some([f32::NAN, 1.])), 0);
        assert_eq!(sample(3, None), 0);
    }
    #[test]
    fn protect_only_mapped_near() {
        let t = Table::from([((0, 0), [0; 4]), ((0, 1), [40; 4])]);
        let pick = |ids: &[u32]| {
            select(
                &t,
                [0; 2],
                None,
                ids.iter().enumerate().map(|(i, &n)| (i as u64, (0, n))),
            )
        };
        assert_eq!(pick(&[0, 2, 1]), Some(2));
        assert_eq!(pick(&[2, 1]), None);
        assert_eq!(pick(&[1, 0]), None);
        assert_eq!(pick(&[0, 0, 2]), None);
        assert_eq!(pick(&[0, 2, 2, 2, 2, 2, 2, 2, 1]), None);
    }
    #[test]
    fn busy_retry_and_duplicate() {
        let m = Maintenance::new();
        let l = Mutex::new(Some(0));
        let g = l.lock().unwrap();
        assert!(!m.run(&l, 3, |_| panic!()));
        drop(g);
        assert!(m.run(&l, 3, |n| *n += 1));
        assert!(!m.run(&l, 3, |_| panic!()));
        assert!(m.run(&l, 4, |n| *n += 1));
        assert_eq!(*l.lock().unwrap(), Some(2));
    }
    #[test]
    fn integrated_map_and_stale_fallback() {
        init_atlas();
        publish(10, Some([525., 2200.]));
        let far = *TABLE
            .get()
            .unwrap()
            .iter()
            .find(|(_, b)| distance2(**b, [21, 88]) > 24 * 24)
            .unwrap()
            .0;
        let list = [(1, (0x0424cb40, 72)), (2, far)];
        assert_eq!(alternate(10, list.into_iter()), Some(2));
        assert_eq!(alternate(14, list.into_iter()), None);
        assert!(counters().0 > 0);
        publish(15, None);
        assert_eq!(alternate(15, list.into_iter()), None);
    }
    #[test]
    fn missing_store_is_not_a_success() {
        let m = Maintenance::new();
        let l = Mutex::new(None);
        assert!(!m.run(&l, 5, |_| panic!()));
        *l.lock().unwrap() = Some(1);
        assert!(m.run(&l, 5, |n| *n += 1));
    }
}
