$ErrorActionPreference="Stop"
$out="F:\JHX-Dev\Build\v13\MeshCompat"
New-Item -ItemType Directory -Force $out|Out-Null
dxc -WX -O3 -T cs_6_0 -E expand "$PSScriptRoot\expand.hlsl" -Fo "$out\expand.dxil"
if($LASTEXITCODE){throw "DXC"}
cl /nologo /O2 /EHsc /W4 /WX "$PSScriptRoot\check.cpp" "/Fo$out\check.obj" "/Fe$out\check.exe"
if($LASTEXITCODE){throw "MSVC"}
& "$out\check.exe"
if($LASTEXITCODE){throw "expansion checks"}
