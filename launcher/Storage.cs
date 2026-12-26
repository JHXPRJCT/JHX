using System;
using System.Windows;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
partial class JHX {
 const string Saves=@"data\7952987A\saves";
 static readonly string[] caches={"shaders","pipelines","dstorage","images"};
 static void Plain(string path){
  if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Link / junction: "+path);
 }
 static void Tree(string d){
  Plain(d);
  foreach(var f in Directory.EnumerateFiles(d))Plain(f);
  foreach(var f in Directory.EnumerateDirectories(d))Tree(f);
 }
 static void Local(string relative){
  if(activeCache!=null&&UnderKey(relative,"cache")||activeSaves!=null&&UnderKey(relative,Saves)){
   if(relative.Split('\\').Any(x=>x==".."||x.Contains(":")))throw new IOException(relative);
   CheckParents(P(relative));
   return;
  }
  string d=Root;Plain(d);
  foreach(var part in relative.Split('\\')){
   if(part==".."||part.Contains(":"))throw new IOException(relative);
   d=Path.Combine(d,part);if(File.Exists(d)||Directory.Exists(d))Plain(d);
  }
 }
 void Idle(){
  if(busy||EngineRunning())throw new IOException(T("Önce oyunu kapat.","Close the game first."));
 }
 static string Stamp=>DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,5);
 string Backup(){
  Local(Saves);Local("backups");
  string src=P(Saves);if(!Directory.Exists(src))throw new IOException(T("Kayıt bulunamadı.","No saves found."));Tree(src);
  if(!Directory.EnumerateFiles(src,"manifest",SearchOption.AllDirectories).Any())throw new IOException(T("Kayıt bulunamadı.","No save files found."));
  Directory.CreateDirectory(P("backups"));
  string dest=P(@"backups\JHX-"+Stamp+".zip");
  ZipFile.CreateFromDirectory(src,dest,CompressionLevel.Fastest,false);
  return dest;
 }
 static void Extract(string path,string stage){
  long total=0;int count=0;bool found=false;
  using(var zip=ZipFile.OpenRead(path)){
   foreach(var entry in zip.Entries){
    string name=entry.FullName.Replace('\\','/');if(name.EndsWith("/"))continue;
    if(name.StartsWith("saves/",StringComparison.OrdinalIgnoreCase))name=name.Substring(6);
    if(++count>5000||entry.Length>128*1024*1024||(total+=entry.Length)>1024L*1024*1024||
      !Regex.IsMatch(name,@"^[0-9A-Fa-f]{16}/[0-9A-Fa-f-]{36}/[a-zA-Z0-9_~-]+/v[0-9]+/(manifest|[0-9]+)$"))
     throw new InvalidDataException("JHX ZIP: "+name);
    string target=Path.Combine(stage,name.Replace('/','\\'));
    Directory.CreateDirectory(Path.GetDirectoryName(target));using(var input=entry.Open())using(var output=File.Open(target,FileMode.CreateNew))CopyLimited(input,output,entry.Length);
    if(name.EndsWith("/manifest"))found=true;
   }
  }
  ValidateStagedSaves(stage,found);
 }
 static void ValidateStagedSaves(string stage,bool found){
  foreach(var item in Directory.EnumerateFiles(stage,"*",SearchOption.AllDirectories))if(!File.Exists(Path.Combine(Path.GetDirectoryName(item),"manifest")))throw new InvalidDataException("ZIP: manifest");
  if(!found)throw new InvalidDataException("ZIP: manifest");
  foreach(var m in Directory.GetFiles(stage,"manifest",SearchOption.AllDirectories))
   if(!File.Exists(Path.Combine(Path.GetDirectoryName(m),"0"))||new FileInfo(m).Length==0)throw new InvalidDataException("ZIP: "+m);
 }
 void Import(string path,bool folder=false){
  Idle();Local(Saves);string dest=P(Saves),stage=dest+"-import-"+Stamp,old=dest+"-old-"+Stamp;
  Directory.CreateDirectory(stage);
  try{
   if(folder)StageFolder(path,stage,false);else Extract(path,stage);
   Idle();
   if(Directory.Exists(dest)){
    Tree(dest);
    if(activeSaves!=null&&Directory.EnumerateFileSystemEntries(dest).Any(p=>!Directory.Exists(p)||!Regex.IsMatch(Path.GetFileName(p),@"^[0-9a-fA-F]{16}$")))
     throw new IOException(T("Bu konumda kayıt dışı dosyalar var. Ayrı bir kayıt klasörü seç.","This location contains unrelated files. Select a dedicated saves folder."));
    if(Directory.EnumerateFiles(dest,"*",SearchOption.AllDirectories).Any())Backup();
    Directory.Move(dest,old);
   }
   try{Directory.Move(stage,dest);}catch{if(Directory.Exists(old))Directory.Move(old,dest);throw;}
   // Never recursively remove a user-selected external directory.
   if(activeSaves==null&&Directory.Exists(old))Directory.Delete(old,true);
  }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
 bool Ask(string s)=>MessageBox.Show(this,s,"JHX",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
 static void ClearCache(string name){
  if(!caches.Contains(name))throw new ArgumentException(name);
  string rel=@"cache\"+name;Local(rel);string dest=P(rel);
  if(Directory.Exists(dest)){Tree(dest);Directory.Delete(dest,true);}
  Directory.CreateDirectory(dest);
 }
 async void Clear(string name){
  try{
   Idle();if(!Ask(T("Bu önbellek kalıcı olarak temizlensin mi?","Permanently clear this cache?")+"\n"+P(@"cache\"+name)))return;
   IsEnabled=false;status.Text=T("Temizleniyor…","Clearing…");
   await System.Threading.Tasks.Task.Run(()=>ClearCache(name));if(name=="shaders"||name=="pipelines"){Write(CountFile,"0");warmed=0;stats=new Counters();}
   status.Text=T("Önbellek temizlendi","Cache cleared");
  }catch(Exception e){Error(e);}finally{IsEnabled=true;}
 }
 void FilesPage(){
  Section(T("FOTOĞRAFLAR","PHOTOS"));
  var photos=Box(Row(Stack(Txt(T("Telefon fotoğrafları","Phone photos"),15,ink,true),
    Txt(T("F12 ile ayrı kare PNG kaydı  ·  SDR","F12 saves a separate square PNG  ·  SDR"),13,sub)),
    Btn(T("Telefon fotoğraflarını al","Export phone photos"),ViewPhonePhotos)),card,12);
  photos.Tag="Photos";Add(photos);
  LocationPanel();
  Section(T("ÖNBELLEK","CACHE"));
  Note(T("Temizlenen dosyalar yeniden oluşturulurken geçici takılmalar olabilir. Derlenmiş shader paketi korunur.","Rebuilding cache can cause stutter. The compiled shader package stays intact."));
  foreach(var s in caches){
   var rel=@"cache\"+s;var path=Txt(P(rel),12,sub);path.ToolTip=P(rel);path.TextWrapping=TextWrapping.Wrap;
   Add(Box(Row(Stack(Txt(NameFor(s),15,ink,true),path),Line(Btn(T("Aç","Open"),()=>Open(rel)),Btn(T("Temizle","Clear"),()=>Clear(s),"#412936","#FFBAD0"))),card,12));
  }
  Add(Row(Txt(T("TEK SEFERLİK AKTARIM · KLASÖR VEYA ZIP","ONE-TIME TRANSFER · FOLDER OR ZIP"),12,violet,true),Btn(T("ZIP klasörünü aç","Open ZIP folder"),()=>Open("backups"))));
  TransferCard(false);TransferCard(true);
  Note(T("Aktarım dosyaları etkin konuma kopyalar. Yazma yolunu değiştirmez. Shader ZIP’i aynı motor sürümünü gerektirir.","Imports copy files into the active folders and keep the paths unchanged. Shader ZIPs require the same engine build."));
 }
}
