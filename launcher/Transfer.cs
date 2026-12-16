using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Win32;
partial class JHX {
 static readonly string[] Catalog={"created-pipelines.bin","created-shaders.bin","drawn-pipelines.txt","quad-pipelines.txt"};
 static string CatalogFile(string dir,string file)=>Path.Combine(dir,file);
 static string Digest(string path){
  using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
 }
 static string CatalogIndex(string dir){
  var lines=new List<string>{"JHX-SHADERS-1",Digest(P(@"bin\JHX.exe"))};
  foreach(string file in Catalog){
   string path=CatalogFile(dir,file);
   if(File.Exists(path))lines.Add(file+" "+Digest(path));
  }
  return string.Join("\n",lines);
 }
 static void CheckCatalog(string dir){
  for(int i=0;i<2;i++){
   using(var f=File.OpenRead(CatalogFile(dir,Catalog[i])))
   using(var r=new BinaryReader(f)){
    if(Encoding.ASCII.GetString(r.ReadBytes(8))!=(i==0?"VICPSOS1":"VICPSHD1")||f.Length<=8)throw new InvalidDataException(Catalog[i]);
    int count=0;
    while(f.Position<f.Length){
     if(++count>2000000||f.Length-f.Position<4)throw new InvalidDataException(Catalog[i]);
     long size=r.ReadUInt32();
     if(size<2||size>64L*1024*1024||size>f.Length-f.Position)throw new InvalidDataException(Catalog[i]);
     long end=f.Position+size;
     if(i==0){
      int stages=r.ReadByte();
      if(stages>8||size<2+9*stages)throw new InvalidDataException(Catalog[i]);
      for(int n=0;n<stages;n++){if(r.ReadByte()>=8)throw new InvalidDataException(Catalog[i]);r.ReadUInt64();}
      if(r.ReadByte()!=0)while(f.Position<end){
       if(end-f.Position<8)throw new InvalidDataException(Catalog[i]);
       r.ReadUInt32();long part=r.ReadUInt32();
       if(part>end-f.Position)throw new InvalidDataException(Catalog[i]);
       f.Position+=part;
      }
      if(f.Position!=end)throw new InvalidDataException(Catalog[i]);
     }else f.Position=end;
    }
   }
  }
 }
 static void PackCatalog(string dir,string path,bool share){
  if(share)CheckCatalog(dir);
  using(var z=ZipFile.Open(path,ZipArchiveMode.Create)){
   using(var w=new StreamWriter(z.CreateEntry("jhx-shaders.txt").Open(),new UTF8Encoding(false)))w.Write(CatalogIndex(dir));
   foreach(var name in Catalog)if(File.Exists(CatalogFile(dir,name)))z.CreateEntryFromFile(CatalogFile(dir,name),name,CompressionLevel.Fastest);
  }
 }
 string ExportShaders(){
  Idle();Local(pipes);Local("backups");
  foreach(var file in Catalog)Local(pipes+"\\"+file);
  if(!HaveList||!File.Exists(P(pipes+@"\created-shaders.bin")))throw new IOException(T("Shader listesi henüz oluşmadı. Oyunu oynayıp normal şekilde kapat.","No shader catalog yet. Play and exit the game normally."));
  Directory.CreateDirectory(P("backups"));string path=P(@"backups\JHX-Shaders-"+Stamp+".zip");
  try{PackCatalog(P(pipes),path,true);return path;}catch{if(File.Exists(path))File.Delete(path);throw;}
 }
 static void UnpackCatalog(string path,string stage){
  using(var z=ZipFile.OpenRead(path)){
   var seen=new HashSet<string>();long total=0;
   foreach(var e in z.Entries){
    string name=e.FullName;
    if(!seen.Add(name)||(!Catalog.Contains(name)&&name!="jhx-shaders.txt"))throw new InvalidDataException("JHX ZIP");
    long limit=name=="jhx-shaders.txt"?1024:name.EndsWith(".txt")?32L<<20:2L<<30;
    if(e.Length>limit||(total+=e.Length)>(3L<<30))throw new InvalidDataException("ZIP size");
    using(var input=e.Open())using(var dest=File.Open(CatalogFile(stage,name),FileMode.CreateNew)){
     CopyLimited(input,dest,e.Length);
    }
   }
   if(!seen.Contains(Catalog[0])||!seen.Contains(Catalog[1])||!seen.Contains("jhx-shaders.txt")||
     Read(CatalogFile(stage,"jhx-shaders.txt"))!=CatalogIndex(stage))throw new InvalidDataException("JHX shader ZIP · sürüm veya dosya doğrulaması başarısız / version or integrity mismatch");
   CheckCatalog(stage);
  }
 }
 static void CopyLimited(Stream input,Stream output,long remaining){
  byte[] buffer=new byte[81920];int n;
  while((n=input.Read(buffer,0,buffer.Length))!=0){
   if(n>remaining)throw new InvalidDataException("ZIP length");output.Write(buffer,0,n);remaining-=n;
  }
  if(remaining!=0)throw new InvalidDataException("ZIP length");
 }
 void ImportShaders(string path,bool folder=false){
  Idle();Local(pipes);Local("backups");Local(@"cache\jhx-prepared.txt");
  foreach(var f in Catalog)Local(pipes+"\\"+f);
  string dir=P(pipes),stage=dir+"-import-"+Stamp,old=dir+"-rollback-"+Stamp;
  Directory.CreateDirectory(stage);
  try{
   if(folder)StageFolder(path,stage,true);else UnpackCatalog(path,stage);
   Idle();Directory.CreateDirectory(dir);
   if(Catalog.Any(n=>File.Exists(CatalogFile(dir,n)))){
    Directory.CreateDirectory(P("backups"));
    PackCatalog(dir,P(@"backups\JHX-Shaders-before-"+Stamp+".zip"),false);
   }
   Directory.CreateDirectory(old);var replaced=new List<string>();
   try{
    foreach(string name in Catalog){
     string file=CatalogFile(dir,name),incoming=CatalogFile(stage,name);
     if(File.Exists(file))File.Move(file,CatalogFile(old,name));
     replaced.Add(name);if(File.Exists(incoming))File.Move(incoming,file);
    }
    Write(CountFile,"0");
   }catch{
    foreach(string name in replaced){
     string file=CatalogFile(dir,name),prior=CatalogFile(old,name);
     if(File.Exists(file))File.Delete(file);
     if(File.Exists(prior))File.Move(prior,file);
    }
    throw;
   }
   Directory.Delete(old,true);
  }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
 async void Transfer(bool shader,bool import,string source=null){
  try{
   Idle();string path=null;bool folder=source!=null;
   if(import){
    if(folder)path=SourceFolder(source,shader);
    else{
     var dlg=new OpenFileDialog{Filter="JHX ZIP |*.zip",Title=shader?T("Shader ZIP seç","Select shader ZIP"):T("Kayıt ZIP seç","Select save ZIP")};
     if(dlg.ShowDialog(this)!=true)return;path=dlg.FileName;
    }
    if(!Ask((shader?T("Shader listesi değiştirilecek. Mevcut liste önce yedeklenir. Yalnızca güvenilir bir kaynaktan gelen arşivi kullan.","Replace the shader catalog after backup? Only use trusted archives."):T("Tüm kayıt yuvaları değiştirilecek. Mevcut kayıtlar önce yedeklenir. Devam edilsin mi?","Replace all save slots after backup?"))+"\n"+path))return;
   }
   IsEnabled=false;status.Text=T("Aktarılıyor…","Transferring…");
   await Task.Run(()=>{
    Idle();
    if(import){if(shader)ImportShaders(path,folder);else Import(path,folder);}
    else path=shader?ExportShaders():Backup();
   });
   if(import&&shader){warmed=0;stats=new Counters();failed=false;page=8;Draw();status.Text=T("Liste aktarıldı. Shaderları hazırla.","Catalog imported. Prepare shaders next.");}
   else if(import)status.Text=T("Kayıtlar aktarıldı.","Saves imported.");
   else {status.Text=Path.GetFileName(path);Open("backups");}
  }catch(Exception ex){status.Text=T("Aktarım tamamlanamadı.","Transfer incomplete.");Error(ex);}
  finally{IsEnabled=true;}
 }
 void TransferCard(bool shader){
  string label=shader?T("Shader paketi","Shader package"):T("Oyun kayıtları","Game saves");
  var desc=Txt(shader?T("Klasör yolunu yapıştır veya Göz at’ı kullan. Aktarımdan sonra Shaderları hazırla’ya bas.","Paste a folder path or browse. After importing, select Prepare shaders."):T("Klasör yolunu yapıştır veya Göz at’ı kullan. Aktarım tüm yuvaları yedekleyip değiştirir.","Paste a folder path or browse. Importing backs up and replaces all slots."),13,sub);
  desc.TextWrapping=System.Windows.TextWrapping.Wrap;desc.Margin=M(0,7,0,13);
  Add(Box(Stack(Txt(label,16,ink,true),desc,FolderRow(shader),Line(Btn(shader?T("Shader ZIP’i oluştur","Create shader ZIP"):T("Kayıt ZIP’i oluştur","Create save ZIP"),()=>Transfer(shader,false),violet,bg),Btn(shader?T("Shader yükle","Import shaders"):T("Kayıt yükle","Import saves"),()=>Transfer(shader,true)),Btn(shader?T("Shader klasörü","Shader folder"):T("Kayıt klasörü","Save folder"),()=>Open(shader?pipes:Saves))))));
 }
}
