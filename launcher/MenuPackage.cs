using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
partial class JHX {
 const string menuDll=@"mods\MenyooDX12.dll",stuff=@"mods\menyooStuff",menuState=@"mods\JHX-Menyoo.txt";
 const string releaseBase="https://github.com/joeplenty/menyoo-dx12/releases/download/";
 const string tagPattern=@"^v\d{1,5}\.\d{1,5}\.\d{1,5}(\.\d{1,5})?\z";
 class MenuAsset {public string name{get;set;} public string digest{get;set;} public string browser_download_url{get;set;} public long size{get;set;}}
 class MenuRelease {public string tag_name{get;set;} public MenuAsset[] assets{get;set;} public bool draft{get;set;} public bool prerelease{get;set;}}
 static void Fetch(string url,Stream output,long max,Action<int> report=null){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var q=(HttpWebRequest)WebRequest.Create(url);q.UserAgent="JHXlauncher/1.5";q.Timeout=60000;q.ReadWriteTimeout=60000;
  using(var response=(HttpWebResponse)q.GetResponse()){
   if(response.ResponseUri.Scheme!="https"||response.ContentLength>max)throw new InvalidDataException("GitHub HTTPS");
   using(var input=response.GetResponseStream()){
    byte[] buf=new byte[81920];long got=0;int n,prior=-1;
    while((n=input.Read(buf,0,buf.Length))>0){
     got+=n;if(got>max)throw new InvalidDataException("GitHub size");
     output.Write(buf,0,n);int pct=(int)(got*100/max);
     if(pct!=prior){report?.Invoke(pct);prior=pct;}
    }
   }
  }
 }
 static MenuRelease LatestMenu(){
  using(var bytes=new MemoryStream()){
   Fetch("https://api.github.com/repos/joeplenty/menyoo-dx12/releases/latest",bytes,2000000);
   return new JavaScriptSerializer().Deserialize<MenuRelease>(Encoding.UTF8.GetString(bytes.ToArray()));
  }
 }
 static MenuAsset Package(MenuRelease release){
  if(release==null||release.draft||release.prerelease||!Regex.IsMatch(release.tag_name??"",tagPattern))throw new InvalidDataException("GitHub release");
  var tag=release.tag_name;var name="Menyoo-DX12-"+tag+"-Windows-x64.zip";
  var a=release.assets?.SingleOrDefault(x=>x.name==name);
  if(a==null||a.size<=0||a.size>256L*1024*1024||a.browser_download_url!=releaseBase+tag+"/"+name||!Regex.IsMatch(a.digest??"",@"^sha256:[0-9a-fA-F]{64}\z"))throw new InvalidDataException("Menyoo ZIP / SHA-256");
  return a;
 }
 static string[] ModInfo(){
  Local(menuDll);Local(menuState);Local(stuff);
  var a=Read(P(menuState)).Split('|');
  return a.Length==2&&Regex.IsMatch(a[0],tagPattern)&&Regex.IsMatch(a[1],@"^[0-9A-F]{64}\z")?a:null;
 }
 void CheckModOwner(){
  Idle();var a=ModInfo();
  if((a==null&&(File.Exists(P(menuDll))||Directory.Exists(P(stuff))||File.Exists(P(menuState))))||
     (File.Exists(P(menuDll))&&Digest(P(menuDll))!=a[1])||
     new[]{@"mods\menyoo.dll",@"bin\mods\MenyooDX12.dll",@"bin\mods\menyoo.dll"}.Any(x=>File.Exists(P(x))))
    throw new IOException(T("Elle kurulmuş veya değiştirilmiş Menyoo bulundu. Dosyalar korunuyor.","Manual or modified Menyoo installation detected. Files left untouched."));
 }
 static void StageMenu(string zip,MenuRelease release,string stage){
  var asset=Package(release);var tag=release.tag_name;
  if(new FileInfo(zip).Length!=asset.size||!String.Equals("sha256:"+Digest(zip),asset.digest,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Menyoo SHA-256");
  string prefix="Menyoo-DX12-"+tag+"-Windows-x64/";
  long total=0;
  using(var z=ZipFile.OpenRead(zip)){
   if(z.Entries.Count>3000)throw new InvalidDataException("Menyoo ZIP");
   foreach(var entry in z.Entries){
    string path=entry.FullName.Replace('\\','/');
    if(!path.StartsWith(prefix,StringComparison.Ordinal)||path.EndsWith("/"))continue;
    string name=path.Substring(prefix.Length);
    if(name=="bins/trainer/dxgi.dll")name="MenyooDX12.dll";
    else if(name=="menyooStuff/menyooConfig.example.ini")name="menyooStuff/menyooConfig.ini";
    else if(!Regex.IsMatch(name,@"^menyooStuff/(menyooConfig\.ini|names\.json|rvas\.json|version\.txt|languages/[a-z]{2}-[A-Z]{2}\.json)\z"))continue;
    if(entry.Length==0||(total+=entry.Length)>128L*1024*1024)throw new InvalidDataException("Menyoo size");
    string file=Path.Combine(stage,name);Directory.CreateDirectory(Path.GetDirectoryName(file));
    using(var input=entry.Open())using(var output=File.Open(file,FileMode.CreateNew))CopyLimited(input,output,entry.Length);
   }
  }
  if(!File.Exists(Path.Combine(stage,"MenyooDX12.dll"))||Read(Path.Combine(stage,"menyooStuff","version.txt"))!=tag||
     !File.Exists(Path.Combine(stage,"menyooStuff","menyooConfig.ini"))||!File.Exists(Path.Combine(stage,"menyooStuff","languages","en-US.json")))throw new InvalidDataException("Menyoo Trainer ZIP");
 }
}
