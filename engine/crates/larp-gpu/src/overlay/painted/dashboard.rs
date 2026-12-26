//! JHX startup card and detailed telemetry. Paint outside the graphics queue.
use super::super::{Band, Painter, Panel, Tone, panels, perf};
use super::{
    canvas::{Align, Canvas},
    shows, straight,
};
use std::sync::{
    Arc, OnceLock,
    mpsc::{SyncSender, sync_channel},
};
const WHITE: [u8; 3] = [247, 247, 255];
const MUTED: [u8; 3] = [190, 197, 221];


const PINK: [u8; 3] = [254, 139, 186];

fn rect(c: &mut Canvas, x: u32, y: u32, w: u32, h: u32, r: u32, col: [u8; 3], alpha: u8) {
    let a = u16::from(alpha);
    let [red, g, b] = col.map(|v| ((u16::from(v) * a + 127) / 255) as u8);
    let r = r.min(w / 2).min(h / 2);
    for j in 0..h.min(c.h.saturating_sub(y)) {
        let dy = r.saturating_sub(j.min(h - 1 - j));
        let pad = if dy > 0 {
            r - ((r * r - dy * dy) as f32).sqrt() as u32
        } else {
            0
        };
        let off = ((y + j) * c.w + x + pad) * 4;
        let end = ((y + j) * c.w + (x + w - pad).min(c.w)) * 4;
        if off < end {
            for p in c.px[off as usize..end as usize].chunks_exact_mut(4) {
                p.copy_from_slice(&[red, g, b, alpha]);
            }
        }
    }
}
fn label(c: &mut Canvas, x: u32, y: u32, size: u32, col: [u8; 3], align: Align, t: &str) {
    c.text(
        x as f32,
        y as f32,
        size as f32,
        if size >= 17 { 700 } else { 400 },
        col,
        1.,
        align,
        t,
    );
}
fn pack(c: Canvas) -> super::Strip {
    Arc::new((c.w, c.h, straight(&c.px)))
}

fn scaled(c: Canvas, scale: f32, (w, h): (u32, u32)) -> super::Strip {
    let k = scale
        .min(w.saturating_sub(32) as f32 / c.w as f32)
        .min(h.saturating_sub(32) as f32 / c.h as f32);
    if k == 1.0 {
        return pack(c);
    }
    let (a, b) = (
        ((c.w as f32 * k) as u32).max(1),
        ((c.h as f32 * k) as u32).max(1),
    );
    let source = straight(&c.px);
    let mut out = Vec::with_capacity((a * b) as usize);
    for y in 0..b {
        for x in 0..a {
            out.push(source[((y * c.h / b) * c.w + x * c.w / a) as usize]);
        }
    }
    Arc::new((a, b, out))
}
fn card(made: u64, total: u64, tr: bool) -> Canvas {
    static BASE: OnceLock<Vec<u8>> = OnceLock::new();
    let mut c = Canvas::new(552, 238);
    if let Some(base) = BASE.get() {
        c.px.copy_from_slice(base);
    } else {
        let brand = include_bytes!("brand.rgba");
        for (i, p) in brand.chunks_exact(4).enumerate() {
            let at = ((i / 356 + 18) * 552 + 98 + i % 356) * 4;
            let a = u16::from(p[3]);
            for k in 0..3 {
                c.px[at + k] = ((u16::from(p[k]) * a + 127) / 255) as u8;
            }
            c.px[at + 3] = p[3];
        }
        let _ = BASE.set(c.px.clone());
    }
    let title = if tr {
        "Shaderlar hazırlanıyor…"
    } else {
        "Preparing shaders…"
    };
    let n = made.min(total);
    if total == 0 {
        c.text(276., 148., 16., 400, WHITE, 1., Align::Center, title);
    } else {
        c.text(52., 141., 16., 400, WHITE, 1., Align::Left, title);
        c.text(
            500.,
            141.,
            16.,
            400,
            [255, 213, 243],
            1.,
            Align::Right,
            &format!("{}%", n.saturating_mul(100) / total),
        );
        c.text(
            276.,
            191.,
            14.,
            400,
            [234, 223, 255],
            0.90,
            Align::Center,
            &format!("{n}  /  {total}"),
        );
        rect(&mut c, 52, 174, 448, 4, 2, [244, 222, 255], 52);
        let fill = (448 * n as u128 / total as u128) as u32;
        for x in 0..fill {
            let mix = |a: u32, b: u32| ((a * (448 - x) + b * x) / 448) as u8;
            let pad = u32::from(x == 0 || x + 1 == fill);
            rect(
                &mut c,
                52 + x,
                174 + pad,
                1,
                4 - 2 * pad,
                0,
                [mix(183, 255), mix(136, 148), mix(255, 199)],
                255,
            );
        }
    }
    c
}

