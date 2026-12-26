using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Shell;
partial class JHX {
 Button zoom;
 const string MaxPath="M 1,1 H 15 V 15 H 1 Z",RestorePath="M 4,4 V 1 H 15 V 12 H 12 M 1,4 H 12 V 15 H 1 Z";
 static System.Windows.Shapes.Path CaptionGlyph(string path){
  return new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=Brushes.White,StrokeThickness=1.6,
   Width=16,Height=16,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
 }
 void SyncCaption(){
  if(zoom==null)return;
  bool full=WindowState==WindowState.Maximized;
  zoom.Content=CaptionGlyph(full?RestorePath:MaxPath);
  var label=full?T("Önceki boyuta dön","Restore"):T("Ekranı kapla","Maximize");
  AutomationProperties.SetName(zoom,label);zoom.ToolTip=label;
 }
 void ToggleWindow(){
  if(WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(this);else SystemCommands.MaximizeWindow(this);
 }
 Image Wordmark(){
  var logo=new Image{Source=Brand.Value,Width=219,Height=65,Stretch=Stretch.Uniform};
  RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality);
  AutomationProperties.SetName(logo,"JHX Launcher");return logo;
 }
 Border WindowKeys(){
  var strip=new StackPanel{Orientation=Orientation.Horizontal};
  Button Key(string path,string label,Action act,bool close=false){
   var control=new Button{Style=(Style)Resources["CaptionKey"],Content=CaptionGlyph(path),ToolTip=label};
   AutomationProperties.SetName(control,label);WindowChrome.SetIsHitTestVisibleInChrome(control,true);
   void Tint(bool on){
    var light=(Border)control.Template.FindName("light",control);
    light.Background=C(close?"#D33A50":"#38FFFFFF");
    double prior=light.Opacity;light.Opacity=on?1:0;
    light.BeginAnimation(OpacityProperty,MotionAllowed?Ease(prior,light.Opacity,150):null);
   }
   control.MouseEnter+=(s,e)=>Tint(true);control.MouseLeave+=(s,e)=>Tint(false);
   control.Click+=(s,e)=>act();strip.Children.Add(control);return control;
  }
  Key("M1,8 H15",T("Küçült","Minimize"),()=>SystemCommands.MinimizeWindow(this));
  zoom=Key(MaxPath,"",ToggleWindow);SyncCaption();
  Key("M1,1 L15,15 M15,1 L1,15",T("Kapat","Close"),Close,true);
  var capsule=Pill(strip,"#800F0C19",24);capsule.BorderBrush=C("#3FFFFFFF");capsule.Height=48;
  capsule.Padding=M(4,2,4,2);capsule.VerticalAlignment=VerticalAlignment.Center;
  return capsule;
 }
 void NativeCaption(FrameworkElement header){
  // Let Windows handle dragging, snapping, double click, and sizing on all four edges.
  void Adjust(){
   var chrome=WindowChrome.GetWindowChrome(this);
   if(chrome!=null&&header.IsLoaded)chrome.CaptionHeight=Math.Max(0,header.ActualHeight-chrome.ResizeBorderThickness.Top);
  }
  header.Loaded+=(s,e)=>Adjust();header.SizeChanged+=(s,e)=>Adjust();
 }
 FrameworkElement Frame(DockPanel inner){
  var shell=new Grid{Background=C(bg)};shell.Children.Add(inner);
  var top=new Grid{Width=1672,Height=83,Background=Brushes.Transparent};
  var name=Wordmark();name.Margin=M(39);name.HorizontalAlignment=HorizontalAlignment.Left;top.Children.Add(name);
  var keys=WindowKeys();keys.HorizontalAlignment=HorizontalAlignment.Right;keys.Margin=M(0,0,27);top.Children.Add(keys);
  var header=Fit(top);header.VerticalAlignment=VerticalAlignment.Top;NativeCaption(header);shell.Children.Add(header);
  return shell;
 }
}