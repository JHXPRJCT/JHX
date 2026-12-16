param([string]$OutDir='F:\JHX-Dev\Test\GPU-13')
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\Env.ps1"
New-Item -ItemType Directory -Force -Path $OutDir|Out-Null
$src="$PSScriptRoot\..\engine\crates\larp-gpu\src"
$draw=Get-Content "$src\draw.rs" -Raw
$tex=Get-Content "$src\pipeline\samplers.rs" -Raw
$table=[regex]::Match($tex,'(?s)type Words = .*?\r?\n\];').Value
$index=[regex]::Match($tex,'(?s)const fn title_slot.*?fn title_place.*?\r?\n\}').Value
$span=[regex]::Match($draw,'(?s)fn constant_span\(.*?\r?\n\}').Value
if(!$table -or !$index -or !$span){throw 'Expected GPU helpers not found'}
$table,$index,$span,(Get-Content "$PSScriptRoot\gpu_bench.rs" -Raw)|Set-Content "$OutDir\compare.rs"
rustc --edition 2024 -O "$OutDir\compare.rs" -o "$OutDir\compare.exe"
if($LASTEXITCODE){throw 'GPU comparison build failed'}
& "$OutDir\compare.exe" |Tee-Object "$OutDir\compare.txt"
if($LASTEXITCODE){throw 'GPU comparison failed'}
rustc --edition 2024 -O "$PSScriptRoot\registry_bench.rs" -o "$OutDir\registry.exe"
if($LASTEXITCODE){throw 'Registry comparison build failed'}
& "$OutDir\registry.exe" |Tee-Object "$OutDir\registry.txt"
if($LASTEXITCODE){throw 'Registry comparison failed'}
