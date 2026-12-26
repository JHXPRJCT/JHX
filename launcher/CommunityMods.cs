using System;
using System.IO;
using System.IO.Compression;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
partial class JHX {
 bool browsingMods;
 string browseQuery="";
 int browseCat,browseOffset;
 UniformGrid browseList;
 TextBox browseInput;
 const string CommunityHost="https://gta6-mods.fr/en/";
 class CommunityMod {
  public string slug,name,hint,key,date;
  public int id,cat;
  public bool external;
  public string Url=>CommunityHost+slug+"/";
  public CommunityMod(string row){
   var f=row.Split('\t');
   id=int.Parse(f[0]);cat=int.Parse(f[1]);slug=f[2];name=f[3];hint=f[4];key=f[5];external=f[6]=="publisher";date=f[7];
   if(f.Length!=8||cat<1||cat>18||!Regex.IsMatch(slug,@"\A(?:[a-z0-9_-]|%[0-9a-f]{2}){1,220}\z")||
      Regex.IsMatch(slug,@"%(?![89a-f])")||name.Length==0)throw new InvalidDataException("Mod #"+id);
  }
  public string Download(string html){
   var match=Regex.Match(html,@"href=[""']"+Regex.Escape(Url)+@"(telechargement/[0-9]{1,12}/)(?:#actuelle)?[""']",RegexOptions.IgnoreCase,TimeSpan.FromSeconds(1));
   return match.Success?Url+match.Groups[1].Value:Url;
  }
 }
 static readonly Lazy<CommunityMod[]> ModIndex=new Lazy<CommunityMod[]>(()=>{
  using(var r=new StreamReader(typeof(JHX).Assembly.GetManifestResourceStream("community.tsv")))
   return r.ReadToEnd().Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries).Select(s=>new CommunityMod(s)).ToArray();
 });
 string[] BrowseCategories=>en?
  new[]{"All","Trainers","Drones","Vehicles","Character","Graphics","Tools","Weapons","Homes","World","Police","Jobs","Economy","Audio","HUD & phone","NPCs & pets","Gameplay","Languages","Other"}:
  new[]{"Tümü","Trainer","Drone","Araçlar","Karakter","Grafik","Yardımcılar","Silah","Ev ve garaj","Dünya","Polis","Görevler","Ekonomi","Ses","Arayüz ve telefon","NPC ve hayvan","Oynanış","Dil","Diğer"};
 string BrowseNeeds(CommunityMod m){
  if(m.key!="")return T("Gereken · ","Needs · ")+ModNeeds(m.key);
  if(m.hint=="@")return T("Yükleyici · Ayrıntılar mod sayfasında","Loader · See the mod page");
  if(m.hint=="")return T("Gereksinim doğrulanamadı · Kurulum sayfasına bak","Unconfirmed · Check the installation guide");
  if(m.hint.StartsWith("?"))return T("İsteğe bağlı · ","Optional · ")+m.hint.Substring(1);
  if(m.hint.StartsWith("~"))return T("Kılavuzda geçenler · ","Guide mentions · ")+m.hint.Substring(1);
  return T("Gereken · ","Needs · ")+m.hint.Replace(" / ~",T(" · Kılavuzda ayrıca "," · Guide also mentions "));
 }
 static void PublisherPage(string url){
  if(!url.StartsWith(CommunityHost,StringComparison.Ordinal))throw new InvalidDataException("URL");
  Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
 }
 static string ResolveCommunity(CommunityMod m){
  var q=(HttpWebRequest)WebRequest.Create(m.Url);
  q.AllowAutoRedirect=false;q.Timeout=12000;q.ReadWriteTimeout=12000;
  q.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
  q.UserAgent="JHXlauncher/1.3.9";q.UseDefaultCredentials=false;
  using(var resp=(HttpWebResponse)q.GetResponse()){
   if(resp.StatusCode!=HttpStatusCode.OK||resp.ContentLength>4000000)return m.Url;
   using(var stream=resp.GetResponseStream())using(var bytes=new MemoryStream()){
    byte[] buf=new byte[32768];int len;
    while((len=stream.Read(buf,0,buf.Length))>0){
     if(bytes.Length+len>4000000)return m.Url;
     bytes.Write(buf,0,len);
    }
    return m.Download(Encoding.UTF8.GetString(bytes.ToArray()));
   }
  }
 }
 async void OpenCommunity(CommunityMod mod){
  if(!IsEnabled||busy)return;
  try{
   Idle();IsEnabled=false;status.Text=T("Güncel sürüm aranıyor…","Checking the current release…");
   var link=await Task.Run(()=>ResolveCommunity(mod));
   if(!IsLoaded||busy)return;
   PublisherPage(link);
   status.Text=link==mod.Url?T("Mod sayfası açıldı.","Opened the listing."):T("İndirme sayfası açıldı. Kurulum elle yapılır.","Opened the download page. Install manually.");
  }catch(Exception ex){IsEnabled=true;Error(ex);}
  finally{IsEnabled=true;}
 }
 const int BrowsePageSize=12;
 static ZipArchive PhotoArchive()=>new ZipArchive(typeof(JHX).Assembly.GetManifestResourceStream("community-covers.zip"),ZipArchiveMode.Read,false);
 static BitmapImage ReadPhoto(ZipArchive photos,int id,int width){
  var entry=photos.GetEntry(id.ToString(System.Globalization.CultureInfo.InvariantCulture)+".jpg");
  if(entry==null||entry.Length>1024*1024)throw new InvalidDataException("Cover "+id);
  using(var stream=entry.Open())using(var bytes=new MemoryStream()){
   stream.CopyTo(bytes);bytes.Position=0;
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
   image.DecodePixelWidth=width;image.StreamSource=bytes;image.EndInit();image.Freeze();return image;
  }
 }
 void ShowCommunityPhoto(CommunityMod m){
  if(busy)return;
  BitmapImage source;
  using(var photos=PhotoArchive())source=ReadPhoto(photos,m.id,720);
  var image=new Image{Source=source,Stretch=Stretch.Uniform,Margin=new Thickness(10)};
  var view=new Window{Owner=this,Title=m.name,Width=Math.Min(1020,Width),Height=Math.Min(655,Height),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=C(bg),Content=image};
  view.KeyDown+=(w,k)=>{if(k.Key==Key.Escape)view.Close();};
  image.MouseLeftButtonUp+=(s,e)=>view.Close();
  DialogMotion(view);view.ShowDialog();
 }
 FrameworkElement CommunityTile(ZipArchive photos,CommunityMod m,string category,StackPanel actions){
  var picture=ReadPhoto(photos,m.id,448);
  var background=new ImageBrush(picture){Stretch=Stretch.UniformToFill};
  var frame=new Border{Background=background,CornerRadius=new CornerRadius(12,12,0,0),Height=155,Focusable=true,Cursor=Cursors.Hand};
  frame.SizeChanged+=(s,e)=>{if(e.WidthChanged&&e.NewSize.Width>1)frame.Height=Math.Round(e.NewSize.Width*9/16);};
  var categoryLabel=Box(Txt(category,11,mint,true),"#EB171926",6,7);
  categoryLabel.Margin=M(10,0,0,9);categoryLabel.VerticalAlignment=VerticalAlignment.Bottom;categoryLabel.HorizontalAlignment=HorizontalAlignment.Left;
  frame.Child=categoryLabel;
  string preview=T("Görseli büyüt","Enlarge preview");
  frame.ToolTip=preview;AutomationProperties.SetName(frame,preview+" · "+m.name);
  frame.MouseLeftButtonUp+=(s,e)=>Guard(()=>ShowCommunityPhoto(m));
  frame.KeyDown+=(s,e)=>{if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;Guard(()=>ShowCommunityPhoto(m));}};
  var title=Txt(m.name,15,ink,true);title.TextWrapping=TextWrapping.Wrap;title.LineHeight=19;title.Height=40;title.ToolTip=m.name;
  var needs=Txt(BrowseNeeds(m),12,m.hint==""&&m.key==""?sub:mint,true);
  needs.TextWrapping=TextWrapping.Wrap;needs.LineHeight=16;needs.Height=34;needs.ToolTip=needs.Text;
  var modified=Txt(m.date,11,sub);modified.Margin=M(0,0,0,6);
  var details=Stack(title,needs,modified,actions);details.Margin=M(12,9,10,12);
  var item=Box(Stack(frame,details),card,0,12);item.Tag=m.id;item.Margin=M(4,2,5,9);
  return item;
 }
 void BrowseMods(){
  catalogGrid=null;ModPhotos.Clear();
  var categories=BrowseCategories;
  var back=Btn(T("‹  JHX modları","‹  JHX mods"),()=>{browsingMods=false;Draw();},card,mint);
  var title=Txt(T("Topluluk kataloğu","Community catalog"),17,ink,true);
  Add(Row(title,back));
  var filters=new WrapPanel();
  for(int n=0;n<categories.Length;n++){
   int i=n;bool active=browseCat==i;
   var b=Btn(categories[n],()=>{browseCat=i;browseOffset=0;Draw();},active?violet:"#252539",active?bg:sub);
   b.FontSize=12;b.Padding=M(10,6,10,6);b.Margin=M(0,0,5,4);filters.Children.Add(b);
  }
  Add(filters);
  var search=browseInput=new TextBox{Text=browseQuery,Background=C(card),Foreground=C(ink),CaretBrush=C(mint),BorderBrush=C("#443D59"),Padding=M(9,7,9,7),FontSize=14,MaxLength=90};
  string placeholder=T("Mod veya bileşen ara","Find mod or component");
  AutomationProperties.SetName(search,placeholder);
  var label=Txt(placeholder,13,violet,true);label.Margin=M(0,0,10);
  var bar=new DockPanel();bar.Children.Add(label);bar.Children.Add(search);
  var counter=Txt("",13,mint,true);
  const int count=BrowsePageSize;
  int Columns(double w)=>w>=1280?4:w>=930?3:2;
  var list=browseList=new UniformGrid{Columns=Columns(Width-70)};
  list.SizeChanged+=(s,e)=>{int cols=Columns(e.NewSize.Width);if(cols!=list.Columns)list.Columns=cols;};
  Button prev=null,next=null;
  prev=Btn("‹",()=>{browseOffset--;Render();});next=Btn("›",()=>{browseOffset++;Render();});
  var paging=Line(prev,counter,next);paging.Margin=M(10,0);
  Add(Row(bar,paging));
  Note(T("JHX kartı kurulum seçeneklerini gösterir. Diğer indirmeler tarayıcıda açılır ve elle kurulur. Kılavuzda adı geçen her bileşen zorunlu olmayabilir.",
    "JHX cards show setup options. Other downloads open in your browser and need manual installation. A guide may mention optional components."));
  Add(list);
  void Render(){
   string q=Term(browseQuery.Trim());
   var rows=ModIndex.Value.Where(m=>(browseCat==0||m.cat==browseCat)&&(q==""||Term(m.name+" "+m.key+" "+BrowseNeeds(m)+" "+categories[m.cat]).Contains(q))).ToArray();
   int last=Math.Max(0,(rows.Length-1)/count);
   browseOffset=Math.Max(0,Math.Min(last,browseOffset));
   prev.IsEnabled=browseOffset>0;next.IsEnabled=browseOffset<last;
   counter.Text=rows.Length+T(" mod"," mods")+"    ·    "+(browseOffset+1)+" / "+(last+1);
   list.Children.Clear();
   if(rows.Length==0)list.Children.Add(Txt(T("Eşleşme yok.","No results."),14,sub));
   if(rows.Length==0)return;
   using(var photos=PhotoArchive())foreach(var m in rows.Skip(browseOffset*count).Take(count)){
    bool jhx=m.key!="";
    var info=Btn(T("Sayfa","Page"),()=>PublisherPage(m.Url));info.Padding=M(10,8,10,8);
    var actions=Line(info);
    string dep=m.hint.Contains("Menyoo")?"menu":m.hint.Contains("Kerosene")?"kerosene":m.hint.Contains("WorldSmith")?"world":m.hint.Contains("Homestead")?"Homestead":"";
    if(dep!=""){
     var open=Btn(dep=="menu"?"Menyoo":dep=="kerosene"?"Kerosene":dep=="world"?"WorldSmith":"Homestead",()=>Jump(12,0,dep),"#24383C",mint);
     open.Padding=M(8,8,8,8);open.Margin=M(0,0,6);open.ToolTip=T("İlgili JHX kartına git","Open related JHX card");
     actions.Children.Add(open);
    }
    if(jhx||!m.external){
     var go=Btn(jhx?T("JHX kartı","JHX card"):T("İndir ↗","Get ↗"),()=>{
      if(jhx)Jump(12,0,m.key=="voices"&&!CanUseDLSS?"voicesAlt":m.key);else OpenCommunity(m);
     },jhx?violet:"#39314E",jhx?bg:ink);
     go.Padding=M(11,8,11,8);go.Margin=M(0,0,6);go.MinWidth=84;
     go.ToolTip=jhx?T("Kurulum ve güncelleme seçenekleri","Installation and update options"):T("Güncel paketin indirme sayfasını aç","Open current download page");
     actions.Children.Add(go);
    }else info.Content=T("Yayıncı sayfası ↗","Publisher page ↗");
    foreach(Button b in actions.Children){b.FontSize=13;b.Padding=M(10,8,10,8);b.MinWidth=0;}
    list.Children.Add(CommunityTile(photos,m,categories[m.cat],actions));
   }
  }
  search.TextChanged+=(s,e)=>{browseQuery=search.Text;browseOffset=0;Render();};
  Render();
 }
}
