param([Parameter(Mandatory)][string]$WorkDir)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\Env.ps1"
$dir=(New-Item -ItemType Directory -Force $WorkDir).FullName
$src=[IO.File]::ReadAllText("$PSScriptRoot\..\engine\crates\larp-gpu\src\host.rs")
$start=$src.IndexOf('#[derive(Default)]',$src.IndexOf('// Only a single, uninterrupted group'))
$end=$src.IndexOf('fn record_shadow_uploads(',$start)
if($start -lt 0 -or $end -lt $start -or [regex]::Matches($src,'record_shadow_uploads\(&list, &owned\)').Count -ne 2){throw 'Check the two upload sites and the planner'}
$generator=@"
fn main(){
 let mut p=UploadPlan::default();
 let mut seed=3519u32;
 let mut rnd=||{seed=seed.wrapping_mul(1664525).wrapping_add(1013904223);seed>>8};
 for pass in 0..128 {
  let mut v=vec![(0,0u64,4096u64)];
  for _ in 0..127 {
    let dst=(rnd()%896)*4;
    let len=(1+rnd()%128)*4;
    v.push((0,dst as u64,len as u64));
  }
  p.plan(v.len(), |i|v[i]);
  for (i,&(_,dst,len)) in v.iter().enumerate(){println!("0 {} {} {}",pass*4096+dst,(pass*128+i as u64)*4096,len);}
  for &(i,at,end) in &p.segments {println!("1 {} {} {}",pass*4096+at,(pass*128+i as u64)*4096+(at-v[i].1),end-at);}
 }
}
"@
Push-Location $dir
try{
 [IO.File]::WriteAllText("$dir\segments.rs",$src.Substring($start,$end-$start)+$generator)
 rustc --edition 2024 -O segments.rs -o segments.exe
 if($LASTEXITCODE){throw 'planner build'}
 .\segments.exe | Set-Content -Encoding ascii list.txt
 if($LASTEXITCODE){throw 'generate cases'}
 cl.exe /nologo /O2 /EHsc /std:c++17 "$PSScriptRoot\GpuUploadCheck.cpp" /Fe:GpuUploadCheck.exe d3d12.lib dxgi.lib
 if($LASTEXITCODE){throw 'hardware test build'}
 .\GpuUploadCheck.exe
 if($LASTEXITCODE){throw "D3D12 test failed $LASTEXITCODE"}
}finally{Pop-Location}