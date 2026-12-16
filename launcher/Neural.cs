using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
partial class JHX {
 const string NrDir=@"tools\JHX-NR", NrExe=NrDir+@"\Magpie.exe", NrCfg=NrDir+@"\config\v4e\config.json", NrState=NrDir+@"\jhx.release", NrSwitch=NrDir+@"\jhx.enabled";
 const string NrRepo="https://github.com/SAOG0721/Magpie/releases/", NrZip="Magpie-Experimental-x64.zip";
 string nrMessage="";
 static string[] NrInfo(){
  Local(NrState);Local(NrExe);Local(NrSwitch);
  var f=Read(P(NrState)).Split('|');
  return f.Length==3&&Regex.IsMatch(f[0],@"^v\d+\.\d+\.\d+-experimental\z")&&f.Skip(1).All(x=>Regex.IsMatch(x,"^[A-F0-9]{64}$"))?f:null;
 }
 static MenuRelease NrRelease(){
  var r=Lookup<MenuRelease[]>("https://api.github.com/repos/SAOG0721/Magpie/releases?per_page=10").First(x=>!x.draft&&Regex.IsMatch(x.tag_name??"", @"^v\d+\.\d+\.\d+-experimental\z")&&x.assets.Any(a=>a.name==NrZip));
  var asset=r.assets.Single(x=>x.name==NrZip);
  if(asset.browser_download_url!=NrRepo+"download/"+r.tag_name+"/"+NrZip||asset.size<=0||asset.size>1024L*1024*1024||!Regex.IsMatch(asset.digest??"","^sha256:[0-9a-fA-F]{64}$"))throw new InvalidDataException(NrZip);
  return r;
 }
 static void UnpackNr(string file,string dest,MenuRelease release){
  var asset=release.assets.Single(a=>a.name==NrZip);
  if(new FileInfo(file).Length!=asset.size||Digest(file)!=asset.digest.Substring(7).ToUpperInvariant())throw new InvalidDataException("SHA-256 / Magpie");
  const string prefix="Magpie-Experimental-x64/";
  long total=0;
  using(var z=ZipFile.OpenRead(file)){
   if(z.Entries.Count>15000)throw new InvalidDataException(NrZip);
   foreach(var e in z.Entries){
    if(e.FullName.EndsWith("/"))continue;
    if(!e.FullName.StartsWith(prefix,StringComparison.Ordinal)||(total+=e.Length)>3200000000L)throw new InvalidDataException(NrZip);
    string rel=e.FullName.Substring(prefix.Length);
    if(rel.Contains("\\")||rel.Contains(":")||rel.Split('/').Any(n=>n.Length==0||n.EndsWith(".")||n.EndsWith(" ")||Regex.IsMatch(n,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase)))throw new InvalidDataException(rel);
    var target=Path.Combine(dest,rel);
    Directory.CreateDirectory(Path.GetDirectoryName(target));
    using(var s=e.Open())using(var o=File.Open(target,FileMode.CreateNew))CopyLimited(s,o,e.Length);
   }
  }
  foreach(var name in new[]{@"effects\DLSSNR\DLSSNR_AI_Filter.hlsl","Magpie.exe","nvngx_dlssnr.dll"})
   if(!File.Exists(Path.Combine(dest,name)))throw new InvalidDataException(name);
  Write(Path.Combine(dest,"jhx.release"),release.tag_name+"|"+Digest(Path.Combine(dest,"Magpie.exe"))+"|"+Digest(Path.Combine(dest,"nvngx_dlssnr.dll")));
 }
 static void SwapNr(string stage){
  var prior=NrInfo();string dest=P(NrDir);Local("backups");
  if(Directory.Exists(dest)&&prior==null)throw new IOException(dest);
  string backup=P(@"backups\Magpie-"+Stamp);
  Directory.CreateDirectory(P("tools"));Directory.CreateDirectory(P("backups"));
  if(prior!=null){Tree(dest);Directory.Move(dest,backup);}
  try{if(stage!=null)Directory.Move(stage,dest);}
  catch{if(prior!=null)Directory.Move(backup,dest);throw;}
 }
 static string InstallNr(Action<int> progress){
  var release=NrRelease();var asset=release.assets.Single(a=>a.name==NrZip);
  var prior=NrInfo();
  if(prior!=null&&File.Exists(P(NrExe))&&File.Exists(P(NrDir+@"\nvngx_dlssnr.dll"))&&Digest(P(NrExe))==prior[1]&&Digest(P(NrDir+@"\nvngx_dlssnr.dll"))==prior[2]&&Version.Parse(prior[0].Split('-')[0].Substring(1))>=Version.Parse(release.tag_name.Split('-')[0].Substring(1))&&File.Exists(P(NrExe)))return prior[0];
  var dir=P(".jhx-nr-"+Stamp);Directory.CreateDirectory(dir);
  try{
   var file=Path.Combine(dir,NrZip);var stage=Path.Combine(dir,"install");
   using(var output=File.Open(file,FileMode.CreateNew))Fetch(asset.browser_download_url,output,asset.size,progress);
   UnpackNr(file,stage,release);if(prior!=null&&Read(P(NrSwitch))=="1")Write(Path.Combine(stage,"jhx.enabled"),"1");SwapNr(stage);return release.tag_name;
  }finally{if(Directory.Exists(dir)){Tree(dir);Directory.Delete(dir,true);}}
 }
 void NrConfig(){
  Local(NrCfg);Directory.CreateDirectory(Path.GetDirectoryName(P(NrCfg)));
  var preset=new {name="JHX NR",effects=new[]{new {name=@"DLSSNR\DLSSNR_AI_Filter",scalingType=0,scale=new{x=1,y=1},
   parameters=new {__dlssnrModeVersion=4,modelPreset=0,multiPass=1,enableInputResolutionScaling=1,resolutionControl=1,inputResolutionPercent=vram<5500?50:Legacy?60:75,processingMode=1,sparseUpdateInterval=vram<5500?4:Legacy?3:2,residualTransfer=0,opticalFlowMethod=0,antiFlicker=0,residualMultiplier=0.8}}}};
  var config=new {alwaysRunAsAdmin=false,adminStartupDefaultsVersion=1,adminAutoStartDefaultsVersion=1,autoCheckForUpdates=false,showNotifyIcon=true,experimentalDlssnrSettingsVersion=2,
    scalingModes=new[]{preset},profiles=new object[]{new{scalingMode=-1},new{name="JHX",packaged=false,pathRule=P(@"bin\JHX.exe"),classNameRule="larp",allowScalingMaximized=true,autoScale=1,scalingMode=0}}};
  Write(P(NrCfg),new JavaScriptSerializer().Serialize(config));
 }
 Process StartNr(){
  if(!Modern&&!Legacy)return null;
  var state=NrInfo();if(state==null||Read(P(NrSwitch))!="1")return null;
  if(Process.GetProcessesByName("Magpie").Length>0)throw new IOException(T("Açık Magpie oturumunu kapat veya JHX NR’yi devre dışı bırak.","Close Magpie or disable JHX NR."));
  Local(NrDir+@"\nvngx_dlssnr.dll");
  if(Digest(P(NrExe))!=state[1]||Digest(P(NrDir+@"\nvngx_dlssnr.dll"))!=state[2])throw new InvalidDataException("Magpie / SHA-256");
  NrConfig();
  return Process.Start(new ProcessStartInfo(P(NrExe),"-t"){WorkingDirectory=P(NrDir),UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden});
 }
 static void StopNr(Process p){
  if(p==null)return;
  using(p){try{if(!p.HasExited&&(!p.CloseMainWindow()||!p.WaitForExit(1500))&&!p.HasExited)p.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
 }
 async void ManageNr(string action){
  try{
   Idle();if(Process.GetProcessesByName("Magpie").Length>0)throw new IOException(T("Önce Magpie’yi kapat.","Close Magpie first."));
   IsEnabled=false;status.Text=T("İşleniyor…","Working…");
   if(action=="remove"){SwapNr(null);nrMessage=T("Kaldırıldı. Önceki sürüm yedeklerde.","Removed. Previous version in backups.");}
   else{
    IProgress<int> progress=new Progress<int>(n=>{if(!IsEnabled)status.Text="Magpie    "+n+"%";});
    var version=await Task.Run(()=>InstallNr(progress.Report));
    nrMessage=version+T("  ·  Kurulu","  ·  Installed");
   }
  }catch(Exception e){IsEnabled=true;Error(e);}
  finally{IsEnabled=true;Draw();}
 }
 void NeuralCard(){
  var state=NrInfo();bool supported=Legacy||Modern,enabled=state!=null&&Read(P(NrSwitch))=="1";
  var actions=Line();
  if(state!=null){
   var toggle=Btn(enabled?T("Devre dışı bırak","Disable"):T("Etkinleştir","Enable"),()=>{Idle();Write(P(NrSwitch),enabled?"0":"1");Draw();},violet,bg);
   toggle.IsEnabled=supported||enabled;actions.Children.Add(toggle);
  }
  var get=Btn(state==null?T("İndir  ·  610 MB","Download  ·  610 MB"):T("Güncelle","Update"),()=>ManageNr("get"),state==null?violet:"#2B2C3D",state==null?bg:ink);
  get.IsEnabled=supported;actions.Children.Add(get);
  if(state!=null)actions.Children.Add(Btn(T("Kaldır","Uninstall"),()=>ManageNr("remove"),"#412936","#FFBAD0"));
  actions.Children.Add(Btn(T("Sürüm notları","Release notes"),()=>Process.Start(new ProcessStartInfo(NrRepo){UseShellExecute=true})));
  foreach(System.Windows.FrameworkElement el in actions.Children)el.Margin=M(0,0,8,0);
  var title=Row(Txt("DLSS NR  ·  Magpie Experimental",20,ink,true),Txt(!supported?T("RTX gerekli","RTX required"):enabled?T("Seçili","Selected"):T("Kapalı","Off"),14,enabled?mint:sub,true));
  var label=Txt("Magpie Experimental  "+(state==null?"":state[0])+"   /   RTX 20–50   ·   "+T("Harici pencere efekti","External window effect"),13,sub);label.Margin=M(0,4,0,14);
  Add(Box(Stack(title,label,actions),card,18));
  Note(T("DLSS 5 adıyla sunulan harici filtre. İndirdikten sonra Etkinleştir’e bas. Oyunla başlar, JHX penceresini işler. Tek geçiş, seyrek güncelleme. FPS düşebilir ve VRAM kullanımı artabilir. 4 GB’ta kapalı önerilir.","External filter previously labeled DLSS 5. Select Enable after download. Starts with the game and processes the JHX window. Single pass with spaced updates. May lower FPS and use more VRAM. Leave off at 4 GB."));
  if(nrMessage!="")Note(nrMessage);
 }
}
