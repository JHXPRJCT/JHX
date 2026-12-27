#if TEST
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Paths=System.IO.Path;
partial class JHX {
 void TestRelease(List<string> results){
  void Check(bool ok,string label){if(!ok)throw new Exception(label);}
  Check(InstalledVersion==new Version(1,4,0,0)&&TagVersion("v1.4.1")>InstalledVersion,"version");
  Check(NightPreset(5,8192)&&!NightPreset(3,8192)&&!NightPreset(5,4096)&&!NightPreset(6,8192),"night defaults");
  Check(Plan().EnvironmentVariables["LARP_D3D12_DRED"]==null,"DRED opt in");
  v["diagnoseGpu"]="1";
  Check(Plan().EnvironmentVariables["LARP_D3D12_DRED"]=="1"&&Plan(true).EnvironmentVariables["LARP_D3D12_DRED"]==null,"DRED session");
  v["diagnoseGpu"]="default";
  var test=new SessionSignals();
  test.ReadLine("[advisor] NVIDIA 0x887A0005 Device Lost");
  Check(!test.DeviceLost,"advisor false positive");
  test.ReadLine("larp: host GPU failure: host GPU device removed after 1 submissions");
  Check(test.DeviceLost,"device removed");
  test.ReadLine("JHX FG invalid inputs, presenting original frame (first occurrence)");
  Check(test.InvalidFG,"FG review");
  var beforeGpu=gpu;var originalSettings=new Dictionary<string,string>(v);
  foreach(var model in new[]{"RTX 3070","RTX 5070"})foreach(var provider in Generators.Split('|'))
   foreach(var multiplier in new[]{"2x","4x","6x"}){
    gpu=model;v["frame_generator"]=provider;
    bool alternate=AlternateFG&&multiplier!="2x";
    SelectMultiplier(multiplier);
    Check(v["frame_generator"]==(alternate?"mvfg":provider)&&v["frame_generation"]==multiplier&&v["UPSCALER"]==originalSettings["UPSCALER"],"FG selector "+provider+multiplier);
   }
  gpu=beforeGpu;v=originalSettings;
  results.Add("42 multiplier routes OK, upscaler unchanged");
  var logs=Environment.GetEnvironmentVariable("JHX_TEST_REPORTS");
  if(!string.IsNullOrEmpty(logs))foreach(var path in Directory.GetFiles(logs)){
   var report=new SessionSignals();
   foreach(var line in File.ReadLines(path))report.ReadLine(line);
   results.Add(Paths.GetFileName(path)+" "+report.Summary(true));
   Check(report.DeviceLost==(Environment.GetEnvironmentVariable("JHX_EXPECT_LOSS_"+Paths.GetFileNameWithoutExtension(path))=="1"),"GPU loss "+path);
  }
  string zip=P("bundle.zip"),root=P("sandbox"),stage=P("unpacked");
  using(var z=ZipFile.Open(zip,ZipArchiveMode.Create)){
   z.CreateEntryFromFile(Assembly.GetExecutingAssembly().Location,"JHX/"+LauncherFile);
   using(var o=new StreamWriter(z.CreateEntry("JHX/bin/JHX.exe").Open()))o.Write("new");
  }
  var a=new MenuAsset{name="JHX-v1.4.0-Update.zip",size=new FileInfo(zip).Length,digest="sha256:"+Digest(zip),browser_download_url="https://github.com/"+RepoId+"/releases/download/v1.4.0/JHX-v1.4.0-Update.zip"};
  var r=new MenuRelease{tag_name="v1.4.0",assets=new[]{a}};
  var prior=TagVersion("v1.3.8.1");
  Check(prior==new Version(1,3,8,1)&&prior<InstalledVersion,"hotfix order");
  Check(AvailableTag(r,prior)=="v1.4.0"&&AvailableTag(r,InstalledVersion)==null,"newer only");
  r.draft=true;Check(AvailableTag(r,prior)==null,"ignore draft");r.draft=false;
  r.prerelease=true;Check(AvailableTag(r,prior)==null,"ignore pre-release");r.prerelease=false;
  var lang=en;newerTag=r.tag_name;en=false;Draw();
  Check(upgrade.Content.ToString()=="Yeni sürüm var · v1.4.0","Turkish notice");
  en=true;Draw();Check(upgrade.Content.ToString()=="Update available · v1.4.0","English notice");
  en=lang;newerTag=null;Draw();results.Add("Release notification TR/EN, latest only OK");
  Check(SelectUpdate(r,TagVersion("v1.3"))==a&&SelectUpdate(r,InstalledVersion)==null,"release selection");
  CheckPackage(zip,a);
  a.digest="sha256:"+new string('0',64);
  try{CheckPackage(zip,a);throw new Exception("bad hash");}catch(InvalidDataException){}
  a.browser_download_url="https://example.org";
  try{SelectUpdate(r,TagVersion("v1.3"));throw new Exception("foreign URL");}catch(InvalidDataException){}
  using(var z=ZipFile.Open(P("unsafe.zip"),ZipArchiveMode.Create))z.CreateEntry("JHX/../outside");
  try{ExtractUpdate(P("unsafe.zip"),stage,InstalledVersion);throw new Exception("unsafe path");}catch(InvalidDataException){}
  Directory.CreateDirectory(Paths.Combine(root,"bin"));
  var host=Paths.Combine(root,@"bin\JHX.exe");var launcher=Paths.Combine(root,LauncherFile);
  Write(host,"original");Write(launcher,"before");Write(Paths.Combine(root,"JHX.cfg"),"keep");
  ExtractUpdate(zip,stage,InstalledVersion);
  using(File.Open(launcher,FileMode.Open,FileAccess.Read,FileShare.None)){
   try{ReplaceRuntime(root,stage,P("rollback"),()=>{});throw new Exception("locked target");}catch(IOException){}
  }
  Check(Read(host)=="original"&&Read(launcher)=="before","rollback");
  stage=P("unpacked2");ExtractUpdate(zip,stage,InstalledVersion);
  bool ok=false;ReplaceRuntime(root,stage,P("backup"),()=>ok=true);
  Check(ok&&Read(host)=="new"&&Read(Paths.Combine(root,"JHX.cfg"))=="keep"&&Read(P(@"backup\bin\JHX.exe"))=="original","commit");
  var current=Paths.Combine(root,"JHX 1.3.9.exe");File.Move(launcher,current);
  var next=TagVersion("v1.4.0.1");var targetName=Paths.Combine(root,ReleaseExe(next));
  var versionZip=P("versioned.zip");
  using(var z=ZipFile.Open(versionZip,ZipArchiveMode.Create))z.CreateEntryFromFile(Assembly.GetExecutingAssembly().Location,"JHX/"+ReleaseExe(InstalledVersion));
  stage=P("unpacked3");ExtractUpdate(versionZip,stage,InstalledVersion);
  var oldHash=Digest(current);
  try{InstallVersion(root,stage,P("rollback3"),current,next,path=>{throw new IOException("launch");});throw new Exception("rollback");}catch(IOException){}
  Check(!File.Exists(targetName)&&Digest(current)==oldHash,"version rollback");
  stage=P("unpacked4");ExtractUpdate(zip,stage,InstalledVersion);
  InstallVersion(root,stage,P("backup4"),current,next,path=>Check(path==targetName&&File.Exists(path),"new path"));
  Check(File.Exists(targetName)&&!File.Exists(current)&&File.Exists(launcher),"version commit");
  stage=P("unpacked5");ExtractUpdate(zip,stage,InstalledVersion);
  InstallVersion(root,stage,P("backup5"),launcher,next,path=>Check(path==launcher&&File.Exists(path),"stable filename"));
  results.Add("Versioned and legacy package names, hotfix update and launch rollback OK");
  results.Add("1.4.0 version, night presets, device loss, URL, hash, ZIP path, locked launcher rollback, backup and install OK");
  if(Environment.GetEnvironmentVariable("JHX_LIVE_RELEASE_TEST")=="1"){
   var live=Lookup<MenuRelease>(ReleaseApi);SelectUpdate(live,InstalledVersion);results.Add("Live GitHub "+live.tag_name);
  }
  var nrzip=Environment.GetEnvironmentVariable("TEST_NR_ZIP");
  if(!string.IsNullOrEmpty(nrzip)){
   var nr=NrRelease();var target=P("test-nr");UnpackNr(nrzip,target,nr);SwapNr(target);NrConfig();
   Check(NrInfo()[0]==nr.tag_name&&Read(P(NrCfg)).Contains("allowScalingMaximized")&&StartNr()==null,"nr");
   results.Add("Verified NR install and profile "+nr.tag_name);
  }
 }
}
#endif
