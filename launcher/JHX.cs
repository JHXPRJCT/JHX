using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Shell;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Diagnostics;
using System.Reflection;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading;
using System.Windows.Threading;
using IO=System.IO.Path;
using Microsoft.Win32;
[assembly:AssemblyTitle(JHX.DisplayName)]
[assembly:AssemblyProduct("JHX")]
[assembly:AssemblyCompany("JHX")]
[assembly:AssemblyVersion(JHX.ReleaseNumber)]
partial class JHX:Window {
 internal const string ReleaseNumber="1.3.9",DisplayName="JHX "+ReleaseNumber;
 const string ink="#FFFFFF",sub="#B9BBCB",violet="#C28AFF",mint="#72EDC7",card="#191B2C",bg="#0B0D17";
 StackPanel body;TextBlock status;Button play;
 static Brush C(string s)=> (Brush)new BrushConverter().ConvertFromString(s);
 static Thickness M(double x=0,double y=0,double r=0,double b=0)=>new Thickness(x,y,r,b);
 static TextBlock Txt(string text,double size=14,string color=ink,bool bold=false)=>new TextBlock{Text=text,Foreground=C(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 static Border Box(UIElement child,string color=card,int pad=16,int radius=12)=>new Border{Background=C(color),CornerRadius=new CornerRadius(radius),Child=child,Padding=new Thickness(pad)};
 static StackPanel Stack(params UIElement[] children){var st=new StackPanel();foreach(var el in children)st.Children.Add(el);return st;}
 static DockPanel Row(UIElement left,UIElement right){
  var d=new DockPanel();DockPanel.SetDock(right,Dock.Right);d.Children.Add(right);d.Children.Add(left);return d;
 }
 static StackPanel Line(params FrameworkElement[] els){var l=new StackPanel{Orientation=Orientation.Horizontal};foreach(var e in els){e.Margin=M(0,0,8);l.Children.Add(e);}return l;}
 Button Btn(string label,Action fn,string color="#2B2C3D",string fg=ink){
  var btn=new Button{Content=label,Background=C(color),Foreground=C(fg),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  btn.Click+=(s,a)=>Guard(fn);Wire(btn);return btn;
 }
 void Guard(Action a){try{a();}catch(Exception e){Error(e);}}
 void Error(Exception e)=>MessageBox.Show(this,e.Message,DisplayName,MessageBoxButton.OK,MessageBoxImage.Warning);
 const int QualityS=8;
 string[] Slots=>new[]{T("JHX  ·  Orijinal","JHX  ·  Original"),T("Şehir  ·  Native","City  ·  Native"),T("Native  ·  1080p","Native  ·  1080p"),T("Minimum","Minimum"),T("Maksimum","Maximum"),T("Otomatik  ·  Önerilen","Auto  ·  Recommended"),T("4 GB  ·  Net harita","4 GB  ·  Clear world"),T("Laptop  ·  4–8 GB","Laptop  ·  4–8 GB"),T("Series S · DLSS Kalite","Series S · DLSS Quality")};
 static bool LightKey(string key)=>key=="lighting_quality"||key=="global_illumination_quality";
 bool GuardLocalShadows()=>v["localShadowGuard"]=="1"&&v["rt_local_shadows"]=="medium";
 string EffectiveQuality(string key){
  if(key=="rt_local_shadows"&&GuardLocalShadows())return "default";
  string value=v[key];
  return v["nightLighting"]=="1"&&LightKey(key)&&(value=="default"||value=="low")?"medium":value;
 }
 static bool NightPreset(int index,long mb)=>index!=3&&index!=6&&index!=QualityS&&(mb==0||mb>=5500);
 void ResetSlot(){
  v=new Dictionary<string,string>(defaults);
  v["nightLighting"]=NightPreset(slot,vram)?"1":"0";
  if(slot==QualityS){
   v["FRAME_RATE"]="40";
   v["lighting_quality"]=v["global_illumination_quality"]="medium";
   v["JHX_DYNAMIC"]="1";
   return;
  }
  if(slot==0)return;
  if(slot==7){MobilePreset();return;}
  if(ClearProfile){ClearWorld();return;}
  v["UPSCALER_SCALE"]="native";v["scaling_mode"]="1/1";if(slot!=5)v["SHARPENING"]="off";v["motion_blur"]="off";
  if(slot==5)Recommend();else v["UPSCALER"]="off";if(!gpu.ToUpperInvariant().Contains("NVIDIA"))v["REFLEX"]="off";if(slot==3||slot==4){
   bool high=slot==4;
   v["console"]=high?"series-x":"series-s";
   v["RESOLUTION"]=high?"3840x2160":"1280x720";
   v["budget"]=high?"default":"2500";v["vehicle_hd_count"]=high?"default":"1";
   v["TEXTURE_DETAIL"]=high?"full":"2 levels down";
   v["lod_scale"]=high?"1.5":"0.5";v["grass_lod"]=high?"1.5":"0.25";
   foreach(var k in options.Where(a=>a[1]==quality).Select(a=>a[0]))v[k]=high?"ultra":"low";
  }
  if(slot==1){
   v["RESOLUTION"]="1664x936";v["lod_scale"]="0.75";v["grass_lod"]="0.5";v["vehicle_hd_count"]="2";
   v["directional_shadow_quality"]="low";v["reflection_quality"]="low";v["mirror_quality"]="low";v["volumetrics_quality"]="low";
  }
 }
 ComboBox Select(string[] names,int index,Action<int> action){
  var cb=new ComboBox{ItemsSource=names,SelectedIndex=Math.Max(0,index)};
  PopupMotion(cb);cb.SelectionChanged+=(s,e)=>{if(cb.SelectedIndex>=0)action(cb.SelectedIndex);};
  cb.PreviewMouseWheel+=(s,e)=>{if(!cb.IsDropDownOpen){e.Handled=true;var args=new MouseWheelEventArgs(e.MouseDevice,e.Timestamp,e.Delta){RoutedEvent=UIElement.MouseWheelEvent};((UIElement)cb.Parent)?.RaiseEvent(args);}};
  return cb;
 }
 void Browse(){
  if(busy)return;
  var d=new OpenFileDialog{Title=T("Oyun dosyasını seç","Select game executable"),FileName=gameExe,Filter="Xbox Series |"+gameExe};
  if(HasGame)d.InitialDirectory=dir;
  if(d.ShowDialog(this)==true&&String.Equals(IO.GetFileName(d.FileName),gameExe,StringComparison.OrdinalIgnoreCase)){
   string folder=IO.GetDirectoryName(d.FileName);Write(P("game-dir.txt"),folder);dir=folder;Draw();
  }
 }
 bool Confirm(){FlushChanges();return true;}
 void Open(string name){string d=P(name);Directory.CreateDirectory(d);Process.Start(new ProcessStartInfo(d){UseShellExecute=true});}
 void Update(){
  if(status!=null)status.Text=busy?T("Oyun açık","Running"):dirty?T("Kaydediliyor…","Saving…"):Ready?T("Başlatmaya hazır","Ready to play"):T("Kurulum gerekli","Setup needed");
 }
 void Draw(){
  if(launchStage!=0)return;
  if(page!=13&&libraryScan!=null)InvalidateLibrary();
  string[] tabs=en?new[]{"Play","Display","Graphics","Controls","Advanced","Setup","Sessions","Saves & Shaders","Shaders","FPS map","Frame generation","Performance","Mods","Mission saves","Language Center","","Online"}:new[]{"Oyna","Görüntü","Grafik","Kontroller","Gelişmiş","Kurulum","Oturumlar","Kayıt ve Shader","Shader","FPS haritası","Kare üretimi","Performans","Modlar","Görev kayıtları","Dil Merkezi","","Online"};
  string[] glyphs={"\uE768","\uE7F4","\uE91B","\uE7FC","\uE9E9","\uE8B7","\uE9D9","\uE74E","\uE9F9","\uE909","\uE7F8","\uE945","\uE74C","\uE823","\uE774","\uE7B8","\uE774"};
  tabs[0]=T("Ana sayfa","Home");glyphs[0]="\uE80F";
  tabs=tabs.Concat(new[]{T("Güncellemeler","Updates"),T("Ayarlar","Settings"),QuickLabel,T("Görünüm","Appearance")}).ToArray();
  freezeScene?.Invoke();freezeScene=null;spaceLabel=null;
  if(page!=0)StopDiskCheck();
  edition=null;if(page!=19)quick=null;
  if(page!=8){info=detail=notice=memInfo=null;progress=null;}
  refreshDirectoryView=null;nameEditor=null;serverSearch=null;
  var main=new DockPanel{Margin=page==0||page==16?M():M(29,13,22,14)};
  Content=ShellJhx(main,tabs);
  upgrade=Btn("",CheckRelease);upgrade.IsEnabled=!busy;PaintRelease();
  status=Txt("",13,sub);
  play=JhxPlay();
  body=new StackPanel{Margin=M(0,0,8,2),IsEnabled=!busy||page==6||page==8};
  if(page!=12){browseList=null;browseInput=null;catalogGrid=null;ModPhotos.Clear();}
  if(page==0){Update();Landing(main);RefreshStats();return;}
  if(page==16){OnlinePage(main);return;}
  var pick=Flat(T("Profil seç","Choose profile"),ChooseProfile,Pair("\uE77B",ProfileTitle,14,"#E1C5FF"));
  pick.Padding=M(16,10,16,10);pick.Background=C("#292339");pick.IsEnabled=!busy;
  var title=Txt(tabs[page],26,ink,true);
  var back=Flat(T("Tüm ayarlar","All settings"),()=>NavigateJhx(18),Glyph("\uE72B",18,violet));
  back.Padding=M(8,10,8,10);
  FrameworkElement head=page==18?SettingsHeading(title,pick):(FrameworkElement)Row(Line(back,title),pick);head.Margin=M(0,0,8,13);DockPanel.SetDock(head,Dock.Top);main.Children.Add(head);
  var bottom=Row(status,page==17?Line():Line(play));bottom.Margin=M(0,11,0,0);DockPanel.SetDock(bottom,Dock.Bottom);main.Children.Add(bottom);
  main.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=body});Update();
  switch(page){case 17:ReleasePage();break;case 18:SettingsPage(glyphs);break;case 19:PresetsPage();break;case 20:Appearance();break;case 1:Display();break;case 2:GraphicsPage();break;case 3:ControlsPage();break;case 4:Advanced();break;case 5:Setup();break;case 6:Sessions();break;case 7:FilesPage();break;case 8:ShaderPage();break;case 9:MapPage();break;case 10:FramePage();break;case 11:PerfPage();break;case 12:ModsPage();break;case 13:MissionPage();break;case 14:LanguageCenter();break;}RefreshStats();
 }
 void Add(FrameworkElement e){e.Margin=M(0,0,0,11);body.Children.Add(e);}
 void Note(string s){var t=Txt(s,13,sub);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=20;Add(t);}
 void Section(string s)=>Add(Txt(s,12,violet,true));
 string NameFor(string s){
  switch(s){
   case "default":return T("Varsayılan","Default");case "0":case "off":return T("Kapalı","Off");case "on":return T("Açık","On");case "auto":return T("Otomatik","Auto");
   case "series-s":return "Series S";case "series-x":return "Series X";case "ps4":return "DualShock 4";case "ps5":return "DualSense";case "playstation":return "PlayStation";case "keys":return T("Klavye + fare","Keyboard + mouse");case "xbox":return "Xbox";
   case "low":return T("Düşük","Low");case "medium":return T("Orta","Medium");case "high":return T("Yüksek","High");case "quality":return T("Kalite","Quality");case "balanced":return T("Dengeli","Balanced");case "ultra performance":return T("Ultra Performans","Ultra Performance");case "ultra quality":return T("Ultra Kalite","Ultra Quality");case "performance":return T("Performans","Performance");
   case "borderless":return T("Kenarlıksız","Borderless");case "windowed":return T("Pencere","Windowed");case "unlimited":return T("Sınırsız","Unlimited");
   case "native":return "Native  ·  1:1";case "xess":return "Intel XeSS";case "dlss":case "fsr":return s.ToUpperInvariant();
   default:return s.Length==0?s:char.ToUpperInvariant(s[0])+s.Substring(1);
  }
 }
 ComboBox Field(string key,string label,string options,string labels=null,bool compact=false){
  var values=options.Split('|');var names=labels==null?values.Select(NameFor).ToArray():labels.Split('|');
  var cb=Select(names,Array.IndexOf(values,v[key]),i=>{v[key]=values[i];ProfileEdited();Update();});
  if(compact){var t=Txt(label,12,sub,true);t.Margin=M(0,0,0,8);var wrap=Stack(t,cb);wrap.Margin=M(5,0,5,0);quick.Children.Add(wrap);}
  else{cb.Width=240;var b=Box(Row(Txt(label,14,ink,true),cb),card,10,10);b.Padding=M(17,10,12,10);b.Tag=key;Add(b);}
  return cb;
 }
 UniformGrid quick;
 const string res="1280x720|1664x936|1920x1080|2560x1080|2560x1440|3440x1440|3840x2160|5120x1440",fps="30|40|60|120|240|unlimited",quality="default|low|medium|high|ultra";
 static readonly Lazy<BitmapImage> Brand=EmbeddedImage("brand.png");
 static Lazy<BitmapImage> EmbeddedImage(string name)=>new Lazy<BitmapImage>(()=>{
  using(var stream=typeof(JHX).Assembly.GetManifestResourceStream(name)){
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
   image.StreamSource=stream;image.EndInit();image.Freeze();return image;
  }
 });
 void PresetsPage(){
  Note(Hardware);
  var scaling=v["UPSCALER"]=="off"?T("Kapalı","Off"):v["UPSCALER"].ToUpperInvariant()+" · "+NameFor(v["UPSCALER_SCALE"]);
  var optionsLink=Btn(T("Görüntü","Display")+"  ·  "+scaling+"   ›",()=>NavigateJhx(1),"#262338",violet);
  optionsLink.Padding=M(12,5,12,5);optionsLink.FontSize=13;
  Add(Row(Txt(QuickLabel,12,violet,true),optionsLink));
  quick=new UniformGrid{Rows=1,Columns=3};
  Field("console",T("Konsol","Console"),"series-s|series-x",null,true);
  var quickSize=Field("RESOLUTION",T("Çıktı çözünürlüğü","Output resolution"),res,null,true);
  Field("FRAME_RATE",T("FPS sınırı","FPS cap"),fps,null,true);
  Add(Box(quick,card,12));
  StreamBudget();
  quickSize.SelectionChanged+=(s,e)=>{if(page==19)Draw();};
  Dashboard();
  HomeLinks();
  if(Recommended!=""&&ActiveTranslation()=="off"){
   var suggestion=Txt(T("Windows diline uygun yama","Matches your Windows language")+"   ·   "+PackName(Recommended),14,mint,true);
   Add(Box(Row(suggestion,Btn(T("Dil Merkezi","Language Center")+"  →",()=>{page=14;Draw();})),card,12));
  }
  if(MeshRisk)Note(T("Bu kartta mesh shader desteği eksik olabilir. Geometri kaybı veya siyah ekran görülebilir.","This card may lack mesh shaders. Geometry may be missing or the screen may go black."));
  if(slot==QualityS)Note(T("Profil varsayılanları • 720p → 1080p DLSS Kalite, dinamik VRAM, en fazla 40 FPS. Kare üretimi kapalı.","Profile defaults • 720p → 1080p DLSS Quality, dynamic VRAM, 40 FPS cap. Frame generation off."));
  else if(slot==7)Note(T("Dizüstü için 936p, 1:1 ve dinamik VRAM. 60 FPS üst sınırdır. Kare üretimi kapalıdır.","Laptop defaults to 936p, native scaling and dynamic VRAM. 60 FPS is a cap. Frame generation starts off."));
  else if(ClearProfile)Note(T("4 GB profili karakter, aksesuar, saç ve efekt yükünü azaltır. Harita dokularını korumak için 1:1 ölçek önerilir.","The 4 GB preset reduces character, accessory, hair and effects detail. Keep 1:1 scaling for world clarity."));
  else Note(T("Değişiklikler otomatik kaydedilir ve oyunu açtığında uygulanır.","Changes save automatically and apply when you launch the game."));
 }




}



