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
[assembly:AssemblyTitle("JHXlauncher")]
[assembly:AssemblyProduct("JHX")]
[assembly:AssemblyVersion("1.3.3.0")]
partial class JHX:Window {
 const string ink="#F6F6FF",sub="#B0B1C6",violet="#CCAAFF",mint="#72EDC7",card="#1C1D29",bg="#12131D";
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
  btn.Click+=(s,a)=>Guard(fn);return btn;
 }
 void Guard(Action a){try{a();}catch(Exception e){Error(e);}}
 void Error(Exception e)=>MessageBox.Show(this,e.Message,"JHXlauncher",MessageBoxButton.OK,MessageBoxImage.Warning);
 string[] Slots=>new[]{T("JHX  ·  Orijinal","JHX  ·  Original"),T("Şehir  ·  Native","City  ·  Native"),T("Native  ·  1080p","Native  ·  1080p"),T("Minimum","Minimum"),T("Maksimum","Maximum"),T("Otomatik  ·  Önerilen","Auto  ·  Recommended"),T("4 GB  ·  Net harita","4 GB  ·  Clear world"),T("Laptop  ·  4–8 GB","Laptop  ·  4–8 GB")};
 static bool LightKey(string key)=>key=="lighting_quality"||key=="global_illumination_quality";
 // Only the reproduced Series X / 4K DLSS Performance path. Keep the saved choice intact.
 bool ShadowProfile()=>v["console"]=="series-x"&&v["RESOLUTION"]=="3840x2160"
  &&v["UPSCALER"]=="dlss"&&v["UPSCALER_SCALE"]=="performance"
  &&gpu.IndexOf("NVIDIA",StringComparison.OrdinalIgnoreCase)>=0;
 bool GuardLocalShadows()=>v["localShadowGuard"]=="1"&&ShadowProfile()&&v["rt_local_shadows"]=="medium";
 string EffectiveQuality(string key){
  if(key=="rt_local_shadows"&&GuardLocalShadows())return "default";
  string value=v[key];
  return v["nightLighting"]=="1"&&LightKey(key)&&(value=="default"||value=="low")?"medium":value;
 }
 static bool NightPreset(int index,long mb)=>index!=3&&index!=6&&(mb==0||mb>=5500);
 void ResetSlot(){
  v=new Dictionary<string,string>(defaults);
  v["nightLighting"]=NightPreset(slot,vram)?"1":"0";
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
 static ComboBox Select(string[] names,int index,Action<int> action){
  var cb=new ComboBox{ItemsSource=names,SelectedIndex=Math.Max(0,index)};
  cb.SelectionChanged+=(s,e)=>{if(cb.SelectedIndex>=0)action(cb.SelectedIndex);};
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
 bool Confirm(){
  if(!dirty)return true;
  var choice=MessageBox.Show(this,T("Profildeki değişiklikler kaydedilsin mi?","Save changes to this profile?"),"JHXlauncher",MessageBoxButton.YesNoCancel);
  if(choice==MessageBoxResult.Yes)Save();return choice!=MessageBoxResult.Cancel;
 }
 void Open(string name){string d=P(name);Directory.CreateDirectory(d);Process.Start(new ProcessStartInfo(d){UseShellExecute=true});}
 void Update(){
  if(status!=null)status.Text=busy?T("Oyun açık","Running"):dirty?T("Kaydedilmemiş ayarlar","Unsaved changes"):Ready?T("Başlatmaya hazır","Ready to play"):T("Kurulum gerekli","Setup needed");
 }
 void Draw(){
  string[] tabs=en?new[]{"Play","Display","Graphics","Controls","Advanced","Setup","Sessions","Saves & Shaders","Shaders","FPS map","Frame generation","Performance","Mods","Mission saves","Language Center"}:new[]{"Oyna","Görüntü","Grafik","Kontroller","Gelişmiş","Kurulum","Oturumlar","Kayıt ve Shader","Shader","FPS haritası","Kare üretimi","Performans","Modlar","Görev kayıtları","Dil Merkezi"};
  string[] glyphs={"\uE768","\uE7F4","\uE91B","\uE7FC","\uE9E9","\uE8B7","\uE9D9","\uE74E","\uE9F9","\uE909","\uE7F8","\uE945","\uE74C","\uE823","\uE774"};
  var root=new DockPanel{Background=C(bg)};Content=Frame(root);
  var sidebar=new DockPanel{Width=212,Background=C("#191A26")};DockPanel.SetDock(sidebar,Dock.Left);root.Children.Add(sidebar);
  var brand=new Image{Source=Brand.Value,Width=174,Height=43,Stretch=Stretch.Uniform,Margin=M(0,0,0,17)};
  System.Windows.Automation.AutomationProperties.SetName(brand,"JHX launcher");
  RenderOptions.SetBitmapScalingMode(brand,BitmapScalingMode.HighQuality);
  DockPanel.SetDock(brand,Dock.Top);sidebar.Children.Add(brand);
  upgrade=Btn("",CheckRelease);
  PaintRelease();
  upgrade.Padding=M(4,6,4,6);upgrade.FontSize=13;upgrade.Margin=M(0,4,0,7);upgrade.IsEnabled=!busy;
  var foot=Stack(upgrade,Txt("JHX   /   "+InstalledVersion.ToString(3)+" Hotfix",12,violet,true));foot.Margin=M(15,0,15,12);DockPanel.SetDock(foot,Dock.Bottom);sidebar.Children.Add(foot);
  var nav=Stack();sidebar.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=nav});
  foreach(int i in new[]{0,1,2,10,11,3,4,9,12,14,5,6,7,13,8}){
   int j=i;var b=Btn("",()=>{page=j;Draw();},page==i?"#392C50":"#191A26");
   var symbol=Txt(glyphs[i],17,page==i?violet:sub);symbol.FontFamily=new FontFamily("Segoe MDL2 Assets");symbol.Width=27;
   b.Content=Line(symbol,Txt(tabs[i],15,page==i?ink:sub,page==i));b.HorizontalContentAlignment=HorizontalAlignment.Left;
   b.Height=34;b.Margin=M(13,i==5?19:3,13);b.Padding=M(14,0);nav.Children.Add(b);
  }
  var main=new DockPanel{Margin=M(29,0,29,20)};root.Children.Add(main);
  var lang=Select(new[]{T("Otomatik","Automatic")+" · "+(SystemLanguage=="tr"?"TR":"EN"),"Türkçe","English"},uiMode=="auto"?0:uiMode=="tr"?1:2,
   i=>Guard(()=>{SetUiMode(new[]{"auto","tr","en"}[i]);Meta();languageStatus="";Draw();}));
  lang.Width=161;lang.ToolTip=T("Başlatıcı dili","Launcher language")+" · Windows "+WindowsTag;
  var top=Row(Txt(Hardware,13,sub,true),lang);top.Height=57;top.Background=Brushes.Transparent;top.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)DragMove();};DockPanel.SetDock(top,Dock.Top);main.Children.Add(top);
  var title=Txt(tabs[page],27,ink,true);
  var pick=Btn(Slots[slot]+"    ⌄",ChooseProfile,"#382338","#FFB7D7");pick.Width=235;pick.ToolTip=T("Profil seç","Choose a profile");pick.IsEnabled=!busy;
  var head=Row(title,Line(Txt(T("PROFİL","PROFILE"),11,sub,true),pick));head.Margin=M(0,0,0,20);DockPanel.SetDock(head,Dock.Top);main.Children.Add(head);
  status=Txt("",13,sub);var save=Btn(T("Kaydet","Save"),()=>{Save();Update();status.Text=T("Profil kaydedildi","Profile saved");});save.IsEnabled=!busy;
  play=Btn(busy?T("Çalışıyor","Running"):!HasGame?T("Oyun seç","Select game"):T("▶    Başlat","▶    Launch"),PlaySelected,violet,"#1A102A");
  play.Width=152;play.Height=47;play.FontSize=16;play.IsEnabled=!busy;
  var bottom=Row(status,Line(save,play));bottom.Margin=M(0,16,0,0);DockPanel.SetDock(bottom,Dock.Bottom);main.Children.Add(bottom);
  body=new StackPanel{Margin=M(0,0,8,2),IsEnabled=!busy||page==6||page==8};
  var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=body};
  main.Children.Add(scroll);Update();
  switch(page){case 0:Home();break;case 1:Display();break;case 2:GraphicsPage();break;case 3:ControlsPage();break;case 4:Advanced();break;case 5:Setup();break;case 6:Sessions();break;case 7:FilesPage();break;case 8:ShaderPage();break;case 9:MapPage();break;case 10:FramePage();break;case 11:PerfPage();break;case 12:ModsPage();break;case 13:MissionPage();break;case 14:LanguageCenter();break;}RefreshStats();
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
   case "native":return "Native  ·  1:1";case "dlss":case "fsr":return s.ToUpperInvariant();
   default:return s.Length==0?s:char.ToUpperInvariant(s[0])+s.Substring(1);
  }
 }
 ComboBox Field(string key,string label,string options,string labels=null,bool compact=false){
  var values=options.Split('|');var names=labels==null?values.Select(NameFor).ToArray():labels.Split('|');
  var cb=Select(names,Array.IndexOf(values,v[key]),i=>{v[key]=values[i];dirty=true;Update();});
  if(compact){var t=Txt(label,12,sub,true);t.Margin=M(0,0,0,8);var wrap=Stack(t,cb);wrap.Margin=M(5,0,5,0);quick.Children.Add(wrap);}
  else{cb.Width=240;var b=Box(Row(Txt(label,14,ink,true),cb),card,10,10);b.Padding=M(17,10,12,10);Add(b);}
  return cb;
 }
 UniformGrid quick;
 const string res="1280x720|1664x936|1920x1080|2560x1440|3440x1440|3840x2160|5120x1440",fps="30|40|60|120|240|unlimited",quality="default|low|medium|high|ultra";
 static readonly Lazy<BitmapImage> Brand=EmbeddedImage("brand.png");
 static readonly Lazy<BitmapImage> Cover=EmbeddedImage("cover.jpg");
 static Lazy<BitmapImage> EmbeddedImage(string name)=>new Lazy<BitmapImage>(()=>{
  using(var stream=typeof(JHX).Assembly.GetManifestResourceStream(name)){
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
   image.StreamSource=stream;image.EndInit();image.Freeze();return image;
  }
 });
 void Home(){
  var hero=new Grid{Height=212,ClipToBounds=true};
  hero.Background=new LinearGradientBrush(Color.FromRgb(46,32,90),Color.FromRgb(184,80,115),12);
  hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(28,GridUnitType.Star)});
  hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(72,GridUnitType.Star)});
  var art=new Border{Background=new ImageBrush(Cover.Value){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Top,Viewbox=new Rect(0,.09,1,.90),ViewboxUnits=BrushMappingMode.RelativeToBoundingBox}};
  RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
  Grid.SetColumn(art,1);hero.Children.Add(art);
  var shade=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
  shade.GradientStops.Add(new GradientStop(Color.FromRgb(23,17,42),0));
  shade.GradientStops.Add(new GradientStop(Color.FromRgb(34,20,52),.285));
  shade.GradientStops.Add(new GradientStop(Color.FromArgb(218,42,22,61),.39));
  shade.GradientStops.Add(new GradientStop(Color.FromArgb(0,55,22,69),.59));
  var badge=Txt("J H X     /     PC",12,mint,true);badge.Margin=M(0,0,0,15);
  var caption=Txt("Grand Theft Auto VI",29,ink,true);caption.Margin=M(0,0,0,8);
  var detail=Txt(HasGame?T("F10  Ayarlar     F9  Performans","F10  Settings     F9  Performance"):T("Başlamak için oyun dosyanı seç.","Select your game to begin."),14,"#DED7F4");
  var inner=Stack(badge,caption,detail);inner.VerticalAlignment=VerticalAlignment.Center;inner.Margin=M(25,0);
  var overlay=new Border{Background=shade,Child=inner};Grid.SetColumnSpan(overlay,2);hero.Children.Add(overlay);hero.SizeChanged+=(s,e)=>hero.Clip=new RectangleGeometry(new Rect(hero.RenderSize),16,16);
  Add(hero);
  if(Recommended!=""&&ActiveTranslation()=="off"){
   var suggestion=Txt(T("Windows diline uygun yama","Matches your Windows language")+"   ·   "+PackName(Recommended),14,mint,true);
   Add(Box(Row(suggestion,Btn(T("Dil Merkezi","Language Center")+"  →",()=>{page=14;Draw();})),card,12));
  }
  Section(T("HIZLI AYARLAR","QUICK SETTINGS"));
  quick=new UniformGrid{Rows=1,Columns=3};
  Field("console",T("Konsol","Console"),"series-s|series-x",null,true);
  Field("RESOLUTION",T("Çözünürlük","Resolution"),res,null,true);
  Field("FRAME_RATE",T("FPS sınırı","FPS cap"),fps,null,true);
  Add(Box(quick,card,12));
  Add(Box(Row(Stack(Txt(v["UPSCALER"]=="off"?T("Oyun ölçeği   /   ","Game scale   /   ")+NameFor(v["scaling_mode"]):NameFor(v["UPSCALER"])+"   /   "+NameFor(v["UPSCALER_SCALE"]),16,ink,true),Txt(NameFor(v["input"])+"    ·    "+(v["budget"]=="default"?NameFor("default"):v["budget"]+" MB"),13,sub)),Btn(T("Düzenle  ›","Edit  ›"),()=>{page=1;Draw();}))));
  Add(Btn(T("GPU desteğini kontrol et","Check GPU capabilities"),()=>{MessageBox.Show(this,MeshReport(),"JHX · Direct3D 12");}));
  if(MeshRisk)Note(T("Bu kartta mesh shader desteği eksik olabilir. Geometri kaybı veya siyah ekran görülebilir.","This card may lack mesh shaders. Geometry may be missing or the screen may go black."));
  if(slot==7)Note(T("Dizüstü için 936p, 1:1 ve dinamik VRAM. 60 FPS üst sınırdır. Kare üretimi kapalıdır.","Laptop defaults to 936p, native scaling and dynamic VRAM. 60 FPS is a cap. Frame generation starts off."));
  else if(ClearProfile)Note(T("4 GB profili karakter, aksesuar, saç ve efekt yükünü azaltır. Harita dokularını korumak için 1:1 ölçek önerilir.","The 4 GB preset reduces character, accessory, hair and effects detail. Keep 1:1 scaling for world clarity."));
  else Note(slot==5?T("Donanımına göre önerildi. Başlatırken değişiklikler bu profile kaydedilir.","Suggested for your hardware. Launch saves changes to this profile."):T("Başlatırken profil otomatik kaydedilir. Ayarlar bir sonraki açılışta uygulanır.","Launch saves your profile automatically. Changes apply on the next start."));
 }




}



