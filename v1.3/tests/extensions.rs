#[path="../engine/crates/larp-hle/src/modules/dsp/finite.rs"]
mod finite;
#[path="../engine/crates/larp-gpu/src/stream13.rs"]
#[allow(dead_code)]
mod stream;
#[path="../engine/crates/larp-gpu/src/dynamic.rs"]
#[allow(dead_code)]
mod dynamic;

// Size of the GPU allocator block for the standalone test harness.
mod texheap { pub const BLOCK: u64 = 64 << 20; }
