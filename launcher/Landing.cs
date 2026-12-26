using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
partial class JHX {
 static readonly Lazy<BitmapImage> Mark=EmbeddedImage("jx.png"),TitleArt=EmbeddedImage("title.png"),
   FluxerArt=EmbeddedImage("fluxer.png"),Coast=EmbeddedImage("shore.png"),Skyline=EmbeddedImage("city.png"),Strip=EmbeddedImage("neon.png");
 Lazy<BitmapImage> Beach=EmbeddedImage("beach.png");
 static LinearGradientBrush Blend(string a,string b,double angle=0)=>new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a),(Color)ColorConverter.ConvertFromString(b),angle);
 static TextBlock Glyph(string s,double n,string color=ink)=>JhxSymbol(s,n,color);
 static Viewbox Fit(UIElement ui)=>new Viewbox{Child=ui,Stretch=Stretch.Uniform};
 static Border Pill(UIElement child,string color,double radius=14){
  var box=Box(child,color,0,(int)radius);box.BorderBrush=C("#473F4058");box.BorderThickness=new Thickness(1);return box;
 }
 static FrameworkElement Rule()=>new Border{Width=1,Height=19,Background=C("#765E5D77"),VerticalAlignment=VerticalAlignment.Center};
 static StackPanel Pair(string icon,string label,double sz,string color=ink){
  var glyph=Glyph(icon,sz+2,color);var txt=Txt(label,sz,color,true);var p=Line(glyph,txt);txt.Margin=M();glyph.Margin=M(0,0,10);return p;
 }
 Button Flat(string name,Action fn,UIElement child){
  var b=Btn("",fn,"Transparent");b.Content=child;b.Padding=M();b.ToolTip=name;AutomationProperties.SetName(b,name);return b;
 }
 Button ActionTile(string icon,string caption,int target){
  var text=Fit(Pair(icon,caption,16));text.MaxWidth=162;text.StretchDirection=StretchDirection.DownOnly;
  var b=Flat(caption,()=>NavigateJhx(target),text);
  b.Background=Blend("#ED29293D","#EB171827",80);b.Height=64;b.Width=185;
  b.BorderBrush=C("#69565972");b.BorderThickness=new Thickness(1);return b;
 }
 CancellationTokenSource diskCheck;
 string sizedDir;long installedBytes;
 TextBlock spaceLabel,playHours;
 void StopDiskCheck(){var old=diskCheck;diskCheck=null;old?.Cancel();}
 static long InstallBytes(DirectoryInfo folder,CancellationToken cancel){
  cancel.ThrowIfCancellationRequested();if((folder.Attributes&FileAttributes.ReparsePoint)!=0)return 0;
  long total=0;
  foreach(var entry in folder.EnumerateFileSystemInfos()){
   cancel.ThrowIfCancellationRequested();
   if((entry.Attributes&FileAttributes.ReparsePoint)!=0)continue;
   if(entry is FileInfo f)total+=f.Length;else if(entry is DirectoryInfo sub)total+=InstallBytes(sub,cancel);
  }
  return total;
 }
 string GameSize=>sizedDir==dir&&installedBytes>0?(installedBytes/1073741824d).ToString("N1")+" GB":"—";
 async void CheckSize(){
  if(!HasGame||busy||diskCheck!=null||sizedDir==dir||WindowState==WindowState.Minimized||!IsVisible||page!=0)return;
  var source=diskCheck=new CancellationTokenSource();var path=dir;
  try{
   var n=await Task.Run(()=>InstallBytes(new DirectoryInfo(path),source.Token));
   if(!source.IsCancellationRequested&&dir==path){installedBytes=n;sizedDir=path;if(spaceLabel!=null)spaceLabel.Text=GameSize;}
  }catch(OperationCanceledException){}catch(IOException){}catch(UnauthorizedAccessException){}
  finally{if(diskCheck==source)diskCheck=null;source.Dispose();}
 }
 static string TimeCaption(long seconds,bool english)=>seconds/3600+(english?" h ":" sa ")+(seconds/60%60)+(english?" min":" dk");
 const string HoursPath=@"data\JHX-playtime.txt";
 long playedSeconds;
 void ReadHours(){
  try{Local(HoursPath);if(long.TryParse(Read(P(HoursPath)),out var n)&&n>=0)playedSeconds=n;}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void RecordTime(TimeSpan span){
  if(span.TotalSeconds<=0)return;
  var n=checked(playedSeconds+(long)span.TotalSeconds);
  Local(HoursPath);Write(P(HoursPath),n.ToString());playedSeconds=n;
 }
 Button Feature(int i,string title,string desc,string caption,string kind,Action click){
  var photo=new Border{Width=i==0?212:305,HorizontalAlignment=HorizontalAlignment.Right,
    Background=new ImageBrush((i==0?FluxerArt:i==1?Skyline:Strip).Value){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right}};
  var grid=new Grid{Width=500,Height=212,Background=C("#131525"),ClipToBounds=true};
  grid.Clip=new RectangleGeometry(new Rect(0,0,500,212),16,16);
  if(i==0){grid.Background=Blend("#121423","#200222");photo.OpacityMask=Blend("#00000000","#FF000000");((LinearGradientBrush)photo.OpacityMask).GradientStops.Add(new GradientStop(Colors.Black,.22));}
  grid.Children.Add(photo);
  var shade=Blend("#FF121423","#24100A29");shade.GradientStops.Add(new GradientStop(Color.FromArgb(248,18,20,35),.45));
  if(i!=0)grid.Children.Add(new Border{Background=shade});
  var badge=Box(Txt(kind,13,ink,true),i==0?"#642B6F":i==1?"#7935BA":"#414058",0,15);
  badge.Padding=M(14,5,14,5);badge.HorizontalAlignment=HorizontalAlignment.Left;
  var name=Txt(title,24,ink,true);name.Margin=M(0,10,0,7);name.FontWeight=FontWeights.Bold;
  var summary=Txt(desc,16,"#E1E2F2");summary.TextWrapping=TextWrapping.Wrap;summary.Width=i==0?270:293;summary.Height=65;summary.HorizontalAlignment=HorizontalAlignment.Left;summary.LineHeight=21;
  if(i==0&&SystemLanguage=="ar")summary.FlowDirection=FlowDirection.RightToLeft;
  var arrow=Glyph("\uE72A",14,violet);
  var copy=Stack(badge,name,summary,Line(Txt(caption,16,violet,true),arrow));copy.Margin=M(25,21,18,8);grid.Children.Add(copy);
  var edge=Pill(null,"Transparent",16);edge.BorderBrush=C("#644F4E6F");edge.BorderThickness=new Thickness(1.5);grid.Children.Add(edge);
  var button=new Button{Content=grid,Background=Brushes.Transparent,Padding=M(),BorderThickness=M(),ToolTip=title};
  if(i==0){button.ToolTip=CommunityUrl;AutomationProperties.SetName(button,title+" · "+caption);}
  button.Click+=(s,e)=>Guard(click);if(i!=0)AutomationProperties.SetName(button,title);Wire(button,true,photo,arrow,edge);
  button.Loaded+=(s,e)=>Enter(button,false,i*60,true);return button;
 }
 void Landing(DockPanel main){
  var foot=new DockPanel{Height=74,Background=Brushes.Transparent};
  var links=Line(Flat(T("Görev kayıtları","Mission saves"),()=>NavigateJhx(13),Pair("\uE823",T("Görev kayıtları","Mission saves"),16)),Rule(),
   Flat(T("Mod Yönetimi","Manage mods"),()=>NavigateJhx(12),Pair("\uECAA",T("Mod Yönetimi","Manage mods"),16)),Rule(),
   Flat(T("Yedekler","Backups"),()=>NavigateJhx(7),Pair("\uE753",T("Yedekler","Backups"),16)));
  foreach(FrameworkElement el in links.Children)el.Margin=M(17,0,17,0);
  links.Margin=M(0,0,36);DockPanel.SetDock(links,Dock.Right);foot.Children.Add(links);
  var check=Glyph(Ready?"\uE73E":"\uE946",21,Ready?"#32D66B":violet);
  status.FontSize=16;status.Foreground=C(ink);var state=Line(check,status);state.Margin=M(55,0,0,0);foot.Children.Add(state);
  foot.Width=1672;var baseBar=Fit(foot);var rail=new Border{Child=baseBar,Background=C("#AC0D0F1A")};DockPanel.SetDock(rail,Dock.Bottom);main.Children.Add(rail);
  var scene=new Grid{ClipToBounds=true,Background=Brushes.Transparent};main.Children.Add(scene);
  var backdrop=new Grid{ClipToBounds=true,IsHitTestVisible=false};((Grid)Content).Children.Insert(0,backdrop);
  bool Full()=>WindowState==WindowState.Maximized;
  var wall=new Border{Margin=new Thickness(-7),Background=new ImageBrush(Beach.Value){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right,AlignmentY=AlignmentY.Top},Opacity=brightness/100};
  var shift=new TranslateTransform();var zoom=new ScaleTransform();var transforms=new TransformGroup();transforms.Children.Add(zoom);transforms.Children.Add(shift);wall.RenderTransform=transforms;wall.RenderTransformOrigin=new Point(.8,.22);
  backdrop.Children.Add(wall);
  var shadow=Blend("#F4090B14","#000B0D17");shadow.GradientStops.Add(new GradientStop(Color.FromArgb(169,11,13,23),.24));shadow.GradientStops.Add(new GradientStop(Color.FromArgb(0,11,13,23),.66));
  backdrop.Children.Add(new Border{Background=shadow});
  var veil=Blend("#000B0D17","#FF0B0D17",90);veil.GradientStops.Add(new GradientStop(Color.FromArgb(0,11,13,23),.44));veil.GradientStops.Add(new GradientStop(Color.FromArgb(115,11,13,23),.68));
  var fade=new Border{Background=veil};backdrop.Children.Add(fade);
  backdrop.Children.Add(new Border{Background=C(bg),Opacity=shade/300});
  backdrop.Children.Add(new Border{Background=Blend("#AB100C22","#00040718",90),Height=178,VerticalAlignment=VerticalAlignment.Top});
  var logo=new Image{Source=TitleArt.Value,Width=320,Height=232,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left,Margin=M(62,0,0,15)};
  RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality);
  var description=Txt(T("Vice City’ye geri dön. Grand Theft Auto VI, suç, özgürlük ve hayatta kalma mücadelesini yeni nesil bir açık dünyada sunuyor.","Return to Vice City. Explore a new generation of open-world crime, freedom and survival in Grand Theft Auto VI."),19,"#F1F1F8");
  description.TextWrapping=TextWrapping.Wrap;description.Width=425;description.LineHeight=25;description.Height=80;description.Margin=M(6,0,0,22);description.HorizontalAlignment=HorizontalAlignment.Left;
  var buttons=Line(play,ActionTile("\uE713",T("Oyun Ayarları","Game Settings"),1),ActionTile("\uE8F1",QuickLabel,19));
  foreach(FrameworkElement el in buttons.Children)el.Margin=M(0,0,18,0);
  buttons.Margin=M(0,0,0,22);
  var gameState=Pair(Ready?"\uE73E":"\uE946",Ready?T("Oyun hazır","Game ready"):T("Kurulum gerekli","Setup needed"),16);
  ((TextBlock)gameState.Children[0]).Foreground=C(Ready?"#32D66B":violet);
  spaceLabel=Txt(GameSize,16,ink,true);playHours=Txt(TimeCaption(playedSeconds,en),16,ink,true);
  playHours.ToolTip=T("JHX ile tamamlanan oyun oturumları","Completed JHX sessions");
  var meta=Line(gameState,Rule(),Pair("\uE895","v"+VersionLabel,16),Rule(),Line(Glyph("\uE7B8",17),spaceLabel),Rule(),Line(new System.Windows.Shapes.Path{Data=Geometry.Parse("M 8,0 A 8,8 0 1 1 7.99,0 M8,3 L8,8 L12,10"),Stroke=Brushes.White,StrokeThickness=1.5,Width=17,Height=17,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center},playHours));
  foreach(FrameworkElement el in meta.Children)el.Margin=M(0,0,17,0);
  edition=EditionBox();meta.Children.Add(Rule());edition.Margin=M(16);meta.Children.Add(edition);
  var details=Fit(meta);details.StretchDirection=StretchDirection.DownOnly;details.HorizontalAlignment=HorizontalAlignment.Left;details.MaxWidth=720;
  var intro=Stack(logo,description,buttons,details);intro.Width=730;
  var left=Fit(intro);left.HorizontalAlignment=HorizontalAlignment.Left;left.VerticalAlignment=VerticalAlignment.Center;
  var deck=new UniformGrid{Columns=3,Rows=1,Width=1578,Height=224};
  void Card(Button btn){btn.Margin=M(13,5,13,7);deck.Children.Add(btn);}
  Card(Feature(0,"Fluxer",SystemCopy(WindowsTag,6),SystemCopy(WindowsTag,7),SystemCopy(WindowsTag,5),JoinFluxer));
  Card(Feature(1,"JHX  v"+VersionLabel,T("Bu sürümdeki değişiklikleri incele ve güncellemeleri kontrol et.","Read the release notes and check for updates."),T("Detayları Gör","View details"),T("GÜNCELLEME","UPDATE"),()=>NavigateJhx(17)));
  Card(Feature(2,T("Topluluk modları","Community mods"),T("Modları kategoriye göre keşfet, gereken bileşenleri gör.","Browse categories and check each mod’s requirements."),T("Kataloğu Aç","Open catalog"),T("MODLAR","MODS"),()=>{browsingMods=true;NavigateJhx(12);}));
  var shelf=Fit(deck);shelf.VerticalAlignment=VerticalAlignment.Bottom;
  scene.Children.Add(left);scene.Children.Add(shelf);
  scene.SizeChanged+=(s,e)=>{
   double w=e.NewSize.Width,h=e.NewSize.Height,k=Math.Min(w/1672,h/784);
   bool full=Full();
   baseBar.MaxHeight=full?Math.Min(67,w*.036):double.PositiveInfinity;
   wall.Margin=full?M():new Thickness(-7);fade.Opacity=full?.54:.64;
   if(full)freezeScene?.Invoke();
   double cards=full?Math.Min(207,Math.Min(w*.107,h*.24)):Math.Min(w*.134,h*.30);
   shelf.Width=Math.Min(w*.944,cards*1578/224);shelf.Height=cards;shelf.Margin=M(0,0,0,14*k);
   left.Width=Math.Min(w*.52,730*k);left.Height=Math.Max(0,Math.Min(h-cards-44*k,500*k));
   left.Margin=M(w*.036,0,0,cards+29*k);
  };
  scene.Loaded+=(s,e)=>{
   CheckSize();Enter(intro);
   if(!Full()&&MotionAllowed){zoom.BeginAnimation(ScaleTransform.ScaleXProperty,Ease(1.022,1,710));zoom.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(1.022,1,710));}
  };
  scene.MouseMove+=(s,e)=>{
   if(Full()||!MotionAllowed||!parallax||!IsActive||scene.ActualWidth<1||scene.ActualHeight<1)return;
   var at=e.GetPosition(scene);shift.X=5-10*at.X/scene.ActualWidth;shift.Y=5-10*at.Y/scene.ActualHeight;
  };
  scene.MouseLeave+=(s,e)=>{shift.X=shift.Y=0;};
  freezeScene=()=>{zoom.BeginAnimation(ScaleTransform.ScaleXProperty,null);zoom.BeginAnimation(ScaleTransform.ScaleYProperty,null);shift.X=shift.Y=0;};
  CheckSize();
 }
 Action freezeScene;
}
