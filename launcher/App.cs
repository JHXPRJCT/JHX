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
  Title=DisplayName;FontFamily=new FontFamily("Segoe UI");Background=C(bg);
  Width=Math.Min(1672,Math.Min(SystemParameters.WorkArea.Width-16,(SystemParameters.WorkArea.Height-16)*16/9));Height=Math.Min(SystemParameters.WorkArea.Height-16,Math.Max(580,Width*9/16));
  MinWidth=Math.Min(880,Width);MinHeight=Math.Min(580,Height);
  WindowStartupLocation=WindowStartupLocation.CenterScreen;
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("styles.xaml"))
   Resources=(ResourceDictionary)XamlReader.Load(stream);
  WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;
  {
   WindowChrome.SetWindowChrome(this,new WindowChrome{
    CaptionHeight=27,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),
    CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false
   });
   StateChanged+=(s,e)=>SyncCaption();
  }
  PreviewKeyDown+=JhxKeys; Init();InitializeMotion();
#if TEST
  Draw();
#else
  Draw();
  Loaded+=(s,e)=>StartReleaseWatch();
#endif
  Closing+=(s,e)=>{if(busy||!IsEnabled){e.Cancel=true;WindowState=WindowState.Minimized;}else try{e.Cancel=!closingForUpdate&&!Confirm();}catch(Exception err){Error(err);e.Cancel=true;}};
 }
 [STAThread]static int Main(){
  try{
   var args=Environment.GetCommandLineArgs().Skip(1).ToArray();
   if(args.FirstOrDefault()=="--jhx-install")return InstallPending(args);
   CleanPending(args);
   if(Read(P("JHX.id"))!="JHX-BUILD-1")throw new IOException("JHXlauncher: JHX.id gerekli / missing. Use the JHX folder.");
   foreach(string p in new[]{@"bin\JHX.exe",ini,Saves,"cache","logs","backups","mods","game-dir.txt","JHX.cfg"})Local(p);
#if TEST
   if(args.FirstOrDefault()=="--mock-shader-host")return MockShaderHost();
   using(var mutex=new Mutex(true,@"Local\JHXlauncher-GridSmokeTest",out bool fresh)){
#else
   using(var mutex=new Mutex(true,@"Local\JHXlauncher-JHX",out bool fresh)){
#endif
    if(!fresh){MessageBox.Show("JHXlauncher zaten açık / already running.");return 1;}
 #if TEST
   AppDomain.CurrentDomain.UnhandledException+=(o,e)=>File.WriteAllText(P("error.txt"),e.ExceptionObject.ToString());
#endif
   var app=new Application();
    app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(e.Exception.Message,DisplayName);e.Handled=true;};
    var win=new JHX();
#if TEST
    if(Environment.GetEnvironmentVariable("JHX_BENCH_UI")=="1")win.BenchUI();else win.Test();return 0;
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
  if(Environment.GetEnvironmentVariable("JHX_TEST_MOTION")=="1"){TestMotion(summary);File.WriteAllLines(P("passed.txt"),summary);return;}
  if(Environment.GetEnvironmentVariable("JHX_TEST_MODS")=="1"){
   TestCatalog(summary);File.WriteAllLines(P("passed.txt"),summary);return;
  }
  if(Environment.GetEnvironmentVariable("JHX_TEST_ONLINE")=="1"){
   TestOnline(summary);File.WriteAllLines(P("passed.txt"),summary);return;
  }
  if(Environment.GetEnvironmentVariable("JHX_TEST_RENDERERS")=="1"){
   TestRenderers(summary);File.WriteAllLines(P("passed.txt"),summary);return;
  }
  if(Environment.GetEnvironmentVariable("JHX_TEST_HOMESTEAD")=="1"){
   TestHomestead(summary);File.WriteAllLines(P("passed.txt"),summary);return;
  }
  if(Environment.GetEnvironmentVariable("JHX_TEST_INPUT_LIBRARY")=="1"){
   TestInputLibrary(summary);File.WriteAllLines(P("passed.txt"),summary);return;
  }
  var snapshot=v;int beforeSlot=slot;bool wasDirty=dirty;dirty=true;
  foreach(bool lang in new[]{false,true}){
   bool wasEnglish=en;en=lang;
   for(int i=0;i<Slots.Length;i++){
    var detail=ProfileSummary(i);
    Assert(detail.Contains("×")&&detail.Contains("FG ")&&v==snapshot&&slot==beforeSlot&&dirty,"profile card");
   }
   en=wasEnglish;
  }
  dirty=wasDirty;summary.Add(Slots.Length+" profile cards x TR/EN, active edits preserved");
  if(Environment.GetEnvironmentVariable("JHX_TEST_13")=="1"){
   VerifyQuick(summary);TestRelease(summary);
   TestDlc(summary);
   {
    var savedGpu=gpu;var savedMb=vram;var oldIndex=slot;var oldValues=v;
    try{
     gpu="NVIDIA GeForce RTX 3070";vram=8192;
     slot=0;string previous=Read(Profile);
     slot=QualityS;ResetSlot();Save();LoadProfile();
     var planS=Plan();var flagsS=planS.EnvironmentVariables;
     Assert(CanUseDLSS&&Profile==P("JHX-9.ini")&&Read(P("JHX-1.ini"))==previous,"separate RTX profile");
     Assert(planS.Arguments.EndsWith("--console series-s --execute --stream-budget 3500")&&
      flagsS["LARP_UPSCALER"]=="dlss"&&flagsS["LARP_UPSCALER_SCALE"]=="quality"&&flagsS["LARP_RESOLUTION"]=="1920x1080"&&
      flagsS["LARP_DISPLAY_MODE"]=="borderless"&&flagsS["LARP_FRAME_RATE"]=="40"&&flagsS["LARP_SHARPENING"]=="0.3"&&
      flagsS["LARP_REFLEX"]=="boost"&&flagsS["LARP_MFG_UNLOCKER"]=="0"&&flagsS["LARP_OWNED"]==null&&
      v["frame_generation"]=="off"&&v["frame_generator"]=="default"&&v["input"]=="auto","Quality S graphics");
     var memS=Choose(8192,false);
     Assert(memS.mips==160&&memS.floor==64&&flagsS["LARP_JHX_DYNAMIC"]=="1"&&flagsS["LARP_JHX_ATLAS"]=="1"&&
      Plan(true).EnvironmentVariables["LARP_JHX_DYNAMIC"]==null,"Quality S memory");
     Assert(v["TEXTURE_DETAIL"]=="default"&&v["nightLighting"]=="0"&&v["lighting_quality"]=="medium"&&
      v["global_illumination_quality"]=="medium"&&v["localShadowGuard"]=="1"&&v["lod_scale"]=="default","Quality S detail");
     summary.Add("Series S DLSS Quality, RTX 3070 simulation, memory limits, preload and separate profile OK");
    }finally{gpu=savedGpu;vram=savedMb;slot=oldIndex;v=oldValues;Meta();}
   }
   int firstSlot=slot;
   Assert(slot==5&&Plan().EnvironmentVariables["LARP_SHARPENING"]=="0.3","first launch");
   foreach(var index in Enumerable.Range(0,Slots.Length)){
    slot=index;ResetSlot();
    string expectedSharp=v["UPSCALER"]=="off"?"off":"0.3";
    Assert(Plan().EnvironmentVariables["LARP_SHARPENING"]==expectedSharp,"preset "+index);
    foreach(var manual in new[]{"0.2","off","0.5"}){
     v["SHARPENING"]=manual;Save();LoadProfile();
     Assert(Plan().EnvironmentVariables["LARP_SHARPENING"]==manual,"saved sharpness "+index);
    }
    ResetSlot();Save();
   }
   slot=firstSlot;ResetSlot();Save();
   summary.Add("Initial sharpness and manual overrides OK");
   Assert(Plan().EnvironmentVariables["JHX_LIVE_FG"]=="1"&&Plan(true).EnvironmentVariables["JHX_LIVE_FG"]==null,"F10 FG startup policy");
   Assert(Plan().EnvironmentVariables["LARP_FRAME_GENERATION"]==null&&Plan().EnvironmentVariables["LARP_FRAME_GENERATOR"]==null,"FG menu unlocked");
   summary.Add("F10 live FG settings unlocked, shader-only launch excluded");
   {
    var original=File.ReadAllText(P(ini));var originalGpu=gpu;
    gpu="NVIDIA GeForce RTX 3070";v["UPSCALER"]="dlss";
    var hdr="\r\nhdr_output = on\r\nhdr_scene = 120%\r\nhdr_white = 200 nit\r\n";
    var fixture=original.Replace("frame_generation = off","").Replace("frame_generator = default","")+hdr;
    foreach(bool reverse in new[]{true,false}){
     foreach(var row in new[]{
      "mvfg 5x mvfg 5x","FSR 4x fsr 2x","ditto 6x ditto 2x","dlss 6x dlss 2x",
      "skodar 4x skodar 2x","fsr default fsr off","bad 4x default off","fsr bad fsr off",
      "mvfg off mvfg off","default 2X default 2x","default default default off","skodar off skodar off"}){
      var parts=row.Split(' ');
      NormalizeFG("default","off");Save();ApplyIni();
      var a="  frame_generator = "+parts[0]+" ; engine = test\r\n";
      var c="frame_generation = "+parts[1]+" # count\r\n";
      Write(P(ini),fixture+(reverse?c+a:a+c));ReadSessionSettings();Save();LoadProfile();ApplyIni();
      Assert(v["frame_generator"]==parts[2]&&v["frame_generation"]==parts[3],"FG readback "+row);
      var applied=Read(P(ini));
      Assert(applied.Contains(hdr.Trim())&&applied.Contains("; engine = test")&&applied.Contains("# count"),"HDR and comments "+row);
      Assert(applied.Contains("frame_generator = "+(StartupProvider&&parts[3]=="off"?"default":parts[2])+" ;"),"generator restart "+row);
      Assert(applied.Contains("frame_generation = "+parts[3]+" #"),"count restart "+row);
      ReadSessionSettings();Save();LoadProfile();ApplyIni();
      Assert(v["frame_generator"]==parts[2]&&v["frame_generation"]==parts[3]&&Read(P(ini))==applied,"second session "+row);
     }
    }
    NormalizeFG("skodar","default");ApplyIni();
    var offPlan=Plan().EnvironmentVariables;
    Assert(offPlan["LARP_MFG_UNLOCKER"]=="0"&&offPlan["LARP_FG_BACKEND"]==null&&offPlan["LARP_HDR"]==null,"preserve Skodar opt out");
    NormalizeFG("mvfg","4x");ApplyIni(true);
    Assert(Read(P(ini)).Contains("frame_generator = default")&&Read(P(ini)).Contains("frame_generation = off")&&Read(P(ini)).Contains(hdr.Trim()),"shader-only isolation");
    gpu=originalGpu;Write(P(ini),original);ResetSlot();Save();
    summary.Add("F10 HDR + FG persistence OK, 24 cases across two sessions, shader-only and Skodar off OK");
   }
   v["UPSCALER"]="dlss";
   foreach(var state in new[]{"default","0","1"}){
    v["JHX_HISTORY_GAP"]=state;Save();LoadProfile();
    Assert(Plan().EnvironmentVariables["LARP_JHX_HISTORY_GAP"]==(state=="0"?"0":"1")&&Plan(true).EnvironmentVariables["LARP_JHX_HISTORY_GAP"]==null,"DLSS history "+state);
   }
   foreach(var engine in new[]{"fsr","off"}){
    v["UPSCALER"]=engine;Assert(Plan().EnvironmentVariables["LARP_JHX_HISTORY_GAP"]==null,"skip temporal override "+engine);
   }
   v["JHX_HISTORY_GAP"]="default";v["UPSCALER"]="dlss";
   foreach(var language in new[]{false,true}){en=language;page=1;Draw();UpdateLayout();}
   v["roadPreset"]="1";Save();LoadProfile();
   var road=Plan();var roadEnv=road.EnvironmentVariables;
   foreach(string key in new[]{"JHX_DYNAMIC","JHX_ATLAS","JHX_CORRIDOR","JHX_HISTORY_GAP","JHX_STORE_BATCH","JHX_HOLD_IO"})
    Assert(roadEnv["LARP_"+key]=="1"&&Plan(true).EnvironmentVariables["LARP_"+key]==null,key+" driving");
   Assert(roadEnv["LARP_JHX_FRAME_SAMPLE"]==null&&roadEnv["LARP_JHX_IO"]==null,"no profiling");
   TightSession(road);
   Assert(roadEnv["LARP_JHX_ROAD_ROOM"]==null&&roadEnv["LARP_JHX_WARM"]==null,"tight driving");
   v["JHX_ATLAS"]="0";v["prepCap"]="2";
   Assert(Plan().EnvironmentVariables["LARP_JHX_CORRIDOR"]==null&&Plan().EnvironmentVariables["LARP_JHX_WARM"]==null,"driving opt-out");
   ResetSlot();Save();
   summary.Add("Driving preset, opt-out and budget protection OK");
   {
    var originalGpu=gpu;
    gpu="NVIDIA GeForce RTX 4070 SUPER";
    v["console"]="series-x";v["RESOLUTION"]="3840x2160";
    v["UPSCALER"]="dlss";v["UPSCALER_SCALE"]="performance";
    v["rt_local_shadows"]="medium";v["rt_directional_shadows"]="medium";
    Assert(GuardLocalShadows(),"4K guard default");
    ApplyIni();ReadSessionSettings();
    Assert(Read(P(ini)).Split('\n').Any(l=>l.Trim()=="rt_local_shadows = default")&&v["rt_local_shadows"]=="medium"&&v["rt_directional_shadows"]=="medium","4K guard readback");
    foreach(var item in new[]{"localShadowGuard=0","rt_local_shadows=high","rt_local_shadows=ultra","rt_local_shadows=low"}){
     var a=item.Split('=');var prev=v[a[0]];v[a[0]]=a[1];
     Assert(!GuardLocalShadows()&&EffectiveQuality("rt_local_shadows")==v["rt_local_shadows"],"4K exclusion "+item);
     v[a[0]]=prev;
    }
    int priorSlot=slot;int tested=0;
    foreach(int profile in Enumerable.Range(0,Slots.Length)){
     slot=profile;ResetSlot();v["rt_local_shadows"]="medium";
     foreach(var model in new[]{"AMD Radeon RX 6600","NVIDIA RTX 3070"})
     foreach(var engine in new[]{"off","fsr","dlss"})
     foreach(var mode in scales.Split('|')){
      gpu=model;v["UPSCALER"]=engine;v["UPSCALER_SCALE"]=mode;
      Assert(GuardLocalShadows()&&EffectiveQuality("rt_local_shadows")=="default","guard "+profile+model+engine+mode);tested++;
     }
     ApplyIni();ReadSessionSettings();Assert(v["rt_local_shadows"]=="medium","profile readback");
    }
    slot=priorSlot;gpu=originalGpu;ResetSlot();ApplyIni();
    summary.Add("All profiles local shadow guard, readback and opt-out OK "+tested);   }
   foreach(string key in new[]{"global_illumination_quality","lighting_quality"}){
    foreach(string level in new[]{"default","low","medium","high","ultra"}){
     v[key]=level;v["nightLighting"]="1";ApplyIni();
     string applied=level=="low"||level=="default"?"medium":level;
     Assert(Read(P(ini)).Split('\n').Any(l=>l.Trim()==key+" = "+applied),"night "+key+level);
     ReadBack(key,applied);v["nightLighting"]="0";ApplyIni();
     Assert(v[key]==level&&Read(P(ini)).Split('\n').Any(l=>l.Trim()==key+" = "+level),"night revert "+key+level);
    }
   }
   ResetSlot();Save();ApplyIni();
   summary.Add("Temporal history and 10 night transitions OK");
   var savedMode=uiMode;
   foreach(var launcherMode in new[]{"tr","en","auto"}){
    SetUiMode(launcherMode);
    var expected=launcherMode=="auto"?(SystemLanguage=="tr"?"tr":"en"):launcherMode;
    Assert(Plan().EnvironmentVariables["JHX_UI_LANG"]==expected&&Plan(true).EnvironmentVariables["JHX_UI_LANG"]==expected,"shader language "+launcherMode);
    summary.Add("Shader language OK "+launcherMode+" -> "+expected);
   }
   SetUiMode(savedMode);
   foreach(var mode in new[]{"0","mini","1"}){v["PERF_OVERLAY"]=mode;Assert(Plan().EnvironmentVariables["LARP_PERF_OVERLAY"]==mode,"overlay "+mode);}
   v["PERF_OVERLAY"]="default";
   v["MESH_COMPAT"]="1";Assert(Plan().EnvironmentVariables["LARP_MESH_COMPAT"]=="1","mesh enabled");
   v["MESH_COMPAT"]="default";Assert(Plan().EnvironmentVariables["LARP_MESH_COMPAT"]==null,"mesh default");
   summary.Add(MeshReport());
   Assert(!HardwareAdapter(new Desc{flags=2})&&HardwareAdapter(new Desc{flags=0}),"hardware filtering");
   var factoryId=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
   if(CreateDXGIFactory1(ref factoryId,out var testFactory)==0){
    try{
     var preferred=PreferredHardware(testFactory);
     if(preferred.HasValue)Assert(adapterLuid==preferred.Value.luid,"adapter mismatch");
     summary.Add("DXGI high performance: "+(preferred.HasValue?preferred.Value.name:"unavailable"));
    }finally{Marshal.Release(testFactory);}
   }
   summary.Add("DXGI budget MiB "+CurrentBudgetMiB()+" free "+NvidiaFreeMiB());
   Assert(ReadFreeMiB("NVIDIA X, 6151","NVIDIA X")==6151&&ReadFreeMiB("NVIDIA X, 12\nNVIDIA X, 21","NVIDIA X")==0&&ReadFreeMiB("NVIDIA Y, 123","NVIDIA X")==0,"free memory source");
   Assert(BudgetWarning(8018,5834)&&!BudgetWarning(8018,7187)&&!BudgetWarning(8018,0)&&!BudgetWarning(4096,3000),"budget thresholds");
   var guarded=Plan();var originalArgs=guarded.Arguments;TightSession(guarded);
   var ge=guarded.EnvironmentVariables;
   Assert(ge["LARP_KEPT_MIPS_MB"]=="96"&&ge["LARP_KEPT_FLOOR_MB"]=="0"&&ge["LARP_KEEP_DRAWN_PIPELINES"]=="0"&&ge["LARP_JHX_ROOM"]=="1","session guard");
   Assert(originalArgs==guarded.Arguments&&Plan().EnvironmentVariables["LARP_JHX_ROOM"]==null,"no profile changes");
   ge["LARP_JHX_ROOM"]="0";ge["LARP_KEPT_MIPS_MB"]="64";TightSession(guarded);
   Assert(ge["LARP_KEPT_MIPS_MB"]=="64"&&ge["LARP_JHX_ROOM"]=="0","keep explicit settings");
   var initial=Plan();
   Assert(initial.EnvironmentVariables["LARP_JHX_ATLAS"]==null&&initial.EnvironmentVariables["LARP_JHX_TRIM"]==null,"opt-in");
   ApplyIni();var baseline=Read(P(ini));
   var keys13=new[]{"JHX_ATLAS","JHX_TRIM","JHX_LOOM","JHX_STREAM","JHX_ROOM","JHX_FRONTIER","JHX_DYNAMIC"};
   foreach(var key13 in keys13)Assert(initial.EnvironmentVariables["LARP_"+key13]==null,"default "+key13);
   foreach(var mode in Enumerable.Range(0,1<<keys13.Length).Select(bits=>Convert.ToString(bits,2).PadLeft(keys13.Length,'0'))){
    for(int k13=0;k13<keys13.Length;k13++)v[keys13[k13]]=mode.Substring(k13,1);
    Save();LoadProfile();ApplyIni();var plan13=Plan();
    for(int k13=0;k13<keys13.Length;k13++)Assert(plan13.EnvironmentVariables["LARP_"+keys13[k13]]==mode.Substring(k13,1),"switches "+mode);
    Assert(initial.Arguments==plan13.Arguments&&baseline==Read(P(ini)),"unchanged arguments and settings "+mode);
    foreach(string k in initial.EnvironmentVariables.Keys)
     if(k.StartsWith("LARP_"))Assert(plan13.EnvironmentVariables[k]==initial.EnvironmentVariables[k],k);
    foreach(bool lang in new[]{false,true}){en=lang;page=11;perfGroup=1;Draw();UpdateLayout();}
    summary.Add("JHX 1.3 "+mode+" persisted, quality settings unchanged, TR/EN OK");
   }
   var review=new SessionSignals();
   review.ReadLine("streamed memory: 25 refusals of 2.9 MB");
   review.ReadLine("25 streamed loads were refused");
   review.ReadLine("streamed memory: 866271 refusals of 260831.6 MB");
   review.ReadLine("the title's streaming pause is over");
   review.ReadLine("indirect execution: dropped (said once per signature) reason=host pipeline unavailable");
   review.ReadLine("JHX temporal history reset");review.ReadLine("the host device has no D3D12 enhanced barriers");
   review.ReadLine("host device: selected high-performance adapter");
   Assert(review.RefusedRequests==866296&&review.DrawWarnings==1&&review.StreamingPauses==1&&review.HistoryResets==1&&!review.MissingBarriers,"session counters");
   Assert(!review.DeviceLost&&!review.Fault&&review.Summary(true).Contains("Draw pipeline warnings")&&review.Summary(false).Contains("Çizim uyarısı"),"session summary");
   review.ReadLine("Bink movie width=3840 height=2160 frames=450 looping=false skip=false");
   Assert(!review.IntroSkipped,"skip disabled");
   review.ReadLine("Bink movie width=3840 height=2160 frames=450 looping=false skip=true");
   review.ReadLine("indirect execution: dropped args=[[10, 0, 0, 0]] reason=host pipeline unavailable");
   review.ReadLine("indirect execution: dropped args=[[1, 0, 0, 0]] reason=host pipeline unavailable");
   review.ReadLine("dropped per frame: 0 without a host pipeline (1 being made), 0 indirect executions");
   review.ReadLine("dropped per frame: 4 without a host pipeline (2 being made), 0 indirect executions");
   review.ReadLine("dropped per frame: 0 without a host pipeline (0 being made), 1 indirect executions");
   Assert(review.IntroSkipped&&review.MeshWarnings==1&&review.IndexedWarnings==1&&review.DropIntervals==2&&review.CompilingIntervals==1,"drop intervals and intro");
   var displayReview=new SessionSignals();
   displayReview.ReadLine("host device: mesh shaders supported=false");
   displayReview.ReadLine("HDR: Windows display is not in HDR mode; falling back to SDR color_space=0");
   displayReview.ReadLine("MVFG frame generation: on, 3 generated to each frame of the title (4x) generated_each=3");
   Assert(displayReview.Hdr==false&&displayReview.MeshSupport==false&&displayReview.LastFG=="MVFG 4×"&&!displayReview.SkodarPresented,"display fallback");
   displayReview.ReadLine("swap chain: HDR10 (DXGI_COLOR_SPACE_RGB_FULL_G2084_NONE_P2020) active");
   displayReview.ReadLine("Skodar frame generation: 1 generated to each frame of the title generated_each=1 streamline_on=true");
   Assert(displayReview.Hdr==true&&displayReview.LastFG=="Skodar 2×"&&!displayReview.SkodarPresented,"FG mode alone");
   displayReview.ReadLine("Skodar: driver reported multiple frames for one present presented=2");
   displayReview.ReadLine("Skodar frame generation: off");
   Assert(displayReview.SkodarPresented&&displayReview.LastFG=="off"&&displayReview.Summary(false).Contains("Kapalı")&&displayReview.Summary(true).Contains("HDR10 active"),"driver evidence");
   summary.Add("HDR10 fallback, mesh support, FG mode and separate driver confirmation OK");
   var replayPath=Environment.GetEnvironmentVariable("JHX_REPLAY_SESSION");
   if(!string.IsNullOrEmpty(replayPath)){
    var replayData=new SessionSignals();
    foreach(string row in File.ReadLines(replayPath))replayData.ReadLine(row);
    summary.Add(replayData.Summary(true));
   }
   var signals=new SessionSignals();signals.ReadLine("60.0 fps, 193 draws/frame");signals.ReadLine("JHX_PIPE 1 20 19 1 0");
   Assert(signals.Waiting==19&&signals.BusyDraws==0&&signals.Reports==0,"menu only");
   signals.ReadLine("own in use 3910 MB of a budget of 3800 MB");signals.ReadLine("22 streamed loads were refused");signals.ReadLine("every queued one is made");
   Assert(signals.Over==1&&signals.Waiting==0&&signals.RefusalWindows==1&&!signals.Fault,"pressure separate from crash");
   signals.ReadLine("times between presents 95th percentile 37.5, 99th 41.0");signals.ReadLine("31 fps, 7211 draws/frame");
   signals.ReadLine("times between presents 95th percentile 15.0, 99th 22.0");signals.ReadLine("60 fps, 11 draws/frame");
   signals.ReadLine("JHX dynamic residency changes=3 near_buffers=88");
   Assert(signals.MeanP95==37.5&&signals.PeakOver==110&&signals.Changes==3&&signals.Near==88,"dynamic session report");
   gpu="NVIDIA GeForce RTX 3050 Laptop GPU";ram=16;threads=12;slot=5;
   foreach(var cfg in new[]{new[]{4010,96,0,2000},new[]{6144,128,32,2500},new[]{8192,160,64,3500},new[]{10240,192,96,4000},new[]{12288,256,128,4600},new[]{16384,320,160,6000}}){
    vram=cfg[0];ResetSlot();var policy=Choose(8000,false);var actual=Plan();
    Assert(policy.mips==cfg[1]&&policy.floor==cfg[2]&&policy.budget==cfg[3].ToString(),"VRAM tier "+vram);
    Assert(actual.Arguments.EndsWith("--stream-budget "+cfg[3])&&actual.EnvironmentVariables["LARP_KEPT_MIPS_MB"]==cfg[1].ToString(),"effective limits "+vram);
    Assert(Choose(1024,false).floor==0&&Choose(8000,true).floor==0,"pressure");
    if(FourGB)Assert(policy.io<=3&&policy.prep<=3&&v["RESOLUTION"]=="1664x936"&&v["UPSCALER_SCALE"]=="native"&&v["TEXTURE_DETAIL"]=="default"&&v["frame_generation"]=="off","3050");
    v["KEPT_MIPS_MB"]="64";Assert(Choose(8000,false).floor<=64,"manual cap");
    v["JHX_DYNAMIC"]="1";Assert(Choose(8000,true).mips==64,"dynamic manual limit");
    v["KEPT_MIPS_MB"]="default";var dynPlan=Plan();var dynChoice=Choose(8000,true);
    Assert(dynChoice.budget==policy.budget&&dynChoice.floor==policy.floor&&dynChoice.mips==policy.mips,"preserve stream capacity");
    Assert(dynPlan.Arguments==actual.Arguments&&dynPlan.EnvironmentVariables["LARP_JHX_ATLAS"]=="1"&&dynPlan.EnvironmentVariables["LARP_JHX_DYNAMIC"]=="1","dynamic tier "+vram);
    Assert(Plan(true).EnvironmentVariables["LARP_JHX_DYNAMIC"]==null,"shader-only startup");
    v["JHX_ATLAS"]="0";Assert(Plan().EnvironmentVariables["LARP_JHX_ATLAS"]=="0","manual opt-out");
    v["JHX_DYNAMIC"]="default";v["JHX_ATLAS"]="default";
    summary.Add("VRAM test "+vram+" MiB OK");
   }
   int reserveChecks=0;
   foreach(var index in new[]{5,6,7})foreach(var mb in new[]{4096,6144,8192})foreach(var cpuCount in new[]{8,12}){
    slot=index;ram=16;vram=mb;threads=cpuCount;ResetSlot();
    v["balance"]="1";v["IN_PLAY_WORKERS"]="8";v["PRELOAD_THREADS"]="high";
    foreach(var free in new[]{1024,2784,3072,3584,4095,4096,4800,5119,5120,8192}){
     var a=Choose(free,false);
     Assert(a.io>=1&&a.io<=3&&a.play>=1&&a.play<=a.prep,"worker bounds");
     Assert(free<2784||a.prep*640+a.io*96<=free-2048,"staging reserve including IO");
     Assert(a.play==((cpuCount<=8||free<5120)?1:a.prep),"balanced worker cap");
     Assert(v["IN_PLAY_WORKERS"]=="8","worker preference preserved");
     var sample=new System.Diagnostics.ProcessStartInfo{UseShellExecute=false};
     Tune(sample,a,false);
     Assert(sample.EnvironmentVariables["LARP_IN_PLAY_WORKERS"]==a.play.ToString(),"effective worker count");
     reserveChecks++;
    }
    v["balance"]="0";Assert(Choose(4800,false).play>1,"manual mode preserved");
    v["balance"]="1";ram=32;Assert(Choose(4800,false).play>1,"desktop unaffected");
   }
   summary.Add("Balanced staging checks OK "+reserveChecks);
   slot=7;ram=16;threads=12;
   foreach(var model in new[]{"NVIDIA RTX 3050 Laptop GPU","AMD Radeon RX 6500M","AMD Radeon RX 5600 XT","AMD Radeon RX 6600","NVIDIA GTX 1650","NVIDIA RTX 3060 Laptop GPU","AMD Radeon RX 6600M"}){
    gpu=model;vram=model.Contains("6600")?8192:model.Contains("5600")||model.Contains("3060")?6144:4096;
    ResetSlot();var mobile=Plan();var me=mobile.EnvironmentVariables;
    Assert(MeshRisk==(model.Contains("5600")||model.Contains("1650")),"mesh risk "+model);
    Assert(me["LARP_UPSCALER"]==(model.Contains("RTX")?"dlss":"fsr")&&me["LARP_REFLEX"]==(model.Contains("RTX")?"on":"off"),"vendor "+model);
    Assert(me["LARP_JHX_DYNAMIC"]=="1"&&me["LARP_JHX_ATLAS"]=="1"&&me["LARP_FRAME_RATE"]=="60"&&v["TEXTURE_DETAIL"]=="default"&&v["frame_generation"]=="off","mobile "+model);
    Assert(mobile.Arguments.Contains("--stream-budget "+(FourGB?"2000":vram==6144?"2500":"3500")),"mobile budget");
    foreach(int free in new[]{1024,3072,4096,4800,8192}){
     var ml=Choose(free,false);
     Assert(ml.io>=1&&ml.io<=3&&ml.play>=1&&ml.play<=ml.prep&&ml.prep<=4,"mobile limits");
     if(free<5120)Assert(ml.play==1,"memory pressure");
     if(free>=3072)Assert(ml.prep*640+ml.io*96<=free-2048,"staging reserve");
    }
    v["FRAME_RATE"]="40";Save();LoadProfile();
    Assert(v["FRAME_RATE"]=="40"&&DynamicMemory&&v["TEXTURE_DETAIL"]=="default","laptop reload "+model);
    summary.Add("Laptop OK "+model);
   }
   slot=0;ResetSlot();Assert(Plan().EnvironmentVariables["LARP_KEPT_FLOOR_MB"]==null,"original");
   File.WriteAllLines(P("passed.txt"),summary);return;
  }
  {
   Assert(ActiveTranslation()=="off"&&!Installed("ar")&&!Installed("tr"),"empty");
   foreach(string id in Extra.Keys.Concat(new[]{"ar","tr"})){
    Write(P("net.txt"),id);
        Assert(GetLanguage(id,null),"install "+id);
    ChangeTranslation(id);ValidateLive(id);
    Assert(ActiveTranslation()==id,"activate "+id);
   }
   using(var held=File.Open(P(@"bin\winmm.dll"),FileMode.Open,FileAccess.Read,FileShare.Read)){
    bool refused=false;try{ChangeTranslation("ar");}catch(IOException){refused=true;}catch(UnauthorizedAccessException){refused=true;}
    Assert(refused&&ActiveTranslation()=="tr"&&File.Exists(P(@"bin\"+DataName)),"locked DLL rollback");
   }
   foreach(var key in new[]{"off","ar","tr","ar","off","tr"}){
    ChangeTranslation(key);ValidateLive(key);
    Assert(ActiveTranslation()==key,"switch "+key);
    Assert(Plan().EnvironmentVariables["JHX_AR_FONT"]==(key=="ar"?"1":"0"),"font");
    foreach(bool ui in new[]{false,true}){en=ui;page=14;Draw();UpdateLayout();}
   }
   foreach(var code in Extra.Keys){
    ChangeTranslation(code);ValidateLive(code);Assert(Plan().EnvironmentVariables["JHX_AR_FONT"]=="0","no arabic font");
    RemoveLanguage(code);Assert(!Installed(code)&&ActiveTranslation()=="off","removed "+code);
    summary.Add(code+" download, conversion, activation, removal OK");
   }
   ChangeTranslation("tr");
   Assert(!GetLanguage("tr",null)&&ActiveTranslation()=="tr","current online version");
   RemoveLanguage("ar");
   Assert(ActiveTranslation()=="tr"&&!Installed("ar"),"inactive remove");
   RemoveLanguage("tr");
   Assert(ActiveTranslation()=="off"&&!Installed("tr")&&!File.Exists(P(@"bin\winmm.dll")),"active remove");
   Assert(GetLanguage("ar",null),"reinstall ar");
   ChangeTranslation("ar");ValidateLive("ar");RemoveLanguage("ar");
   Assert(!Directory.Exists(P(@"bin\tr_yama"))&&!File.Exists(P(@"bin\winmm.dll")),"clean after reinstall");
   summary.Add("Online update check, reinstall and full Arabic removal passed");
   summary.Add("Live downloads, checksums, conversion, six switches, locked DLL rollback and both removals passed");
   en=false;page=0;
  }
  slot=0;
  Write(Profile,"console=series-s\r\nnightLighting=0\r\nlighting_quality=low\r\nglobal_illumination_quality=default\r\n");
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
   Assert(v["nightLighting"]==(NightPreset(slot,vram)?"1":"0"),"night preset");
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
  currentPoint=testB;Recent(new[]{testB,testA});page=13;Draw();WaitForLibrary();Assert(Points().Count(InBatch)==2&&chosen.dir==testB,"batch");
  for(int l=0;l<2;l++)for(int n=0;n<18;n++){
   en=l==1;hour=l;storyTab=n==16?1:0;page=n==17?14:n>=15?13:n==14?12:Math.Min(11,n);perfGroup=Math.Max(0,n-11);category=4;Draw();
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
  v["input"]="ps5";v["DS_BT_HAPTICS"]="1";v["DS_SPEAKER"]="both";
  var dual=Plan().EnvironmentVariables;
  Assert(dual["LARP_DS_BT_HAPTICS"]=="1"&&dual["LARP_DS_SPEAKER"]=="both","ps5 output");
  v["input"]="ps4";Assert(Plan().EnvironmentVariables["LARP_DS_SPEAKER"]=="0","ps4 speaker");
  v["DS_BT_HAPTICS"]="0";v["DS_SPEAKER"]="0";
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
   InvalidateLibrary();var network=Points().Where(OnlinePoint).ToArray();
   summary.Add("Online "+network.Length+" / "+network.Select(x=>x.name).Distinct().Count());
   if(errors.Length!=0)throw new Exception(string.Join(" / ",errors)+" "+network.Length);
   foreach(var p in network){Assert(ForSave(p)!=null&&Shot(ForSave(p))!=null,p.name);var replayCheck=Plan();PrepareReplay(p,replayCheck);}
   Assert(network.Length==available&&SyncOnline(i=>{},"unused").Length==0,"online count");
   en=false;gpu=priorGpu;vram=priorVram;dirty=false;page=13;storyTab=7;currentPoint=null;offset=0;Draw();WaitForLibrary();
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


