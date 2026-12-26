#[path = "../engine/crates/larp-gpu/src/stream13.rs"]
#[allow(dead_code)]
mod stream;
use std::{collections::BTreeMap, sync::Barrier, time::Instant};
fn run(fast: bool, workers: usize, miss: usize) -> u128 {
    let map = stream::Index::<BTreeMap<usize, usize>>::new(fast);
    for k in 0..4096usize {
        map.shard(k as u64 * 65536).write(|m| {
            m.insert(k, 0);
        });
    }
    let gate = Barrier::new(workers + 1);
    let elapsed = std::thread::scope(|scope| {
        let mut threads = Vec::new();
        for w in 0..workers {
            let (map, gate) = (&map, &gate);
            threads.push(scope.spawn(move || {
                gate.wait();
                for i in 0..25000usize {
                    let k = (i * 31 + w * 67) % 4096;
                    let write = miss != 0 && i % miss == 0;
                    map.shard(k as u64 * 65536).insert_if(
                        |m| !write && m.contains_key(&k),
                        |m| {
                            m.insert(k, i);
                        },
                    );
                }
            }));
        }
        let start = Instant::now();
        gate.wait();
        for t in threads {
            t.join().unwrap();
        }
        start.elapsed().as_nanos()
    });
    elapsed / (workers * 25000) as u128
}
fn main() {
    for n in [1, 4, 8] {
        for m in [0, 20, 1] {
            let mut old = Vec::new();
            let mut loom = Vec::new();
            for r in 0..5 {
                for mode in [r % 2 == 0, r % 2 != 0] {
                    let result = run(mode, n, m);
                    if mode {
                        loom.push(result)
                    } else {
                        old.push(result)
                    }
                }
            }
            old.sort();
            loom.sort();
            println!(
                "workers={n} write_every={m} old_ns={} loom_ns={}",
                old[2], loom[2]
            );
        }
    }
}
