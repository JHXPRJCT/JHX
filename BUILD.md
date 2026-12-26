# JHX 1.3.9 · Windows x64
See BUILD-Advanced.md for the Windows launcher and engine. License information is in LICENSE and notices/.

## Build / Derleme
Windows x64, Rust 1.98.1 MSVC, Visual Studio C++ tools, Windows SDK and DXC, .NET SDK and .NET Framework 4.8 reference assemblies. Run in a Visual Studio developer PowerShell session with dxc.exe on PATH. Set DXC or DXC_6_10 to the compiler path if needed.

    cd engine
    cargo build --locked --profile dist -p larp
    cd ..
    pwsh -NoProfile -File launcher/build.ps1 -Dest "$PWD/out"

Copy engine/target/dist/larp.exe to bin/JHX.exe and keep the v1.3.5 shader set except for both variants of 2561af9577c47289.compute.dxil. Replace those two files with the freshly built versions for their respective heap sizes. The build writes shaders under engine/target/shader-replace. Keep the packaged SM 6.10 variants if the SDK cannot build them. Place the launcher output at the root. Third-party runtime DLLs are distributed separately in the full package.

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
