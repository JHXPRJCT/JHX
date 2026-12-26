using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
partial class JHX {
 bool effects=true,lite,parallax=true;
 double brightness=100,shade=28;
 const string LookPath="JHX-appearance.ini";
 bool MotionPreference=>effects&&!lite&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;
 bool MotionAllowed=>MotionPreference&&!busy&&IsVisible&&WindowState!=WindowState.Minimized;
 void ReadLook(){
  try{
   Local(LookPath);var s=Read(P(LookPath)).Split('|');if(s.Length!=5)return;
   effects=s[0]=="1";lite=s[1]=="1";parallax=s[2]=="1";
   if(int.TryParse(s[3],out int b))brightness=Math.Max(55,Math.Min(100,b));
   if(int.TryParse(s[4],out int d))shade=Math.Max(0,Math.Min(85,d));
  }catch(IOException){}
 }
 void SaveLook(){
  Local(LookPath);Write(P(LookPath),string.Join("|",effects?"1":"0",lite?"1":"0",parallax?"1":"0",((int)brightness).ToString(),((int)shade).ToString()));
 }
 static DoubleAnimation Ease(double from,double to,int duration=200,bool spring=false,int delay=0){
  var a=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(duration)){
   BeginTime=TimeSpan.FromMilliseconds(delay),FillBehavior=FillBehavior.Stop,
   EasingFunction=spring?(IEasingFunction)new BackEase{Amplitude=.48,EasingMode=EasingMode.EaseOut}:new CubicEase{EasingMode=EasingMode.EaseOut}};
  Timeline.SetDesiredFrameRate(a,60);return a;
 }
 static void MoveTo(Animatable item,DependencyProperty prop,double target,int ms=190,bool spring=false){
  double from=(double)item.GetValue(prop);item.SetValue(prop,target);
  item.BeginAnimation(prop,Math.Abs(from-target)<.0001?null:Ease(from,target,ms,spring));
 }
 void Enter(UIElement ui,bool scale=false,int delay=0,bool vertical=false){
  if(!MotionAllowed||ui==null)return;
  var delta=new TranslateTransform();ui.RenderTransformOrigin=new Point(.5,.5);
  ui.RenderTransform=delta;
  if(scale){
   var t=new ScaleTransform();ui.RenderTransform=t;
   t.BeginAnimation(ScaleTransform.ScaleXProperty,Ease(.965,1,245));
   t.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(.965,1,245));
  }else delta.BeginAnimation(vertical?TranslateTransform.YProperty:TranslateTransform.XProperty,Ease(vertical?-10:-12,0,250,false,delay));
  var fade=Ease(.25,1,250);
  if(delay>0){fade.BeginTime=TimeSpan.Zero;fade.Duration=TimeSpan.FromMilliseconds(delay+250);fade.From=0;fade.EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseInOut};}
  ui.BeginAnimation(OpacityProperty,fade);
 }
 void RevealJhx(UIElement area)=>Enter(area);
 void DialogMotion(Window w){w.Loaded+=(s,e)=>Enter(w.Content as UIElement,true);}
 void PopupMotion(ComboBox cb){
  cb.DropDownOpened+=(s,e)=>{
   if(!MotionAllowed||!(cb.Template.FindName("PART_Popup",cb) is Popup pop)||pop.Child==null)return;
   var t=new ScaleTransform();pop.Child.RenderTransform=t;
   t.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(.86,1,180));
   pop.Child.BeginAnimation(OpacityProperty,Ease(.3,1,180));
  };
 }
 static FrameworkElement FirstGlyph(object obj){
  if(obj is Viewbox box)return FirstGlyph(box.Child);
  if(obj is TextBlock txt&&txt.FontFamily.Source.Contains("MDL2"))return txt;
  if(obj is System.Windows.Shapes.Path path)return path;
  if(obj is Panel p)foreach(UIElement child in p.Children){var found=FirstGlyph(child);if(found!=null)return found;}
  return null;
 }
 void Wire(Button b,bool news=false,UIElement art=null,UIElement arrow=null,Border edge=null){
  ScaleTransform size=null,zoomImage=null,iconScale=null;
  TranslateTransform move=null,slide=null;
  RotateTransform turn=null;
  Border light=null;RadialGradientBrush spot=null;
  bool down=false;
  void Render(bool over,bool pressed){
   if(!MotionAllowed||!b.IsEnabled){if(size!=null){size.BeginAnimation(ScaleTransform.ScaleXProperty,null);size.BeginAnimation(ScaleTransform.ScaleYProperty,null);size.ScaleX=size.ScaleY=1;move.BeginAnimation(TranslateTransform.YProperty,null);move.Y=0;if(light!=null)light.Opacity=0;}return;}
   if(size==null){
    size=new ScaleTransform();move=new TranslateTransform();
    var g=new TransformGroup();g.Children.Add(size);g.Children.Add(move);b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=g;
    if(art!=null){zoomImage=new ScaleTransform();art.RenderTransformOrigin=new Point(.65,.5);art.RenderTransform=zoomImage;}
    var ico=arrow??FirstGlyph(b.Content);
    if(ico!=null){
     var ig=new TransformGroup();slide=new TranslateTransform();turn=new RotateTransform();iconScale=new ScaleTransform();
     ig.Children.Add(iconScale);ig.Children.Add(turn);ig.Children.Add(slide);ico.RenderTransformOrigin=new Point(.5,.5);ico.RenderTransform=ig;
    }
    light=b.Template?.FindName("glint",b) as Border;
    if(light!=null){spot=new RadialGradientBrush(Color.FromArgb(52,255,255,255),Color.FromArgb(0,255,220,255)){RadiusX=.56,RadiusY=1.6};light.Background=spot;}
   }
   double k=pressed?.96:over&&!news?1.03:1;
   int ms=pressed?105:210;
   MoveTo(size,ScaleTransform.ScaleXProperty,k,ms,!pressed);MoveTo(size,ScaleTransform.ScaleYProperty,k,ms,!pressed);
   MoveTo(move,TranslateTransform.YProperty,over&&!pressed?(news?-4:-2):0,ms);
   if(light!=null){var prior=light.Opacity;light.Opacity=over?1:0;light.BeginAnimation(OpacityProperty,Ease(prior,light.Opacity,180));}
   if(zoomImage!=null){MoveTo(zoomImage,ScaleTransform.ScaleXProperty,over?1.05:1);MoveTo(zoomImage,ScaleTransform.ScaleYProperty,over?1.05:1);}
   if(edge!=null)edge.BorderBrush=C(over?"#B881FF":"#644F4E6F");
   if(slide!=null){
    var gear=FirstGlyph(b.Content) is TextBlock icon&&icon.Text=="\uE713";
    MoveTo(slide,TranslateTransform.XProperty,over&&!gear?(b==play||news?5:1.6):0);
    MoveTo(turn,RotateTransform.AngleProperty,over&&gear?28:0);
    MoveTo(iconScale,ScaleTransform.ScaleXProperty,over?1.09:1);MoveTo(iconScale,ScaleTransform.ScaleYProperty,over?1.09:1);
   }
   if(b==play&&b.Background is LinearGradientBrush gradient&&!gradient.IsFrozen)MoveTo(gradient.GradientStops[1],GradientStop.OffsetProperty,over?.28:.57,230);
  }
  b.MouseEnter+=(s,e)=>Render(true,down);
  b.MouseLeave+=(s,e)=>{down=false;Render(false,false);};
  b.PreviewMouseLeftButtonDown+=(s,e)=>{down=true;Render(true,true);};
  b.PreviewMouseLeftButtonUp+=(s,e)=>{down=false;Render(b.IsMouseOver,false);};
  b.PreviewKeyDown+=(s,e)=>{if(!e.IsRepeat&&(e.Key==Key.Space||e.Key==Key.Enter))Render(true,true);};
  b.PreviewKeyUp+=(s,e)=>{if(e.Key==Key.Space||e.Key==Key.Enter)Render(b.IsMouseOver,false);};
  b.MouseMove+=(s,e)=>{if(spot==null||!MotionAllowed||b.ActualWidth<1||b.ActualHeight<1)return;var p=e.GetPosition(b);spot.GradientOrigin=spot.Center=new Point(p.X/b.ActualWidth,p.Y/b.ActualHeight);};
 }
 void Switch(string key,string name,bool value,Action<bool> apply){
  var knob=Box(null,"#FFFFFF",0,10);knob.Width=knob.Height=18;knob.HorizontalAlignment=HorizontalAlignment.Left;
  var pos=new TranslateTransform(value?22:0,0);knob.RenderTransform=pos;
  var track=Box(knob,value?"#9844D8":"#47485F",3,12);track.Width=46;track.Height=24;
  var label=Txt(value?T("Açık","On"):T("Kapalı","Off"),13,sub);
  var button=Btn("",()=>{
   value=!value;apply(value);track.Background=C(value?"#9844D8":"#47485F");label.Text=value?T("Açık","On"):T("Kapalı","Off");
   if(MotionAllowed)MoveTo(pos,TranslateTransform.XProperty,value?22:0);else{pos.BeginAnimation(TranslateTransform.XProperty,null);pos.X=value?22:0;}
  },"Transparent");
  button.Padding=M(5,5,0,5);button.Content=Line(label,track);AutomationProperties.SetName(button,name);
  var tile=Box(Row(Txt(name,14,ink,true),button),card,12);tile.Tag=key;Add(tile);
 }
 void Appearance(){
  Section(T("GÖRÜNÜM VE KİŞİSELLEŞTİRME","APPEARANCE"));
  Switch("effects",T("Arayüz animasyonları","Interface animations"),effects,x=>{effects=x;SaveLook();});
  Switch("lite",T("Performans modu · Hareketi kapat","Performance mode · Disable motion"),lite,x=>{lite=x;SaveLook();});
  Switch("parallax",T("Fareyle hafif arka plan hareketi","Subtle pointer parallax"),parallax,x=>{parallax=x;SaveLook();});
  void Level(string label,double from,double to,double initial,Action<double> set){
   var percent=Txt(initial+"%",14,violet,true);
   var slider=new Slider{Minimum=from,Maximum=to,Value=initial,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Margin=M(0,10)};
   slider.ValueChanged+=(s,e)=>{set(slider.Value);percent.Text=slider.Value+"%";};
   slider.LostMouseCapture+=(s,e)=>Guard(SaveLook);slider.KeyUp+=(s,e)=>Guard(SaveLook);slider.Unloaded+=(s,e)=>{if(initial!=slider.Value)Guard(SaveLook);};
   Add(Box(Stack(Row(Txt(label,14,ink,true),percent),slider)));
  }
  Level(T("Arka plan parlaklığı","Background brightness"),55,100,brightness,n=>brightness=n);
  Level(T("Arka plan karartma","Background dimming"),0,85,shade,n=>shade=n);
  Note(T("Windows’ta hareket azaltıldığında, pencere küçültüldüğünde ve oyun çalışırken efektler durur.","Effects stop with reduced motion, when minimized and while the game runs."));
 }
 DispatcherTimer toastClock;
 Grid toastHost;
 void Toast(string message){
  if(toastHost==null||busy)return;
  var host=toastHost;var bubble=Box(Line(JhxSymbol("\uE73E",16,mint),Txt(message,14,ink,true)),"#FA28213F",15);
  bubble.HorizontalAlignment=HorizontalAlignment.Right;bubble.VerticalAlignment=VerticalAlignment.Bottom;bubble.Margin=M(0,0,24,76);
  host.Children.Clear();host.Children.Add(bubble);Enter(bubble,false,0,true);
  toastClock?.Stop();var timer=toastClock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2.1)};
  timer.Tick+=(s,e)=>{timer.Stop();toastClock=null;host.Children.Remove(bubble);};timer.Start();
 }
}
