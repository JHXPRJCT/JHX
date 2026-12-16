using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.IO.Compression;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Shell;
partial class JHX {
 [DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 protected override void OnSourceInitialized(EventArgs e){
  base.OnSourceInitialized(e);
  if(SystemParameters.HighContrast)return;
  var hwnd=new WindowInteropHelper(this).Handle;
  void Set(int attribute,int value){
   int result=DwmSetWindowAttribute(hwnd,attribute,ref value,sizeof(int));
#if TEST
   if(result!=0 && Environment.OSVersion.Version.Build>=22000)Marshal.ThrowExceptionForHR(result);
#endif
  }
  Set(20,1);
  Set(33,1); // DWMWCP_DONOTROUND
  Set(34,unchecked((int)0xFFFFFFFE)); // DWMWA_COLOR_NONE
 }
 JHX(){
  Title="JHXlauncher   /   JHX";FontFamily=new FontFamily("Segoe UI");Background=C(bg);
  Width=Math.Min(1080,SystemParameters.WorkArea.Width-16);Height=Math.Min(788,SystemParameters.WorkArea.Height-16);
  MinWidth=Math.Min(880,Width);MinHeight=Math.Min(580,Height);
  WindowStartupLocation=WindowStartupLocation.CenterScreen;
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("styles.xaml"))
   Resources=(ResourceDictionary)XamlReader.Load(stream);
  if(!SystemParameters.HighContrast){
   WindowChrome.SetWindowChrome(this,new WindowChrome{
    CaptionHeight=27,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),
    CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false
   });
   StateChanged+=(s,e)=>SyncCaption();
  }
  Init();Draw();
  Closing+=(s,e)=>{if(busy||!IsEnabled){e.Cancel=true;WindowState=WindowState.Minimized;}else try{e.Cancel=!Confirm();}catch(Exception err){Error(err);e.Cancel=true;}};
 }
 [STAThread]static int Main(){
  try{
   if(Read(P("JHX.id"))!="JHX-BUILD-1")throw new IOException("JHXlauncher: JHX.id gerekli / missing. Use the JHX folder.");
   foreach(string p in new[]{@"bin\JHX.exe",ini,Saves,"cache","logs","backups","mods","game-dir.txt","JHX.cfg"})Local(p);
   using(var mutex=new Mutex(true,@"Local\JHXlauncher-JHX",out bool fresh)){
    if(!fresh){MessageBox.Show("JHXlauncher zaten açık / already running.");return 1;}
 #if TEST
   AppDomain.CurrentDomain.UnhandledException+=(o,e)=>File.WriteAllText(P("error.txt"),e.ExceptionObject.ToString());
#endif
   var app=new Application();
    app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(e.Exception.Message,"JHXlauncher");e.Handled=true;};
    var win=new JHX();
#if TEST
    win.Test();return 0;
#else
    return app.Run(win);
#endif
   }
  }catch(Exception ex){
#if TEST
   File.WriteAllText(P("failed.txt"),ex.ToString());
#else
   MessageBox.Show(ex.Message,"JHXlauncher",MessageBoxButton.OK,MessageBoxImage.Error);
#endif
   return 2;
  }
 }
