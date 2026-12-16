#[path = "../engine/crates/larp-gpu/src/dynamic.rs"]
#[allow(dead_code)]
mod dynamic;
fn main() {
    for path in std::env::args().skip(1) {
        let mut control = dynamic::Controller::new();
        let mut visits = [0usize; 3];
        let mut seen = 0;
        for line in std::fs::read_to_string(&path).unwrap().lines() {
            let Some((_, rest)) = line.split_once("own in use ") else {
                continue;
            };
            let Some((used, rest)) = rest.split_once(" MB of a budget of ") else {
                continue;
            };
            let used = used.parse::<u64>().unwrap() << 20;
            let budget = rest
                .split_whitespace()
                .next()
                .unwrap()
                .parse::<u64>()
                .unwrap()
                << 20;
            // One input per reported sample. Unreported frames are deliberately not estimated.
            let target = budget.saturating_sub((budget / 16).max(256 << 20));
            control.update(
                seen,
                budget,
                used,
                target,
                (budget / 16).clamp(256 << 20, 1 << 30),
            );
            seen += 1;
            visits[dynamic::level() as usize] += 1;
        }
        control.update(seen, 0, 0, 0, 0);
        assert!(seen > 0);
        println!(
            "{} clean={} tight={} critical={}",
            std::path::Path::new(&path)
                .file_name()
                .unwrap()
                .to_string_lossy(),
            visits[0],
            visits[1],
            visits[2]
        );
    }
}

// Size of the GPU allocator block for the standalone test harness.
mod texheap { pub const BLOCK: u64 = 64 << 20; }
