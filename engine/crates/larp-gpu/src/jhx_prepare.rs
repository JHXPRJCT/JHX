//! Build the same DXIL entries that gameplay consumes. Keep the cache codec
//! and its source-derived identity untouched when adding an offline caller.
pub fn start(dir: std::path::PathBuf) -> anyhow::Result<()> {
    anyhow::ensure!(crate::host::host().is_some(), "D3D12 device unavailable");
    crate::descriptor::host::probe_view_limit();
    std::fs::create_dir_all(&dir)?;
    crate::shader_cache::use_shader_cache(dir);
    Ok(())
}
pub fn prepare(data: &[u8]) -> bool {
    crate::shader_cache::host_shader(data).is_ok()
}
pub fn counts() -> (u64, u64) {
    crate::shader_cache::counts()
}
