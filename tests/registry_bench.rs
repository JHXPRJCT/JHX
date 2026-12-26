use std::{collections::HashMap, hint::black_box as bb, time::Instant};
fn trial<K: Eq + std::hash::Hash>(keys: &[String], convert: impl Fn(&String) -> K) -> (u128, u128) {
    let mut m = HashMap::new();
    let start = Instant::now();
    for (i, key) in keys.iter().enumerate() {
        bb(m.entry(convert(bb(key))).or_insert(i));
    }
    let fill = start.elapsed().as_nanos();
    let start = Instant::now();
    for (i, key) in keys.iter().enumerate() {
        assert_eq!(*m.entry(convert(bb(key))).or_insert(usize::MAX), i);
    }
    let hit = start.elapsed().as_nanos();
    (fill, hit)
}
fn main() {
    let keys: Vec<_> = (0u128..83786)
        .map(|i| {
            format!(
                "{:032x}",
                i.wrapping_mul(0x9e3779b97f4a7c159e3779b97f4a7c15)
            )
        })
        .collect();
    let mut times = [Vec::new(), Vec::new(), Vec::new(), Vec::new()];
    for i in 0..11 {
        for j in 0..2 {
            let k = (i + j) % 2;
            let (fill, hit) = if k == 0 {
                trial(&keys, String::clone)
            } else {
                trial(&keys, |key| <[u8; 32]>::try_from(key.as_bytes()).unwrap())
            };
            times[k].push(fill);
            times[k + 2].push(hit);
        }
    }
    for (label, t) in [
        "before insert",
        "after insert",
        "before repeat",
        "after repeat",
    ]
    .iter()
    .zip(times.iter_mut())
    {
        t.sort();
        println!("{label}: {:.2} ms", t[5] as f64 / 1e6);
    }
}
