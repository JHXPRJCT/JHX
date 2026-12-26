using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using IOPath=System.IO.Path;

partial class JHX {
 const string HsSite="https://git.gtahub.st/seven/homestead";
 const string HsApi="https://git.gtahub.st/api/v1/repos/seven/homestead/releases/latest";
 const string HsDll="homestead.dll",HsDir="Homestead",HsManifest="Homestead/MANIFEST.txt",HsOwner="JHX-Homestead.txt";
 const string HsTag=@"^v[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z";
 const string HsHash=@"^[A-Fa-f0-9]{64}\z";
 static string HsMod(string name)=>P(@"mods\"+name.Replace('/','\\'));
 string hsMessage="";
 static bool HsSame(string a,string b)=>String.Equals(a,b,StringComparison.OrdinalIgnoreCase);
 static MenuAsset HsAsset(MenuRelease release,bool sums=false){
  if(release==null||release.draft||release.prerelease||!Regex.IsMatch(release.tag_name??"",HsTag))
   throw new InvalidDataException("Homestead / release");
  string tag=release.tag_name,name=sums?"SHA256SUMS.txt":"Homestead-"+tag.Substring(1)+".zip";
  var asset=release.assets?.SingleOrDefault(x=>x!=null&&x.name==name);
  if(asset==null||asset.browser_download_url!=HsSite+"/releases/download/"+tag+"/"+name||
      asset.size<=0||asset.size>(sums?65536:384L*1024*1024))throw new InvalidDataException("Homestead / "+name);
  return asset;
 }
 static string HsChecksum(MenuRelease release,string sums){
  var zip=HsAsset(release);
  var found=Regex.Matches(sums,@"(?m)^([a-fA-F0-9]{64})[ \t]+\*?"+Regex.Escape(zip.name)+@"[ \t]*\r?$");
  if(found.Count!=1)throw new InvalidDataException("Homestead / SHA256SUMS.txt");
  string expected=found[0].Groups[1].Value;
  if((release.tag_name=="v0.3.1"&&!HsSame(expected,"ba7f86cdfca5385c19dc78e04f6e791259752b46dbecc1063981bf7abc3e2734"))||
     (!String.IsNullOrEmpty(zip.digest)&&!HsSame("sha256:"+expected,zip.digest)))
   throw new InvalidDataException("Homestead / SHA-256");
  return expected;
 }
 static bool HsPath(string key){
  if(key==HsDll)return true;
  if(key.Length>165||!key.StartsWith("Homestead/",StringComparison.Ordinal)||
     !Regex.IsMatch(key,@"\.(tsv|png|jpg|jpeg|md|txt)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))return false;
  return key.Split('/').All(p=>Regex.IsMatch(p,@"^[A-Za-z0-9_-][A-Za-z0-9._-]*\z")&&!p.EndsWith(".")&&
   !Regex.IsMatch(p,@"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
 }
 static Dictionary<string,string> HsInventory(string folder,string tag,bool verify){
  string manifest=IOPath.Combine(folder,HsManifest);
  var entries=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  if(!File.Exists(manifest)||new FileInfo(manifest).Length>4*1024*1024)throw new InvalidDataException("Homestead / MANIFEST.txt");
  using(var reader=File.OpenText(manifest)){
   if(!(reader.ReadLine()??"").StartsWith("Homestead "+tag.Substring(1)+" | ",StringComparison.Ordinal))
    throw new InvalidDataException("Homestead / version");
   string line;
   while((line=reader.ReadLine())!=null){
    var fields=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
    long size;
    if(fields.Length!=3||!Regex.IsMatch(fields[0],HsHash)||!long.TryParse(fields[1],out size)||size<0||
       !HsPath(fields[2])||HsSame(fields[2],HsManifest)||entries.ContainsKey(fields[2]))throw new InvalidDataException("Homestead / manifest");
    entries.Add(fields[2],fields[0]);
    if(verify){
     string file=IOPath.Combine(folder,fields[2]);
     if(!File.Exists(file)||new FileInfo(file).Length!=size||!HsSame(Digest(file),fields[0]))
      throw new InvalidDataException("Homestead / "+fields[2]);
    }
   }
  }
  foreach(string key in new[]{HsDll,"Homestead/natives.tsv","Homestead/listings.tsv","Homestead/CREDITS.md","Homestead/THIRD-PARTY.txt"})
   if(!entries.ContainsKey(key))throw new InvalidDataException("Homestead / "+key);
  entries.Add(HsManifest,Digest(manifest));
  return entries;
 }
 static void HsStage(string path,string stage,MenuRelease release,string checksum){
  var package=HsAsset(release);
  if(new FileInfo(path).Length!=package.size||!HsSame(Digest(path),checksum))throw new InvalidDataException("Homestead / SHA-256");
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
  using(var zip=ZipFile.OpenRead(path)){
   if(zip.Entries.Count>20000)throw new InvalidDataException("Homestead / ZIP");
   foreach(var e in zip.Entries){
    string key=e.FullName;
    if(key.EndsWith("/")&&e.Length==0)continue;
    if(!HsPath(key)||!names.Add(key)||e.Length>128L*1024*1024||(total+=e.Length)>768L*1024*1024)
     throw new InvalidDataException("Homestead / ZIP path or size");
    string file=IOPath.Combine(stage,key);
    Directory.CreateDirectory(IOPath.GetDirectoryName(file));
    using(var input=e.Open())using(var output=File.Open(file,FileMode.CreateNew))CopyLimited(input,output,e.Length);
   }
  }
  var files=HsInventory(stage,release.tag_name,true);
  if(!names.SetEquals(files.Keys))throw new InvalidDataException("Homestead / unexpected ZIP files");
  Write(IOPath.Combine(stage,HsOwner),release.tag_name+"|"+files[HsDll]+"|"+files[HsManifest]);
 }
 static string[] HsInfo(){
  foreach(string n in new[]{HsOwner,HsDir,HsDll,HsManifest})Local(@"mods\"+n.Replace('/','\\'));
  string marker=HsMod(HsOwner);
  if(!File.Exists(marker)||new FileInfo(marker).Length>200)return null;
  var parts=Read(marker).Split('|');
  return parts.Length==3&&Regex.IsMatch(parts[0],HsTag)&&Regex.IsMatch(parts[1],HsHash)&&Regex.IsMatch(parts[2],HsHash)?parts:null;
 }
 string[] HsCheck(){
  Idle();var info=HsInfo();
  var shared=IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"larp","mods");
  if(new[]{HsMod("HomesteadStart.dll"),P(@"bin\mods\homestead.dll"),IOPath.Combine(shared,HsDll)}.Any(File.Exists)||
    (info==null&&(File.Exists(HsMod(HsDll))||File.Exists(HsMod(HsOwner))||File.Exists(HsMod(HsManifest))))||
    (info!=null&&(!File.Exists(HsMod(HsManifest))||!HsSame(info[2],Digest(HsMod(HsManifest)))||
      File.Exists(HsMod(HsDll))&&!HsSame(info[1],Digest(HsMod(HsDll))))))
   throw new IOException(T("Elle kurulmuş, değiştirilmiş veya ikinci bir Homestead bulundu. Dosyalar korundu.","Manual, modified or duplicate Homestead detected. Files left untouched."));
  return info;
 }
 static void HsBackup(string backup){
  Local(Saves);Local("data");Local("backups");
  var saves=P(Saves);
  if(activeSaves!=null&&!Directory.Exists(saves))throw new DirectoryNotFoundException(saves);
  if(Directory.Exists(saves))Tree(saves);
  Directory.CreateDirectory(backup);
  // LARP_DATA_DIR holds mod records even when game slots use a custom path.
  var sources=new List<string>();
  if(Directory.Exists(saves))sources.AddRange(Directory.GetFiles(saves,"*",SearchOption.AllDirectories));
  if(Directory.Exists(P("data")))sources.AddRange(Directory.GetFiles(P("data"),"homestead-*"));
  if(sources.Count==0)return;
  using(var zip=ZipFile.Open(IOPath.Combine(backup,"records.zip"),ZipArchiveMode.Create)){
   foreach(string file in sources){
    Plain(file);
    string key=UnderKey(file,saves)?"saves/"+file.Substring(saves.Length+1).Replace('\\','/'):"data/"+IOPath.GetFileName(file);
    zip.CreateEntryFromFile(file,key,CompressionLevel.Fastest);
   }
  }
 }
 void HsApply(string stage,string prior,bool remove){
  var info=HsCheck();
  if(info?[0]!=prior||(remove&&info==null))throw new IOException("Homestead / installation changed");
  string live=HsMod(HsDir),next=IOPath.Combine(stage,HsDir),backup=P(@"backups\Homestead-"+Stamp);
  if(Directory.Exists(live)){
   Tree(live);
   var old=info==null?new Dictionary<string,string>():HsInventory(P("mods"),prior,false);
   foreach(string file in Directory.EnumerateFiles(live,"*",SearchOption.AllDirectories)){
    string rel=file.Substring(live.Length+1);
    if(old.ContainsKey(HsDir+"/"+rel.Replace('\\','/')))continue;
    // Keep unlisted home packs, photographs, settings and fallback records.
    string dest=IOPath.Combine(next,rel);
    Directory.CreateDirectory(IOPath.GetDirectoryName(dest));File.Copy(file,dest,false);
   }
  }
  HsBackup(backup);
  Idle();Directory.CreateDirectory(P("mods"));
  var undo=new Stack<Action>();
  void MoveItem(string from,string to,bool folder=false){
   if(folder){Directory.Move(from,to);undo.Push(()=>Directory.Move(to,from));}
   else{File.Move(from,to);undo.Push(()=>File.Move(to,from));}
  }
  try{
   foreach(string key in new[]{HsDll,HsOwner})if(File.Exists(HsMod(key)))MoveItem(HsMod(key),IOPath.Combine(backup,key));
   if(Directory.Exists(live))MoveItem(live,IOPath.Combine(backup,HsDir),true);
   if(Directory.Exists(next))MoveItem(next,live,true);
   if(!remove)foreach(string key in new[]{HsOwner,HsDll})MoveItem(IOPath.Combine(stage,key),HsMod(key));
  }catch{
   while(undo.Count>0)undo.Pop()();
   throw;
  }
 }
 bool HsInstall(MenuRelease release,Action<int> progress){
  var pkg=HsAsset(release);var sums=HsAsset(release,true);
  var info=HsCheck();
  if(info!=null){
   int cmp=Version.Parse(info[0].Substring(1)).CompareTo(Version.Parse(release.tag_name.Substring(1)));
   if(cmp>0)throw new IOException(T("Daha eski sürüme dönülmedi.","Downgrade blocked."));
   if(cmp==0&&File.Exists(HsMod(HsDll))){
    Tree(HsMod(HsDir));
    try{HsInventory(P("mods"),info[0],true);return false;}catch(InvalidDataException){}
   }
  }
  string stage=P(".jhx-homestead-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  try{
   string checksum;
   using(var bytes=new MemoryStream()){
    Fetch(sums.browser_download_url,bytes,sums.size);
    checksum=HsChecksum(release,Encoding.UTF8.GetString(bytes.ToArray()).TrimStart('\uFEFF'));
   }
   string zip=IOPath.Combine(stage,"download.zip");
   using(var output=File.Open(zip,FileMode.CreateNew))Fetch(pkg.browser_download_url,output,pkg.size,progress);
   HsStage(zip,stage,release,checksum);HsApply(stage,info?[0],false);return true;
  }finally{Tree(stage);Directory.Delete(stage,true);}
 }
 void HsRemove(){
  var info=HsCheck();
  if(info==null)throw new IOException("Homestead / no managed installation");
  string stage=P(".jhx-homestead-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  try{HsApply(stage,info[0],true);}
  finally{Tree(stage);Directory.Delete(stage,true);}
 }
 async void HsAction(string action){
  if(busy||!IsEnabled)return;
  try{
   Idle();IsEnabled=false;status.Text=T("Homestead kontrol ediliyor…","Checking Homestead…");
   if(action=="remove"){
    await Task.Run(HsRemove);
    hsMessage=T("Homestead kaldırıldı. Evler ve ayarlar korundu. Mod olmadan 40 üzeri araç silinebilir.","Homestead removed. Homes and settings kept. Vehicles over 40 may be lost without the mod.");
   }else{
    var release=await Task.Run(()=>Lookup<MenuRelease>(HsApi));HsAsset(release);HsAsset(release,true);
    if(action=="check")hsMessage=T("Son kararlı sürüm · ","Latest stable release · ")+release.tag_name;
    else{
     IProgress<int> progress=new Progress<int>(pct=>{if(!IsEnabled)status.Text=pct<100?"Homestead   /   "+pct+"%":T("Dosyalar doğrulanıyor ve kayıtlar yedekleniyor…","Verifying files and backing up saves…");});
     bool changed=await Task.Run(()=>HsInstall(release,progress.Report));
     hsMessage=changed?T("Homestead kuruldu · ","Homestead installed · ")+release.tag_name:T("Homestead güncel.","Homestead is up to date.");
    }
   }
  }catch(Exception e){hsMessage=T("İşlem tamamlanamadı.","Action failed.");IsEnabled=true;Error(e);}
  finally{IsEnabled=true;Draw();}
 }
 void HomesteadCard(){
  var info=HsInfo();bool manual=info==null&&(File.Exists(HsMod(HsDll))||File.Exists(HsMod(HsManifest))||File.Exists(HsMod(HsOwner)));
  string label=manual?T("Elle kuruldu","Manual install"):info==null?T("Kurulu değil","Not installed"):info[0];
  var title=Row(Txt(T("Homestead · Ev ve garaj","Homestead · Homes and garages"),21,ink,true),Txt(label,14,info==null?sub:mint,true));
  var actions=Line();
  if(!manual)actions.Children.Add(Btn(info==null?T("İndir ve kur","Download & install"):T("Güncelle","Update"),()=>HsAction("install"),violet,bg));
  actions.Children.Add(Btn(T("Sürümü kontrol et","Check version"),()=>HsAction("check")));
  if(info!=null)actions.Children.Add(Btn(T("Kaldır","Uninstall"),()=>HsAction("remove"),"#412936","#FFBAD0"));
  actions.Children.Add(Btn(T("Rehber","Guide"),()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(HsSite+"/src/branch/main/GUIDE.md"){UseShellExecute=true})));
  var desc=Txt(T("Tek oyunculu · Serbest dolaşımda yaya iken H · Satın aldıktan sonra elle kaydet.","Single player · Press H on foot in free roam · Save manually after buying."),14,sub);
  desc.TextWrapping=TextWrapping.Wrap;desc.Margin=M(0,5,0,12);
  var stack=Stack(title,desc);
  if(info!=null){
   var warn=Txt(T("Kaldırmadan önce araç sayısını 38’e indir. Mod olmadan kayıt açıldığında 40’ı aşan araçlar kalıcı silinebilir.","Reduce your collection to 38 before uninstalling. Loading without the mod may permanently delete vehicles over 40."),13,"#FFD08A");
   warn.TextWrapping=TextWrapping.Wrap;warn.Margin=M(0,0,0,12);stack.Children.Add(warn);
  }
  stack.Children.Add(actions);
  var panel=Box(stack,card,18);panel.Tag="Homestead";Add(panel);
  if(hsMessage!="")Note(hsMessage);
  Note(manual?T("JHX elle kurulan Homestead dosyalarını değiştirmez.","JHX leaves manual Homestead installations untouched."):
   T("Oyun kapalıyken kullan. JHX, seven’ın GTAHub paketini doğrular ve değişiklik öncesi kayıtları backups klasörüne yedekler.","Close the game first. JHX verifies seven’s GTAHub package and backs up saves in backups before changes."));
 }
}
