//! Compact pipeline progress. The producer owns both the localized labels
//! and the fraction. Only rasterize when the overlay content changes.
use super::canvas::interface_mask;
use crate::overlay::{Band, Look, Panel, Picture, size};
use std::rc::Rc;

type Mask = Rc<(u32, u32, Vec<u8>)>;
const BACK: [u8; 4] = [0x12, 0x14, 0x1d, 242];
const TRACK: [u8; 4] = [0x35, 0x35, 0x43, 255];
const BAR_HEIGHT: u32 = 4;

fn white_text(pixels: &mut [[u8; 4]], width: u32, x: u32, center: u32, mask: &Mask) {
    let (w, h, coverage) = mask.as_ref();
    let top = center.saturating_sub((h - 2) / 2);
    for (row, line) in coverage.chunks_exact(*w as usize).enumerate() {
        let start = (top as usize + row) * width as usize + x as usize;
        for (pixel, &amount) in pixels[start..].iter_mut().zip(line) {
            if amount != 0 {
                for channel in pixel {
                    *channel += ((u16::from(255 - *channel) * u16::from(amount) + 127) / 255) as u8;
                }
            }
        }
    }
}

pub(in crate::overlay) fn paint(panel: &Panel, look: Look) -> Option<Picture> {
    let [line, meter] = panel.rows.as_slice() else { return None };
    let [title, count] = line.spans.as_slice() else { return None };
    let Band::Meter { parts, .. } = &meter.band else { return None };
    let fraction = u32::from(parts.first()?.0);
    let (w, h) = size(panel, &look);
    let (width, height) = (look.px(w), look.px(h));
    let margin = look.px(look.margin);
    let track = width.checked_sub(2 * margin)?;
    let y = height.checked_sub(margin + BAR_HEIGHT)?;
    let mut pixels = vec![BACK; (width * height) as usize];

    // Round the corners without changing the panel bounds or its top inset.
    let radius = look.px(5).min(height / 2).min(width / 2);
    for j in 0..radius {
        for i in 0..radius {
            let dx = (radius - i) as f32 - 0.5;
            let dy = (radius - j) as f32 - 0.5;
            let coverage = (radius as f32 + 0.5 - dx.hypot(dy)).clamp(0.0, 1.0);
            for row in [j, height - 1 - j] {
                for col in [i, width - 1 - i] {
                    pixels[(row * width + col) as usize][3] = (242.0 * coverage).round() as u8;
                }
            }
        }
    }

    // Scale text with the existing DPI policy. Reuse digit masks as the count
    // changes, and shrink only if a localized title would touch the counter.
    let mut font = look.px(21);
    loop {
        let label = interface_mask(font as f32, &title.text)?;
        let mut right = width - margin;
        let mut digits = Vec::with_capacity(count.text.len());
        for digit in count.text.chars().rev() {
            let mask = interface_mask(font as f32, digit.encode_utf8(&mut [0; 4]))?;
            right = right.checked_sub(mask.0.saturating_sub(4))?;
            digits.push((right, mask));
        }
        if margin + label.0 + look.px(6) <= right && label.1 <= y && digits.iter().all(|(_, m)| m.1 <= y) {
            let center = (y + look.px(3)) / 2;
            white_text(&mut pixels, width, margin, center, &label);
            for (x, mask) in digits {
                white_text(&mut pixels, width, x, center, &mask);
            }
            break;
        }
        if font <= look.px(12) { return None; }
        font -= 1;
    }

    let filled = (track * fraction + 32767) / 65535;
    for row in 0..BAR_HEIGHT {
        let start = ((y + row) * width + margin) as usize;
        let line = &mut pixels[start..start + track as usize];
        let edge = u32::from(row == 0 || row == BAR_HEIGHT - 1);
        line[edge as usize..(track - edge) as usize].fill(TRACK);
        let cap = edge.min(filled / 2);
        let span = filled.saturating_sub(1).max(1);
        for x in cap..filled - cap {
            line[x as usize] = [255, 128 - ((40 * x + span / 2) / span) as u8,
                107 + ((43 * x + span / 2) / span) as u8, 255];
        }
    }
    Some(Picture { width, height, pixels: Vec::new(), rgba: Some(pixels) })
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::overlay::{Row, Span, Tone};

    #[test]
    fn compact_pipeline_panel() {
        let mut panel = Panel {
            columns: 40,
            rows: vec![
                Row { band: Band::Plain, spans: vec![
                    Span { column: 0, text: "Ardışık düzenler derleniyor".into(), tone: Tone::Text },
                    Span { column: 28, text: "2361 / 22867".into(), tone: Tone::Value },
                ]},
                Row { band: Band::Meter { parts: vec![(6766, [120, 170, 255])], mark: None, thick: 4 }, spans: vec![] },
            ],
        }.fit(40);
        for scale in [0.5, 0.75, 1.0, 1.5, 2.0, 4.0] {
            let look = Look::corner(scale);
            let picture = paint(&panel, look).unwrap();
            let (w, h) = size(&panel, &look);
            assert_eq!((picture.width, picture.height), (look.px(w), look.px(h)));
            let pixels = picture.rgba.unwrap();
            assert_eq!(pixels[0][3], 0);
            assert_eq!(pixels[picture.width as usize / 2], BACK);
            assert!(pixels.contains(&[255; 4]));
            let track_rows = pixels.chunks_exact(picture.width as usize).filter(|row| row.contains(&TRACK)).count();
            assert_eq!(track_rows, 4);
            assert!(pixels.contains(&[255, 128, 107, 255]));
            assert!(pixels.contains(&[255, 88, 150, 255]));
            if scale == 0.75 {
                if let Some(path) = std::env::var_os("JHX_PROGRESS_RGBA") {
                    std::fs::write(path, pixels.as_flattened()).unwrap();
                }
            }
        }
        for fraction in [0, 1, 150, 65535] {
            if let Band::Meter { parts, .. } = &mut panel.rows[1].band {
                parts[0].0 = fraction;
            }
            let pixels = paint(&panel, Look::corner(0.75)).unwrap().rgba.unwrap();
            assert_eq!(pixels.contains(&TRACK), fraction != 65535);
            assert_eq!(pixels.contains(&[255, 128, 107, 255]), fraction >= 150);
        }
    }
}

