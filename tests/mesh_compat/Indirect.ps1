$ErrorActionPreference='Stop'
$out='F:\JHX-Dev\Build\v13\MeshCompat'
New-Item -ItemType Directory -Force $out | Out-Null
$sdk='F:\JHX-Dev\Build\v13\stage\JHX\bin\D3D12'
New-Item -ItemType Directory -Force "$out\D3D12" | Out-Null
Copy-Item "$sdk\D3D12Core.dll","$sdk\d3d12SDKLayers.dll" "$out\D3D12" -Force
$rs=Get-Content -Raw "$PSScriptRoot\..\..\engine\crates\larp-gpu\src\indirect.rs"
if($rs -notmatch '(?s)const MESH_ARGS: &str = r#"(.*?)"#;'){throw 'mesh shader source missing'}
$Matches[1] | Set-Content -Encoding ascii "$out\args.hlsl"
cl /nologo /O2 /EHsc /W4 /WX "$PSScriptRoot\Indirect.cpp" "/Fo$out\Indirect.obj" "/Fe$out\Indirect.exe" d3d12.lib d3dcompiler.lib /link "/IMPLIB:$out\Indirect.lib"
if($LASTEXITCODE){throw 'compile'}
& "$out\Indirect.exe" "$out\args.hlsl"
if($LASTEXITCODE){throw 'readback'}
