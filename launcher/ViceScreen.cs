using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Threading;
partial class JHX {
 // The road climbs monotonically. A single clip reveals the pre-lit strip up to the sampled path point.
 sealed class ViceScreen:Window {
  internal const string Road="M977 861 C987 837 1011 842 1046 840 S1089 828 1109 792 L1141 736 C1165 689 1202 714 1231 695 C1263 672 1243 624 1282 590 C1300 573 1331 572 1342 546 C1355 516 1347 484 1368 454 C1389 424 1377 393 1401 362 C1425 331 1402 328 1442 297 C1457 285 1453 246 1471 216 C1488 184 1490 141 1548 130";
  readonly PathGeometry route=Geometry.Parse(Road).GetFlattenedPathGeometry(.2,ToleranceType.Absolute);
  readonly RectangleGeometry reveal=new RectangleGeometry();
  readonly TranslateTransform pin=new TranslateTransform();
  readonly Border fill;
  readonly Image logo;
  readonly TextBlock caption,dots,percent,phase;
  readonly Grid scene;
  readonly Button option;
  readonly DispatcherTimer frames=new DispatcherTimer(DispatcherPriority.Background),blink=new DispatcherTimer(DispatcherPriority.Background);
  readonly Stopwatch ease=new Stopwatch();
  readonly bool motion;
  readonly string lang;
  double from,target;
  string stageName="";long doneCount,whole;
  internal string CountText=>phase.Text;
  bool closing,known;
  int tick;
  internal double Displayed{get;private set;}
  internal string Percentage=>percent.Text;
  internal Point Tip=>new Point(pin.X,pin.Y);
  internal string Label=>caption.Text;
  internal ViceScreen(string tag,bool animate,Action stopPass=null){
   lang=tag;motion=animate;Title="JHX Launcher";ShowInTaskbar=false;WindowStyle=WindowStyle.None;
   Background=C("#050D1C");ResizeMode=ResizeMode.NoResize;ShowActivated=false;Topmost=true;
   WindowStartupLocation=WindowStartupLocation.Manual;
   var map=new Canvas{Width=1672,Height=941,ClipToBounds=true};
   void Put(FrameworkElement el,double x,double y,double w,double h){
    el.Width=w;el.Height=h;Canvas.SetLeft(el,x);Canvas.SetTop(el,y);map.Children.Add(el);
   }
   Put(new Image{Source=EmbeddedImage("vice.png").Value,Stretch=Stretch.Fill},0,0,1672,941);
   logo=new Image{Source=Brand.Value,Stretch=Stretch.Uniform};
   Put(logo,62,62,737,219);
   Put(new Image{Source=EmbeddedImage("route.png").Value,Stretch=Stretch.Fill,Clip=reveal},935,85,660,821);
   var halo=new RadialGradientBrush();
   halo.GradientStops.Add(new GradientStop(Colors.White,0));halo.GradientStops.Add(new GradientStop(Colors.White,.22));
   halo.GradientStops.Add(new GradientStop(Color.FromRgb(255,0,140),.28));halo.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,0,140),1));
   Put(new Border{Background=halo,RenderTransform=pin},-40,-40,80,80);
   TextBlock Letter(string text,double size){
    var t=Txt(text,size,ink,true);t.FontStyle=FontStyles.Italic;t.FontWeight=FontWeights.Bold;t.TextTrimming=TextTrimming.None;return t;
   }
   caption=Letter(SystemCopy(lang,0),46);dots=Letter("...",46);dots.MinWidth=58;
   var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(caption);row.Children.Add(dots);
   if(LanguageCode(lang)=="ar")row.FlowDirection=FlowDirection.RightToLeft;
   Put(new Viewbox{Child=row,StretchDirection=System.Windows.Controls.StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,Stretch=Stretch.Uniform},80,709,Math.Min(698,MeasureText(row)),70);
   var track=Pill(null,"#EB1E132D",22);track.BorderBrush=C("#FF4DB6");track.BorderThickness=new Thickness(3);
   Put(track,80,797,568,44);
   fill=Box(null,"#FF008C",0,16);var shine=Blend("#FF81D8","#FF008C",90);
   shine.GradientStops.Insert(1,new GradientStop(Color.FromRgb(255,18,162),.52));
   fill.Background=shine;Put(fill,87,804,0,30);
   percent=Letter("",47);Put(percent,670,780,180,76);
   phase=Txt("",21,"#EEE8FA",true);Put(phase,81,847,742,31);
   if(stopPass!=null){
    option=new Button{Foreground=Brushes.White,Background=C("#D4171C34"),BorderBrush=C("#624272"),BorderThickness=new Thickness(1),FontSize=16,Padding=M(12,6,12,6),Content=SystemCopy(lang,3),Cursor=Cursors.Hand};
    option.Click+=(s,e)=>{stopPass();option.Visibility=Visibility.Hidden;};
    Put(option,80,884,350,38);
   }
   scene=new Grid();scene.Children.Add(new Viewbox{Child=map,Stretch=Stretch.Fill});
   Content=scene;
   frames.Interval=TimeSpan.FromMilliseconds(34);frames.Tick+=(s,e)=>Step();
   blink.Interval=TimeSpan.FromMilliseconds(395);blink.Tick+=(s,e)=>{
    dots.Text=new string('.',++tick%4);
    if(!known)Canvas.SetLeft(fill,87+Math.Abs(4-tick%8)*110);
   };
   Closed+=(s,e)=>{frames.Stop();blink.Stop();Content=null;};
   Loaded+=(s,e)=>{if(motion&&!closing){Fade(scene,0,1);Fade(logo,0,1);blink.Start();}};
   PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}};
   Indeterminate();
  }
  static double MeasureText(UIElement e){e.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));return e.DesiredSize.Width+6;}
  internal void OpenAt(JHX owner){
   var monitor=System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(owner).Handle).Bounds;
   var source=PresentationSource.FromVisual(owner);
   var bounds=source==null?new Rect(0,0,SystemParameters.PrimaryScreenWidth,SystemParameters.PrimaryScreenHeight):
     Rect.Transform(new Rect(monitor.X,monitor.Y,monitor.Width,monitor.Height),source.CompositionTarget.TransformFromDevice);
   Left=bounds.Left;Top=bounds.Top;Width=bounds.Width;Height=bounds.Height;
   Show();
  }
  static void Fade(UIElement part,double a,double b,Action done=null){
   var anim=new DoubleAnimation(a,b,TimeSpan.FromMilliseconds(300)){FillBehavior=FillBehavior.Stop};
   Timeline.SetDesiredFrameRate(anim,30);part.Opacity=b;
   if(done!=null)anim.Completed+=(s,e)=>done();
   part.BeginAnimation(OpacityProperty,anim);
  }
  internal void Indeterminate(){
   if(closing)return;
   known=false;frames.Stop();percent.Text="";phase.Text="";stageName="";fill.Width=110;Canvas.SetLeft(fill,87);
   PointAt(Displayed);
  }
  void PointAt(double f){
   route.GetPointAtFractionLength(f,out Point p,out Point tangent);
   pin.X=p.X;pin.Y=p.Y;reveal.Rect=f==0?Rect.Empty:new Rect(0,p.Y-85,660,906-p.Y);
  }
  void Paint(double f){
   Displayed=f;PointAt(f);fill.Width=554*f;Canvas.SetLeft(fill,87);
   int n=(int)Math.Floor(100*f+1e-8);
   string label=LanguageCode(lang)=="tr"?"%"+n:n+"%";
   if(label!=percent.Text)percent.Text=label;

  }
  void Step(){
   double t=Math.Min(1,ease.Elapsed.TotalMilliseconds/198);
   Paint(from+(target-from)*(1-(1-t)*(1-t)));
   if(t>=1)frames.Stop();
  }
  internal void Report(long count,long total,string stage=""){
   if(closing)return;
   if(total<=0||count<0||count>total){Indeterminate();return;}
   double ratio=Math.Min(.99,(double)count/total);
   if(known&&stage==stageName&&count==doneCount&&whole==total)return;
   bool reset=stage!=stageName;stageName=stage;doneCount=count;whole=total;
   phase.Text=count.ToString("N0")+" / "+total.ToString("N0");
   known=true;target=ratio;from=reset?0:Displayed;
   if(!motion||from==target){frames.Stop();Paint(target);return;}
   Paint(from);ease.Restart();frames.Start();
  }
  internal void HideOption(){if(option!=null)option.Visibility=Visibility.Collapsed;}
  internal void Finish(){
   if(closing)return;
   closing=true;blink.Stop();frames.Stop();HideOption();Paint(1);phase.Text="";dots.Text="";
   caption.Text=SystemCopy(lang,1);
   if(motion&&IsVisible)Fade(scene,scene.Opacity,0,Close);else if(IsVisible)Close();
  }
 }
 ViceScreen vice;
 DispatcherTimer staleMap;
 bool mapDismissed;
 void OpenMap(Action stopPass=null){
  if(vice!=null||mapDismissed)return;
  try{
   var window=new ViceScreen(WindowsTag,MotionPreference,stopPass);
   window.Resources=Resources;
   window.Closed+=(s,e)=>{if(vice==window){vice=null;mapDismissed=true;StopTimeout();}};
   vice=window;Spin(false);window.OpenAt(this);
   if(!warming&&WindowState!=WindowState.Minimized){
    WindowState=WindowState.Minimized;ReleaseVisuals();
    var hidden=new DockPanel();status=Txt(SystemCopy(WindowsTag,0)+"…",20,ink,true);status.HorizontalAlignment=HorizontalAlignment.Center;hidden.Children.Add(status);Content=Frame(hidden);
   }
  }catch(Exception ex){Debug.WriteLine(ex);CloseMap(false);mapDismissed=true;}
 }
 void StopTimeout(){staleMap?.Stop();staleMap=null;}
 void WatchMap(){
  if(vice==null)return;
  if(staleMap==null){
   staleMap=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};
   staleMap.Tick+=(s,e)=>{CloseMap(false);mapDismissed=true;};
  }
  staleMap.Stop();staleMap.Start();
 }
 void CloseMap(bool confirmed){
  StopTimeout();var screen=vice;vice=null;
  if(screen==null)return;
  if(confirmed)screen.Finish();else screen.Close();
 }
 void PipelineUI(string line){
  if(stats.input&&!warming){CloseMap(true);return;}
  if(stats.complete&&warming)return;
  if(!line.Contains("JHX_PIPE "))return;
  if(!stats.hold){if(!warming&&stats.input)CloseMap(true);return;}
  if(stats.waiting>0){
   if(warming&&pass<rounds&&!stopAfter)OpenMap(()=>stopAfter=true);else OpenMap();
  }
  if(vice==null)return;
  WatchMap();
  vice.Report(stats.finished,stats.finished+stats.waiting,warming?"pass"+pass:"queue");
 }
 // Only one pending UI delivery. Producers never wait for the UI thread.
 sealed class ArchiveFeed {
  readonly JHX host;
  string latest;
  int posted;
  bool ended;
  internal bool recorded;
  internal ArchiveFeed(JHX app){host=app;}
  internal void ReadLine(string line){
   if(line.StartsWith("JHX_DXIL ",StringComparison.Ordinal)){
    recorded=System.Text.RegularExpressions.Regex.IsMatch(line,@"^JHX_DXIL cached=\d+ built=\d+ skipped=\d+$");return;
   }
   if(!line.StartsWith("JHX_PREP ",StringComparison.Ordinal))return;
   Interlocked.Exchange(ref latest,line);
   if(Interlocked.Exchange(ref posted,1)==0)host.Dispatcher.BeginInvoke(new Action(Flush));
  }
  internal void End(){Flush();ended=true;}
  void Flush(){
   Interlocked.Exchange(ref posted,0);
   var sample=Interlocked.Exchange(ref latest,null);
   if(ended||sample==null)return;
   var p=sample.Split(' ');
   if(p.Length!=4||!long.TryParse(p[2],out long done)||!long.TryParse(p[3],out long total)||done<0||total<=0||done>total)return;
   host.OpenMap();
   host.vice?.Report(done,total,p[1]);
  }
 }
}
