using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
partial class JHX {
 static TextBlock JhxSymbol(string code,double size,string color){
  var icon=Txt(code,size,color);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");return icon;
 }
 int launchStage;
 bool launchGuard;
 RotateTransform spinner;
 void Spin(bool active){
  if(spinner==null)return;
  var a=new DoubleAnimation(0,360,TimeSpan.FromSeconds(.85)){RepeatBehavior=RepeatBehavior.Forever};
  Timeline.SetDesiredFrameRate(a,30);
  spinner.BeginAnimation(RotateTransform.AngleProperty,active&&MotionPreference&&WindowState!=WindowState.Minimized?a:null);
 }
 void InitializeMotion(){
  Icon=Mark.Value;
  StateChanged+=(s,e)=>{
   if(WindowState==WindowState.Minimized){freezeScene?.Invoke();StopDiskCheck();Spin(false);}
   else{if(!busy)CheckSize();else Spin(launchStage==1||launchStage==2);}
  };
  Closed+=(s,e)=>{StopDiskCheck();Spin(false);};
 }
 void NavigateJhx(int target){
  if(busy)return;
  CloseLayers();if(page==target)return;
  if(target==13)InvalidateLibrary();
  if(target==12){modCategory=0;onlyInstalled=false;}
  page=target;Draw();if(page!=0)RevealJhx(body);
 }
 static StackPanel JhxPlayLabel(string label,int size=17){
  var glyph=new System.Windows.Shapes.Path{
   Data=Geometry.Parse("M1,1 Q1,-1 3,0 L14,7 Q16,8 14,9 L3,16 Q1,17 1,15 Z"),
   Fill=Brushes.White,Width=size*.8,Height=size*.92,Stretch=Stretch.Fill,VerticalAlignment=VerticalAlignment.Center};
  var caption=Txt(label,size,ink,true);caption.FontWeight=FontWeights.Bold;
  var row=Line(glyph,caption);caption.Margin=M(6);return row;
 }
 Button JhxPlay(){
  bool large=page==0||page==16;
  string label=launchStage==1?T("HAZIRLANIYOR…","PREPARING…"):launchStage==2?T("BAŞLATILIYOR…","STARTING…"):launchStage==3?T("OYUN ÇALIŞIYOR","GAME RUNNING"):busy?T("İşlem sürüyor","Working"):!HasGame&&page!=16?T("Oyun seç","Select game"):T("OYNA","PLAY");
  var btn=Btn("",PlaySelected,violet);btn.Width=large?292:180;btn.Height=large?80:45;btn.Padding=M(5,0,5,0);
  btn.Content=JhxPlayLabel(label,large?28:17);
  Spin(false);spinner=null;
  if(launchStage==1||launchStage==2){
   spinner=new RotateTransform();
   var arc=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 10,1 A 9,9 0 1 1 1,10"),Width=20,Height=20,StrokeThickness=2,Stroke=Brushes.White,RenderTransformOrigin=new Point(.5,.5),RenderTransform=spinner};
   btn.Content=Line(arc,Txt(label,large?20:13,ink,true));Spin(true);
  }
  var gradient=Blend("#8B35EB","#EC2B98",20);gradient.GradientStops.Insert(1,new GradientStop(Color.FromRgb(187,45,214),.57));btn.Background=gradient;
  btn.IsEnabled=!busy;AutomationProperties.SetName(btn,label);return btn;
 }
 void StartDisplay(){
  if(launchStage==1&&page==0){
   var old=play;play=JhxPlay();play.Margin=old.Margin;
   var bar=(Panel)old.Parent;bar.Children.Remove(old);bar.Children.Insert(0,play);bar.IsEnabled=false;
   status.Text=T("Hazırlanıyor…","Preparing…");return;
  }
  play=JhxPlay();status=Txt("",14,sub);
  var panel=Stack(new Image{Source=Brand.Value,Width=228,Height=88},play,status);
  panel.HorizontalAlignment=HorizontalAlignment.Center;panel.VerticalAlignment=VerticalAlignment.Center;
  var host=new DockPanel();host.Children.Add(panel);Content=Frame(host);
 }
 void ReleaseVisuals(){
  Spin(false);spinner=null;freezeScene?.Invoke();freezeScene=null;StopDiskCheck();InvalidateLibrary();
  toastClock?.Stop();toastClock=null;
  browseList=null;browseInput=null;catalogGrid=null;ModPhotos.Clear();
  edition=null;quick=null;info=detail=notice=memInfo=null;progress=null;body=null;toastHost=null;notificationBell=null;notificationDot=null;menuButton=null;searchBox=null;resultsBox=scrim=null;matches=null;
  nameEditor=serverSearch=null;refreshDirectoryView=null;onlineWall=EmbeddedImage("online-wall.png");
  play=null;upgrade=null;spaceLabel=playHours=null;Beach=EmbeddedImage("beach.png");
 }
 void SessionDisplay(){
  ReleaseVisuals();
  var root=new DockPanel();status=Txt(T("OYUN ÇALIŞIYOR","GAME RUNNING"),22,ink,true);
  var label=Stack(new Image{Source=Brand.Value,Width=206,Height=70},status);
  label.HorizontalAlignment=HorizontalAlignment.Center;label.VerticalAlignment=VerticalAlignment.Center;
  root.Children.Add(label);Content=Frame(root);WindowState=WindowState.Minimized;
 }
 void Dashboard(){
  var tiles=new UniformGrid{Columns=3,Rows=1,Margin=M()};
  void Tile(string icon,string title,string value,string color,Action go){
   var text=Txt(value,16,ink,true);text.Margin=M(0,9);text.ToolTip=value;
   var top=Row(Line(JhxSymbol(icon,15,color),Txt(title,12,sub,true)),JhxSymbol("\uE76C",11,sub));
   var tile=Btn("",go,card);tile.HorizontalContentAlignment=HorizontalAlignment.Stretch;tile.Padding=M(15,13,15,14);
   tile.Content=Stack(top,text);
   tile.Margin=M(tiles.Children.Count==0?0:5,0,tiles.Children.Count==2?0:5);
   tiles.Children.Add(tile);
  }
  Tile("\uE91B",T("Ölçekleme","Upscaling"),v["UPSCALER"]=="off"?NameFor(v["scaling_mode"]):NameFor(v["UPSCALER"])+" · "+NameFor(v["UPSCALER_SCALE"]),violet,()=>NavigateJhx(1));
  Tile("\uE7F8",T("Kare üretimi","Frame generation"),v["frame_generation"]=="off"?T("Kapalı","Off"):NameFor(v["frame_generator"])+" · "+v["frame_generation"],mint,()=>NavigateJhx(10));
  Tile("\uE950",T("GPU desteği","GPU support"),gpu.Replace("NVIDIA GeForce ","").Replace("AMD Radeon ",""),"#FF9AC6",()=>MessageBox.Show(this,MeshReport(),"JHX · Direct3D 12"));
  Add(tiles);
 }
}
