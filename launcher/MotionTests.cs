#if TEST
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class JHX {
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr CaptionMessage(IntPtr hwnd,int message,IntPtr param,IntPtr position);
 void TestMotion(List<string> report){
  void Check(bool state,string what){if(!state)throw new Exception(what);}
  void Capture(FrameworkElement el,string name,int w,int h){
   var size=new Size(w,h);el.Measure(size);el.Arrange(new Rect(size));el.UpdateLayout();
   var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
   bmp.Render(el);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
   using(var f=File.Create(P(name+".png")))enc.Save(f);
  }
  en=false;page=0;Draw();
  Check(notificationDot.Visibility!=Visibility.Visible,"bell inactive");newerTag="v1.4.0";PaintRelease();
  Check(notificationDot.Visibility==Visibility.Visible&&notificationBell.ToolTip.ToString().Contains("1.4.0"),"bell active");newerTag=null;PaintRelease();
  foreach(int w in new[]{880,1280,1366,1600,1672,1920,2560}){
   page=0;Draw();Capture((FrameworkElement)Content,"home"+w,w,w==880?580:(int)Math.Round(w*9/16d));
   Check(play.ActualWidth==292&&play.ActualHeight==80,"button");
  }
  Check(!profileChosen&&ProfileCaption=="Profil seçin","empty selector");
  NavigateJhx(19);
  var combo=((StackPanel)quick.Children[0]).Children.OfType<ComboBox>().Single();
  combo.SelectedIndex=1;combo.SelectedIndex=0;combo.SelectedIndex=1;
  Pump(520);Check(!dirty&&!pendingWrite.IsEnabled,"autowrite timer");
  RestoreProfile(Read(P("JHX.cfg")).Split('|'));
  Check(!profileChosen&&slot==5&&v["console"]=="series-x","unselected autosave");
  ApplyProfile(5);Check(profileChosen,"explicit auto");RestoreProfile(Read(P("JHX.cfg")).Split('|'));
  Check(slot==5&&profileChosen,"explicit auto restored");
  ApplyProfile(2);Check(ProfileCaption=="Native 1080p","native selected");
  ((StackPanel)quick.Children[0]).Children.OfType<ComboBox>().Single().SelectedIndex=1;
  ApplyProfile(0);Check(ProfileCaption=="JHX Orijinal"&&!dirty,"slot switch flush");
  RestoreProfile(Read(P("JHX.cfg")).Split('|'));Check(slot==0&&profileChosen,"original restored");
  ApplyProfile(2);Check(v["console"]=="series-x","switch retains settings");
  ((StackPanel)quick.Children[0]).Children.OfType<ComboBox>().Single().SelectedIndex=0;
  Check(Confirm()&&!dirty&&!pendingWrite.IsEnabled,"close flush");
  RestoreProfile(Read(P("JHX.cfg")).Split('|'));Check(v["console"]=="series-s"&&ProfileCaption=="Native 1080p","close persistence");
  RestoreProfile(new[]{"tr","0","detail"});Check(ProfileCaption=="JHX Orijinal","legacy");
  report.Add("Profile placeholder, explicit Auto, Native, Original, legacy selection, autosave, switch/close flush OK");
  NavigateJhx(18);Check(previousSection==2,"settings order");Capture((FrameworkElement)Content,"hub",1080,788);
  searchBox.Text="resolution";Check(matches.Children.Count>0,"inline");Capture((FrameworkElement)Content,"search",1080,788);
  ((Button)matches.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(page==1,"jump");
  NavigateJhx(17);Check(previousSection==3,"updates order");NavigateJhx(19);Capture((FrameworkElement)Content,"preset",1280,720);
  NavigateJhx(20);Capture((FrameworkElement)Content,"look",1280,720);
  NavigateJhx(0);
  report.Add("Home x7, inline search, navigation, presets and verified bell states OK");
  Check(MapLabels.Count==18,"shader languages");foreach(var lang in MapLabels.Keys)Check(MapLabels[lang].Length==8&&MapLabels[lang].All(x=>x.Length>0),"locale "+lang);
  Check(SystemCopy("zh-TW",1)==MapLabels["zh-Hant"][1]&&SystemCopy("xx",0)==MapLabels["en"][0],"fallback");
  var map=new ViceScreen("tr-TR",false);map.Resources=Resources;
  Check(map.Percentage=="","unknown");
  double last=942;
  for(int n=0;n<=100;n++){
   map.Report(n*100,10000,"shaders.rpf");Check(map.Tip.Y<last+.01&&map.Tip.Y>=129&&map.Displayed<1,"route "+n);
   last=map.Tip.Y;
   if(n==68){ 
    Check(map.Percentage=="%68"&&map.CountText==6800.ToString("N0")+" / "+10000.ToString("N0"),"sync");
    foreach(int w in new[]{1280,1672,1920,2560,3840})Capture((FrameworkElement)map.Content,"map"+w,w,(int)Math.Round(w*9/16d));
   }
  }
  Check(map.Percentage=="%99","early 100");map.Finish();
  Check(map.Percentage=="%100"&&map.Label=="Shaderlar hazır"&&Math.Abs(map.Tip.Y-130)<1,"end");
  Capture((FrameworkElement)map.Content,"ready",1280,720);map.Close();
  report.Add("Map 720p, 1672, 1080p, 1440p, 4K. Monotonic route, unknown, real ratio, delayed 100, ready. 18 locales OK");
  ShowInTaskbar=false;ShowActivated=false;WindowStartupLocation=WindowStartupLocation.Manual;Left=-13000;Top=-12000;
  Width=1280;Height=720;Show();Pump(850);
  Check(Wordmark().Source==Brand.Value,"original logo");
  Check(WindowStyle==WindowStyle.None&&ResizeMode==ResizeMode.CanResize,"frameless");
  var hwnd=new System.Windows.Interop.WindowInteropHelper(this).Handle;
  int Hit(double x,double y){
   var p=PointToScreen(new Point(x,y));var packed=((int)p.X&65535)|(((int)p.Y&65535)<<16);
   return (int)CaptionMessage(hwnd,0x84,IntPtr.Zero,new IntPtr(packed));
  }
  Check(Hit(210,24)==2,"drag area "+Hit(210,24));
  Check(Hit(1,270)==10&&Hit(450,1)==12,"resize edges");
  var pcenter=zoom.TranslatePoint(new Point(zoom.ActualWidth/2,zoom.ActualHeight/2),this);
  Check(Hit(pcenter.X,pcenter.Y)==1,"title controls");
  Check(Hit(323,33)==1,"tab active");
  CaptionMessage(hwnd,0xA3,new IntPtr(2),IntPtr.Zero);Pump(320);
  Check(WindowState==WindowState.Maximized,"double click maximize");
  Capture((FrameworkElement)Content,"maximized",(int)ActualWidth,(int)ActualHeight);
  CaptionMessage(hwnd,0xA3,new IntPtr(2),IntPtr.Zero);Pump(320);
  Check(WindowState==WindowState.Normal,"double click restore");
  zoom.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(300);Check(WindowState==WindowState.Maximized,"capsule maximize");
  zoom.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(300);Check(WindowState==WindowState.Normal,"capsule restore");
  var close=(Button)((StackPanel)zoom.Parent).Children[2];
  close.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseEnterEvent});Pump(220);
  var surface=(Border)close.Template.FindName("light",close);
  Check(surface.Opacity==1&&((SolidColorBrush)surface.Background).Color.R==211,"red hover");
  close.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseLeaveEvent});Pump(220);Check(surface.Opacity==0,"hover clears");
  report.Add("Native resize / drag hit tests, double-click, capsule maximize, restore and close hover OK");
  string folder=P("mock-desktop");Directory.CreateDirectory(folder);
  var path=Path.Combine(folder,"JHX "+VersionLabel+".lnk");
  var app=typeof(JHX).Assembly.Location;
  var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
  var link=shell.GetType().InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{path});
  link.GetType().InvokeMember("TargetPath",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{app});
  link.GetType().InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,link,null);
  Check(Title==DisplayName&&DisplayName=="JHX "+VersionLabel,"version title");
  var next=new Version(1,3,9,1);
  var nextExe=P(ReleaseExe(next));File.Copy(app,nextExe);
  Check(!RenameDesktopLink(folder,P("different.exe"),next)&&File.Exists(path),"preserve other install");
  Check(RenameDesktopLink(folder,app,next)&&File.Exists(Path.Combine(folder,"JHX 1.3.9.1.lnk")),"rename shortcut");
  var renamed=shell.GetType().InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{Path.Combine(folder,"JHX 1.3.9.1.lnk")});
  string ReadLink(string key)=>(string)renamed.GetType().InvokeMember(key,System.Reflection.BindingFlags.GetProperty,null,renamed,null);
  Check(ReadLink("TargetPath")==nextExe&&ReadLink("IconLocation").Replace(", ",",")==nextExe+",0","versioned link target and icon");
  report.Add("Desktop version link, hotfix target, icon, window title and independent install OK");
  if(MotionAllowed){
   play.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseEnterEvent});Pump(310);
   var group=(TransformGroup)play.RenderTransform;Check(Math.Abs(((ScaleTransform)group.Children[0]).ScaleX-1.03)<.002,"hover");
   Check(Math.Abs(((TranslateTransform)group.Children[1]).Y+2)<.01,"rise");report.Add("Hover +3%, -2px OK");
  }else report.Add("System motion disabled");
  play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(testLaunchCount==1&&testLaunchServer==null,"direct play");
  busy=true;launchStage=1;StartDisplay();Check(!play.IsEnabled&&!MotionAllowed,"blocked");
  var same=play;StartSession(null);Check(same==play,"double");
  launchStage=2;StartDisplay();Check(!play.IsEnabled,"start");
  launchStage=3;SessionDisplay();Check(WindowState==WindowState.Minimized&&spinner==null&&freezeScene==null,"suspend");
  stats=new Counters();Observe("JHX_PIPE 1 0 0 0 0");Pump(60);Check(vice==null,"skip");
  Observe("JHX_PIPE 1 50 50 25 25");Pump(430);Check(vice!=null&&vice.Displayed==.5&&vice.CountText=="50 / 100","live progress");
  var screen=vice;Observe("every queued one is made");Pump(490);Check(vice==null&&screen.Content==null&&staleMap==null,"disposed");
  launchStage=0;busy=false;WindowState=WindowState.Normal;Draw();
  Check(testLaunchCount==1,"no duplicate session while busy");
  report.Add("Play opens one session directly, busy state blocks duplicate launches OK");
  bool started=false;TimeSpan elapsed=TimeSpan.Zero;
  Run(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"ping.exe"),"-n 2 127.0.0.1"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true},P("process.log"),null,()=>started=true,span=>elapsed=span);
  Check(started&&elapsed.TotalMilliseconds>=500&&playedSeconds==0,"process duration");RecordTime(TimeSpan.FromSeconds(3663));playedSeconds=0;ReadHours();
  Check(playedSeconds==3663&&TimeCaption(playedSeconds,false)=="1 sa 1 dk","clock");
  Hide();report.Add("Suspension, double launch guard, queue skip, ready event, disposal, session duration and persistence OK");
 }
}
#endif
