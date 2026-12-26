// LarpCeption / VODKA #5132: do not let invalid samples poison the spectrum history.
#[inline]
pub(super) fn capture(dst: &mut [f32], src: &[f32]) {
    for (d, &x) in dst.iter_mut().zip(src) {
        *d = if x.is_finite() { x } else { 0.0 };
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn invalid_samples_do_not_escape() {
        let mut block = [1.0; 6];
        capture(
            &mut block,
            &[f32::NAN, 0.25, f32::INFINITY, -0.5, f32::NEG_INFINITY, -0.0],
        );
        assert_eq!(
            block.map(f32::to_bits),
            [0., 0.25, 0., -0.5, 0., -0.0].map(f32::to_bits)
        );
    }
    #[test]
    fn valid_audio_is_bit_exact() {
        let samples: [f32; 1024] = std::array::from_fn(|i| ((i as f32) * 0.013).sin() * 1.25);
        let mut out = [0.; 1024];
        capture(&mut out, &samples);
        assert_eq!(out.map(f32::to_bits), samples.map(f32::to_bits));
    }
}
