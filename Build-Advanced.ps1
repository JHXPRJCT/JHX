# Windows x64, MSVC and the DirectX shader compiler on PATH.
param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$dest=[IO.Path]::GetFullPath($Destination)
if(Test-Path -LiteralPath $dest){throw 'Use a new destination.'}
$oldTarget=$env:CARGO_TARGET_DIR
Push-Location "$root\engine"
try{
 $env:CARGO_TARGET_DIR="$dest\target"
 cargo build --locked --profile dist -p larp
 if($LASTEXITCODE){throw 'Engine build failed'}
 & "$root\launcher\build.ps1" -Dest "$dest\JHX"
 [void][IO.Directory]::CreateDirectory("$dest\JHX\bin")
 Copy-Item -LiteralPath "$dest\target\dist\larp.exe" -Destination "$dest\JHX\bin\JHX.exe"
}finally{Pop-Location;$env:CARGO_TARGET_DIR=$oldTarget}
