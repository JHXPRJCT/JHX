#if TEST
using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class JHX {
 void TestRenderers(List<string> report){
  void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
  void Shot(string file,int x,int y){
   var view=(FrameworkElement)Content;
   view.Measure(new Size(x,y));view.Arrange(new Rect(0,0,x,y));view.UpdateLayout();
   var bmp=new RenderTargetBitmap(x,y,96,96,PixelFormats.Pbgra32);
   bmp.Render(view);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
   using(var f=File.Create(P(file+".png")))enc.Save(f);
  }
  SetUiMode("tr");
  var iniHash=Digest(P(ini));int active=slot;
  var before=Plan();
  Check(before.EnvironmentVariables["LARP_JHX_RT_GUARD"]==null,"RDNA2 guard off by default");
  v["gpuStrict"]="1";
  Check(Plan().EnvironmentVariables["LARP_JHX_RT_GUARD"]=="1"&&Plan(true).EnvironmentVariables["LARP_JHX_RT_GUARD"]==null&&
   DxilPlan().EnvironmentVariables["LARP_JHX_RT_GUARD"]==null,"guard restricted to game sessions");
  v["gpuStrict"]="default";
  var mem=vram;var fixedMb=v["cardMB"];var pct=v["cardPercent"];
  vram=24576;v["cardPercent"]="default";v["cardMB"]="20480";ValidatePerf();
  Check(Plan().Arguments.Contains("--card-budget 20480"),"20 GiB manual budget");
  vram=8192;Check(VideoLimit()==8192,"manual budget cannot exceed physical capacity");
  v["cardPercent"]="75";Check(VideoLimit()==6144,"percentage keeps priority");
  vram=mem;v["cardMB"]=fixedMb;v["cardPercent"]=pct;
  var signals=new SessionSignals();
  foreach(var invalid in new[]{"file.rpf","[../bad.rpf] offset=9","[profile.ini] offset=8","[broken.rpf"}){
   signals.ReadLine("JHX archive EOF "+invalid);
   Check(signals.ShortArchive==null,"invalid archive warning");
  }
  signals.ReadLine("WARN dstorage: JHX archive EOF [world.rpf] offset=128 requested=512 received=32");
  signals.ReadLine("WARN dstorage: JHX archive EOF [other.rpf] offset=8 requested=16 received=0");
  Check(signals.ShortArchive=="world.rpf"&&signals.Summary(false).Contains("world.rpf")&&
   signals.Summary(true).Contains("world.rpf")&&!signals.DeviceLost,"first short archive, TR/EN");
  report.Add("Manual 20 GiB, capacity clamp, RDNA2 guard isolation and archive diagnostics OK");
  var previousResolution=v["RESOLUTION"];
  v["RESOLUTION"]="2560x1080";
  Check(Plan().EnvironmentVariables["LARP_RESOLUTION"]=="2560x1080","ultrawide");
  v["RESOLUTION"]=previousResolution;
  Check(slot==active&&res.Split('|').Length==8,"profile and display options");
  var pre=DxilPlan();var play=Plan();
  Check(pre.FileName==P(@"bin\JHX.exe")&&before.FileName==pre.FileName&&play.FileName==before.FileName,"one executable");
  Check(pre.Arguments.StartsWith("prepare-shaders ")&&!pre.Arguments.Contains("--execute")&&play.Arguments==before.Arguments,"preparation cannot run title");
  foreach(string k in new[]{"LARP_CACHE_DIR","LARP_SHADER_REPLACE","LARP_DATA_DIR"})Check(pre.EnvironmentVariables[k]==play.EnvironmentVariables[k]&&pre.EnvironmentVariables[k]==before.EnvironmentVariables[k],k);
  Check(pre.EnvironmentVariables["LARP_NO_MODS"]=="1"&&pre.EnvironmentVariables["LARP_JHX_SAVE_DIR"]==null,"offline isolation");
  Check(Digest(P(ini))==iniHash&&!Directory.Exists(P("advanced")),"shared settings and saves");
  Check(new FileInfo(pre.FileName).Length==0&&dir==P("test-game"),"mock files only");
  Write(pre.FileName,"engine");Write(Path.Combine(dir,gameExe),"game");Write(Path.Combine(dir,"shaders.rpf"),"test");
  string key=DxilKey(pre);
  Directory.CreateDirectory(P(@"cache\shaders\ab"));Write(P(NativeMarker),key);
  Check(!AlreadyPrepared(key),"empty cache");
  Write(P(@"cache\shaders\ab\"+new string('a',62)),"test");
  Check(AlreadyPrepared(key),"reuse");Write(Path.Combine(dir,"shaders.rpf"),"updated");
  Check(!AlreadyPrepared(DxilKey(pre)),"input change");
  Write(pre.FileName,"engine2");Check(!AlreadyPrepared(DxilKey(pre)),"engine change");
  var b=new byte[72];Array.Copy(System.Text.Encoding.ASCII.GetBytes("VSH1"),b,4);
  b[8]=48;Array.Copy(System.Text.Encoding.ASCII.GetBytes("DXBC"),0,b,12,4);b[36]=48;b[40]=1;b[44]=36;
  Array.Copy(System.Text.Encoding.ASCII.GetBytes("DXIL"),0,b,48,4);
  var path=P(@"cache\shaders\ab\"+new string('a',62));
  File.WriteAllBytes(path,b);Check(BuildDxilPack(key)==1&&HasDxilPack(key)&&!HasDxilPack("changed"),"pack");
  File.Delete(path);Check(RestoreDxil(key)==1&&File.ReadAllBytes(path).Length==72&&RestoreDxil(key)==0,"pack restore");
  var pack=File.ReadAllBytes(P(PackFile));pack[pack.Length-1]^=1;File.WriteAllBytes(P(PackFile),pack);
  File.Delete(path);bool caught=false;try{RestoreDxil(key);}catch(InvalidDataException){caught=true;}
  Check(caught&&!File.Exists(path),"corrupt pack rejected");
  var sample=Environment.GetEnvironmentVariable("JHX_TEST_DXIL_SAMPLES");
  if(!string.IsNullOrEmpty(sample)){
   int files=0;
   foreach(var subdir in Directory.EnumerateDirectories(sample)){
    foreach(var item in Directory.EnumerateFiles(subdir)){
     var name=Path.GetFileName(item);
     if(name.Length!=62)continue;
     var dest=P(@"cache\shaders\"+Path.GetFileName(subdir));
     Directory.CreateDirectory(dest);
     File.Copy(item,Path.Combine(dest,name));files++;
     if(files==64)break;
    }
    if(files==64)break;
   }
   Check(files==64&&BuildDxilPack(key)==64&&HasDxilPack(key),"actual DXIL packing");
   Check(RestoreDxil(key)==0,"actual pack integrity");
   report.Add("Real DXIL cache samples packed and verified: "+files);
  }
  report.Add("Automatic preparation, ultrawide, pack round-trip, mismatch, no overwrite and bad hash OK");
  SetUiMode("tr");Shot("home-tr",1050,740);
  SetUiMode("en");Draw();Shot("home-en",1050,740);
  report.Add("TR/EN UI, single JHX, shared cache/saves, isolated offline command, empty/reused/changed cache OK.");
 }
}
#endif