pub(in crate::overlay) fn startup(made: u64, total: u64) -> Painter {
    let tr = launcher_tr(
        std::env::var("JHX_UI_LANG").ok().as_deref(),
        larp_core::i18n::language(),
    );
    let c = pack(card(made, total, tr));
    Arc::new(move |_, _| Some((c.0, c.1, c.2.clone())))
}

fn launcher_tr(ui: Option<&str>, fallback: &str) -> bool {
    match ui {
        Some("tr") => true,
        Some("en") => false,
        _ => fallback == "tr",
    }
}
fn shade(opacity: f32) -> u8 {
    (255. * opacity.clamp(0., 1.)).round() as u8
}
#[test]
fn launcher_and_opacity() {
    assert!(launcher_tr(Some("tr"), "en"));
    assert!(!launcher_tr(Some("en"), "tr"));
    assert!(launcher_tr(None, "tr"));
    assert_eq!([shade(0.), shade(0.5), shade(1.)], [0, 128, 255]);
}
fn plot(panel: &Panel, alpha: u8) -> Canvas {
    const W: u32 = 432;
    const H: u32 = 616;
    const VIOLET: [u8; 3] = [204, 170, 255];
    const PERIWINKLE: [u8; 3] = [159, 163, 255];
    const GOLD: [u8; 3] = [255, 194, 103];
    const SUB: [u8; 3] = [191, 190, 232];
    let tr = launcher_tr(
        std::env::var("JHX_UI_LANG").ok().as_deref(),
        larp_core::i18n::language(),
    );
    let t = |a: &'static str, b: &'static str| if tr { a } else { b };
    let mut c = Canvas::new(W, H);
    c.single_shadow = true;
    rect(&mut c, 0, 0, W, H, 7, [18, 19, 29], alpha);
    let first = |k: &str| {
        panel
            .rows
            .iter()
            .find(|r| r.spans.first().is_some_and(|s| s.text == k))
    };
    let val = |k: &str| {
        first(k)
            .and_then(|r| r.spans.get(1))
            .map_or("—", |s| s.text.as_str())
    };
    let head = panel
        .rows
        .iter()
        .find(|r| matches!(r.band, Band::Head))
        .map_or(&[][..], |r| r.spans.as_slice());
    let base = head.first().map_or("—", |s| s.text.as_str());
    let shown = head
        .get(1)
        .filter(|s| s.text.starts_with('('))
        .map_or(base, |s| s.text.trim_matches(['(', ')']));
    let ms = head
        .last()
        .filter(|s| s.text.ends_with("ms"))
        .map_or("—", |s| s.text.as_str());
    let divider = |c: &mut Canvas, y| rect(c, 10, y, 412, 1, 0, [117, 106, 170], alpha.min(105));
    let tag = |c: &mut Canvas, x, y, txt: &str| label(c, x, y, 11, SUB, Align::Left, txt);
    label(&mut c, 12, 8, 16, VIOLET, Align::Left, "JHX");
    label(
        &mut c,
        420,
        10,
        12,
        MUTED,
        Align::Right,
        t("Gizle    F9", "Hide    F9"),
    );
    label(&mut c, 11, 30, 34, WHITE, Align::Left, shown);
    label(
        &mut c,
        90,
        44,
        13,
        WHITE,
        Align::Left,
        t("gösterilen FPS", "shown FPS"),
    );
    label(
        &mut c,
        13,
        72,
        15,
        MUTED,
        Align::Left,
        &format!("{base}  {}", t("taban FPS", "base FPS")),
    );
    label(
        &mut c,
        420,
        34,
        11,
        SUB,
        Align::Right,
        t("KARE SÜRESİ", "FRAME TIME"),
    );
    label(&mut c, 420, 48, 17, WHITE, Align::Right, ms);
    let fg = val("FG");
    label(
        &mut c,
        420,
        73,
        13,
        if fg == "OFF" { MUTED } else { VIOLET },
        Align::Right,
        &format!("FG   {}", if fg == "OFF" { t("Kapalı", "Off") } else { fg }),
    );
    divider(&mut c, 97);
    let header = panel
        .rows
        .iter()
        .position(|r| r.spans.first().is_some_and(|s| s.text == "AVG"));
    let stats = header.and_then(|i| panel.rows.get(i + 1));
    for (i, key) in [t("ORT. FPS", "AVG FPS"), "1% LOW", "0.1% LOW", ">100 ms"]
        .iter()
        .enumerate()
    {
        let x = 13 + 104 * i as u32;
        tag(&mut c, x, 106, key);
        let value = stats
            .and_then(|r| r.spans.get(i))
            .map_or("—", |s| s.text.as_str());
        label(
            &mut c,
            x,
            121,
            15,
            if i == 0 {
                WHITE
            } else if i == 3 {
                GOLD
            } else {
                PINK
            },
            Align::Left,
            if value == "0.0" { "—" } else { value },
        );
    }
    for (i, (k, key)) in [
        ("MIN", "MIN"),
        ("MAX", "MAX"),
        ("MED", t("ORTANCA", "MEDIAN")),
        ("WINDOW", t("ARALIK", "WINDOW")),
    ]
    .iter()
    .enumerate()
    {
        let x = 13 + 104 * i as u32;
        tag(&mut c, x, 146, key);
        label(
            &mut c,
            x,
            161,
            13,
            if i == 1 { GOLD } else { WHITE },
            Align::Left,
            val(k),
        );
    }
    tag(&mut c, 13, 187, t("HEDEFTEKİ KARELER", "TARGET HELD"));
    label(
        &mut c,
        420,
        185,
        13,
        PERIWINKLE,
        Align::Right,
        &format!("30 / 60 FPS     {}", val("30 / 60 FPS")),
    );
    rect(&mut c, 10, 209, 412, 61, 3, [28, 29, 41], alpha);
    for y in [224, 239, 254] {
        rect(&mut c, 11, y, 410, 1, 0, [73, 70, 114], alpha.min(105));
    }
    if let Some(bars) = panel.rows.iter().find_map(|r| {
        if let Band::Bars(b) = &r.band {
            Some(b)
        } else {
            None
        }
    }) {
        let mut last = None;
        for (i, (value, tone)) in bars.iter().enumerate() {
            let x = 13 + (406 * i / bars.len().saturating_sub(1).max(1)) as u32;
            let y = 265 - u32::from(*value) * 51 / 255;
            if let Some((a, b)) = last {
                let dx: u32 = x - a;
                let dy = y as i32 - b as i32;
                let n = dx.max(dy.unsigned_abs()).max(1);
                for j in 0..=n {
                    rect(
                        &mut c,
                        a + dx * j / n,
                        (b as i32 + dy * j as i32 / n as i32) as u32,
                        2,
                        2,
                        0,
                        if *tone == Tone::Fixed { GOLD } else { VIOLET },
                        238,
                    );
                }
            }
            last = Some((x, y));
        }
    }
    rect(&mut c, 215, 282, 1, 321, 0, [117, 106, 170], alpha.min(105));
    let pair = |c: &mut Canvas, x, y, k: &str, v: &str| {
        label(c, x, y, 12, MUTED, Align::Left, k);
        label(c, x + 190, y, 12, WHITE, Align::Right, v);
    };
    let meter = |c: &mut Canvas, x, y, v: &str| {
        let mut fields = v
            .split(" / ")
            .filter_map(|s| s.split_ascii_whitespace().next()?.parse::<f32>().ok());
        if let (Some(a), Some(b)) = (fields.next(), fields.last()) {
            if b > 0.0 {
                rect(c, x, y, 190, 3, 1, [68, 64, 107], alpha);
                rect(
                    c,
                    x,
                    y,
                    (190.0 * (a / b).clamp(0., 1.)) as u32,
                    3,
                    1,
                    if a > b { GOLD } else { PERIWINKLE },
                    242,
                );
            }
        }
    };
    tag(&mut c, 13, 283, "CPU");
    tag(&mut c, 228, 283, "GPU");
    let cpu = panel
        .rows
        .iter()
        .position(|r| r.spans.first().is_some_and(|s| s.text.starts_with("CPU ")));
    for (i, x) in [13, 228].into_iter().enumerate() {
        let field = |offset| {
            cpu.and_then(|j| panel.rows.get(j + offset))
                .and_then(|r: &super::super::Row| r.spans.get(i))
                .map_or("—", |s| s.text.as_str())
        };
        let name = field(1);
        label(
            &mut c,
            x,
            301,
            14,
            WHITE,
            Align::Left,
            if name.is_empty() { "—" } else { name },
        );
        pair(
            &mut c,
            x,
            325,
            t("Kullanım", "Utilization"),
            field(0).split_ascii_whitespace().last().unwrap_or("—"),
        );
    }
    pair(&mut c, 13, 350, "RAM", val("RAM"));
    meter(&mut c, 13, 370, val("RAM"));
    pair(&mut c, 13, 386, t("Özel bellek", "Commit"), val("Commit"));
    let vram = val("VRAM");
    let usage = vram
        .split_once(" / ")
        .and_then(|(a, rest)| rest.rsplit_once(" / ").map(|(_, b)| format!("{a} / {b}")));
    pair(&mut c, 228, 350, "VRAM", usage.as_deref().unwrap_or(vram));
    meter(&mut c, 228, 370, val("VRAM"));
    let copy = val("GPU COPY").replace("frame", t("kare", "frame"));
    pair(&mut c, 228, 386, t("Kopya", "Copy"), &copy);
    divider(&mut c, 414);
    tag(&mut c, 13, 428, t("VRAM DAĞILIMI", "VRAM POOLS"));
    tag(&mut c, 228, 428, t("YAPILANDIRMA", "CONFIGURATION"));
    let mut at = 0;
    for rows in panel.rows.windows(2) {
        if !matches!(rows[1].band, Band::Meter { thick: 2, .. }) || rows[0].spans.len() < 2 {
            continue;
        }
        let s = &rows[0].spans;
        let y = 451 + at * 21;
        let col = match s[0].tone {
            Tone::Rgb(rgb) => rgb,
            _ => PERIWINKLE,
        };
        rect(&mut c, 13, y + 5, 5, 5, 1, col, 245);
        let name = if tr && s[0].text == larp_core::i18n::text("perf.unnamed_vram") {
            "Diğer VRAM"
        } else if tr && s[0].text == larp_core::i18n::text("perf.smaller_pools") {
            "Küçük havuzlar"
        } else {
            &s[0].text
        };
        label(
            &mut c,
            24,
            y,
            12,
            MUTED,
            Align::Left,
            &name.chars().take(15).collect::<String>(),
        );
        label(&mut c, 203, y, 12, WHITE, Align::Right, &s[1].text);
        at += 1;
        if at == 7 {
            break;
        }
    }
    if at == 0 {
        label(&mut c, 13, 451, 12, MUTED, Align::Left, "—");
    }
    let mut mode = panel
        .rows
        .iter()
        .find(|r| r.spans.len() == 1 && r.spans[0].text.contains(" / "))
        .map_or("", |r| r.spans[0].text.as_str())
        .split(" / ");
    for (i, (k, v)) in [
        (t("Profil", "Profile"), mode.next().unwrap_or("—")),
        (t("Çözünürlük", "Resolution"), mode.next().unwrap_or("—")),
        (t("Ölçekleme", "Upscaling"), mode.next().unwrap_or("—")),
        (
            "HDR",
            if crate::hdr::hdr_active() {
                "HDR10"
            } else {
                "SDR"
            },
        ),
        ("FG", if fg == "OFF" { t("Kapalı", "Off") } else { fg }),
        (
            t("İş hatları", "Pipelines"),
            val(larp_core::i18n::text("perf.pipelines")),
        ),
        (t("Örnek", "Samples"), val("SAMPLES")),
    ]
    .into_iter()
    .enumerate()
    {
        pair(&mut c, 228, 451 + 21 * i as u32, k, v);
    }
    c
}

