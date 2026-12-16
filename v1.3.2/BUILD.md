# JHX 1.3.1 · Windows x64
Includes Atlas Package (Atlas, Mid-Layer, Loom) — GPL-3.0-or-later. See LICENSE and notices.

## Build / Derleme
Windows x64, Rust 1.98.1 MSVC, Visual Studio C++ tools, Windows SDK and DXC, .NET SDK and .NET Framework 4.8 reference assemblies. Run in a Visual Studio developer PowerShell session with dxc.exe on PATH. Set DXC or DXC_6_10 to the compiler path if needed.

    cd engine
    cargo build --locked --profile dist -p larp
    cd ..
    pwsh -NoProfile -File launcher/build.ps1 -Dest "$PWD/out"

Copy engine/target/dist/larp.exe to bin/JHX.exe and use the v1.3.1 shader set, including both DXIL variants of the seven shadow programs in launcher/Updater.cs. The build writes shaders under engine/target/shader-replace. Keep the packaged SM 6.10 variants if the SDK cannot build them. Place the launcher output at the root. Third-party runtime DLLs are distributed separately in the full package.

Motoru tam pakette bin/JHX.exe olarak kullanın. Tam paketteki bin/shader-replace klasörünü koruyun. Başlatıcı çıktılarını ana klasöre kopyalayın. Çalışma zamanı DLL dosyaları tam pakettedir.




Run cargo test --profile dist --locked -p larp-shader --test shadow_atlas from engine. For the launcher use JHX_TEST_13=1 with the -Test switch and a fresh destination. The optional GitHub release check uses JHX_LIVE_RELEASE_TEST=1.
