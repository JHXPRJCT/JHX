use crate::modules::gameinput::mouse;
use std::{io::Write, path::PathBuf, sync::Mutex};
use truekeys_controls::{Config, key_code, key_name};
static FILE: Mutex<Option<Editor>> = Mutex::new(None);
struct Editor {
    path: PathBuf,
    text: String,
    rows: Vec<Row>,
}
struct Row {
    line: usize,
    section: String,
    code: u16,
    action: String,
    option: bool,
}
fn rows(text: &str) -> Vec<Row> {
    let mut section = "";
    let mut result = Vec::new();
    for (line, raw) in text.lines().enumerate() {
        let body = raw.split('#').next().unwrap().trim();
        if let Some(h) = body.strip_prefix('[').and_then(|x| x.strip_suffix(']')) {
            section = h.split(':').next().unwrap().trim();
            continue;
        }
        let Some((a, b)) = body.split_once('=') else {
            continue;
        };
        let option = section == "options";
        if matches!(section, "mouse" | "groups" | "")
            || option && !matches!(a.trim(), "aim_key" | "pressure_key")
        {
            continue;
        }
        let (key, action) = if option { (b, a) } else { (a, b) };
        let Some(code) = key_code(key) else { continue };
        if action.trim().is_empty() {
            continue;
        }
        result.push(Row {
            line,
            section: section.into(),
            code,
            action: action.trim().into(),
            option,
        });
    }
    result
}
fn tr() -> bool {
    larp_core::i18n::text("look.tab.controls") == "Kontroller"
}
fn msg(t: &'static str, e: &'static str) -> &'static str {
    if tr() { t } else { e }
}
pub(super) fn hint() -> &'static str {
    msg(
        "Enter ile seç, tuşa bas. Esc iptal eder.",
        "Enter to edit, then press a key. Esc cancels.",
    )
}
pub(super) fn refresh() {
    if !mouse::truekeys_active() {
        return;
    }
    let path = PathBuf::from(std::env::var_os("LARP_ROOT").unwrap_or_default())
        .join("TrueKeys/truekeys.ini");
    *FILE.lock().unwrap() = std::fs::read_to_string(&path).ok().map(|text| Editor {
        rows: rows(&text),
        text,
        path,
    });
}
pub(super) fn count() -> usize {
    FILE.lock().unwrap().as_ref().map_or(0, |f| f.rows.len())
}
pub(super) fn describe(i: usize) -> (String, String, String) {
    let f = FILE.lock().unwrap();
    let Some(r) = f.as_ref().and_then(|f| f.rows.get(i)) else {
        return ("TrueKeys".into(), "-".into(), "".into());
    };
    let first = r.action.split_whitespace().next().unwrap_or("");
    let action = match first {
        "@LS_UP" => msg("İleri", "Forward"),
        "@LS_DOWN" => msg("Geri", "Back"),
        "@LS_LEFT" => msg("Sol", "Left"),
        "@LS_RIGHT" => msg("Sağ", "Right"),
        "JUMP" => msg("Zıpla", "Jump"),
        "SPRINT" => msg("Koş", "Sprint"),
        "ATTACK" => msg("Ateş", "Fire"),
        "AIM" => msg("Nişan", "Aim"),
        "RELOAD" => msg("Şarjör değiştir", "Reload"),
        "DUCK" => msg("Eğil", "Duck"),
        "ENTER" => msg("Araca bin", "Enter vehicle"),
        "COVER" => msg("Siper", "Cover"),
        "DYNAMIC_REST_SCENARIO" => msg("Dinlen", "Rest"),
        "QUICK_THROW" => msg("Hızlı fırlat", "Quick throw"),
        "DETONATE" => msg("Patlat", "Detonate"),
        "PING" => msg("İşaretle", "Ping"),
        "SELECT_RADAR_MODE" => msg("Radar modu", "Radar mode"),
        "MAP" => msg("Harita", "Map"),
        "VEH_DUCK" => msg("Araçta eğil", "Duck in vehicle"),
        "SPECIAL_ABILITY" => msg("Özel yetenek", "Special ability"),
        "NEXT_CAMERA" => msg("Sonraki kamera", "Next camera"),
        "PICKUP" => msg("Yerden al", "Pick up"),
        "MELEE_ATTACK" => msg("Yakın saldırı", "Melee attack"),
        "FRONTEND_PAUSE" => msg("Duraklat", "Pause"),
        "FRONTEND_ACCEPT" => msg("Onayla", "Accept"),
        "FRONTEND_CANCEL" => msg("İptal", "Cancel"),
        "@STEER_LEFT" => msg("Sola dön", "Steer left"),
        "@STEER_RIGHT" => msg("Sağa dön", "Steer right"),
        "VEH_SELECT_PREV_WEAPON" => msg("Önceki silah", "Previous weapon"),
        "VEH_SELECT_NEXT_WEAPON" => msg("Sonraki silah", "Next weapon"),
        "VEH_EXIT" => msg("Araçtan in", "Exit vehicle"),
        "VEH_HORN" => msg("Korna", "Horn"),
        "VEH_CAR_BOOST" => msg("Nitro", "Boost"),
        "VEH_HANDBRAKE" => msg("El freni", "Handbrake"),
        "VEH_BRAKE" => msg("Fren", "Brake"),
        "VEH_HEADLIGHT_NEXT" => msg("Farlar", "Lights"),
        "VEH_ATTACK" => msg("Araçta ateş", "Vehicle fire"),
        "VEH_AIM" => msg("Araçta nişan", "Vehicle aim"),
        "PHONE" => msg("Telefon", "Phone"),
        "OPEN_WHEEL_MENU" => msg("Silah çarkı", "Weapon wheel"),
        "LOOK_BEHIND" => msg("Arkaya bak", "Look behind"),
        "aim_key" => msg("Nişan modu", "Aim layer"),
        "pressure_key" => msg("Tetik basıncı", "Trigger pressure"),
        "weapon:next" => msg("Sonraki silah", "Next weapon"),
        "weapon:prev" => msg("Önceki silah", "Previous weapon"),
        _ => first,
    };
    let group = match r.section.as_str() {
        "native" => msg("Genel", "General"),
        "options" => msg("Seçenekler", "Options"),
        "common" => msg("Ortak", "Common"),
        "motorbike" => msg("Motosiklet", "Motorbike"),
        "bicycle" => msg("Bisiklet", "Bicycle"),
        "boat" => msg("Tekne", "Boat"),
        "plane" => msg("Uçak", "Plane"),
        "heli" => msg("Helikopter", "Helicopter"),
        "wheel" => msg("Çark", "Wheel"),
        "passenger" => msg("Yolcu", "Passenger"),
        "map" => msg("Harita", "Map"),
        "melee" => msg("Yakın dövüş", "Melee"),
        "foot" => msg("Yaya", "On foot"),
        "car" => msg("Araba", "Car"),
        "vehicle" => msg("Araç", "Vehicle"),
        "aim" => msg("Nişan", "Aim"),
        "menu" => msg("Menü", "Menu"),
        g => g,
    };
    (
        format!("{group} / {}", action.replace('_', " ")),
        key_name(r.code),
        r.action.clone(),
    )
}
fn changed(text: &str, rs: &[Row], i: usize, code: u16) -> Result<String, &'static str> {
    let r = rs.get(i).ok_or("TrueKeys")?;
    let key = key_name(code);
    if key_code(&key) != Some(code) || code == 0x79 || code >= 256 && r.section == "native" {
        return Err(msg("Bu tuş desteklenmiyor", "Unsupported key"));
    }
    let mut out = String::new();
    for (n, line) in text.split_inclusive('\n').enumerate() {
        let Some(entry) = rs.iter().find(|x| x.line == n) else {
            out.push_str(line);
            continue;
        };
        let new = if n == r.line {
            &key
        } else if !r.option
            && r.section != "native"
            && entry.section == r.section
            && entry.code == code
        {
            &key_name(r.code)
        } else {
            out.push_str(line);
            continue;
        };
        let eq = line.find('=').unwrap();
        let (start, end) = if entry.option {
            (eq + 1, line.find('#').unwrap_or(line.len()))
        } else {
            (0, eq)
        };
        let part = &line[start..end];
        out.push_str(&line[..start + part.len() - part.trim_start().len()]);
        out.push_str(new);
        out.push_str(&line[start + part.trim_end().len()..]);
    }
    if Config::parse(&out).1 != Config::parse(text).1 {
        return Err(msg("Ayar doğrulanamadı", "Invalid mapping"));
    }
    Ok(out)
}
impl Editor {
    fn save(&mut self, text: String) -> std::io::Result<()> {
        let tmp = self
            .path
            .with_extension(format!("{}.tmp", std::process::id()));
        let mut file = std::fs::OpenOptions::new()
            .write(true)
            .create_new(true)
            .open(&tmp)?;
        let result = (|| {
            file.write_all(text.as_bytes())?;
            file.sync_all()?;
            drop(file);
            if std::fs::read_to_string(&self.path)? != self.text {
                return Err(std::io::Error::other("INI changed"));
            }
            std::fs::rename(&tmp, &self.path)
        })();
        if result.is_err() {
            let _ = std::fs::remove_file(tmp);
        }
        result?;
        self.rows = rows(&text);
        self.text = text;
        Ok(())
    }
}
pub(super) fn reset(index: Option<usize>) -> String {
    let mut guard = FILE.lock().unwrap();
    let Some(f) = guard.as_mut() else {
        return "TrueKeys INI".into();
    };
    let stock = rows(include_str!("../../../../truekeys/config/truekeys.ini"));
    let mut text = f.text.clone();
    for (i, row) in f.rows.iter().enumerate() {
        if index.is_some_and(|at| i != at) {
            continue;
        }
        let same = |x: &&Row| x.section == row.section && x.action == row.action;
        let n = f.rows[..i].iter().filter(same).count();
        let Some(default) = stock.iter().filter(same).nth(n) else {
            if index.is_some() {
                return msg("Özel atama korunuyor", "Custom binding retained").into();
            }
            continue;
        };
        let current = rows(&text);
        if current[i].code != default.code {
            match changed(&text, &current, i, default.code) {
                Ok(updated) => text = updated,
                Err(error) => return error.into(),
            }
        }
    }
    match f.save(text) {
        Ok(()) => msg("Varsayılan tuşlar geri yüklendi", "Default keys restored").into(),
        Err(e) => format!("{} · {e}", msg("Kaydedilemedi", "Save failed")),
    }
}
pub(super) fn assign(i: usize, vk: u8) -> String {
    if vk == 27 {
        return msg("İptal", "Cancelled").into();
    }
    let mut guard = FILE.lock().unwrap();
    let Some(f) = guard.as_mut() else {
        return "TrueKeys INI".into();
    };
    let code = match vk {
        16 => 0xa0,
        17 => 0xa2,
        18 => 0xa4,
        0xfe => 0x100,
        0xff => 0x101,
        _ => vk as u16,
    };
    match changed(&f.text, &f.rows, i, code) {
        Err(e) => e.into(),
        Ok(text) => match f.save(text) {
            Ok(()) => format!(
                "TrueKeys · {} · {}",
                key_name(code),
                msg("Kaydedildi", "Saved")
            ),
            Err(e) => format!("{} · {e}", msg("Kaydedilemedi", "Save failed")),
        },
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    const STOCK: &str = include_str!("../../../../truekeys/config/truekeys.ini");
    #[test]
    fn remap_and_reload() {
        let dir = std::env::temp_dir().join(format!("jhx-tk-test-{}", std::process::id()));
        std::fs::create_dir(&dir).unwrap();
        let path = dir.join("truekeys.ini");
        std::fs::write(&path, STOCK).unwrap();
        let mut f = Editor {
            path: path.clone(),
            text: STOCK.into(),
            rows: rows(STOCK),
        };
        let find = |group: &str, key: &str| {
            f.rows
                .iter()
                .position(|r| r.section == group && r.code == key_code(key).unwrap())
                .unwrap()
        };
        let walk = find("foot", "W");
        let jump = find("native", "Space");
        let changed_walk = changed(STOCK, &f.rows, walk, 5).unwrap();
        f.save(changed_walk).unwrap();
        f.save(changed(&f.text, &f.rows, jump, 0x4a).unwrap())
            .unwrap();
        let (cfg, notes) = Config::parse(&std::fs::read_to_string(&path).unwrap());
        assert!(notes.is_empty(), "{notes:?}");
        assert!(cfg.binds_in("foot", 5));
        assert!(!cfg.binds_in("foot", 87));
        assert!(cfg.keybind.iter().any(|(a, k)| a == "JUMP" && *k == 0x4a));
        assert!(!cfg.keybind.iter().any(|(a, k)| a == "JUMP" && *k == 32));
        assert!(changed(STOCK, &f.rows, walk, 0x79).is_err());
        std::fs::write(&path, "# external edit").unwrap();
        assert!(f.save(STOCK.into()).is_err());
        assert_eq!(std::fs::read_to_string(&path).unwrap(), "# external edit");
        std::fs::remove_file(path).unwrap();
        std::fs::remove_dir(dir).unwrap();
    }
    #[test]
    fn swap_only_in_selected_layer() {
        let text = "[foot]\r\nW = FORWARD # note\r\nS = BACK\r\n[car]\r\nW = DRIVE\r\n";
        assert_eq!(
            changed(text, &rows(text), 0, 83).unwrap(),
            text.replace("W = FORWARD", "S = FORWARD")
                .replace("S = BACK", "W = BACK")
        );
    }
}