#if TEST
 void Test(){
  new WindowInteropHelper(this).EnsureHandle();
  void Assert(bool b,string what){if(!b)throw new Exception(what);}
  Assert(Ready,"paths");Assert(options.Count==88,"options");
  var summary=new List<string>{Hardware};
  slot=0;
  Write(Profile,"console=series-s\r\nlighting_quality=low\r\nglobal_illumination_quality=default\r\n");
  LoadProfile();ApplyIni();string beforeLights=Read(P(ini));
  Assert(v["nightLighting"]=="0"&&beforeLights.Contains("lighting_quality = low"),"unchanged legacy settings");
  v["nightLighting"]="1";Save();LoadProfile();ApplyIni();
  Assert(Read(P(ini))==beforeLights.Replace("\nlighting_quality = low","\nlighting_quality = medium").Replace("\nglobal_illumination_quality = default","\nglobal_illumination_quality = medium"),"only two lighting fields");
  ReadBack("lighting_quality","medium");ReadBack("global_illumination_quality","medium");
  Save();LoadProfile();v["nightLighting"]="0";ApplyIni();Assert(Read(P(ini))==beforeLights,"restore lighting");
  Write(Profile,"console=series-s\r\nlighting_quality=high\r\nglobal_illumination_quality=ultra\r\n");
  LoadProfile();v["nightLighting"]="1";Assert(EffectiveQuality("lighting_quality")=="high"&&EffectiveQuality("global_illumination_quality")=="ultra","preserve high");
  Write(Profile,"console=series-x\r\nlighting_quality=low\r\nglobal_illumination_quality=default\r\n");
  LoadProfile();Assert(v["lighting_quality"]=="low"&&v["global_illumination_quality"]=="default","preserve X");
  summary.Add("v1.2 optional night lighting, exact restore, higher quality and Series X tests passed");
  for(slot=0;slot<Slots.Length;slot++){
   ResetSlot();Save();ApplyIni();LoadProfile();
   Assert(v["nightLighting"]=="0","night lighting off by default");
   foreach(var a in options)Assert(a[1].Split('|').Contains(v[a[0]]),"wrong value "+a[0]+" "+v[a[0]]);
   foreach(string c in new[]{"series-s","series-x"})foreach(string size in res.Split('|'))foreach(string mode in scales.Split('|')){
    v["console"]=c;v["RESOLUTION"]=size;v["UPSCALER_SCALE"]=mode;
    var info=Plan();var e=info.EnvironmentVariables;
    Assert(e["LARP_FRAME_GENERATION"]==null&&e["LARP_SKIP_INTRO"]=="1"&&v["frame_generation"]=="off"&&e["LARP_LPT_DYNAMIC_POP"]=="0"&&e["LARP_RESOLUTION"]==size&&e["LARP_UPSCALER_SCALE"]==mode&&info.Arguments.Contains("--console "+c)&&e["LARP_DATA_DIR"]==P("data")&&e["LARP_CACHE_DIR"]==P("cache"),"plan");
   }
   LoadProfile();summary.Add(Slots[slot]+" "+v["RESOLUTION"]+" "+v["console"]+" "+v["UPSCALER_SCALE"]);
  }
  slot=6;ResetSlot();var originalMb=vram;vram=4096;
  Assert(!Plan().Arguments.Contains("--card-budget"),"default VRAM");
  v["cardPercent"]="85";v["cardMB"]="2560";v["INPLACE"]="0";v["startShaders"]="demand";v["KEPT_MIPS_MB"]="128";v["PIPELINE_WAIT_MS"]="0";v["prepCap"]="1";
  Save();LoadProfile();var perf=Plan();var vars=perf.EnvironmentVariables;
  Assert(perf.Arguments.Contains("--card-budget 3481")&&vars["LARP_INPLACE"]=="0"&&vars["LARP_KEPT_MIPS_MB"]=="128"&&vars["LARP_PRELOAD_THREADS"]=="1"&&vars["VIKING_PIPELINE_DROP_MS"]=="0","performance profile");
  Assert(vars["LARP_PIPELINE_DEMAND_ONLY"]=="1"&&Plan(true).EnvironmentVariables["LARP_PIPELINE_DEMAND_ONLY"]=="0"&&Plan(true).EnvironmentVariables["LARP_PIPELINE_WAIT"]=="1","warmup guard");
  v["cardPercent"]="default";Assert(VideoLimit()==2560,"fixed VRAM");vram=originalMb;
  ResetSlot();Save();
  var priorGpu=gpu;var priorVram=vram;
  foreach(string model in new[]{"RTX 3050 Laptop GPU","GTX 1650","Radeon RX 6500 XT"}){
   gpu=model;vram=4010;slot=5;ResetSlot();
   Assert(v["nightLighting"]=="0"&&v["lighting_quality"]=="default"&&v["global_illumination_quality"]=="default","4 GB lighting");
   Assert(ClearProfile&&v["UPSCALER"]==(model.StartsWith("RTX")?"dlss":"fsr")&&v["UPSCALER_SCALE"]=="native"&&v["TEXTURE_DETAIL"]=="default"&&v["tex_lod_scale_buildings"]=="default"&&v["frame_generation"]=="off"&&v["ped_max_texture_quality"]=="low"&&Plan().Arguments.Contains("--stream-budget 2000"),"4GB preset");
   ApplyIni();Assert(Read(P(ini)).Contains("ped_prop_max_texture_quality = low"),"4GB settings");
  }
  foreach(string model in new[]{"RTX 2060","RTX 3070","RTX 4070","RTX 5080"}){
   gpu=model;slot=6;ResetSlot();page=10;QuickFg();ValidateFG();Assert(v["frame_generation"]=="2x"&&v["frame_generator"]=="dlss","quick on");QuickFg();Assert(v["frame_generation"]=="off","quick off");v["frame_generation"]="2x";
   foreach(string gen in new[]{"dlss","skodar","fsr","anr"}){
    v["frame_generator"]=gen;ValidateFG();ApplyIni();
    bool compat=Legacy&&(gen=="dlss"||gen=="skodar");
    var env=Plan().EnvironmentVariables;
    Assert((env["LARP_MFG_UNLOCKER_DLL"]==P(CompatFile))==compat&&env["LARP_MFG_UNLOCKER"]==(compat?"1":"0"),"compat "+gen);
    Assert((env["LARP_FG_BACKEND"]=="streamline")== (compat&&gen=="dlss")&&Plan(true).EnvironmentVariables["LARP_MFG_UNLOCKER_DLL"]==null,"backend");
   }
  }
  gpu=priorGpu;vram=priorVram;
  Assert(StoryList.Length==91&&MatchStory("Day Release").id=="1.16","story catalog");foreach(var m in StoryList)Assert(Shot(m).Background!=null,"image "+m.id);
  slot=5;ResetSlot();var saved=v["RESOLUTION"];Save();LoadProfile();Assert(v["RESOLUTION"]==saved,"profile");
    string slotId="SARC0001";ulong hash=14695981039346656037UL;foreach(char c in slotId)hash=unchecked((hash^c)*1099511628211UL);
  var rel=StoryRoot+"\\"+slotId+"~"+hash.ToString("x16")+"\\v1";var story=P(Saves+"\\"+rel);Directory.CreateDirectory(story);
  using(var writer=new BinaryWriter(File.Create(story+@"\manifest")))foreach(var key in new[]{slotId,"","save"}){writer.Write(key.Length);writer.Write(System.Text.Encoding.ASCII.GetBytes(key));}
  var header=new byte[368];System.Text.Encoding.ASCII.GetBytes("ASAV").CopyTo(header,0);BitConverter.GetBytes(1760000000L).CopyTo(header,32);header[4]=2;header[8]=1;BitConverter.GetBytes(368).CopyTo(header,20);
  System.Text.Encoding.Unicode.GetBytes("(Autosave) Day Release").CopyTo(header,40);System.Text.Encoding.ASCII.GetBytes(slotId).CopyTo(header,296);BitConverter.GetBytes(7.5f).CopyTo(header,344);
  File.WriteAllBytes(story+@"\0",header);var first=Points().Single();Assert(first.name=="Day Release"&&first.pct==7.5f,"title");
  var launch=Plan();PrepareReplay(first,launch);string replay=launch.EnvironmentVariables["LARP_DATA_DIR"];Assert(replay!=P("data")&&File.Exists(replay+@"\7952987A\saves\"+rel+@"\0")&&Plan().EnvironmentVariables["LARP_DATA_DIR"]==P("data"),"isolated");
  var testA=CopyPoint(first,@"missions\testA");var testB=CopyPoint(first,@"missions\testB");
  foreach(var sample in new[]{testA,testB}){
   var tempHeader=(byte[])header.Clone();Array.Clear(tempHeader,40,256);
   System.Text.Encoding.Unicode.GetBytes(sample==testA?"Prologue":"Gear Up").CopyTo(tempHeader,40);
   BitConverter.GetBytes(sample==testA?0.8f:2.3f).CopyTo(tempHeader,344);File.WriteAllBytes(P(sample+@"\0"),tempHeader);
  }
  currentPoint=testB;Recent(new[]{testB,testA});page=13;Draw();Assert(Points().Count(InBatch)==2&&chosen.dir==testB,"batch");
  for(int l=0;l<2;l++)for(int n=0;n<17;n++){
   en=l==1;hour=l;storyTab=n==16?1:0;page=n>=15?13:n==14?12:Math.Min(11,n);perfGroup=Math.Max(0,n-11);category=4;Draw();
   var view=(FrameworkElement)Content;view.Measure(new Size(1050,740));view.Arrange(new Rect(0,0,1050,740));view.UpdateLayout();
   var bmp=new RenderTargetBitmap(1050,740,96,96,PixelFormats.Pbgra32);bmp.Render(view);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=new MemoryStream()){enc.Save(f);File.WriteAllBytes(P("screen"+l+n+".png"),f.ToArray());}
  }
  page=1;Draw();var sliders=body.Children.OfType<Border>().Select(b=>b.Child).OfType<StackPanel>().SelectMany(p=>p.Children.OfType<Slider>()).ToArray();
  Assert(sliders.Length>=2,"slider controls"); for(int i=0;i<6;i++){sliders[0].Value=i;Assert(v["UPSCALER_SCALE"]==scales.Split('|')[i],"slider values");}
  Assert(Tier(2048,8,4)==0&&Tier(8192,32,12)==2&&Tier(16384,64,24)==4,"hardware tiers");
  var check=new Counters();
  check.Feed("every queued one is made created_without_blob=15 loaded_with_blob=20");
  check.Feed("JHX_PIPE 0 41 0 19 22");Assert(check.New==4&&check.Reload==2,"pipeline tracking");
  for(int i=0;i<3;i++)check.Feed("own in use 8010 MB of a budget of 8000 MB, shared in use 50 MB");
  Assert(check.pressure&&check.shared==50,"VRAM");
  Assert(Choose(1800,true).prep==1&&Plan(true).EnvironmentVariables["LARP_PRELOAD"]=="1","warmup");
  v["input"]="ps4";Assert(Plan().EnvironmentVariables["LARP_DS_TRIGGERS"]=="0","ps4");
  foreach(string name in new[]{"fsr","skodar","anr","mvfg"}){v["frame_generator"]=name;v["frame_generation"]="2x";ApplyIni();Assert(Read(P(ini)).Contains("frame_generator = "+name),"generator");}
  foreach(string model in new[]{"RTX 2060","RTX 3070","RTX 4070","RTX 5080"}){gpu=model;Assert(Suggest(6)==NameFor("off")&&Suggest(8)==(Legacy?"FSR 2×":"DLSS 2×"),"VRAM hint");}
  v["MFG_UNLOCKER"]="1";ApplyIni(true);Assert(Read(P(ini)).Contains("frame_generation = off")&&Plan(true).EnvironmentVariables["LARP_MFG_UNLOCKER"]=="0","no warmup FG");
  Assert(Apex,"Apex files");
  ResetSlot();ApplyIni();
  var args=Plan();args.Arguments="run --help";Run(args,P("help.log"));Assert(Read(P("help.log")).Contains("series-s"),"CLI");
  KeepHistory();KeepHistory();Assert(Directory.GetDirectories(P("missions"),"auto-*").Length==1,"history");
  if(Environment.GetEnvironmentVariable("JHX_SEARCH_TEST")=="1")Write(P("search.txt"),"ok "+FindZip("Day Release"));
  var archived=AddPoints(Backup());Assert(Points().Any(x=>x.dir==archived)&&File.ReadAllBytes(story+@"\0").SequenceEqual(header),"ZIP isolated");
  header[4]=1;File.WriteAllBytes(story+@"\0",header);Assert(ReadPoint(first.dir,"")==null,"wrong platform");
  try{AddPoints(Backup());throw new Exception("bad save accepted");}catch(InvalidDataException){}
  var raw=new byte[416];header.CopyTo(raw,0);raw[4]=2;raw[12]=3;BitConverter.GetBytes(384).CopyTo(raw,16);BitConverter.GetBytes(380).CopyTo(raw,24);BitConverter.GetBytes(410).CopyTo(raw,28);BitConverter.GetBytes(416).CopyTo(raw,360);
  BitConverter.GetBytes(StoryHash(raw,0,368,0x4bf672ed)).CopyTo(raw,352);File.WriteAllBytes(P("SARC0001"),raw);var loose=AddLoose(P("SARC0001"));
  Assert(ReadPoint(loose,"").name=="Day Release"&&new FileInfo(P(loose+@"\1")).Length==296&&File.ReadAllBytes(P(loose+@"\0")).SequenceEqual(raw),"raw save");
  raw[44]++;File.WriteAllBytes(P("corrupt"),raw);try{AddLoose(P("corrupt"));throw new Exception("checksum");}catch(InvalidDataException){}
  Pin(ReadPoint(loose,""),StoryList[3]);var pinned=Points().Single(x=>x.startId=="1.4");Assert(ForSave(pinned)==StoryList[3]&&pinned.name==first.name,"assigned start");
  var replayPlan=Plan();PrepareReplay(pinned,replayPlan);
  Assert(File.Exists(Path.Combine(replayPlan.EnvironmentVariables["LARP_DATA_DIR"],@"7952987A\saves",rel,"1")),"pinned launch");
  using(var watched=WatchStory(Saves)){
   string tempDir=Path.Combine(Path.GetDirectoryName(story),"tmp");Directory.CreateDirectory(tempDir);
   File.Copy(story+@"\manifest",tempDir+@"\manifest");header[4]=2;BitConverter.GetBytes(1760000011L).CopyTo(header,32);File.WriteAllBytes(tempDir+@"\0",header);
   Directory.Move(tempDir,Path.Combine(Path.GetDirectoryName(story),"v2"));Assert(SpinWait.SpinUntil(()=>Directory.Exists(P(@"missions\auto-0001-1760000011")),4000),"auto history");
  }
  string dummy=P(Saves+@"\0009000000000001\00000000-0000-0000-0000-00007952987a\SARC0001~deadbeef\v1");
  Directory.CreateDirectory(dummy);Write(dummy+@"\manifest","test");Write(dummy+@"\0","original");
  var zip=Backup();Write(dummy+@"\0","replace");Import(zip);Assert(Read(dummy+@"\0")=="original","restore");
  using(var bad=ZipFile.Open(P("bad.zip"),ZipArchiveMode.Create))bad.CreateEntry("../other");
  try{Import(P("bad.zip"));throw new Exception("unsafe import");}catch(InvalidDataException){}
  Assert(Read(dummy+@"\0")=="original","restore rollback");
  string ext=P(@"folder-tests\other build"),external=Path.Combine(ext,Saves);
  Directory.CreateDirectory(external);ZipFile.ExtractToDirectory(zip,external);
  string copySlot=Path.Combine(external,dummy.Substring(P(Saves).Length+1));
  Write(copySlot+@"\0","incoming");
  Assert(SourceFolder(Path.Combine(ext,"data"),false)==external&&SourceFolder(external,false)==external,"save path detection");
  Import(SourceFolder(ext,false),true);
  Assert(Read(dummy+@"\0")=="incoming"&&Read(copySlot+@"\0")=="incoming","save folder import");
  File.Delete(copySlot+@"\manifest");
  try{Import(external,true);throw new Exception("incomplete folder accepted");}catch(InvalidDataException){}
  Assert(Read(dummy+@"\0")=="incoming","invalid save isolation");
  try{SourceFolder(P(Saves),false);throw new Exception("self import");}catch(IOException){}
  Import(zip);
  Directory.CreateDirectory(P(@"cache\shaders"));Write(P(@"cache\shaders\dummy"),"x");ClearCache("shaders");Assert(!File.Exists(P(@"cache\shaders\dummy")),"clear");
  Directory.CreateDirectory(P(pipes+@"\blobs-windows-v1-test"));Write(P(pipes+@"\created-pipelines.bin"),"keep-list");Write(P(@"cache\shaders\sample"),"keep");RebuildOnly();
  Assert(HaveList&&File.Exists(P(@"cache\shaders\sample"))&&!Directory.Exists(P(pipes+@"\blobs-windows-v1-test")),"rebuild isolation");
  try{ClearCache("..");throw new Exception("unsafe clear");}catch(ArgumentException){}
  string catalog=P(pipes);
  void Record(int i,string tag,byte[] bytes){
    using(var w=new BinaryWriter(File.Create(Path.Combine(catalog,Catalog[i])))){w.Write(System.Text.Encoding.ASCII.GetBytes(tag));w.Write(bytes.Length);w.Write(bytes);}
  }
  Record(0,"VICPSOS1",new byte[]{1,5,1,2,3,4,5,6,7,8,0});
  Record(1,"VICPSHD1",new byte[]{1,2,3,4});
  Write(Path.Combine(catalog,Catalog[2]),"abc");
  Write(Path.Combine(catalog,"driver.bin"),"local-only");
  string portable=ExportShaders();
  using(var z=ZipFile.OpenRead(portable))Assert(z.Entries.Count==4&&z.GetEntry("driver.bin")==null,"portable only");
  Write(Path.Combine(catalog,Catalog[2]),"replacement");Write(CountFile,"3");
  ImportShaders(portable);
  Assert(Read(Path.Combine(catalog,Catalog[2]))=="abc"&&Read(CountFile)=="0"&&Read(Path.Combine(catalog,"driver.bin"))=="local-only"&&Read(dummy+@"\0")=="original","catalog import isolation");
  var old=Directory.GetFiles(P("backups"),"JHX-Shaders-before-*.zip").Single();ImportShaders(old);
  Assert(Read(Path.Combine(catalog,Catalog[2]))=="replacement","catalog restore");
  string other=Path.Combine(ext,pipes);Directory.CreateDirectory(other);
  foreach(string file in Catalog.Take(2))File.Copy(Path.Combine(catalog,file),Path.Combine(other,file));
  Write(Path.Combine(other,"driver.bin"),"foreign");
  Write(Path.Combine(other,Catalog[2]),"folder");
  Assert(SourceFolder(other,true)==other&&SourceFolder(ext,true)==other,"shader path detection");
  ImportShaders(SourceFolder(Path.Combine(ext,"cache"),true),true);
  Assert(Read(Path.Combine(catalog,Catalog[2]))=="folder"&&Read(Path.Combine(catalog,"driver.bin"))=="local-only"&&Read(Path.Combine(other,Catalog[2]))=="folder","shader folder isolation");
  Write(Path.Combine(other,Catalog[0]),"invalid");
  try{ImportShaders(other,true);throw new Exception("invalid shader folder");}catch(InvalidDataException){}
  Assert(Read(Path.Combine(catalog,Catalog[2]))=="folder","bad folder rollback");
  ImportShaders(old);
  summary.Add("Save and shader folder import tests passed");
  string customSave=P(@"v4\Kayıt 1"),customCache=P(@"v4\Shader Önbelleği");
  string initialSave=P(Saves),initialCache=P("cache");
  SetLocations(customSave,customCache);
  activeSaves=activeCache=null;LoadLocations();CheckLocations();
  Assert(P(Saves)==customSave&&P("cache")==customCache&&P(ini)==Path.Combine(Root,ini),"persistent roots");
  Assert(CleanLocation(customCache+@"\shaders",true)==customCache&&CleanLocation(initialSave,false)==null,"normalize");
  Assert(CleanLocation(P(@"v4\isolated\shaders"),true)==P(@"v4\isolated\shaders"),"standalone cache root");
  foreach(var leaf in caches)Assert(Directory.Exists(Path.Combine(customCache,leaf)),"cache "+leaf);
  var normal=Plan().EnvironmentVariables;var warmEnv=Plan(true).EnvironmentVariables;
  Assert(normal["LARP_JHX_SAVE_DIR"]==customSave&&warmEnv["LARP_JHX_SAVE_DIR"]==null,"save override");
  foreach(var env in new[]{normal,warmEnv})Assert(env["LARP_CACHE_DIR"]==customCache&&env["LARP_PIPELINE_CACHE_DIR"]==Path.Combine(customCache,"pipelines"),"active caches");
  Import(zip);Assert(File.Exists(Path.Combine(customSave,rel,"0")),"custom files");
  var activePoint=Points().First(x=>x.dir.StartsWith(Saves+"\\")&&x.dir.EndsWith(@"\v2"));
  var testReplay=Plan();PrepareReplay(activePoint,testReplay);
  Assert(testReplay.EnvironmentVariables["LARP_JHX_SAVE_DIR"]==null&&testReplay.EnvironmentVariables["LARP_DATA_DIR"]!=P("data"),"custom replay isolation");
  ImportShaders(old);Assert(HaveList&&File.Exists(Path.Combine(customCache,"pipelines",Catalog[0])),"custom pipeline import");
  Write(P(@"cache\shaders\new.txt"),"test");ClearCache("shaders");
  Assert(!File.Exists(Path.Combine(customCache,"shaders","new.txt"))&&Read(Path.Combine(initialCache,"shaders","sample"))=="keep","clear isolation");
  try{SetLocations(customSave,Path.Combine(customSave,"cache"));throw new Exception("nested targets");}catch(IOException){}
  SetLocations(null,null);LoadLocations();
  Assert(P(Saves)==initialSave&&P("cache")==initialCache&&File.Exists(Path.Combine(customSave,rel,"0"))&&Read(dummy+@"\0")=="original","default paths restored");
  string enginePath=P(@"bin\JHX.exe");
  File.Move(enginePath,enginePath+".test");
  try{
   Write(enginePath,"old engine");
   try{SetLocations(customSave,null);throw new Exception("v3 engine accepted");}catch(IOException){}
   Assert(activeSaves==null,"unsupported engine kept original path");
  }finally{File.Delete(enginePath);File.Move(enginePath+".test",enginePath);}
  summary.Add("v4 active save, cache, shader preparation, replay isolation and path reset passed");
  using(var z=ZipFile.Open(portable,ZipArchiveMode.Update)){z.GetEntry(Catalog[1]).Delete();z.CreateEntry(Catalog[1]);}
  foreach(var invalid in new[]{P("bad.zip"),zip,portable}){
   try{ImportShaders(invalid);throw new Exception("wrong archive accepted");}catch(InvalidDataException){}
   Assert(Read(Path.Combine(catalog,Catalog[2]))=="replacement","catalog unchanged");
  }
  try{InstallComplete(zip,Digest(zip));throw new Exception("partial save accepted");}catch(InvalidDataException){}
  BitConverter.GetBytes(100f).CopyTo(header,344);File.WriteAllBytes(story+@"\0",header);
  var completeZip=Backup();var sha=Digest(completeZip);var fullSlot=InstallComplete(completeZip,sha);
  Assert(ReadPoint(fullSlot,"").pct==100&&InstallComplete(completeZip,sha)==fullSlot,"100% install");
  try{InstallComplete(completeZip,new string('0',64));throw new Exception("bad hash");}catch(InvalidDataException){}
  summary.Add("100% pack, repeat import, replay, 91 cards, live save history passed");
  summary.Add("Save / shader archive tests passed");
  if(Environment.GetEnvironmentVariable("JHX_TEST_MENU")=="1"){
   var release=LatestMenu();var asset=Package(release);
   Assert(InstallMenu(release,null)&&File.Exists(P(menuDll))&&File.Exists(P(stuff+@"\languages\tr-TR.json")),"install");
   Assert(Directory.GetFiles(P("mods"),"*.dll",SearchOption.AllDirectories).Length==1,"trainer only");
   Assert(!InstallMenu(release,null),"already updated");
   string config=P(stuff+@"\menyooConfig.ini");Write(config,"custom");
   Write(P(menuState),"v0.0.1|"+Digest(P(menuDll)));
   Assert(InstallMenu(release,null)&&Read(config)=="custom","update keeps settings");
   ApplyMenu(null,null);Assert(!File.Exists(P(menuDll))&&Read(config)=="custom","uninstall");
   Assert(Plan(true).EnvironmentVariables["LARP_NO_MODS"]=="1","warmup mods");
   summary.Add("Menyoo "+release.tag_name+" install/update/uninstall passed");
  }
  var nrzip=Environment.GetEnvironmentVariable("TEST_NR_ZIP");
  if(!string.IsNullOrEmpty(nrzip)){
   var nr=NrRelease();var stage=P("test-nr");UnpackNr(nrzip,stage,nr);SwapNr(stage);NrConfig();
   Assert(NrInfo()[0]==nr.tag_name&&Read(P(NrCfg)).Contains("DLSSNR")&&StartNr()==null,"nr install off");
   Write(P(NrSwitch),"1");page=12;Draw();Write(P(NrSwitch),"0");SwapNr(null);Assert(!Directory.Exists(P(NrDir)),"nr remove");
   summary.Add(nr.tag_name+" verified package, profile and removal passed");
  }
  if(Environment.GetEnvironmentVariable("JHX_ONLINE_TEST")!=null){
   var errors=SyncOnline(i=>{},Environment.GetEnvironmentVariable("JHX_ONLINE_TEST")=="live"?null:Environment.GetEnvironmentVariable("JHX_ONLINE_TEST"));
   onlineCache=null;var network=Points().Where(OnlinePoint).ToArray();
   summary.Add("Online "+network.Length+" / "+network.Select(x=>x.name).Distinct().Count());
   if(errors.Length!=0)throw new Exception(string.Join(" / ",errors)+" "+network.Length);
   foreach(var p in network){Assert(ForSave(p)!=null&&Shot(ForSave(p))!=null,p.name);var replayCheck=Plan();PrepareReplay(p,replayCheck);}
   Assert(network.Length==available&&SyncOnline(i=>{},"unused").Length==0,"online count");
   en=false;gpu=priorGpu;vram=priorVram;dirty=false;page=13;storyTab=7;currentPoint=null;offset=0;Draw();
   var firstGroup=network.Where(x=>x.name==chosen.name).ToArray();
   currentPoint=firstGroup.Last().dir;Draw();Assert(chosen.dir==currentPoint&&firstGroup.Length>1,"slot selection");
   for(int k=0;k<11;k++){offset=k;currentPoint=null;Draw();Assert(chosen!=null&&OnlinePoint(chosen),"online page");}
   currentPoint=null;offset=0;Draw();
   var content=(FrameworkElement)Content;content.Measure(new Size(1050,740));content.Arrange(new Rect(0,0,1050,740));content.UpdateLayout();
   var screen=new RenderTargetBitmap(1050,740,96,96,PixelFormats.Pbgra32);screen.Render(content);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(screen));using(var output=File.Create(P("community.png")))png.Save(output);
  }
  File.WriteAllLines(P("passed.txt"),summary);
 }
#endif
}


