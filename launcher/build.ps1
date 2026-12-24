param([switch]$Test,[string]$Dest='dist',[string]$TestEngine='..\..\outputs\JHX\bin\JHX.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$compiler=Get-ChildItem "$env:ProgramFiles\dotnet\sdk\*\Roslyn\bincore\csc.dll"|Sort-Object LastWriteTime -Descending|Select-Object -First 1
$refs='mscorlib','System','System.Core','System.Xml','System.Web.Extensions','System.Xaml','System.Management','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework'|ForEach-Object {"/r:$fx\$_.dll"}
New-Item -ItemType Directory -Force $Dest | Out-Null
$refs+="/r:$fx\System.Windows.Forms.dll"
$args2=@(Get-ChildItem scenes/scene* -File | ForEach-Object {"/resource:scenes/$($_.Name),$($_.BaseName).image"})
$args2+=@(Get-ChildItem story/shot* -File | ForEach-Object {"/resource:story/$($_.Name),$($_.BaseName).image"})
$args2+='/resource:online.tsv' 
$args2+='/resource:../engine/truekeys/config/truekeys.ini,truekeys.ini'
$args2+='/resource:beach.png'
$args2+='/resource:brand.png'
if($Test){$args2+='/define:TEST'}
if(Test-Path jhx.ico){$args2+='/win32icon:jhx.ico'}
dotnet $compiler.FullName /nologo /target:winexe /platform:x64 /optimize+ /langversion:latest /nostdlib /utf8output @args2 @refs /resource:story.tsv /resource:bench.tsv /resource:defaults.ini /resource:styles.xaml /resource:options.tsv "/out:$Dest\JHXlauncher.exe" *.cs
if($LASTEXITCODE){throw 'Build failed'}
'JHX-BUILD-1'|Set-Content "$Dest\JHX.id" -Encoding ascii
if($Test){
 New-Item -Type Directory -Force "$Dest\bin\shader-replace","$Dest\data\7952987A","$Dest\logs"|Out-Null

 New-Item -Type Directory -Force "$Dest\test-game"|Out-Null
 New-Item -ItemType File -Force "$Dest\test-game\game_scarlett_master.exe"|Out-Null
 (Resolve-Path "$Dest\test-game").Path | Set-Content "$Dest\game-dir.txt" -Encoding utf8
 if($env:JHX_TEST_13 -eq "1"){New-Item -ItemType File -Path "$Dest\bin\JHX.exe" -Force | Out-Null}else{
 Copy-Item ..\..\outputs\JHX\bin\streamline,..\..\outputs\JHX\bin\rtx-compat "$Dest\bin" -Recurse -Force
 Copy-Item ..\..\outputs\JHX\bin\anr "$Dest\bin" -Recurse -Force
 Copy-Item -LiteralPath $TestEngine -Destination "$Dest\bin\JHX.exe"
 Copy-Item ..\clean\JHX\support $Dest -Recurse
 }
 $process=Start-Process -FilePath "$Dest\JHXlauncher.exe" -WindowStyle Hidden -PassThru -Wait
 if($process.ExitCode){Write-Output $process.ExitCode;Get-Content "$Dest\failed.txt";throw 'Tests failed'}
 Get-Content "$Dest\passed.txt"
}

