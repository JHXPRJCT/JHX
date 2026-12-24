# JHX 1.3.8.1 Hotfix · Windows x64

Homestead is downloaded only on request from the developer. No Homestead binaries or game data are bundled. To test its lifecycle, use JHX_TEST_13=1 and JHX_TEST_HOMESTEAD=1 with launcher/build.ps1 -Test and a new test directory. This uses the live Windows package and mock save files without loading the mod or game.

Includes Atlas Package (Atlas, Mid-Layer, Loom) — GPL-3.0-or-later. See LICENSE and notices.

The combined executable containing TrueKeys 0.6.2 is GPL-3.0-only. See notices/TrueKeys. Use [JHX-v1.3.8.1-Source.zip](https://github.com/JHXPRJCT/JHX/releases/download/v1.3.8.1/JHX-v1.3.8.1-Source.zip) for the complete build tree. Git checkouts and automatic source archives omit three generated input graphics. For those checkouts, run the following command first with a local copy of that source package. It extracts only the three required files and checks their SHA-256 values.

    pwsh -NoProfile -File Restore-InputAssets.ps1 -Archive ./JHX-v1.3.8.1-Source.zip

Tam derleme için yukarıdaki Source.zip paketini kullanın. Git kopyalarında eksik üç tuş görselini aynı paketten almak için yukarıdaki komutu çalıştırın. Tam kaynak paketinde bu adım gerekmez.

## Build / Derleme
Windows x64, Rust 1.98.1 MSVC, Visual Studio C++ tools, Windows SDK and DXC, .NET SDK and .NET Framework 4.8 reference assemblies. Run in a Visual Studio developer PowerShell session with dxc.exe on PATH. Set DXC or DXC_6_10 to the compiler path if needed.

    cd engine
    cargo build --locked --profile dist -p larp
    cd ..
    pwsh -NoProfile -File launcher/build.ps1 -Dest "$PWD/out"

Start with a clean copy of the v1.3.8 full package. Copy engine/target/dist/larp.exe to JHX/bin/JHX.exe and out/JHXlauncher.exe to JHX/JHXlauncher.exe. Preserve all v1.3.8 shader files. Keep the combined software license and third-party notices outside the JHX runtime directory.

For the launcher tests set JHX_TEST_13=1 and run launcher/build.ps1 -Test with a fresh destination. Repeat with JHX_TEST_INPUT_LIBRARY=1 for the synthetic mission archive and keyboard routes. For input tests run cargo test --locked --profile dist -p truekeys-host -p truekeys-controls -p truekeys-runtime --lib in engine.

Motoru tam pakette bin/JHX.exe olarak kullanın. Tam paketteki bin/shader-replace klasörünü koruyun. Başlatıcı çıktılarını ana klasöre kopyalayın. Çalışma zamanı DLL dosyaları tam pakettedir.




Run cargo test --profile dist --locked -p larp-shader --test shadow_atlas from engine. For the launcher use JHX_TEST_13=1 with the -Test switch and a fresh destination. The optional GitHub release check uses JHX_LIVE_RELEASE_TEST=1.

JHX v1.3.3 Hotfix • 2026-12-15
Launcher changes: optional automatic fallback for Medium local RT shadows in the NVIDIA Series X 4K DLSS Performance profile. Bilingual startup and idle update notifications. GitHub updates now use JHXPRJCT/JHX. Engine and shader binaries unchanged from v1.3.2.







JHX v1.3.4 • 2026-12-16
Launcher and engine changes for offline add-on selection. Two explicit IDs supported. Both are off by default. No add-on assets included. Existing Mods page and shaders unchanged. Updated launcher artwork and cover selector. Changed navigation, settings search, device loss reporting and RT shadow handling. Added on-demand square SDR screenshots and explicit export of embedded phone JPEG files outside the phone gallery.
Run cargo test --profile dist --locked -p larp-hle --lib addon_tests from engine.

## JHX v1.3.5 · 2026-12-16

Only the launcher changes. Keep the v1.3.4 engine and runtime files. Build the launcher as above. Run the launcher tests in a fresh directory.

    $env:JHX_TEST_13="1"
    pwsh -NoProfile -File launcher/build.ps1 -Dest "$PWD/test-launcher" -Test

Bu sürümde yalnızca başlatıcı değişti. v1.3.4 motorunu ve çalışma zamanı dosyalarını koruyun. Testleri ayrı bir klasörde çalıştırın.

## JHX v1.3.7

Keep the v1.3.6 shader set. Replace the engine and launcher. Run the streaming tests from engine.

    cargo test --locked --profile dist -p larp-gpu --lib pager:: -- --test-threads=1

v1.3.6 shader dosyalarını koruyun. Motoru ve başlatıcıyı yenileyin. Yukarıdaki testleri engine klasöründe çalıştırın.

## JHX v1.3.8

Keep the v1.3.7 engine, shaders and runtime. Rebuild only the launcher. Use separate, fresh destinations for tests and production.

    $env:JHX_TEST_13="1"
    pwsh -NoProfile -File launcher/build.ps1 -Test -Dest "$PWD/test-138"
    pwsh -NoProfile -File launcher/build.ps1 -Dest "$PWD/out-138"

v1.3.7 motorunu, shader dosyalarını ve çalışma zamanı bileşenlerini koruyun. İki pakette de yalnız JHX/JHXlauncher.exe dosyasını üretim derlemesiyle değiştirin.
