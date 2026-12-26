using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
partial class JHX {
 const string PackZip=@"packages\JHX-100.zip",PackRef=@"packages\JHX-100.txt";
 static string PackRoot(string sha)=>@"missions\full-"+sha.Substring(0,16);
 static string InstallComplete(string zip,string sha){
  Local("missions");Plain(zip);
  if(!Regex.IsMatch(sha??"","^[A-F0-9]{64}$")||Digest(zip)!=sha)throw new InvalidDataException("JHX 100% / SHA-256");
  var root=PackRoot(sha);Local(root);
  var stage=@"missions\."+Guid.NewGuid().ToString("N");Directory.CreateDirectory(P(stage));
  try{
   Extract(zip,P(stage));
   var slots=ScanPoints(stage,"").OrderByDescending(x=>x.pct).ToArray();
   if(slots.Length==0||slots[0].pct!=100f)throw new InvalidDataException("JHX ZIP / Xbox ASAV · 100%");
   if(!Directory.Exists(P(root)))Directory.Move(P(stage),P(root));
   return ScanPoints(root,"").First(p=>p.pct==100f).dir;
  }finally{if(Directory.Exists(P(stage))){Tree(P(stage));Directory.Delete(P(stage),true);}}
 }
 static string DownloadComplete(string link,string sha){
  if(!Regex.IsMatch(sha,"^[A-F0-9]{64}$")||!Regex.IsMatch(link,@"^https://(github\.com/[\w.-]+/[\w.-]+/releases/download/|raw\.githubusercontent\.com/|archive\.org/download/)[^?#]+\.zip\z",RegexOptions.IgnoreCase))
   throw new InvalidDataException("JHX 100% / HTTPS ZIP");
  Local("missions");Directory.CreateDirectory(P("missions"));var temp=P(@"missions\"+Stamp+".download");
  try{
   using(var f=File.Open(temp,FileMode.CreateNew))Fetch(link,f,128*1024*1024);
   return InstallComplete(temp,sha);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 async void CompleteAction(){
  try{
   Idle();Local(PackZip);Local(PackRef);
   var record=Read(P(PackRef)).Split('|');
   var existing=(pagePoints??new System.Collections.Generic.List<PointSave>()).Where(p=>p.dir.StartsWith(@"missions\full-")&&p.pct==100).OrderByDescending(p=>p.time).FirstOrDefault();
   if(existing!=null){currentPoint=existing.dir;Recent(new[]{currentPoint});imports="";return;}
   string zip=P(PackZip);
   if(!File.Exists(zip)&&record.Length!=2){
    var pick=new Microsoft.Win32.OpenFileDialog{Title=T("%100 kayıt paketini seç","Select 100% save package"),Filter="JHX ZIP |*.zip"};
    if(pick.ShowDialog(this)!=true)return;
    zip=pick.FileName;
   }
   IsEnabled=false;status.Text=T("%100 kayıt kontrol ediliyor…","Checking 100% save…");
   currentPoint=await Task.Run(()=>File.Exists(zip)?InstallComplete(zip,record.Length==2?record[0]:Digest(zip)):DownloadComplete(record[1],record[0]));
   Recent(new[]{currentPoint});imports=T("%100 paket ayrı arşive eklendi.","100% package imported separately.");
  }catch(Exception e){IsEnabled=true;Error(e);}
  finally{IsEnabled=true;Draw();}
 }
 string PackLabel(bool installed){
  if(installed)return T("%100 kaydı aç","Open 100% save");
  if(File.Exists(P(PackZip)))return T("%100 kaydı kur","Install 100% save");
  if(File.Exists(P(PackRef)))return T("%100 kaydı indir","Download 100% save");
  return T("%100 ZIP ekle","Import 100% ZIP");
 }
}
