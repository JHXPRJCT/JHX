use super::*;
use crate::barriers::{around, record_textures7};

fn texture_desc([w, h]: [u32; 2]) -> D3D12_RESOURCE_DESC {
    D3D12_RESOURCE_DESC {
        Dimension: D3D12_RESOURCE_DIMENSION_TEXTURE2D,
        Width: w.into(),
        Height: h,
        DepthOrArraySize: 1,
        MipLevels: 1,
        Format: DXGI_FORMAT_R16G16B16A16_FLOAT,
        Flags: D3D12_RESOURCE_FLAG_ALLOW_UNORDERED_ACCESS,
        SampleDesc: DXGI_SAMPLE_DESC {
            Count: 1,
            Quality: 0,
        },
        ..Default::default()
    }
}

#[test]
fn only_full_size_linear_hdr_uavs() {
    let size = [1920, 1080];
    let d = texture_desc(size);
    assert!(compatible(&d, size));
    assert!(!compatible(&d, [1280, 720]));
    assert!(!compatible(&texture_desc([0, 0]), [0, 0]));
    for other in [
        D3D12_RESOURCE_DESC {
            Dimension: D3D12_RESOURCE_DIMENSION_TEXTURE3D,
            ..d
        },
        D3D12_RESOURCE_DESC { MipLevels: 2, ..d },
        D3D12_RESOURCE_DESC {
            DepthOrArraySize: 2,
            ..d
        },
        D3D12_RESOURCE_DESC {
            Format: DXGI_FORMAT_R8G8B8A8_UNORM,
            ..d
        },
        D3D12_RESOURCE_DESC {
            Flags: D3D12_RESOURCE_FLAG_NONE,
            ..d
        },
        D3D12_RESOURCE_DESC {
            Layout: D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
            ..d
        },
        D3D12_RESOURCE_DESC {
            SampleDesc: DXGI_SAMPLE_DESC {
                Count: 4,
                Quality: 0,
            },
            ..d
        },
    ] {
        assert!(!compatible(&other, size));
    }
}

