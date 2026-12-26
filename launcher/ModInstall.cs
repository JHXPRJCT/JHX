using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using IO=System.IO.Path;

partial class JHX {
 const string StoryFolder="story-runtime",StoryEngine=StoryFolder+@"\JHX.exe",CatalogState=@"data\mod-state\";
 class ModPack {
  public string id,mode,tag,url,hash;
  public long size;
  public Dictionary<string,string> files=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  public string state=>CatalogState+id+".txt";
  public string folder=>mode=="native"?"mods":StoryFolder;
  public string Rel(string file)=>folder+@"\"+file.Replace('/','\\');
  public string version=>File.Exists(P(state))?Read(P(state)).Split('\n')[0].Trim():"";
  public bool Managed=>File.Exists(P(state));
  public bool Manual=>!Managed&&files.Values.Any(f=>!Config(f)&&File.Exists(P(Rel(f))));
  public static bool Config(string f)=>f.EndsWith(".ini")||f.EndsWith(".toml")||f.StartsWith("scripts/.data/");
  public static ModPack Parse(string line){
   var p=line.Split('|');
   var e=new ModPack{id=p[0],mode=p[1],tag=p[2],url=p[3],size=long.Parse(p[4]),hash=p[5]};
   foreach(var item in p.Skip(6)){
    var pair=item.Split('>');
    if(pair.Length!=2||pair[1].Split('/').Any(s=>!Regex.IsMatch(s,@"\A[\w.-][\w. -]*\z")||s==".."||s=="."||s.EndsWith("."))||
       e.files.Values.Contains(pair[1],StringComparer.OrdinalIgnoreCase))throw new InvalidDataException(e.id);
    e.files.Add(pair[0],pair[1]);
   }
   return e;
  }
 }
 static readonly Lazy<Dictionary<string,ModPack>> ExtraCatalog=new Lazy<Dictionary<string,ModPack>>(()=>{
  using(var r=new StreamReader(typeof(JHX).Assembly.GetManifestResourceStream("modcatalog.tsv")))
   return r.ReadToEnd().Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries).Select(ModPack.Parse).ToDictionary(e=>e.id);
 });
 static ModPack ExtraBy(string id)=>ExtraCatalog.Value[id];
 static bool StoryModsEnabled()=>ExtraCatalog.Value.Values.Any(m=>m.mode=="addon"&&m.Managed);
 static void VerifyExtra(ModPack e,bool repair=false){
  Local(e.state);
  if(!e.Managed){
   if(e.Manual)throw new IOException("Elle kurulmuş dosyalar korundu / Manual files preserved.");
   return;
  }
  var lines=File.ReadAllLines(P(e.state));
  if(lines.Length!=e.files.Count+1||!Regex.IsMatch(lines[0],@"^v?[0-9][0-9A-Za-z.-]{1,39}\z"))throw new InvalidDataException(e.id);
  var seen=new HashSet<string>();
  foreach(string line in lines.Skip(1)){
   var parts=line.Split('|');
   if(parts.Length!=2||!e.files.Values.Contains(parts[0])||!seen.Add(parts[0]))throw new InvalidDataException(e.id);
   string file=e.Rel(parts[0]);Local(file);
   if(ModPack.Config(parts[0]))continue;
   if(!File.Exists(P(file))&&repair)continue;
   if(!File.Exists(P(file))||Digest(P(file))!=parts[1])throw new IOException("Değiştirilmiş mod dosyası / Modified mod file · "+parts[0]);
  }
 }
 static void UseStoryEngine(ProcessStartInfo plan){
  var env=plan.EnvironmentVariables;
  if(env["LARP_JHX_ONLINE"]=="1"||env["LARP_NO_MODS"]=="1"||!plan.Arguments.StartsWith("run ",StringComparison.Ordinal))throw new InvalidOperationException("JHX");
  var core=ExtraBy("core");if(!core.Managed)throw new IOException("Mod desteği eksik / Missing mod runtime");
  VerifyExtra(core);
  foreach(var e in ExtraCatalog.Value.Values.Where(x=>x.mode=="addon"&&x.Managed))VerifyExtra(e);
  // Keep the story plugin runtime beside an exact local copy of this build.
  // Normal bin, Online and shader preparation never receive its dependencies.
  string record=CatalogState+"engine.txt";Local(record);
  var known=Read(P(record)).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).ToList();
  foreach(string file in new[]{"JHX.exe","msvcp140.dll","SDL3.dll","vcruntime140.dll","vcruntime140_1.dll",@"D3D12\D3D12Core.dll",@"D3D12\d3d12SDKLayers.dll"}){
   string src=@"bin\"+file,dest=StoryFolder+@"\"+file;
   Local(src);Local(dest);var input=P(src);var target=P(dest);
   Directory.CreateDirectory(IO.GetDirectoryName(target));
   string expected=Digest(input);
   if(File.Exists(target)&&Digest(target)==expected)continue;
   if(File.Exists(target)&&!known.Contains(file+"|"+Digest(target)))throw new IOException("Manual file · "+file);
   string tmp=target+"-"+Stamp+".tmp";
   try{
    File.Copy(input,tmp);
    if(Digest(tmp)!=expected)throw new InvalidDataException(file);
    if(File.Exists(target))File.Replace(tmp,target,null);else File.Move(tmp,target);
    known.RemoveAll(x=>x.StartsWith(file+"|",StringComparison.Ordinal));known.Add(file+"|"+expected);Write(P(record),string.Join("\n",known));
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  plan.FileName=P(StoryEngine);
 }
 static ModPack LatestExtra(ModPack current){
  if(current.id=="world"){
   var r=Lookup<WorldRelease>("https://git.gtahub.st/api/v1/repos/WorldSmith/WorldSmithTrainerVI/releases/latest");
   if(r.tag_name==current.tag)return current;
   if(!Regex.IsMatch(r.tag_name??"",@"^v\d{4}\.\d{1,2}\.\d{1,2}(\.\d+)?\z")||r.prerelease||r.draft)throw new InvalidDataException("World");
   var a=r.assets.Single(x=>x.name=="worldsmith.dll");
   var url=current.url.Replace("/"+current.tag+"/","/"+r.tag_name+"/");
   var matches=Regex.Matches(r.body??"",@"worldsmith\.dll.{0,160}?([a-fA-F0-9]{64})",RegexOptions.Singleline);
   if(matches.Count!=1||a.browser_download_url!=url)throw new InvalidDataException("World SHA-256");
   return new ModPack{id=current.id,mode=current.mode,tag=r.tag_name,url=url,size=a.size,hash=matches[0].Groups[1].Value.ToUpperInvariant(),files=current.files};
  }
  var u=new Uri(current.url);var repo=u.Segments[1]+u.Segments[2];
  string api="https://api.github.com/repos/"+repo+"releases";
  bool preview=current.id=="contract"||current.id=="kerosene"||current.id=="mango";
  var release=preview?Lookup<MenuRelease[]>(api+"?per_page=5").First(x=>!x.draft):Lookup<MenuRelease>(api+"/latest");
  if(release.tag_name==current.tag)return current;
  string tag=release.tag_name;
  if(release.draft||(release.prerelease&&!preview)||!Regex.IsMatch(tag??"",@"^v?\d+(\.\d+){1,3}(-(beta|alpha)(\.\d+)*)?\z"))throw new InvalidDataException("Release");
  if(tag.StartsWith("v")!=current.tag.StartsWith("v"))throw new InvalidDataException("Release tag");
  string newer=tag.TrimStart('v'),older=current.tag.TrimStart('v');
  var next=new ModPack{id=current.id,mode=current.mode,tag=tag,url=current.url.Replace(older,newer)};
  var asset=release.assets.Single(a=>a.browser_download_url==next.url);
  if(!Regex.IsMatch(asset.digest??"",@"^sha256:[a-f0-9A-F]{64}\z"))throw new InvalidDataException("SHA-256");
  next.hash=asset.digest.Substring(7).ToUpperInvariant();next.size=asset.size;
  foreach(var p in current.files)next.files.Add(p.Key.Replace(older,newer),p.Value);
  return next;
 }
 class WorldRelease:MenuRelease {public string body{get;set;}}
 static string ExtraArchive(ModPack e,Action<int> progress){
  if(e.size<=0||e.size>128L*1024*1024||!Regex.IsMatch(e.hash,@"^[A-F0-9]{64}\z"))throw new InvalidDataException("SHA-256");
  // Retain original packages including their notices outside the runtime.
  string folder=IO.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JHX","ModPackages",e.id,e.tag);
#if TEST
  folder=P(@"packages\"+e.id+@"\"+e.tag);
#endif
  CheckParents(folder);Directory.CreateDirectory(folder);
  string target=IO.Combine(folder,IO.GetFileName(new Uri(e.url).LocalPath));
  if(File.Exists(target)){Plain(target);if(Digest(target)==e.hash)return target;throw new InvalidDataException("SHA-256 · "+target);}
  string tmp=target+"-"+Stamp+".part";
  try{
   using(var output=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Fetch(e.url,output,e.size,progress);
   if(new FileInfo(tmp).Length!=e.size||Digest(tmp)!=e.hash)throw new InvalidDataException("SHA-256");
   File.Move(tmp,target);return target;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void StageExtra(ModPack e,string file,string stage){
  if(new FileInfo(file).Length!=e.size||Digest(file)!=e.hash||e.files.Count==0)throw new InvalidDataException("SHA-256");
  if(e.id=="world")File.Copy(file,IO.Combine(stage,"worldsmith.dll"));
  else using(var z=ZipFile.OpenRead(file)){
   if(z.Entries.Count>2500)throw new InvalidDataException("ZIP");
   long total=0;
   foreach(var p in e.files){
    var entry=z.Entries.Single(x=>x.FullName.Replace((char)92,'/')==p.Key.Replace((char)92,'/'));
    if((total+=entry.Length)>320L*1024*1024)throw new InvalidDataException("ZIP");
    string dest=IO.Combine(stage,p.Value);
    Directory.CreateDirectory(IO.GetDirectoryName(dest));
    using(var input=entry.Open())using(var output=File.Open(dest,FileMode.CreateNew))CopyLimited(input,output,entry.Length);
   }
  }
  if(e.id=="core"){
   var iniFile=IO.Combine(stage,"vise.ini");
   if(!Regex.IsMatch(Read(iniFile),@"(?im)^\s*enable_overlay\s*="))File.AppendAllText(iniFile,"\r\nenable_overlay = true\r\n");
  }
  Write(IO.Combine(stage,"owner"),e.tag+"\n"+string.Join("\n",e.files.Values.Select(k=>k+"|"+Digest(IO.Combine(stage,k)))));
 }
 void ApplyExtra(ModPack e,string stage,bool remove){
  Idle();VerifyExtra(e,true);
  if(e.id=="core"&&!e.Managed&&Directory.Exists(P(StoryFolder))&&File.Exists(P(StoryEngine))&&!File.Exists(P(CatalogState+"engine.txt")))throw new IOException("Manual story runtime");
  if(remove&&!e.Managed)throw new InvalidOperationException(e.id);
  if(e.id=="kerosene"&&!remove){
   var keyFile=e.Rel("ViceHook.ini");Local(keyFile);
   if(!File.Exists(P(keyFile)))Write(P(keyFile),"[keys]\r\nreload_key=145\r\n");
  }
  if(e.id=="core"&&remove&&StoryModsEnabled())throw new IOException(T("Önce bu desteği kullanan modları kaldır.","Remove dependent mods first."));
  if(e.mode=="native"){
   var dll=e.files.Values.First(f=>f.EndsWith(".dll"));
   foreach(var d in new[]{P("mods"),P(@"bin\mods"),IO.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"larp","mods")}){
    if(File.Exists(IO.Combine(d,IO.ChangeExtension(dll,"asi")))||d!=P("mods")&&File.Exists(IO.Combine(d,dll)))
     throw new IOException(T("Başka bir mod kopyası bulundu. Dosyalar korundu.","Duplicate mod detected. Files preserved."));
   }
  }
  string backup=P(@"backups\"+e.id+"-"+Stamp);HsBackup(backup);Idle();
  var undo=new Stack<Action>();
  void Move(string a,string b){
   Directory.CreateDirectory(IO.GetDirectoryName(b));File.Move(a,b);undo.Push(()=>File.Move(b,a));
  }
  try{
   foreach(string key in e.files.Values.Concat(new[]{"owner"})){
    string rel=key=="owner"?e.state:e.Rel(key);Local(rel);var dest=P(rel);
    if(ModPack.Config(key)&&(remove||File.Exists(dest)))continue;
    if(File.Exists(dest))Move(dest,IO.Combine(backup,key));
    if(!remove)Move(IO.Combine(stage,key),dest);
   }
  }catch{while(undo.Count>0)undo.Pop()();throw;}
 }
 void InstallExtra(ModPack e,Action<int> progress){
  VerifyExtra(e,true);
  if(e.Managed&&e.version==e.tag&&e.files.Values.All(f=>File.Exists(P(e.Rel(f)))))return;
  if(e.Managed&&Version.TryParse(e.version.TrimStart('v').Split('-')[0],out var old)&&Version.TryParse(e.tag.TrimStart('v').Split('-')[0],out var next)&&old>next)throw new InvalidDataException("Downgrade");
  string file=ExtraArchive(e,progress),stage=P(".jhx-stage-"+Stamp);
  Directory.CreateDirectory(stage);
  try{
   StageExtra(e,file,stage);
   if(e.mode=="addon"&&!ExtraBy("core").Managed)InstallExtra(ExtraBy("core"),progress);
   if(e.mode=="addon")VerifyExtra(ExtraBy("core"));
   ApplyExtra(e,stage,false);
  }finally{if(Directory.Exists(stage)){Tree(stage);Directory.Delete(stage,true);}}
 }
}
