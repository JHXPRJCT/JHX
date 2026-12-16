using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
partial class JHX {
 int backdrop;
 static TextBlock JhxSymbol(string code,double size,string color){
  var icon=Txt(code,size,color);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");return icon;
 }
 bool MotionAllowed=>!busy&&IsVisible&&WindowState!=WindowState.Minimized&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;
 void RevealJhx(UIElement area){
  if(!MotionAllowed)return;
  var fade=new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(145)){FillBehavior=FillBehavior.Stop};
  area.BeginAnimation(OpacityProperty,fade);
 }
 void NavigateJhx(int target){
  CloseLayers();if(page==target)return;
  page=target;Draw();RevealJhx(body);
 }
 static StackPanel JhxPlayLabel(string label){
  var glyph=new System.Windows.Shapes.Path{
   Data=Geometry.Parse("M1,1 Q1,-1 3,0 L14,7 Q16,8 14,9 L3,16 Q1,17 1,15 Z"),
   Fill=C("#21142F"),Width=14,Height=16,Stretch=Stretch.Fill,VerticalAlignment=VerticalAlignment.Center};
  var caption=Txt(label,19,"#21142F",true);caption.FontWeight=FontWeights.Bold;
  var row=Line(glyph,caption);caption.Margin=M(3);return row;
 }
 Button JhxPlay(){
  string label=busy?T("Çalışıyor","Running"):!HasGame?T("Oyun seç","Select game"):T("Oyna","Play");
  var btn=Btn("",PlaySelected,violet,"#21142F");
  btn.Width=page==0?(detailedHome?214:167):161;btn.Height=page==0&&detailedHome?59:45;btn.Padding=M(5,0,5,0);
  btn.Content=busy||!HasGame?(object)Txt(label,16,"#21142F",true):JhxPlayLabel(label);
  btn.Background=new LinearGradientBrush(Color.FromRgb(228,185,255),Color.FromRgb(182,144,255),20);
  btn.IsEnabled=!busy;btn.FontSize=15;AutomationProperties.SetName(btn,label);btn.Style=(Style)Resources["JellyPlay"];
  return btn;
 }
 static readonly Lazy<BitmapImage>[] covers={EmbeddedImage("cover.jpg"),EmbeddedImage("sunset.png"),EmbeddedImage("beach.png")};
 void Showcase(){
  var hero=new Grid{Height=detailedHome?266:269,Background=C("#20182F"),ClipToBounds=true};
  if(!detailedHome){
   var shell=(FrameworkElement)Content;
   shell.SizeChanged+=(s,e)=>hero.Height=Math.Min(285,Math.Max(155,e.NewSize.Height-465));
  }
  var picture=new Border();
  var gloss=new Border{Background=new LinearGradientBrush(Color.FromArgb(0,20,11,39),Color.FromArgb(155,19,12,31),90),Height=140,VerticalAlignment=VerticalAlignment.Bottom};
  var tint=new Border();
  var dots=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right,Margin=M(0,0,20,19)};
  void RenderCover(){
   bool cover=backdrop==0;
   var brush=new ImageBrush(covers[backdrop].Value){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Top,ViewboxUnits=BrushMappingMode.RelativeToBoundingBox};
   brush.Viewbox=cover?new Rect(0,detailedHome?.07:.105,1,.895):backdrop==1?new Rect(0,0,1,1):new Rect(0,.235,1,.65);
   RenderOptions.SetBitmapScalingMode(picture,backdrop==1?BitmapScalingMode.HighQuality:BitmapScalingMode.Unspecified);
   picture.Background=brush;
   picture.OpacityMask=cover?null:new LinearGradientBrush(new GradientStopCollection{new GradientStop(Colors.Transparent,0),new GradientStop(Colors.Black,.34)},new Point(0,.5),new Point(1,.5));
   picture.Margin=M(cover?155:0);picture.HorizontalAlignment=cover?HorizontalAlignment.Stretch:HorizontalAlignment.Right;
   picture.Width=cover?double.NaN:422;
   var shade=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
   Color dark=backdrop==0?Color.FromRgb(32,23,52):backdrop==1?Color.FromRgb(48,21,54):Color.FromRgb(58,38,86);
   shade.GradientStops.Add(new GradientStop(dark,0));
   shade.GradientStops.Add(new GradientStop(dark,cover?.23:.41));
   dark.A=167;shade.GradientStops.Add(new GradientStop(dark,cover?.36:.56));
   dark.A=0;shade.GradientStops.Add(new GradientStop(dark,cover?.60:.79));
   tint.Background=shade;
   for(int j=0;j<dots.Children.Count;j++){
    var dot=(Button)dots.Children[j];dot.Width=j==backdrop?32:12;dot.Background=C(j==backdrop?"#FFF4FF":"#9AFFFFFF");
   }
  }
  hero.Children.Add(picture);hero.Children.Add(tint);hero.Children.Add(gloss);
  var label=Line(JhxSymbol("\uE7FC",18,"#D8B3FF"),Txt(T("TEK OYUNCULU","SINGLE PLAYER"),12,"#E7C8FF",true));
  var heading=Txt("Grand Theft\nAuto VI",detailedHome?41:34,ink,true);
  heading.FontWeight=FontWeights.Bold;heading.LineHeight=detailedHome?44:37;heading.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;heading.Margin=detailedHome?M(0,10,0,21):M(0,4,0,12);
  var prefs=Btn("",()=>NavigateJhx(1),"#554F456E");prefs.Content=JhxSymbol("\uE713",22,ink);
  prefs.Height=prefs.Width=detailedHome?59:45;prefs.Padding=M();prefs.ToolTip=T("Görüntü ayarları","Display settings");AutomationProperties.SetName(prefs,(string)prefs.ToolTip);
  var inner=Stack(label,heading,Line(play,prefs));inner.Margin=M(detailedHome?36:30,0);inner.VerticalAlignment=VerticalAlignment.Center;
  inner.HorizontalAlignment=HorizontalAlignment.Left;hero.Children.Add(inner);
  for(int i=0;i<3;i++){
   int j=i;var choice=Btn("",()=>{if(backdrop!=j&&!busy){backdrop=j;RenderCover();RevealJhx(picture);}});
   choice.Padding=M();choice.Height=11;choice.Margin=M(4,4,4,4);
   choice.ToolTip=T("Kapak ","Cover ")+(i+1);AutomationProperties.SetName(choice,(string)choice.ToolTip);
   dots.Children.Add(choice);
  }
  hero.Children.Add(dots);RenderCover();
  hero.SizeChanged+=(s,e)=>hero.Clip=new RectangleGeometry(new Rect(hero.RenderSize),25,25);
  Add(hero);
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