// Input is a deterministic substitute for the *output* of NGX, not a DLSS test.
// The two routes run the production NIS pipeline on identical half-float texels.
#[test]
#[ignore = "native enhanced barriers and NVIDIA adapter, run alone with JHX_NIS_DIRECT=1"]
fn nis_hdr_gpu_compare() {
    let host = crate::host::host().expect("native D3D12");
    let (_, hz) = host.queue_clock(crate::queues::GRAPHICS).unwrap();
    let mut queries: Option<ID3D12QueryHeap> = None;
    // SAFETY: live device and valid timestamp heap description.
    unsafe {
        host.device
            .CreateQueryHeap(
                &D3D12_QUERY_HEAP_DESC {
                    Type: D3D12_QUERY_HEAP_TYPE_TIMESTAMP,
                    Count: 2,
                    NodeMask: 0,
                },
                &mut queries,
            )
            .unwrap()
    };
    let queries = queries.unwrap();
    let timing = host
        .read_back_buffer(crate::hostmem::Pool::ReadBack, 16)
        .unwrap();
    if crate::host::d3d12_debug_on() {
        host.device.cast::<ID3D12InfoQueue>().expect("debug layer");
    }
    for (size, sharp, n) in [
        ([1920, 1080], 0.3, 36usize),
        ([323, 181], 0.2, 6),
        ([1280, 720], 1.0, 6),
        ([1920, 1080], 0.3, 8),
    ] {
        let [w, h] = size;
        let desc = texture_desc(size);
        let output = crate::dlssfg::texture(&desc, D3D12_RESOURCE_STATE_UNORDERED_ACCESS).unwrap();
        ask(0.);
        assert!(prepare(&output, true, Some(size)).is_none());
        ask(sharp);
        assert!(prepare(&output, false, Some(size)).is_none());
        let pitch = (8 * w).next_multiple_of(256);
        let mut pixels = vec![0u8; (pitch * h) as usize];
        for y in 0..h {
            for x in 0..w {
                let v = ((x * 13 + y * 23) & 1023) as u16;
                let edge = if ((x / 15) ^ (y / 11)) & 1 == 0 {
                    0x3100
                } else {
                    0x3700
                };
                let start = (y * pitch + x * 8) as usize;
                for (i, c) in [
                    edge + v,
                    0x3000 + v,
                    if x % 59 == 1 { 0x4800 } else { 0x3300 + v },
                    0x3c00,
                ]
                .iter()
                .enumerate()
                {
                    pixels[start + 2 * i..start + 2 * i + 2].copy_from_slice(&c.to_le_bytes());
                }
            }
        }
        let mut times = [Vec::new(), Vec::new()];
        let mut reference = Vec::new();
        for i in 0..n * 2 {
            // ABBA pairs also check repeated use of each intermediate.
            let fast = matches!(i % 4, 1 | 2);
            let list = host.new_list().unwrap();
            list.mark_work();
            let l = &list.list;
            let mut state = crate::draw::State::default();
            let plan = if fast {
                Some(direct(&list, output.as_raw(), true, size).expect("direct path"))
            } else {
                None
            };
            let target = plan.as_ref().map_or(&output, |p| &p.scratch);
            let (src, ptr) = list.upload(host, pixels.len() as u64).unwrap();
            // Fill the final destination too so an omitted direct dispatch
            // cannot pass by returning the preceding sharpened frame.
            for target in std::iter::once(target).chain(fast.then_some(&output)) {
                let [to, back] = around(target, FIRST, LAYOUT_UNORDERED_ACCESS, ACCESS_COPY_DEST);
                record_textures7(&list.list7, &[to]);
                // SAFETY: upload and target live until execute completes; padding and
                // copy regions match the format. Borrowed COM pointers aren't released.
                unsafe {
                    std::ptr::copy_nonoverlapping(pixels.as_ptr(), ptr, pixels.len());
                    let from = D3D12_TEXTURE_COPY_LOCATION {
                        pResource: std::mem::transmute_copy(&src),
                        Type: D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT,
                        Anonymous: D3D12_TEXTURE_COPY_LOCATION_0 {
                            PlacedFootprint: D3D12_PLACED_SUBRESOURCE_FOOTPRINT {
                                Offset: 0,
                                Footprint: D3D12_SUBRESOURCE_FOOTPRINT {
                                    Format: desc.Format,
                                    Width: w,
                                    Height: h,
                                    Depth: 1,
                                    RowPitch: pitch,
                                },
                            },
                        },
                    };
                    let into = D3D12_TEXTURE_COPY_LOCATION {
                        pResource: std::mem::transmute_copy(target),
                        Type: D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX,
                        Anonymous: D3D12_TEXTURE_COPY_LOCATION_0 {
                            SubresourceIndex: 0,
                        },
                    };
                    l.CopyTextureRegion(&into, 0, 0, 0, &from, None);
                }
                record_textures7(&list.list7, &[back]);
            }
            // SAFETY: both timestamp slots are resolved before reuse.
            unsafe { l.EndQuery(&queries, D3D12_QUERY_TYPE_TIMESTAMP, 0) };
            let before = PASSES.load(Relaxed);
            if let Some(p) = plan {
                p.finish(&list, &mut state, output.as_raw());
            } else {
                record(&list, &mut state, output.as_raw(), true);
            }
            assert_eq!(PASSES.load(Relaxed), before + 1);
            // SAFETY: both queries have been issued, output is 16 bytes.
            unsafe {
                l.EndQuery(&queries, D3D12_QUERY_TYPE_TIMESTAMP, 1);
                l.ResolveQueryData(&queries, D3D12_QUERY_TYPE_TIMESTAMP, 0, 2, &timing, 0);
            }
            let [to, back] = around(&output, FIRST, LAYOUT_UNORDERED_ACCESS, ACCESS_COPY_SOURCE);
            record_textures7(&list.list7, &[to]);
            let (buffer, fp) = crate::capture::read_back(&host.device, l, &output).unwrap();
            record_textures7(&list.list7, &[back]);
            list.close();
            host.execute(&[&list]);
            assert_eq!(host.log_messages(), None);
            // SAFETY: queue has completed. Map only the two timestamps and
            // compare valid texels excluding the pitch padding.
            unsafe {
                host.device.GetDeviceRemovedReason().unwrap();
                let mut data = std::ptr::null_mut();
                timing.Map(0, None, Some(&mut data)).unwrap();
                let [a, b] = data.cast::<[u64; 2]>().read_unaligned();
                timing.Unmap(0, None);
                if i >= 4 {
                    times[fast as usize].push((b - a) as f64 * 1e6 / hz as f64);
                }
                buffer.Map(0, None, Some(&mut data)).unwrap();
                let mut changed = false;
                for y in 0..h as usize {
                    let offset = fp.Offset as usize + y * fp.Footprint.RowPitch as usize;
                    let row =
                        std::slice::from_raw_parts(data.cast::<u8>().add(offset), w as usize * 8);
                    let pos = y * pitch as usize;
                    changed |= row != &pixels[pos..pos + row.len()];
                    if i == 0 {
                        reference.extend_from_slice(row);
                    } else {
                        assert!(
                            row == &reference[y * row.len()..(y + 1) * row.len()],
                            "frame {i} row {y}"
                        );
                    }
                }
                buffer.Unmap(0, None);
                assert!(changed, "NIS did not sharpen");
            }
        }
        let medians = times.map(|mut t| {
            t.sort_by(f64::total_cmp);
            (t[t.len() / 2 - 1] + t[t.len() / 2]) / 2.0
        });
        eprintln!(
            "{w}x{h} sharp={sharp} frames={} identical, GPU us median (copy/direct) {medians:.3?}",
            n * 2
        );
    }
    ask(0.);
}
