# JHX 1.4.0 Windows test
Build-Advanced.ps1 -Destination F:\path\to\new-build creates the two executables. Supply the unchanged support files and shader replacements from the full 1.3.8 test base. Keep notices with the source. Never distribute game data, translated shaders, JHX.pack, profiles or caches in the runtime package.

Windows builds use the release number in launcher/JHX.cs for the launcher filename (JHXlauncher.exe), desktop link and engine version information. The Windows SDK resource compiler rc.exe must be on PATH. Both executables embed launcher/jhx.ico. Use launcher/build.ps1 -UpdatePackage for a legacy update archive that must contain JHX/JHXlauncher.exe.

Play uses one JHX.exe. No renderer selection or Resizable BAR check is needed. The renderer can stage copies when direct GPU upload is unavailable. Feature requirements for the graphics device still apply.

Before play the launcher checks the local preparation marker and pack. When preparation is needed, the same executable runs prepare-shaders offline on shaders.rpf and game_scarlett_master.exe. The renderer consumes the individual DXIL entries. JHX.pack can restore entries with per-entry checksums. Some pipelines can still be created in play. The launcher does not convert the game into another executable.

The optional GPU hang compatibility setting requests a maximum of four builds per batch on detected RDNA2 adapters. The new limit is off by default. The manual card budget can be set up to 20480 MiB and remains subject to device capacity and the Windows budget.

Use JHX_TEST_13=1 with launcher/build.ps1 -Test and a fresh destination. JHX_TEST_RENDERERS=1 tests the single path, readiness, cache invalidation, pack recovery, archive diagnostics and configuration. JHX_TEST_INPUT_LIBRARY=1 and JHX_TEST_HOMESTEAD=1 select other suites. Do not run game processes during maintenance tests.
