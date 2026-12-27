using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows;
using Paths=System.IO.Path;

partial class JHX {
 const string RepoId="JHXPRJCT/JHX", LauncherFile="JHXlauncher.exe";
 const string ReleaseApi="https://api.github.com/repos/"+RepoId+"/releases/latest";
 static readonly string[] ShadowPrograms={"002e93a6cc2aa355","07c93bfb77fecebb","0e64f14fae060d04","96ccb14ef981fd85","b1eb5db361c10621","c07823591d4c66c0","dbdbf36298727135","2561af9577c47289"};
 static readonly string[] ShaderFiles=ShadowPrograms.SelectMany(id=>new[]{@"bin\shader-replace\",@"bin\shader-replace\heap-2097152\"}.Select(folder=>folder+id+".compute.dxil")).ToArray();
 static readonly string[] UpdateFiles=ShaderFiles.Concat(new[]{@"bin\JHX.exe",@"support\JHX-Text.dll",LauncherFile}).ToArray();
 static Version InstalledVersion=>typeof(JHX).Assembly.GetName().Version;
 static string VersionLabel=>InstalledVersion.ToString(InstalledVersion.Revision>0?4:3);
 static Version TagVersion(string tag){
  if(!Regex.IsMatch(tag??"",@"^v[0-9]{1,5}(?:\.[0-9]{1,5}){1,3}\z"))throw new InvalidDataException("GitHub version");
  var v=Version.Parse(tag.Substring(1));return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
 }
 static MenuAsset SelectUpdate(MenuRelease release,Version current){
  if(release==null||release.draft||release.prerelease)throw new InvalidDataException("GitHub release");
  if(TagVersion(release.tag_name)<=current)return null;
  string name="JHX-"+release.tag_name+"-Update.zip";
  var asset=release.assets?.SingleOrDefault(x=>x.name==name);
  if(asset==null||asset.browser_download_url!="https://github.com/"+RepoId+"/releases/download/"+release.tag_name+"/"+name||
    asset.size<1||asset.size>512L*1024*1024||!Regex.IsMatch(asset.digest??"",@"^sha256:[a-fA-F0-9]{64}\z"))
    throw new InvalidDataException("GitHub / "+name+" / SHA-256");
  return asset;
 }
 static void CheckPackage(string zip,MenuAsset a){
  if(new FileInfo(zip).Length!=a.size||!String.Equals(Digest(zip),a.digest.Substring(7),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("JHX SHA-256");
 }
 static void ExtractUpdate(string zip,string folder,Version expected){
  var found=new HashSet<string>();
  using(var z=ZipFile.OpenRead(zip)){
   if(z.Entries.Count>32)throw new InvalidDataException("ZIP");
   foreach(var e in z.Entries){
    if(e.FullName=="LICENSE.txt"||e.FullName=="JHX/"||e.FullName=="JHX/bin/"||e.FullName=="JHX/support/")continue;
    var name=e.FullName=="JHX/"+ReleaseExe(expected)?LauncherFile:UpdateFiles.SingleOrDefault(x=>"JHX/"+x.Replace('\\','/')==e.FullName);
    if(name==null||!found.Add(name)||e.Length<=0||e.Length>256L*1024*1024)throw new InvalidDataException("Unsupported update file / "+e.FullName);
    string target=Paths.Combine(folder,name);
    Directory.CreateDirectory(Paths.GetDirectoryName(target));
    using(var input=e.Open())using(var output=File.Open(target,FileMode.CreateNew))CopyLimited(input,output,e.Length);
   }
  }
  if(ShaderFiles.Any(found.Contains)&&(!ShaderFiles.All(found.Contains)||!found.Contains(@"bin\JHX.exe")))throw new InvalidDataException("Incomplete shader set");
  if(!found.Contains(LauncherFile)||AssemblyName.GetAssemblyName(Paths.Combine(folder,LauncherFile)).Version!=expected)
    throw new InvalidDataException("JHXlauncher / version");
 }
 static string ReleaseExe(Version v)=>LauncherFile;
 // A ZIP may still use the legacy name for older clients. Keep the current
 // filename until the staged payload is validated, then rename before launch.
 static void InstallVersion(string root,string stage,string backup,string current,Version next,Action<string> launch){
  string updated=Paths.Combine(root,ReleaseExe(next));
  if(String.Equals(current,updated,StringComparison.OrdinalIgnoreCase)){
   ReplaceRuntime(root,stage,backup,()=>launch(current),LauncherFile);return;
  }
  if(File.Exists(updated)||Directory.Exists(updated))throw new IOException(updated);
  ReplaceRuntime(root,stage,backup,()=>{
   File.Move(current,updated);
   try{launch(updated);}catch{File.Move(updated,current);throw;}
  },Paths.GetFileName(current));
 }
 // Only replace existing runtime files. Keep the previous set on the same volume.
 static void ReplaceRuntime(string root,string stage,string backup,Action launch,string currentLauncher=LauncherFile){
  string Live(string name)=>Paths.Combine(root,name==LauncherFile?currentLauncher:name);
  var done=new Stack<string>();
  Plain(root);Tree(stage);
  foreach(var name in UpdateFiles){
   if(!File.Exists(Paths.Combine(stage,name)))continue;
   var dest=Live(name);for(var dir=Paths.GetDirectoryName(dest);dir!=null&&!String.Equals(dir,root.TrimEnd((char)92),StringComparison.OrdinalIgnoreCase);dir=Paths.GetDirectoryName(dir))Plain(dir);
   Plain(dest);
   Directory.CreateDirectory(Paths.GetDirectoryName(Paths.Combine(backup,name)));
  }
  try{
   foreach(var name in UpdateFiles){
    var src=Paths.Combine(stage,name);
    if(!File.Exists(src))continue;
    File.Replace(src,Live(name),Paths.Combine(backup,name));
    done.Push(name);
   }
   launch();
  }catch(Exception failure){
   var errors=new List<Exception>{failure};
   foreach(var name in done)try{File.Replace(Paths.Combine(backup,name),Live(name),null);}catch(Exception err){errors.Add(err);}
   if(errors.Count>1)throw new AggregateException(backup,errors);
   throw;
  }
 }
 const string FolderPattern=@"^\.jhx-update-[a-f0-9]{32}\z";
 static int InstallPending(string[] args){
  var here=new DirectoryInfo(Root);
  if(args.Length!=3||!Regex.IsMatch(here.Name,FolderPattern))throw new InvalidDataException("JHX update");
  string root=here.Parent.FullName;
  Plain(root);Plain(Root);
  if(Read(Paths.Combine(root,"JHX.id"))!="JHX-BUILD-1")throw new InvalidDataException("JHX.id");
  try{using(var owner=Process.GetProcessById(int.Parse(args[1])))if(!owner.WaitForExit(60000))throw new TimeoutException("JHXlauncher");}
  catch(ArgumentException){}
  // Recheck the release independently before accepting the staged archive.
  var release=Lookup<MenuRelease>(ReleaseApi);
  var asset=SelectUpdate(release,InstalledVersion);
  if(asset==null||release.tag_name!=args[2])throw new InvalidDataException("GitHub release changed");
  using(var mutex=new Mutex(false,@"Local\JHXlauncher-JHX")){
   try{if(!mutex.WaitOne(3000))throw new IOException("JHXlauncher");}catch(AbandonedMutexException){}
   bool locked=true;
   try{
    if(EngineRunning())throw new IOException("JHX is running");
    var exe=Paths.Combine(root,ReleaseExe(InstalledVersion));
    if(!File.Exists(exe))exe=Paths.Combine(root,LauncherFile);
    Plain(exe);
    if(Digest(exe)!=Digest(P("apply.exe")))throw new InvalidDataException("JHX changed");
    var zip=P("update.zip");Plain(zip);
    string stage=P("files"),backups=Paths.Combine(root,"backups");
    if(Directory.Exists(stage))throw new IOException(stage);
    Directory.CreateDirectory(backups);Plain(backups);
    string backup=Paths.Combine(backups,"JHX-"+Stamp);
    using(var hold=File.Open(zip,FileMode.Open,FileAccess.Read,FileShare.Read)){
     CheckPackage(zip,asset);
     ExtractUpdate(zip,stage,TagVersion(release.tag_name));
    }
    var next=TagVersion(release.tag_name);
    InstallVersion(root,stage,backup,exe,next,updated=>{
     mutex.ReleaseMutex();locked=false;
     Process.Start(new ProcessStartInfo(updated,"--jhx-clean "+here.Name){UseShellExecute=false,WorkingDirectory=root});
    });
    RenameDesktopLink(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),exe,next);
    return 0;
   }finally{if(locked)mutex.ReleaseMutex();}
  }
 }
 static void CleanPending(string[] args){
  if(args.Length!=2||args[0]!="--jhx-clean"||!Regex.IsMatch(args[1],FolderPattern))return;
  Task.Run(()=>{for(int i=0;i<20;i++)try{
   Thread.Sleep(250);Local(args[1]);var dir=P(args[1]);if(!Directory.Exists(dir))return;
   foreach(var name in new[]{"apply.exe","update.zip"})File.Delete(Paths.Combine(dir,name));
   foreach(var path in new[]{@"files\bin\shader-replace\heap-2097152",@"files\bin\shader-replace",@"files\bin",@"files\support","files",""}){var d=Paths.Combine(dir,path);if(Directory.Exists(d))Directory.Delete(d);}
   return;
  }catch(IOException){}catch(UnauthorizedAccessException){}});
 }
 bool closingForUpdate;
 System.Windows.Controls.Button upgrade;
 string newerTag;
 bool polling;
 int noticeSequence;
 readonly System.Windows.Threading.DispatcherTimer releaseClock=new System.Windows.Threading.DispatcherTimer();
 void PaintRelease(){
  SyncBell();if(upgrade==null)return;
  upgrade.Content=newerTag==null?T("GitHub’dan güncelle","Update from GitHub"):T("Yeni sürüm var · ","Update available · ")+newerTag;
  upgrade.ToolTip=newerTag==null?null:T("Güncellemeyi indir","Download update");
  upgrade.Background=C(newerTag==null?"#392C50":"#146452");
 }
 void StartReleaseWatch(){
  if(releaseClock.IsEnabled)return;
  releaseClock.Interval=TimeSpan.FromMinutes(30);
  releaseClock.Tick+=(s,e)=>PollRelease();
  Closed+=(s,e)=>releaseClock.Stop();
  releaseClock.Start();PollRelease();
 }
 static string AvailableTag(MenuRelease release,Version current){
  if(release==null||release.draft||release.prerelease)return null;
  return SelectUpdate(release,current)==null?null:release.tag_name;
 }
 async void PollRelease(){
  if(polling||busy||!IsEnabled||closingForUpdate)return;
  polling=true;int request=++noticeSequence;
  try{
   var tag=await Task.Run(()=>AvailableTag(Lookup<MenuRelease>(ReleaseApi),InstalledVersion));
   if(request!=noticeSequence||!releaseClock.IsEnabled)return;
   bool fresh=tag!=null&&tag!=newerTag;newerTag=tag;PaintRelease();if(fresh&&!busy)Toast(NoticeText);
  }catch(Exception){/* Offline or not yet published. Retry on the next tick. */}
  finally{polling=false;}
 }
 async void CheckRelease(){
  if(!IsEnabled||busy)return;
  ++noticeSequence;
  string folder=null;
  try{
   Idle();IsEnabled=false;status.Text=T("GitHub kontrol ediliyor…","Checking GitHub…");
   var release=await Task.Run(()=>Lookup<MenuRelease>(ReleaseApi));
   var asset=SelectUpdate(release,InstalledVersion);
   newerTag=asset==null?null:release.tag_name;PaintRelease();
   if(asset==null){status.Text=T("En güncel sürüm kurulu","Up to date")+"  ·  "+VersionLabel;return;}
   if(!Confirm()){Update();return;}
   string id=".jhx-update-"+Guid.NewGuid().ToString("N");Local(id);folder=P(id);Directory.CreateDirectory(folder);
   string zip=Paths.Combine(folder,"update.zip"),worker=Paths.Combine(folder,"apply.exe");
   IProgress<int> progress=new Progress<int>(n=>{if(!IsEnabled)status.Text=release.tag_name+"  ·  "+n+"%";});
   await Task.Run(()=>{
    using(var output=File.Open(zip,FileMode.CreateNew))Fetch(asset.browser_download_url,output,asset.size,progress.Report);
    CheckPackage(zip,asset);
    File.Copy(typeof(JHX).Assembly.Location,worker);
   });
   Idle();
   if(!Ask(release.tag_name+T(" hazır. Launcher kapatılıp güncellenecek ve otomatik açılacak. Şimdi kurulsun mu?"," is ready. Close, install and reopen the launcher now?"))){Update();return;}
   string arguments="--jhx-install "+Process.GetCurrentProcess().Id+" "+release.tag_name;
   Process.Start(new ProcessStartInfo(worker,arguments){WorkingDirectory=folder,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden});
   closingForUpdate=true;IsEnabled=true;Close();
  }catch(Exception err){IsEnabled=true;Update();Error(err);}
  finally{
   if(!closingForUpdate){IsEnabled=true;if(folder!=null)try{Tree(folder);Directory.Delete(folder,true);}catch{}}
  }
 }
}
