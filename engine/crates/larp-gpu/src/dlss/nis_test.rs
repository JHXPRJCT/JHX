//! Exercise the real NVIDIA model on a generated HDR image, without game files.
use super::*;
use crate::barriers::{ACCESS_COPY_SOURCE, LAYOUT_UNORDERED_ACCESS, around, record_textures7};
use windows::Win32::Foundation::RECT;
use windows::Win32::Graphics::{Direct3D12::*, Dxgi::Common::*};

#[test]
#[ignore = "native NVIDIA DLSS. Run in isolation with LARP_DLSS_PATH and JHX_NIS_DIRECT=1"]
fn native_ngx_nis_comparison() {
    eprintln!("{}", prepare().unwrap());
    let host = crate::host::host().unwrap();
    let ngx = NGX.get().unwrap();
    let render = [1280, 720];
    let size = [1920, 1080];
    let ctx = Context {
        flags: 0x29,
        max_render: render,
        max_upscale: size,
        feature: Mutex::new(None),
        dispatches: AtomicU64::new(0),
        refused: Mutex::new(None),
        fsr: None,
        xess: None,
    };
    crate::sharpen::ask(0.3);
    let list = host.new_list().unwrap();
    list.mark_work();
    let desc = D3D12_RESOURCE_DESC {
        Dimension: D3D12_RESOURCE_DIMENSION_TEXTURE2D,
        Width: 1920,
        Height: 1080,
        DepthOrArraySize: 1,
        MipLevels: 1,
        Format: DXGI_FORMAT_R16G16B16A16_FLOAT,
        SampleDesc: DXGI_SAMPLE_DESC {
            Count: 1,
            Quality: 0,
        },
        Flags: D3D12_RESOURCE_FLAG_ALLOW_UNORDERED_ACCESS,
        ..Default::default()
    };
    let output = crate::dlssfg::texture(&desc, D3D12_RESOURCE_STATE_UNORDERED_ACCESS).unwrap();
    let input = |format, [w, h]: [u32; 2], clear: [f32; 4], pattern: bool| {
        let rt = D3D12_RESOURCE_STATE_RENDER_TARGET;
        let tex = crate::dlssfg::texture(
            &D3D12_RESOURCE_DESC {
                Format: format,
                Width: w.into(),
                Height: h,
                Flags: D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET,
                ..desc
            },
            rt,
        )
        .unwrap();
        let view = host.rtv(0, Some(&tex), None);
        // SAFETY: RTVs are consumed during recording. Inputs stay alive through
        // every submission. The initial rectangle covers the whole texture.
        unsafe {
            list.list.ClearRenderTargetView(view, &clear, None);
            if pattern {
                for j in 0..28 {
                    let x = 11 + 43 * j;
                    list.list.ClearRenderTargetView(
                        view,
                        &[0.01 * j as f32, 0.3, 1.2, 1.0],
                        Some(&[RECT {
                            left: x,
                            top: 21 + j * 7,
                            right: x + 15,
                            bottom: 690 - j * 4,
                        }]),
                    );
                }
            }
            list.list.ResourceBarrier(&[crate::host::transition(
                &tex,
                rt,
                D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE,
            )]);
        }
        tex
    };
    let color = input(desc.Format, render, [0.25, 0.11, 0.04, 1.0], true);
    let depth = input(DXGI_FORMAT_R32_FLOAT, render, [0.6; 4], false);
    let motion = input(DXGI_FORMAT_R16G16_FLOAT, render, [0.0; 4], false);
    let exposure = input(DXGI_FORMAT_R32_FLOAT, [1, 1], [1.0; 4], false);
    let feature = {
        let _lock = lock();
        let auto = ctx.flags & FFX_AUTO_EXPOSURE != 0;
        make_feature(ngx, &ctx, list.list.as_raw(), render, size, auto).unwrap()
    };
    list.close();
    host.execute(&[&list]);
    assert_eq!(host.log_messages(), None);
    let map = Map {
        params: feature.params as *mut Params,
        layout: ngx.layout,
    };
    let (_, hz) = host.queue_clock(crate::queues::GRAPHICS).unwrap();
    let mut heap: Option<ID3D12QueryHeap> = None;
    // SAFETY: valid heap parameters and output.
    unsafe {
        host.device
            .CreateQueryHeap(
                &D3D12_QUERY_HEAP_DESC {
                    Type: D3D12_QUERY_HEAP_TYPE_TIMESTAMP,
                    Count: 3,
                    NodeMask: 0,
                },
                &mut heap,
            )
            .unwrap();
    }
    let heap = heap.unwrap();
    let ticks = host
        .read_back_buffer(crate::hostmem::Pool::ReadBack, 24)
        .unwrap();
    let mut elapsed: [Vec<f64>; 2] = Default::default();
    let mut nis: [Vec<f64>; 2] = Default::default();
    let mut hashes = Vec::new();
    let mut mismatch = 0;
    for block in 0..16 {
        let fast = matches!(block % 4, 1 | 2);
        for f in 0..8 {
            let cmd = host.new_list().unwrap();
            cmd.mark_work();
            let l = &cmd.list;
            let mut state = crate::draw::State::default();
            let plan = if fast {
                Some(crate::sharpen::direct(&cmd, output.as_raw(), true, size).unwrap())
            } else {
                None
            };
            let target = plan.as_ref().map_or(output.as_raw(), |p| p.target());
            {
                let _lock = lock();
                map.set_resource(c"Color", color.as_raw());
                map.set_resource(c"Output", target);
                map.set_resource(c"Depth", depth.as_raw());
                map.set_resource(c"MotionVectors", motion.as_raw());
                map.set_resource(c"ExposureTexture", exposure.as_raw());
                map.set_resource(c"DLSS.Input.Bias.Current.Color.Mask", std::ptr::null_mut());
                map.set_f32(c"Jitter.Offset.X", halton(f + 1, 2) - 0.5);
                map.set_f32(c"Jitter.Offset.Y", halton(f + 1, 3) - 0.5);
                map.set_f32(c"MV.Scale.X", 1.);
                map.set_f32(c"MV.Scale.Y", 1.);
                map.set_i32(c"Reset", i32::from(f == 0));
                map.set_f32(c"Sharpness", 0.);
                map.set_u32(c"DLSS.Render.Subrect.Dimensions.Width", render[0]);
                map.set_u32(c"DLSS.Render.Subrect.Dimensions.Height", render[1]);
                map.set_f32(c"DLSS.Pre.Exposure", 1.);
                map.set_f32(c"DLSS.Exposure.Scale", 1.);
                map.set_f32(c"FrameTimeDeltaInMsec", 31.25);
                // SAFETY: live feature, input resources and output UAV.
                unsafe {
                    l.EndQuery(&heap, D3D12_QUERY_TYPE_TIMESTAMP, 0);
                    let result = (ngx.evaluate)(
                        l.as_raw(),
                        feature.handle as *const c_void,
                        map.params,
                        std::ptr::null(),
                    );
                    assert!(succeeded(result), "NGX: {result:#x}");
                    l.EndQuery(&heap, D3D12_QUERY_TYPE_TIMESTAMP, 1);
                }
            }
            if let Some(p) = plan {
                p.finish(&cmd, &mut state, output.as_raw());
            } else {
                state.after_foreign(&cmd);
                crate::sharpen::record(&cmd, &mut state, output.as_raw(), true);
            }
            // SAFETY: three timestamp slots, 24-byte readback, waited before reuse.
            unsafe {
                l.EndQuery(&heap, D3D12_QUERY_TYPE_TIMESTAMP, 2);
                l.ResolveQueryData(&heap, D3D12_QUERY_TYPE_TIMESTAMP, 0, 3, &ticks, 0);
            }
            let [to, back] = around(&output, [0; 6], LAYOUT_UNORDERED_ACCESS, ACCESS_COPY_SOURCE);
            record_textures7(&cmd.list7, &[to]);
            let (buffer, fp) = crate::capture::read_back(&host.device, l, &output).unwrap();
            record_textures7(&cmd.list7, &[back]);
            cmd.close();
            host.execute(&[&cmd]);
            assert_eq!(host.log_messages(), None);
            // SAFETY: submission complete. Hash valid pixels only, no row padding.
            unsafe {
                host.device.GetDeviceRemovedReason().unwrap();
                let mut ptr = std::ptr::null_mut();
                ticks.Map(0, None, Some(&mut ptr)).unwrap();
                let [a, b, c] = ptr.cast::<[u64; 3]>().read_unaligned();
                ticks.Unmap(0, None);
                if block >= 4 && f != 0 {
                    elapsed[fast as usize].push((c - a) as f64 * 1e6 / hz as f64);
                    nis[fast as usize].push((c - b) as f64 * 1e6 / hz as f64);
                }
                buffer.Map(0, None, Some(&mut ptr)).unwrap();
                let mut h = blake3::Hasher::new();
                for y in 0..1080 {
                    let start = fp.Offset as usize + y * fp.Footprint.RowPitch as usize;
                    let row = std::slice::from_raw_parts(ptr.cast::<u8>().add(start), 1920 * 8);
                    if y == 360 {
                        assert!(row.chunks_exact(8).any(|p| p != &row[..8]));
                    }
                    h.update(row);
                }
                buffer.Unmap(0, None);
                let hash = h.finalize();
                if block == 0 {
                    hashes.push(hash);
                } else if hashes[f as usize] != hash {
                    mismatch += 1;
                }
            }
        }
    }
    let median = |mut v: Vec<f64>| {
        v.sort_by(f64::total_cmp);
        (v[v.len() / 2 - 1] + v[v.len() / 2]) * 0.5
    };
    eprintln!(
        "128 frames, 8 reference frames, {mismatch} mismatches. GPU median us [copy, direct] total {:.3?} NIS {:.3?}",
        elapsed.map(median),
        nis.map(median)
    );
    assert_eq!(mismatch, 0);
    crate::sharpen::ask(0.);
}
