fn original(old: Option<&[u32]>, new: &[u32]) -> std::ops::Range<usize> {
    let Some(old) = old.filter(|o| o.len() == new.len()) else {
        return 0..new.len();
    };
    let Some(first) = old.iter().zip(new).position(|(a, b)| a != b) else {
        return 0..0;
    };
    let tail = old[first + 1..]
        .iter()
        .rev()
        .zip(new[first + 1..].iter().rev())
        .take_while(|(a, b)| a == b)
        .count();
    first..new.len() - tail
}

use std::{hint::black_box as bb, time::Instant};
fn median(mut f: impl FnMut(usize) -> usize) -> f64 {
    let mut times = [0; 7];
    for t in &mut times {
        let start = Instant::now();
        let mut total = 0;
        for i in 0..250000 {
            total += f(i);
        }
        bb(total);
        *t = start.elapsed().as_nanos();
    }
    times.sort();
    times[3] as f64 / 250000.
}
fn main() {
    for count in [1, 4, 25] {
        let a = median(|i| {
            let w = bb(&TITLE[i % count]);
            TITLE.iter().position(|m| m == w).unwrap()
        });
        let b = median(|i| title_place(bb(&TITLE[i % count])).unwrap());
        println!("sampler {count} {a:.2} -> {b:.2}");
    }
    for len in [4, 8, 12, 16, 20, 32, 64] {
        let v = vec![0u32; len];
        let mut all = vec![v.clone(); 128];
        for (i, s) in all.iter_mut().enumerate() {
            s[i % len] = 1;
        }
        for mode in 0..3 {
            if mode == 2 {
                for s in &mut all {
                    s.fill(1)
                }
            }
            let mut results = vec![];
            for f in [
                original as fn(Option<&[u32]>, &[u32]) -> std::ops::Range<usize>,
                constant_span,
            ] {
                results.push(median(|i| {
                    let w = if mode == 0 { &v } else { &all[i % 128] };
                    f(Some(bb(&v)), bb(w)).len()
                }));
            }
            println!("{len:2}/{mode}: {:.2} -> {:.2}", results[0], results[1]);
        }
    }
}
