use std::os::windows::ffi::OsStrExt;
use std::path::Path;
use anyhow::{Context, Result, ensure};

const SUPPORTED: &str = "b99f876b74d4a77f03af5f878223b27bd647b5c35a79d5decd9f716504239e93";

fn requested(setting: Option<&str>, preload: Option<&str>) -> bool {
    setting == Some("1") && preload != Some("1")
}

fn compatible(hash: &str, external: bool) -> Result<()> {
    ensure!(hash == SUPPORTED, "TrueKeys: unsupported game build. Choose JHX keyboard and mouse.");
    ensure!(!external, "TrueKeys: external installation detected. Do not enable both backends.");
    Ok(())
}

// The caller supplies the mapped, bound title before its entry point.
pub(crate) unsafe fn start(base: usize, hash: &str, title_dir: &Path) -> Result<bool> {
    if !requested(std::env::var("LARP_JHX_TRUEKEYS").ok().as_deref(),
                  std::env::var("LARP_PRELOAD").ok().as_deref()) {
        return Ok(false);
    }
    compatible(hash, title_dir.join("amd_fidelityfx_loader_xbox_original.dll").try_exists()?
        || title_dir.join("input_icons_truekeys.gfx").try_exists()?)?;
    let root = std::env::var_os("LARP_ROOT").context("TrueKeys: missing launcher root")?;
    let folder = Path::new(&root).join("TrueKeys");
    ensure!(folder.is_absolute() && folder.join("truekeys.ini").is_file(), "TrueKeys: missing launcher configuration");
    let wide = folder.as_os_str().encode_wide().chain([u16::from(b'\\')]).collect();
    // SAFETY: only the verified build, before any title thread runs.
    let ready = unsafe { truekeys_runtime::truekeys_start(base, wide, larp_hle::settings::is_open,
        |line| tracing::info!("TrueKeys: {}", line.trim_end())) };
    ensure!(ready, "TrueKeys: initialization failed. Select JHX keyboard and mouse.");
    larp_hle::modules::gameinput::mouse::activate_truekeys();
    tracing::info!("TrueKeys 0.6.2: JHX keyboard and mouse mapping disabled for this session");
    Ok(true)
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn exclusive_selection() {
        assert!(!requested(None,None));
        assert!(!requested(Some("0"),Some("0")));
        assert!(!requested(Some("1"),Some("1")));
        assert!(requested(Some("1"),Some("0")));
        assert!(compatible(SUPPORTED, false).is_ok());
        assert!(compatible(SUPPORTED, true).is_err());
        assert!(compatible("other", false).is_err());
    }
}
