param([Parameter(Mandatory)][string]$Archive)
$ErrorActionPreference='Stop'
$checks=@{
 'input_icons_truekeys.gfx'='8FD8E6CAD027601CECC071FE74316EC555707FA398A717AE36FC4516F5391F88'
 'keycaps/glyphs.bin'='B894D33E87C7C6C30A7D3D4DB737F2148572E54E97B3AAEF2643249C95358E61'
 'meter/truekeys_meter.gfx'='0963E2B7FC5906ED5245DBF45D974B114199BA452497FD3ACC19886B9309AB01'
}
$zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Archive).Path)
try {
 foreach($file in $checks.Keys){
  $path="engine/truekeys/assets/$file"
  $entry=$zip.GetEntry($path)
  if(!$entry -or $entry.Length -gt 2MB){throw $path}
  $stream=$entry.Open()
  try {if((Get-FileHash -InputStream $stream).Hash -ne $checks[$file]){throw $path}}
  finally {$stream.Dispose()}
  $dest=Join-Path $PSScriptRoot $path
  if(Test-Path -LiteralPath $dest){
   if((Get-FileHash -LiteralPath $dest).Hash -ne $checks[$file]){throw "Conflicting file $path"}
   continue
  }
  [void][IO.Directory]::CreateDirectory((Split-Path $dest))
  [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest,$false)
 }
} finally {$zip.Dispose()}