pub(in crate::overlay) fn publish(panel: Panel) {
    static WORKER: OnceLock<Option<SyncSender<Panel>>> = OnceLock::new();
    let worker = WORKER.get_or_init(|| {
        let (send, recv) = sync_channel::<Panel>(1);
        std::thread::Builder::new()
            .name("jhx-f9".into())
            .spawn(move || {
                while let Ok(panel) = recv.recv() {
                    let opacity = shade(panels::opacity());
                    let image = scaled(plot(&panel, opacity), panels::scale(), super::output());
                    perf::show_detailed(shows(image));
                }
            })
            .ok()
            .map(|_| send)
    });
    if let Some(send) = worker {
        let _ = send.try_send(panel);
    } else {
        super::super::show_in_corner(panel);
    }
}

#[cfg(test)]
pub(in crate::overlay) fn preview(panel: &Panel) {
    for (name, c) in [
        ("f9", plot(panel, shade(0.5))),
        ("english", card(61716, 84370, false)),
        ("startup", card(61716, 84370, true)),
        ("unknown", card(0, 0, false)),
    ] {
        assert_eq!(c.px.len(), (c.w * c.h * 4) as usize);
        assert_eq!(c.px[3], 0);
        if name != "f9" {
            assert_eq!(c.px[(120 * 552 + 100) * 4 + 3], 0);
            assert!(c.px.chunks_exact(4).any(|p| p[3] > 200));
        }
        if name == "f9" {
            assert_eq!(c.px[(420 * 432 + 25) * 4 + 3], 128);
            assert!(c.px.chunks_exact(4).any(|px| px[3] == 255));
        }
        if let Some(dir) = std::env::var_os("JHX_PREVIEW") {
            std::fs::write(
                std::path::PathBuf::from(dir).join(format!("{name}.rgba")),
                straight(&c.px).into_iter().flatten().collect::<Vec<_>>(),
            )
            .unwrap();
        }
    }
}
