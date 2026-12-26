using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Threading;
partial class JHX {
 const string StoryRoot=@"0009000000000001\00000000-0000-0000-0000-00007952987a";
 class PointSave {
  public string dir,name,source,slot,startId;
  public Story mission;
  public bool indexed;
  public float pct;
  public long time;
  public string Label=>name+"    ·    "+pct.ToString("0.#")+"%    ·    "+source+"    /    "+slot.Substring(4,4)+(time>0&&time<32503680000?"    ·    "+DateTimeOffset.FromUnixTimeSeconds(time).LocalDateTime.ToString("dd.MM.yy HH:mm"):"");
 }
 string currentPoint;
 static IEnumerable<string> Folders(string rel,string pattern){
  Local(rel);if(!Directory.Exists(P(rel)))yield break;
  foreach(var folder in Directory.EnumerateDirectories(P(rel))){
   var name=Path.GetFileName(folder);
   if(Regex.IsMatch(name,"^"+pattern+@"\z",RegexOptions.IgnoreCase)){
    Plain(folder);yield return rel+@"\"+name;
   }
  }
 }
 static PointSave ReadPoint(string dir,string source){
  Local(dir);string slot=Path.GetFileName(Path.GetDirectoryName(dir));
  string path=P(dir+@"\0"),meta=P(dir+@"\manifest");
  if(!File.Exists(path)||!File.Exists(meta))return null;
  Plain(path);Plain(meta);
  if(new FileInfo(meta).Length>65536||new FileInfo(meta).Length<12)return null;
  using(var m=new BinaryReader(File.OpenRead(meta))){
   int n=0;
   while(m.BaseStream.Position<m.BaseStream.Length){
    if(m.BaseStream.Length-m.BaseStream.Position<4)return null;
    int size=m.ReadInt32();if(size<0||size>m.BaseStream.Length-m.BaseStream.Position)return null;
    string key=Encoding.UTF8.GetString(m.ReadBytes(size));
    if(n==0){
     ulong h=14695981039346656037UL;
     foreach(byte b in Encoding.UTF8.GetBytes(key))h=unchecked((h^b)*1099511628211UL);
     if(key+"~"+h.ToString("x16")!=slot)return null;
    }
    if(n>=2&&!File.Exists(P(dir+@"\"+(n-2))))return null;
    n++;
   }
   if(n<3)return null;
  }
  using(var f=new BinaryReader(File.OpenRead(path))){
   byte[] a=f.ReadBytes(368);
   if(a.Length<368||Encoding.ASCII.GetString(a,0,4)!="ASAV"||BitConverter.ToInt32(a,4)!=2||
      BitConverter.ToInt32(a,8)!=1||BitConverter.ToInt32(a,20)!=368||Encoding.ASCII.GetString(a,296,8)!=slot.Substring(0,8))return null;
   var title=Encoding.Unicode.GetString(a,40,256).Split('\0')[0].Trim();
   title=Regex.Replace(title,@"^\([^)]*\)\s+","").Trim();
   float pct=BitConverter.ToSingle(a,344);
   if(title.Length==0||title.Any(char.IsControl)||!(pct>=0&&pct<=100))return null;
   return new PointSave{dir=dir,source=source,slot=slot,name=title,pct=pct,time=BitConverter.ToInt64(a,32)};
  }
 }
 static IEnumerable<PointSave> ScanPoints(string root,string source){
  foreach(string folder in Folders(root+@"\"+StoryRoot,@"SARC\d{4}~[a-f0-9]{16}"))
   foreach(string vdir in Folders(folder,@"v[1-9][0-9]{0,18}")){
    PointSave p;
    try{p=ReadPoint(vdir,source);}catch(IOException){continue;}
    if(p!=null)yield return p;
   }
 }
 List<PointSave> Points()=>ReadLibrary(en,CancellationToken.None);
 static List<PointSave> ReadLibrary(bool english,CancellationToken cancel){
  string T(string tr,string eng)=>english?eng:tr;
  var points=ScanPoints(Saves,T("Ana","Main")).ToList();
  cancel.ThrowIfCancellationRequested();
  points.AddRange(OnlineList(english));
  var known=new HashSet<(long,string)>(points.Select(x=>(x.time,x.slot)));
  foreach(var root in Folders("missions","(?!online-)[a-z0-9-]+")){
   cancel.ThrowIfCancellationRequested();
   foreach(var item in ScanPoints(root,root.StartsWith(@"missions\full-")?"100%":T("Arşiv","Archive"))){
    if(!known.Add((item.time,item.slot))&&root.Contains("auto-"))continue;
    var marker=Regex.Match(Path.GetFileName(root),@"^start-([1-5])-([0-9]+)-");
    if(marker.Success){item.startId=marker.Groups[1].Value+"."+marker.Groups[2].Value;item.source=T("Başlangıç","Start");}
    points.Add(item);
   }
  }
  var replayKeys=new HashSet<(long,string,string,float)>(points.Select(x=>(x.time,x.name,x.slot,x.pct)));
  foreach(var root in Folders("replays","[a-z0-9-]+")){
   cancel.ThrowIfCancellationRequested();
   foreach(var rp in ScanPoints(root+@"\"+Saves,T("Tekrar","Replay")))
    if(replayKeys.Add((rp.time,rp.name,rp.slot,rp.pct)))points.Add(rp);
  }
  foreach(var p in points){p.mission=ForSave(p);p.indexed=true;}
  return points.OrderBy(p=>p.mission?.order??999).ThenByDescending(p=>p.startId!=null).ThenBy(p=>p.pct).ThenBy(p=>p.time).ToList();
 }
 static string CopyPoint(PointSave p,string root){
  var check=ReadPoint(p.dir,p.source);
  if(check==null||check.time!=p.time||check.name!=p.name)throw new IOException("ASAV / "+p.slot);
  var dest=root+@"\"+StoryRoot+@"\"+p.slot+@"\"+Path.GetFileName(p.dir);
  Local(dest);Directory.CreateDirectory(P(dest));
  foreach(string file in Directory.GetFiles(P(p.dir))){
   Plain(file);string leaf=Path.GetFileName(file);
   if(Regex.IsMatch(leaf,@"^(manifest|[0-9]+)\z"))File.Copy(file,Path.Combine(P(dest),leaf));
  }
  return dest;
 }
 static void PrepareReplay(PointSave p,ProcessStartInfo plan){
  if(OnlinePoint(p)){
   Local(p.dir+@"\0");var hash=Digest(P(p.dir+@"\0"));
   if(!p.dir.StartsWith(OnlineRoot(hash)+@"\")||!sources.Any(row=>row[2].Split(',').Contains(hash)))throw new InvalidDataException("ASAV / SHA-256");
  }
  string root=@"replays\"+Stamp;
  CopyPoint(p,root+@"\"+Saves);
  File.Copy(P(ini),P(root+@"\"+ini));
  plan.EnvironmentVariables["LARP_DATA_DIR"]=P(root+@"\data");
  plan.EnvironmentVariables.Remove("LARP_JHX_SAVE_DIR");
 }
 static string AddPoints(string input){
  Local("missions");string root=@"missions\"+Stamp,stage=root+".tmp";
  Directory.CreateDirectory(P(stage));
  try{
   Extract(input,P(stage));
   var point=ScanPoints(stage,"").OrderByDescending(p=>p.time).FirstOrDefault();
   if(point==null)throw new InvalidDataException("JHX ZIP / Xbox ASAV");
   Directory.Move(P(stage),P(root));return root+point.dir.Substring(stage.Length);
  }finally{if(Directory.Exists(P(stage))){Tree(P(stage));Directory.Delete(P(stage),true);}}
 }
 async void LoadPoints(string input){
  try{
   Idle();IsEnabled=false;status.Text=T("Kayıtlar kontrol ediliyor…","Checking saves…");
   currentPoint=await Task.Run(()=>{

    Uri u;
    if(!Uri.TryCreate(input,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||
       !Regex.IsMatch(u.AbsoluteUri,@"^https://(github\.com/[^/]+/[^/]+/releases/download/|raw\.githubusercontent\.com/|archive\.org/download/)[^?#]+\.zip\z",RegexOptions.IgnoreCase))
      throw new InvalidDataException("HTTPS ZIP · GitHub Releases / raw.githubusercontent.com / archive.org");
    Local("missions");Directory.CreateDirectory(P("missions"));string temp=P(@"missions\"+Stamp+".download");
    try{using(var f=File.Open(temp,FileMode.CreateNew))Fetch(u.AbsoluteUri,f,64*1024*1024);
     return AddPoints(temp);
    }finally{if(File.Exists(temp))File.Delete(temp);}
   });Recent(new[]{currentPoint});
  }catch(Exception e){IsEnabled=true;Error(e);}
  finally{IsEnabled=true;Draw();}
 }
 List<PointSave> pagePoints;
 bool pageLanguage,focusAfterScan;
 CancellationTokenSource libraryScan;
 string libraryError;
 void InvalidateLibrary(bool focus=false){
  libraryScan?.Cancel();libraryScan=null;
  pagePoints=null;chosen=null;libraryError=null;focusAfterScan=focus;
 }
 void ReadLibraryAsync(){
  var scan=new CancellationTokenSource();
  var english=en;var root=activeSaves;
  pageLanguage=english;libraryScan=scan;
  var dispatcher=Dispatcher;
  Task.Run(()=>{
   List<PointSave> found=null;string error=null;
   try{found=ReadLibrary(english,scan.Token);}
   catch(OperationCanceledException)when(scan.IsCancellationRequested){}
   catch(Exception e){error=e.Message;}
   if(dispatcher.HasShutdownStarted)return;
   dispatcher.BeginInvoke(new Action(()=>{
    scan.Dispose();
    if(scan!=libraryScan)return;
    libraryScan=null;
    if(page!=13||root!=activeSaves||english!=en)return;
    pagePoints=found;libraryError=error;
    if(found!=null&&focusAfterScan&&(storyTab==0||storyTab==6)){
     var visible=found.Where(x=>storyTab==6?InBatch(x):!OnlinePoint(x));
     offset=Math.Max(0,visible.ToList().FindIndex(x=>x.dir==currentPoint)/3);
    }
    focusAfterScan=false;
    Draw();
   }));
  });
 }
 void MissionPage(){
  if(pageLanguage!=en)InvalidateLibrary(focusAfterScan);
  var list=pagePoints;
  if(list==null){
   chosen=null;play.IsEnabled=false;play.Content=T("Kayıt seç","Select save");
   if(libraryError!=null){
    Note(libraryError);
    Add(Btn(T("Tekrar dene","Retry"),()=>{InvalidateLibrary(true);Draw();}));
   }else{
    Note(T("Kayıtlar arka planda okunuyor…","Reading saves in the background…"));
    if(libraryScan==null&&!busy)ReadLibraryAsync();
   }
   return;
  }
  var selected=list.Find(p=>p.dir==currentPoint)??list.FirstOrDefault();
  Func<string,TextBox> field=s=>new TextBox{Text=s,Background=C(bg),Foreground=C(ink),CaretBrush=C(mint),BorderBrush=C("#393949"),Padding=M(10,7,10,7),FontSize=15,VerticalContentAlignment=System.Windows.VerticalAlignment.Center};
  var search=field(selected?.name??"");
  OnlineCard(list);
  DropSaves(list.Any(x=>x.dir.StartsWith(@"missions\full-")&&x.pct==100));
  Library(list,search);
  Section(T("GÖREV ADIYLA İNTERNETTE ARA","SEARCH ONLINE BY MISSION"));
  var url=field("");url.ToolTip="https://…/save.zip";
  var hint=Txt(T("ZIP ara, Internet Archive’da görev adıyla arar. Web’de ara tarayıcıyı açar.","Find ZIP searches Internet Archive by mission. Search web opens your browser."),13,sub);hint.TextWrapping=System.Windows.TextWrapping.Wrap;
  Add(Row(search,Line(Btn(T("ZIP ara","Find ZIP"),()=>SearchZip(search,url,hint),violet,bg),Btn(T("Web’de ara","Search web"),()=>{
    string q=search.Text.Trim();if(q==""){search.Focus();return;}
    Process.Start(new ProcessStartInfo("https://www.google.com/search?q="+Uri.EscapeDataString("\"GTA VI\" \""+q+"\" Xbox Larp save download ZIP")){UseShellExecute=true});
  }))));
  Add(hint);
  Section(T("ARŞİVE KAYIT EKLE","ADD TO ARCHIVE"));
  Add(Row(url,Line(Btn(T("Bağlantıdan indir","Download ZIP"),()=>LoadPoints(url.Text.Trim())))));
  Note(T("Güvendiğin bir JHX kayıt ZIP’i seç veya GitHub Releases ya da archive.org bağlantısını yapıştır (64 MB). İçe aktarma ana kayıtları değiştirmez.","Choose a trusted JHX save ZIP or paste a direct GitHub Releases or archive.org link (64 MB). Your main saves stay intact."));
 }
}
