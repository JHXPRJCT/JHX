param([Parameter(Mandatory)][string]$WorkDir)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\Env.ps1"
$dir=(New-Item -ItemType Directory -Force $WorkDir).FullName
Push-Location "$PSScriptRoot\..\engine"
try{
  $env:JHX_PREVIEW=$dir
  $env:CARGO_PROFILE_TEST_DEBUG='0'
  cargo test --offline --locked --target-dir 'F:\JHX-Dev\Build\v13\test-target' -p larp-gpu --lib jhx_panel_sample
  if($LASTEXITCODE){throw 'overlay test'}
  $source=Get-Content 'crates\larp-gpu\src\overlay.rs' -Raw
  $shader=[regex]::Match($source,'(?s)const SOURCE: &str = r#"(.*?)"#;').Groups[1].Value
  if(!$shader.Contains('float drift')){throw 'overlay source missing'}
  [IO.File]::WriteAllText("$dir\overlay.hlsl",$shader)
  Set-Location $dir
  cl.exe /nologo /O2 /EHsc /std:c++17 "$PSScriptRoot\OverlayBench.cpp" d3d12.lib dxgi.lib d3dcompiler.lib
  if($LASTEXITCODE){throw 'D3D12 benchmark build'}
  1..5|ForEach-Object {.\OverlayBench.exe;if($LASTEXITCODE){throw 'GPU benchmark'}}|Tee-Object -FilePath "$dir\gpu-report.txt"
} finally { Pop-Location }
