// Independent, synthetic contention experiment. No engine or game.
#[path = "../engine/crates/larp-gpu/src/jhx13.rs"]
#[allow(dead_code)]
mod policy;
use std::{
    sync::{Barrier, Mutex},
    thread,
    time::{Duration, Instant},
};
fn main() {
    for enabled in [false, true] {
        let m = policy::Maintenance::new();
        let mut samples = Vec::new();
        for frame in 1..=30 {
            let lock = Mutex::new(Some(0));
            let gate = Barrier::new(2);
            thread::scope(|scope| {
                let worker = scope.spawn(|| {
                    let _held = lock.lock().unwrap();
                    gate.wait();
                    thread::sleep(Duration::from_millis(3));
                });
                gate.wait();
                let start = Instant::now();
                if enabled {
                    m.run(&lock, frame, |n| *n += 1);
                } else {
                    *lock.lock().unwrap().as_mut().unwrap() += 1;
                }
                samples.push(start.elapsed().as_nanos());
                worker.join().unwrap();
                if enabled {
                    m.run(&lock, frame, |n| *n += 1);
                }
                assert_eq!(*lock.lock().unwrap(), Some(1));
            });
        }
        samples.sort_unstable();
        println!(
            "defer={enabled} median_ns={} p95_ns={} completed=30",
            samples[15], samples[28]
        );
    }
}
