//! JHX Advanced: pretranslate known containers into the runtime DXIL cache.
//! No title code, input hooks, mods or save directories are loaded here.
use crate::shader::{sources, MAX_FILE};
use anyhow::{Context, Result, ensure};
use larp_hle::modules::d3d12x::{jhx_prepare, shader_replace};
use std::collections::HashSet;
use std::path::Path;
use std::sync::{Mutex, atomic::{AtomicUsize, Ordering::Relaxed}};

fn jobs(logical: usize, requested: Option<usize>) -> usize {
    requested.unwrap_or(logical / 2).clamp(1, logical.saturating_sub(2).clamp(1, 8))
}

pub fn run(folder: &Path, limit: Option<usize>) -> Result<()> {
    let cfg = larp_core::Config::load()?;
    shader_replace::open().map_err(anyhow::Error::msg)?;
    jhx_prepare::start(cfg.cache_subdir("shaders")?)?;
    let workers = jobs(std::thread::available_parallelism().map_or(2, |n| n.get()),
                       std::env::var("LARP_PRELOAD_THREADS").ok().and_then(|n| n.parse().ok()));
    let seen = Mutex::new(HashSet::new());
    let skipped = AtomicUsize::new(0);
    let mut processed = 0;
    for name in ["shaders.rpf", "game_scarlett_master.exe"] {
        let path = folder.join(name);
        let size = path.metadata().with_context(|| format!("reading {name}"))?.len();
        ensure!((1..=MAX_FILE).contains(&size), "unexpected input size for {name}");
        let bytes = std::fs::read(path)?;
        let mut items = sources(&bytes);
        if let Some(cap) = limit { items.truncate(cap.saturating_sub(processed)); }
        let total = items.len();
        if name == "shaders.rpf" { ensure!(total > 0, "no shader containers in {name}"); }
        let next = AtomicUsize::new(0);
        let done = AtomicUsize::new(0);
        println!("JHX_PREP {name} 0 {total}");
        std::thread::scope(|scope| {
            for _ in 0..workers {
                scope.spawn(|| {
                    while let Some(item) = items.get(next.fetch_add(1, Relaxed)) {
                        if let Some(data) = item.bytes() {
                            let key = blake3::hash(&data);
                            let first = seen.lock().unwrap().insert(key);
                            if first && !jhx_prepare::prepare(&data) {
                                skipped.fetch_add(1, Relaxed);
                            }
                        } else { skipped.fetch_add(1, Relaxed); }
                        let n = done.fetch_add(1, Relaxed) + 1;
                        if n % 128 == 0 || n == total { println!("JHX_PREP {name} {n} {total}"); }
                    }
                });
            }
        });
        processed += total;
        if limit.is_some_and(|cap| processed >= cap) { break; }
    }
    let (hits, built) = jhx_prepare::counts();
    let failed = skipped.into_inner();
    ensure!(hits + built > 0, "no supported shader was cached");
    println!("JHX_DXIL cached={hits} built={built} skipped={failed}");
    Ok(())
}

#[test]
fn jhx_worker_limits_allow_small_cpus() {
    assert_eq!(jobs(1, None), 1);
    assert_eq!(jobs(4, Some(99)), 2);
    assert_eq!(jobs(12, None), 6);
    assert_eq!(jobs(128, Some(128)), 8);
}
