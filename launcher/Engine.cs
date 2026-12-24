using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading.Tasks;

partial class JHX {
 static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 static string P(string s){
  if(activeCache!=null&&UnderKey(s,"cache"))return activeCache+s.Substring(5);
  if(activeSaves!=null&&UnderKey(s,Saves))return activeSaves+s.Substring(Saves.Length);
  return Path.Combine(Root,s);
 }
 const string gameExe="game_scarlett_master.exe", ini=@"data\7952987A\settings.ini";
 string dir="",log="",gpu=""; bool en=false,dirty=false,busy=false; int slot=0,page=0;
 string T(string tr,string eng)=>en?eng:tr;
 Dictionary<string,string> v=new Dictionary<string,string>();
 static readonly Dictionary<string,string> defaults=new Dictionary<string,string>{
 {"restoreSize","none"},{"restoreMethod","none"},{"restoreScale","none"},{"dlcUltimate","0"},{"dlcVice","0"},{"nightLighting","0"},{"localShadowGuard","1"},
 {"RESOLUTION","1920x1080"},{"DISPLAY_MODE","borderless"},{"FRAME_RATE","30"},{"UPSCALER","dlss"},{"UPSCALER_SCALE","quality"},{"SHARPENING",InitialSharpness},{"REFLEX","boost"},{"TEXTURE_DETAIL","default"},{"FIRST_PERSON","off"},{"HUD_SCALE","default"},{"HUD_PLACEMENT","default"},{"EXPOSURE","default"},
 {"console","series-s"},{"budget","3500"},{"input","auto"},{"DS_TRIGGERS","1"},{"KEYBOARD_DRIVING","0"},{"AUDIO_LOCK","1"},{"AUDIO_PRIO","2"},{"ASYNC_DSP","1"},{"ASYNC_OPUS","1"},{"ALIAS_OVERLAP_LIMIT","1"},{"LPT_DYNAMIC_POP","0"},{"PRELOAD_THREADS","medium"},{"balance","0"},{"SKIP_INTRO","1"},{"MFG_UNLOCKER","0"},{"frame_generation","off"},{"frame_generator","default"},{"language","default"},{"lod_scale","default"},{"grass_lod","default"},{"motion_blur","default"},{"water_quality","default"},{"texture_quality","default"},{"reflection_quality","default"},{"directional_shadow_quality","default"},{"volumetrics_quality","default"},{"mirror_quality","default"}
 };
 const string InitialSharpness="0.3";
 string Profile=>P("JHX-"+(slot+1)+".ini");
 static string Read(string path)=>File.Exists(path)? File.ReadAllText(path).Trim():"";
 static void Write(string path,string value){
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   File.WriteAllText(tmp,value,new UTF8Encoding(false));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 void LoadProfile(){
   ResetSlot();
   foreach(var l in (((slot==5||slot==7)&&Read(P(slot==7?"JHX-laptop.hw":"JHX.hw"))!=Fingerprint)?"":Read(Profile)).Split('\n')){
    int i=l.IndexOf('=');if(i<=0)continue;
    var k=l.Substring(0,i);var x=l.Substring(i+1).Trim();
    if(v.ContainsKey(k)&&Regex.IsMatch(x,@"^[a-zA-Z0-9% ./+-]{1,36}$"))v[k]=x;
   }
   if(!Regex.IsMatch(v["budget"],"^(default|2000|2500|3000|3500|4000|5000|6000|7000|8000)$"))v["budget"]="3500";
   foreach(var a in options)if(!a[1].Split('|').Contains(v[a[0]]))v[a[0]]="default";
  ValidatePerf();
  if(!new[]{"dlss","fsr","off","xess"}.Contains(v["UPSCALER"]))v["UPSCALER"]=defaults["UPSCALER"];
  NormalizeFG(v["frame_generator"],v["frame_generation"]);
  if(!res.Split('|').Contains(v["RESOLUTION"]))v["RESOLUTION"]=defaults["RESOLUTION"];
  if(v["console"]!="series-x")v["console"]="series-s";
  if(v["localShadowGuard"]!="0")v["localShadowGuard"]="1";
  if(v["nightLighting"]!="0"&&v["nightLighting"]!="1")v["nightLighting"]=NightPreset(slot,vram)?"1":"0";
   dirty=false;
 }
 void Init(){
  LoadLocations();
  if(!File.Exists(P(ini))){Directory.CreateDirectory(Path.GetDirectoryName(P(ini)));using(var f=typeof(JHX).Assembly.GetManifestResourceStream("defaults.ini"))using(var o=File.Open(P(ini),FileMode.CreateNew))f.CopyTo(o);}
  foreach(var k in tuning.Keys)defaults[k]="default";
  ReadWarm();ReadOptions();Detect();dir=Read(P("game-dir.txt")).Trim('"');
  var meta=Read(P("JHX.cfg")).Split('|');SetUiMode(meta[0]);detailedHome=meta.Length>2&&meta[2]=="detail";
  slot=5;if(meta.Length>1)int.TryParse(meta[1],out slot);
  if(slot<0||slot>=Slots.Length)slot=0;
  if(slot==QualityS&&!CanUseDLSS)slot=5;
  LoadProfile();
 }
 void Meta()=>Write(P("JHX.cfg"),uiMode+"|"+slot+(detailedHome?"|detail":""));
 void Save(){
   if(slot==5||slot==7)Write(P(slot==7?"JHX-laptop.hw":"JHX.hw"),Fingerprint);Write(Profile,string.Join("\r\n",v.Select(x=>x.Key+"="+x.Value))+"\r\n");Meta();dirty=false;
 }
 void ApplyIni(bool preload=false){
   string path=P(ini);
   if(!File.Exists(path))throw new IOException(T("Ayar dosyası bulunamadı.","Missing settings.ini."));
   string s=File.ReadAllText(path);var old=s;
   foreach(var k in defaults.Keys.Where(k=>options.Any(a=>a[0]==k)||k=="language"||k=="frame_generator"||k=="frame_generation")){
     var re=new Regex(@"(?m)^[ \t]*"+Regex.Escape(k)+@"[ \t]*=[^;#\r\n]*?([ \t]*(?:[;#][^\r\n]*)?)(?=\r?$)");
     if(!re.IsMatch(s))throw new IOException("settings.ini: "+k);
     var value=k=="frame_generation"&&preload?"off":k=="frame_generator"&&(preload||StartupProvider&&v["frame_generation"]=="off")?"default":EffectiveQuality(k);
     s=re.Replace(s,m=>k+" = "+value+m.Groups[1].Value);
   }
   if(s!=old){Write(path+".bak",old);Write(path,s);}
 }
 // Keep the installed Intel runtime outside the package. A game-side file
 // must match the verified Intel build. No wildcard searches or PATH changes.
 string XeFolder(){
   var local=P(@"bin\xess");
   if(File.Exists(Path.Combine(local,"libxess.dll")))return local;
   if(File.Exists(P(@"bin\libxess.dll")))return P("bin");
   if(string.IsNullOrEmpty(dir)||!Path.IsPathRooted(dir))return null;
   var folder=Path.Combine(dir,"OptiScaler");var path=Path.Combine(folder,"libxess.dll");
   if(!File.Exists(path))return null;
   try{
    using(var sha=System.Security.Cryptography.SHA256.Create())
    using(var stream=File.OpenRead(path)){
     var digest=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
     return digest=="251659DD84A3E84DE67C886A4186E01F3ECA49B00641906FE38BB6B807E5D5B7"?folder:null;
    }
   }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
 }
 bool HasGame=>!string.IsNullOrWhiteSpace(dir)&&Path.IsPathRooted(dir)&&File.Exists(Path.Combine(dir,gameExe));
 bool Ready=>HasGame&&File.Exists(P(@"bin\JHX.exe"))&&File.Exists(P(ini))&&Directory.Exists(P(@"bin\shader-replace"));
 string ActiveEngine=>P(@"bin\JHX.exe");
 static bool EngineRunning(bool localOnly=false){
  foreach(var name in new[]{"JHX"})
   foreach(var proc in Process.GetProcessesByName(name)){
    using(proc){
     if(!localOnly)return true;
     try{if(string.Equals(proc.MainModule.FileName,P(@"bin\"+name+".exe"),StringComparison.OrdinalIgnoreCase))return true;}
     catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){return true;}
    }
   }
  return false;
 }
 ProcessStartInfo Plan(bool preload=false){
  var a=Choose(FreeMB(),Limited);
  string exe=ActiveEngine;
  string args="run \""+Path.Combine(dir,gameExe)+"\" --console "+v["console"]+" --execute";
  if(a.budget!="default")args+=" --stream-budget "+a.budget;
  var si=new ProcessStartInfo(exe,args){WorkingDirectory=Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  var env=si.EnvironmentVariables; env["JHX_UI_LANG"]=en?"en":"tr"; env["JHX_AR_FONT"]=ActiveTranslation()=="ar"?"1":"0";
  foreach(string k in env.Keys.Cast<string>().Where(s=>s.StartsWith("LARP_",StringComparison.OrdinalIgnoreCase)).ToList())env.Remove(k);
  Action<string,string> put=(k,x)=>env["LARP_"+k]=x;
  if(!preload){var ids=SelectedDlc();if(ids.Length!=0)put("OWNED",ids);}
  put("ROOT",Root.TrimEnd('\\'));put("GAME_DIR",dir);put("GAME_EXE",Path.Combine(dir,gameExe));
  put("CACHE_DIR",P("cache"));put("DATA_DIR",P("data"));put("LOG","info");
  if(activeSaves!=null&&!preload)put("JHX_SAVE_DIR",P(Saves));
  put("DLSS_PATH",P(@"bin\dlss"));put("FSR_PATH",P(@"bin\fsr"));put("SHADER_REPLACE",P(@"bin\shader-replace"));
  bool tk=v["input"]=="keys"&&!preload;
  put("CONTROLS",tk?"pad":v["input"]=="classic"||v["input"]=="keys"?"mnk":v["input"]=="auto"?"auto":"pad");
  put("PROMPTS",tk?"xbox":v["input"]=="classic"?"keys":v["input"].StartsWith("ps")?"playstation":v["input"]);
  foreach(var kv in v)if(char.IsUpper(kv.Key[0])&&kv.Value!="default")put(kv.Key,kv.Value);
  if(tk){put("JHX_TRUEKEYS","1");put("KEYBOARD_DRIVING","0");}
  if(v["input"]=="ps4"){put("DS_TRIGGERS","0");put("DS_HAPTICS","0");}
  env["JHX_GPU"]=gpu.Replace("NVIDIA GeForce ","").Replace("AMD Radeon ","").Replace(" Laptop GPU","M");
  try{string cpu=Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString",""));
   env["JHX_CPU"]=Regex.Replace(cpu,@"(Intel\(R\)|Core\(TM\)|AMD|\d+th Gen|CPU|Processor|@.*|\d+-Core)","").Trim();
  }catch{}
  env["JHX_MODE"]=(v["console"]=="series-s"?"S":"X")+" / "+v["RESOLUTION"]+" / "+v["UPSCALER"].ToUpperInvariant()+(v["UPSCALER"]=="off"?"":" "+v["UPSCALER_SCALE"]);
  bool fg=!preload&&v["frame_generation"]!="off"&&v["frame_generation"]!="default";
  if(fg&&NeedsCompat){
   put("MFG_UNLOCKER","1");put("MFG_UNLOCKER_DLL",P(CompatFile));
   put("STREAMLINE_DIR",P(@"bin\streamline"));
   if(v["frame_generator"]=="dlss")put("FG_BACKEND","streamline");
  }else if(!Modern||!fg||v["frame_generator"]=="anr"||v["frame_generator"]=="fsr"||v["frame_generator"]=="mvfg")put("MFG_UNLOCKER","0");
  if(preload)put("NO_MODS","1");
  if(preload)env.Remove("JHX_LIVE_FG");else env["JHX_LIVE_FG"]="1";
  Tune(si,a,preload);PerfPlan(si,preload);
  // XeSS stays optional. Leave the existing DLSS/FSR paths unchanged.
  if(v["UPSCALER"]=="xess"){
   string folder=XeFolder();
   if(folder==null)throw new IOException(T("Intel XeSS bulunamadı. bin/xess/libxess.dll gerekiyor.","Missing Intel XeSS runtime. Expected bin/xess/libxess.dll."));
   put("XESS_PATH",folder);
  }
  put("LPT_DYNAMIC_POP","0");return si;
 }
 static void Run(ProcessStartInfo info,string path,Action<string> observe=null){
  using(var w=new StreamWriter(path,false,new UTF8Encoding(false)))
  using(var p=new Process{StartInfo=info}){
    w.AutoFlush=true;bool lost=false,hung=false;
    var plan=info.EnvironmentVariables;
    w.WriteLine("JHX "+VersionLabel+" mode="+plan["JHX_MODE"]);
    DataReceivedEventHandler record=(s,e)=>{if(e.Data!=null)lock(w){if(SessionSignals.Lost(e.Data)){lost=true;hung|=SessionSignals.Hung(e.Data);}w.WriteLine(e.Data);observe?.Invoke(e.Data);}};
    p.OutputDataReceived+=record;p.ErrorDataReceived+=record;p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();
    uint code=unchecked((uint)p.ExitCode);
    hung|=code==0x887A0006u;
    if(lost||hung||code==0x887A0005u){
     bool tr=info.EnvironmentVariables["JHX_UI_LANG"]=="tr";
     string reason=hung?(tr?"GPU kilitlendi":"GPU hung"):(tr?"GPU aygıtı kaybedildi":"GPU device lost");
     string hint=info.EnvironmentVariables["LARP_D3D12_DRED"]=="1"?
      (tr?"Tanı açık. Günlüğü inceleyin.":"Diagnostics enabled. Review the log."):
      (tr?"Performans → Shader ve CPU bölümünden bir oturum için DRED kaydını açabilirsiniz.":"For one diagnostic run, enable DRED in Performance → Shaders and CPU.");
     throw new Exception(reason+(hung?" (0x887A0006)":" (0x887A0005)")+"\n"+Path.GetFileName(path)+"\n"+hint);
    }    if(p.ExitCode!=0)throw new Exception("0x"+p.ExitCode.ToString("X8")+"  ·  "+Path.GetFileName(path));
  }
 }
 void ReadBack(string key,string value){
  if(key=="rt_local_shadows"&&value=="default"&&GuardLocalShadows())return;
  if(LightKey(key)&&v["nightLighting"]=="1"&&value==EffectiveQuality(key))return;
  v[key]=value;
 }
 void ReadSessionSettings(){
  string generator=null,count=null;
  foreach(var line in File.ReadLines(P(ini))){
   int split=line.IndexOf('=');
   if(split<=0)continue;
   string key=line.Substring(0,split).Trim();
   string value=line.Substring(split+1).Split(';','#')[0].Trim();
   if(key=="frame_generation")count=value;
   else if(key=="frame_generator")generator=value;
   else{
    var a=options.FirstOrDefault(x=>x[0]==key);
    if(a!=null&&a[1].Split('|').Contains(value))ReadBack(key,value);
   }
  }
  // An off launch masks startup-only providers. Keep that preference dormant.
  if(v["frame_generation"]=="off"&&StartupProvider&&
     string.Equals(generator,"default",StringComparison.OrdinalIgnoreCase)&&
     (string.Equals(count,"off",StringComparison.OrdinalIgnoreCase)||string.Equals(count,"default",StringComparison.OrdinalIgnoreCase)))
   generator=v["frame_generator"];
  NormalizeFG(generator,count);
  if(v["UPSCALER"]=="off")v["frame_generation"]="off";
 }
 void Launch()=>StartSession(null);
 async void StartSession(PointSave point){
  if(busy)return;
  try{
   if(!HasGame){Browse();if(point==null||!HasGame)return;}
   if(!Ready)throw new IOException(T("JHX dosyaları eksik. Kurulum sekmesini kontrol et.","Missing JHX files. Check Setup."));

   if(EngineRunning(true))throw new Exception(T("Oyun zaten açık.","Game already running."));
   bool tightBudget;if(!CheckBudget(out tightBudget))return;
   CheckLocations();
   foreach(var s in new[]{"cache","data","logs","mods"})Directory.CreateDirectory(P(s));
   ValidateFG();var start=Plan();if(v["input"]=="keys")EnsureTrueKeys();Save();ApplyIni();if(tightBudget)TightSession(start);if(point!=null)PrepareReplay(point,start);else KeepHistory();log=P(@"logs\jhx-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".log");
   stats=new Counters();failed=false;busy=true;Draw();WindowState=System.Windows.WindowState.Minimized;
   var nr=StartNr();
   var source=point==null?Saves:start.EnvironmentVariables["LARP_DATA_DIR"].Substring(Root.Length).TrimStart((char)92)+@"\7952987A\saves";
   try{using(var watch=WatchStory(source)){await Task.Run(()=>Run(start,log,Observe));}}finally{StopNr(nr);KeepHistory(source);}
   if(point!=null)return;
   ReadSessionSettings();
   Save();
  }catch(Exception ex){WindowState=System.Windows.WindowState.Normal;Error(ex);}
  finally{InvalidateLibrary();if(busy){busy=false;WindowState=System.Windows.WindowState.Normal;Draw();Activate();}}
 }
}





