using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class JHX {
 class Story {
  public string id,title;
  public int order;
 }
 static string StoryKey(string title){
  var key=Regex.Replace(title.ToLowerInvariant(),@"[^\p{L}\p{N}]","");
  return key=="cloninkeysmakings"?"stealthezorrussoforrandy":key;
 }
 static Story[] LoadStory(){
  using(var r=new StreamReader(typeof(JHX).Assembly.GetManifestResourceStream("story.tsv"))){
   return r.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
     .Select((s,i)=>new Story{id=s.Split('|')[0],title=s.Split('|')[1],order=i}).ToArray();
  }
 }
 static readonly Story[] StoryList=LoadStory();
 static readonly Story[] ExtraStory=new[]{"Behind on Payments","Building a Life","Play Nurse","The End of the Road","Twist Wrist, Smash, Grab"}.Select((name,i)=>new Story{id="X"+i,title=name,order=999}).ToArray();
 static readonly Dictionary<string,Story> StoryLookup=StoryList.Concat(ExtraStory).ToDictionary(x=>StoryKey(x.title));
 static Story MatchStory(string title){Story m;return StoryLookup.TryGetValue(StoryKey(title),out m)?m:null;}
 static Story ForSave(PointSave p)=>p.startId==null?MatchStory(p.name):StoryList.FirstOrDefault(x=>x.id==p.startId);
 string marking;
 void Pin(PointSave p,Story m){
  Idle();currentPoint=CopyPoint(p,@"missions\start-"+m.id.Replace(".","-")+"-"+Stamp);marking=null;FocusImport();
 }
 static Border Shot(Story m){
  var tile=new Border{Height=99,CornerRadius=new CornerRadius(7),Background=C("#30344B")};
  if(m==null){tile.Child=Txt("  JHX    /    ASAV",17,violet,true);return tile;}
  using(var stream=typeof(JHX).Assembly.GetManifestResourceStream("shot"+m.id+".image")){
   var photo=new BitmapImage();photo.BeginInit();photo.CacheOption=BitmapCacheOption.OnLoad;photo.StreamSource=stream;photo.EndInit();photo.Freeze();
   tile.Background=new ImageBrush(photo){Stretch=Stretch.UniformToFill};
  }
  return tile;
 }
 int storyTab,offset;
 string[] lastBatch=new string[0];
 bool InBatch(PointSave p)=>lastBatch.Any(root=>p.dir.StartsWith(root,StringComparison.OrdinalIgnoreCase));
 void Recent(IEnumerable<string> paths){
  lastBatch=paths.Select(path=>path.Substring(0,path.IndexOf(StoryRoot,StringComparison.OrdinalIgnoreCase))).Distinct().ToArray();
  storyTab=6;wanted="";offset=Math.Max(0,Points().Where(InBatch).ToList().FindIndex(x=>x.dir==currentPoint)/3);
 }
 string wanted="";
 PointSave chosen;
 void PlaySelected(){
  if(page==13&&chosen!=null)StartSession(chosen);else Launch();
 }
 void Library(List<PointSave> points,TextBox search){
  chosen=points.Find(p=>p.dir==currentPoint)??points.FirstOrDefault();
  int localCount=points.Count(x=>!OnlinePoint(x));
  if(localCount==0&&storyTab==0)storyTab=points.Count==0?1:7;
  var categories=new List<string>{T("Kayıtlarım","My saves")+"  ·  "+localCount};
  for(int i=1;i<=5;i++)categories.Add(T("Bölüm ","Chapter ")+i);
  var groups=points.Where(OnlinePoint).GroupBy(x=>x.name).OrderBy(g=>g.Min(x=>x.pct)).ToArray();
  if(lastBatch.Length>0)categories.Add(T("Son eklenenler","Latest import")+"  ·  "+points.Count(InBatch));
  if(groups.Length>0)categories.Add(T("Topluluk","Community")+"  ·  "+groups.Length);
  int cloud=categories.Count-1;
  if(storyTab==7&&groups.Length==0)storyTab=0;
  var pick=Select(categories.ToArray(),storyTab==7?cloud:storyTab,i=>{storyTab=groups.Length>0&&i==cloud?7:i;offset=0;wanted="";currentPoint=null;Draw();});pick.Width=194;
  var entries=storyTab==7?groups.Select(g=>new{m=MatchStory(g.Key),p=g.FirstOrDefault(x=>x.dir==currentPoint)??g.First()}).ToList():
    storyTab==0||storyTab==6?points.Where(p=>storyTab==0?!OnlinePoint(p):InBatch(p)).Select(p=>new{m=ForSave(p),p}).ToList():
    StoryList.Where(m=>m.id.StartsWith(storyTab+".")).Select(m=>new{m,p=points.FirstOrDefault(x=>ForSave(x)==m)}).ToList();
  int limit=(entries.Count-1)/3;
  offset=Math.Min(limit,Math.Max(0,offset));
  if(!entries.Skip(offset*3).Take(3).Any(x=>wanted!=""?x.m?.title==wanted:x.p!=null&&x.p==chosen)){
   var first=entries.Skip(offset*3).FirstOrDefault();chosen=first?.p;wanted=chosen==null?first?.m?.title??"":"";currentPoint=chosen?.dir;
  }
  var prev=Btn("‹",()=>{offset--;Draw();});prev.IsEnabled=offset>0;
  var next=Btn("›",()=>{offset++;Draw();});next.IsEnabled=offset<limit;
  var pager=Line(prev,Txt((offset+1)+"  /  "+(limit+1),14,sub,true),next);
  if(storyTab==7){
   var jump=Select(groups.Select(g=>g.Key+"  ·  "+g.Count()).ToArray(),Array.FindIndex(groups,g=>g.Key==chosen?.name),i=>{currentPoint=groups[i].First().dir;offset=i/3;Draw();});jump.Width=270;
   Add(Row(Line(pick,jump),pager));
  }else Add(Row(Line(pick,Btn(T("Yenile","Refresh"),()=>{onlineCache=null;Draw();}),Txt(T("91 ana görev","91 story missions"),13,sub)),pager));
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Rows=1};
  foreach(var entry in entries.Skip(offset*3).Take(3)){
   var m=entry.m;var p=entry.p;
   string name=m?.title??p.name;
   bool active=wanted!=""?name==wanted:p!=null&&p==chosen;
   var label=Txt((m==null||m.id.StartsWith("X")?"":m.id+"    ")+name,14,active?violet:ink,true);label.Margin=M(0,7,0,4);
   var details=Txt(p==null?T("Kayıt yok   ·   İnternette ara","No save   ·   Find online"):p.source+"    /    "+p.pct.ToString("0.#")+"%    ·    "+p.slot.Substring(4,4),12,p==null?sub:mint);
   var select=Btn("",()=>{
    if(p==null){wanted=name;currentPoint=null;}
    else{wanted="";currentPoint=p.dir;}
    Draw();
   },active?"#352F50":card);
   if(storyTab==7)details.Text=groups.First(g=>g.Key==name).Count()+T(" kayıt"," saves")+"    ·    "+p.pct.ToString("0.#")+"%";
   select.ToolTip=p?.Label??name;
   select.HorizontalContentAlignment=HorizontalAlignment.Stretch;select.Padding=M(9,9,9,9);select.Height=166;
   select.Content=Stack(Shot(m),label,details);select.Margin=M(0,0,8,0);grid.Children.Add(select);
  }
  Add(grid);
  if(wanted!=""){chosen=null;search.Text=wanted;}
  else search.Text=chosen==null?"":ForSave(chosen)?.title??chosen.name;
  if(chosen!=null){
   var selected=chosen;
   if(storyTab==7){
    var slots=groups.First(g=>g.Key==chosen.name).ToArray();
    var choices=Select(slots.Select((x,i)=>(i+1)+" / "+slots.Length+"    ·    "+x.pct.ToString("0.##")+"%    ·    "+(x.time>0&&x.time<32503680000?DateTimeOffset.FromUnixTimeSeconds(x.time).LocalDateTime.ToString("dd.MM.yyyy  HH:mm:ss"):x.slot)+"    ·    "+x.slot).ToArray(),Array.IndexOf(slots,chosen),i=>{currentPoint=slots[i].dir;Draw();});choices.Width=450;
    Add(Row(choices,Btn(T("Bu kayıttan başlat","Play from save"),()=>StartSession(selected),violet,bg)));
   }else{
   var detail=Txt(selected.Label,14,mint,true);detail.ToolTip=selected.Label;
   Add(Row(detail,Line(Btn(T("Arşive kopyala","Keep a copy"),()=>{
    Idle();currentPoint=CopyPoint(selected,@"missions\"+Stamp);storyTab=0;offset=Points().Where(p=>!OnlinePoint(p)).ToList().FindIndex(p=>p.dir==currentPoint)/3;Draw();
   }),Btn(T("Bu kayıttan başlat","Play from save"),()=>StartSession(selected),violet,bg))));
   if(marking==selected.dir){
    int index=Math.Min(StoryList.Length-1,ForSave(selected)?.order??0);
    var select=Select(StoryList.Select(x=>x.id+"   "+x.title).ToArray(),index,i=>index=i);select.Width=330;
    Add(Line(select,Btn(T("Başlangıç olarak sakla","Save as start"),()=>{Pin(selected,StoryList[index]);Draw();},violet,bg),Btn(T("İptal","Cancel"),()=>{marking=null;Draw();})));
   }else Add(Line(Btn(T("Görev başlangıcı ata","Assign mission start"),()=>{marking=selected.dir;Draw();}),Txt(T("Görevden önce aldığın kaydı seç.","Select a save made before the mission."),13,sub)));
   }
   play.Content=JhxPlayLabel(T("Seçili kayıt","Play save"));
  }else{
   play.IsEnabled=false;play.Content=T("Kayıt seç","Select save");
   Note(wanted==""?T("Kayıt ekle veya bir görev seç.","Import a save or choose a mission."):wanted+T(" için kayıt yok. Aşağıdan ara veya dosya ekle."," has no save. Search below or add one."));
  }
  Note(T("Her kart bir kayıt anını açar. Ad son biten görevi gösterebilir. Tekrar için görevden önceki kaydı seç. Ana ilerlemen ayrı kalır.","Each save opens its stored point. The title may be the last completed mission. Pick an earlier save to replay it. Main progress stays separate."));
 }
 void FocusImport(){
  wanted="";storyTab=0;offset=Math.Max(0,Points().Where(p=>!OnlinePoint(p)).ToList().FindIndex(x=>x.dir==currentPoint)/3);
 }
}
