# JHX 1.3 TEST · Windows x64
Includes Atlas Package (Atlas, Mid-Layer, Loom) — GPL-3.0-or-later. See CREDITS.md, LICENSE and notices.

## Build / Derleme
Windows x64, Rust 1.98.1 MSVC, Visual Studio C++ tools, Windows SDK and DXC, .NET SDK and .NET Framework 4.8 reference assemblies. Run in a Visual Studio developer PowerShell session with dxc.exe on PATH. Set DXC or DXC_6_10 to the compiler path if needed.

    cd engine
    cargo build --locked --profile dist -p larp
    cd ..
    pwsh -NoProfile -File launcher/build.ps1 -Dest "$PWD/out"

Copy engine/target/dist/larp.exe to bin/JHX.exe and keep the full package bin/shader-replace files for parity with this test release in the full runtime. Place the launcher output at the root. Third-party runtime DLLs are distributed separately in the full package.

Motoru tam pakette bin/JHX.exe olarak kullanın. Tam paketteki bin/shader-replace klasörünü koruyun. Başlatıcı çıktılarını ana klasöre kopyalayın. Çalışma zamanı DLL dosyaları tam pakettedir.



