using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
partial class JHX{
 static readonly string[][] sources=ReadSources();
 static string[][] ReadSources(){
  using(var r=new StreamReader(typeof(JHX).Assembly.GetManifestResourceStream("online.tsv")))
   return r.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Split('|')).ToArray();
 }
 static string OnlineRoot(string sha)=>@"missions\online-"+sha.Substring(0,24);
 static bool OnlinePoint(PointSave p)=>p.dir.StartsWith(@"missions\online-",StringComparison.OrdinalIgnoreCase);
 static readonly int available=sources.SelectMany(x=>x[2].Split(',')).Distinct().Count();
 List<PointSave> onlineCache;
 List<PointSave> OnlineList(){
  if(onlineCache==null)onlineCache=sources.SelectMany(x=>x[2].Split(',')).Distinct()
    .SelectMany(h=>ScanPoints(OnlineRoot(h),T("Topluluk","Community"))).ToList();
  foreach(var p in onlineCache)p.source=T("Topluluk","Community");
  return onlineCache;
 }
 static string[] SyncOnline(Action<int> report,string testFolder=null){
  Local("missions");Directory.CreateDirectory(P("missions"));
  var failures=new List<string>();var temp=P(@"missions\."+Stamp);
  Directory.CreateDirectory(temp);
  try{
   int index=0;
   foreach(var row in sources){
    report(++index);
    try{
     var needed=new HashSet<string>(row[2].Split(','));
     needed.RemoveWhere(h=>ScanPoints(OnlineRoot(h),"").Any(x=>Digest(P(x.dir+@"\0"))==h));
     if(needed.Count==0)continue;
     string file=Path.Combine(temp,row[0]+".zip");
     if(testFolder!=null)file=Path.Combine(testFolder,row[0]+".zip");
     else using(var f=File.Open(file,FileMode.CreateNew))Fetch(row[1],f,32*1024*1024);
     using(var zip=ZipFile.OpenRead(file)){
      if(zip.Entries.Count>3000)throw new InvalidDataException();
      long total=0;
      foreach(var entry in zip.Entries){
       if(!Regex.IsMatch(entry.FullName.Replace('\\','/'),@"/SARC[0-9]{4}~[a-f0-9]{16}/v\d+/0\z"))continue;
       if(entry.Length>2097152||(total+=entry.Length)>64000000)throw new InvalidDataException();
       var tmp=Path.Combine(temp,"slot");
       using(var input=entry.Open())using(var output=File.Create(tmp))CopyLimited(input,output,entry.Length);
       string hash=Digest(tmp);
       if(!needed.Contains(hash))continue;
       AddLoose(tmp,OnlineRoot(hash));needed.Remove(hash);
      }
     }
     if(needed.Count>0)throw new InvalidDataException("SHA-256 / "+needed.Count);
    }catch(Exception e){failures.Add(row[0]+" · "+e.Message);}
   }
  }finally{Tree(temp);Directory.Delete(temp,true);}
  return failures.ToArray();
 }
 async void GetOnline(bool ready){
  try{
   Idle();IsEnabled=false;
   if(!ready){
    IProgress<int> progress=new Progress<int>(i=>{if(!IsEnabled)status.Text=T("Arşiv indiriliyor   ","Downloading   ")+i+" / "+sources.Length;});
    var failed=await Task.Run(()=>SyncOnline(progress.Report));
    if(failed.Length!=0)Error(new IOException(T("Bazı paketler alınamadı. Tekrar deneyebilirsin.\n","Some packs failed. Try again.\n")+failed[0]));
   }
   onlineCache=null;pagePoints=null;
   if(OnlineList().Count>0){storyTab=7;offset=0;wanted="";currentPoint=null;imports="";}
  }catch(Exception ex){IsEnabled=true;Error(ex);}
  finally{IsEnabled=true;Draw();}
 }
 void OnlineCard(List<PointSave> list){
  var online=list.Where(OnlinePoint).ToList();int count=online.Count;
  bool ready=count>=available;
  var label=ready?T("Kayıtları göster","Show saves"):count==0?T("Tümünü indir  ·  47 MB","Download all  ·  47 MB"):T("Eksikleri indir","Resume download");
  var title=Txt(T("Topluluk kayıtları","Community saves"),16,ink,true);
  var subline=Txt(count+" / "+available+T(" kayıt   ·   "," saves   ·   ")+online.Select(x=>x.name).Distinct().Count()+T(" farklı başlık"," distinct titles"),13,sub);
  Add(Box(Row(Stack(title,subline),Btn(label,()=>GetOnline(ready),violet,bg)),card,13));
 }
}
