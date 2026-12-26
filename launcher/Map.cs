using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
partial class JHX{
 double[] reference;
 string[] sample;
 int hour;
 static readonly int[] order={1,2,0,3,4,5};
 static double Pixels(string res){var a=res.Split('x');return double.Parse(a[0])*double.Parse(a[1]);}
 void FindSample(){
  using(var f=new StreamReader(typeof(JHX).Assembly.GetManifestResourceStream("bench.tsv"))){
   var rows=f.ReadToEnd().Split('\n').Select(line=>line.Trim().Split('|')).Where(a=>a.Length==12&&a[0].Equals(gpu,StringComparison.OrdinalIgnoreCase));
   sample=rows.OrderBy(a=>(a[1]==v["console"]?0:4)+(a[2]==v["UPSCALER"]?0:2)+Math.Abs(Math.Log(Pixels(a[3])/Pixels(v["RESOLUTION"])))+Math.Abs(int.Parse(a[4])-threads)*.05+Math.Abs(int.Parse(a[5])/1024d-ram)*.005).FirstOrDefault();
   reference=sample==null?new[]{25.9,24.4,29.3,30.9,30.3,26.3}:order.Select(i=>double.Parse(sample[6+i],CultureInfo.InvariantCulture)).ToArray();
  }
 }
 string Estimate(int zone){
  var size=v["RESOLUTION"].Split('x');
  double pixels=double.Parse(size[0])*double.Parse(size[1]);
  int scale=v["UPSCALER"]=="off"?5:Array.IndexOf(scales.Split('|'),v["UPSCALER_SCALE"]);
  double ratio=new[]{.33,.5,.58,.667,.77,1}[Math.Max(0,scale)];
  double cardFactor=new[]{.57,.72,.85,1,1.12}[Tier(vram,ram,threads)];
  var m=Regex.Match(gpu,@"RTX\s*([2345])0([56789])0",RegexOptions.IgnoreCase);
  if(m.Success)cardFactor=Math.Min(1.6,.48+.13*(int.Parse(m.Groups[1].Value)-2)+.19*(int.Parse(m.Groups[2].Value)-5)+(gpu.Contains("Ti")?.08:0));
  if(gpu.ToUpperInvariant().Contains("LAPTOP"))cardFactor*=.82;
  double power=cardFactor*Math.Pow(1920*1080*.667*.667/(pixels*ratio*ratio),.23)*(v["console"]=="series-s"?1.14:1);
  double cpu=threads<8?.62:threads<12?.83:threads<16?1.02:1.23;
  double mid=reference[zone]*Math.Min(cpu,Math.Max(.25,power))*(ram<16?.8:1)*(vram<7000?.9:1);
  if(sample!=null){
   double sourceRatio=sample[2]=="off"?1:.667;
   double adjust=Math.Pow(Pixels(sample[3])*sourceRatio*sourceRatio/(pixels*ratio*ratio),.18);
   if(sample[1]!=v["console"])adjust*=v["console"]=="series-s"?1.14:1/1.14;
   adjust*=Math.Max(.85,Math.Min(1.1,Math.Pow((double)threads/int.Parse(sample[4]),.18)));
   mid=reference[zone]*Math.Max(.55,Math.Min(1.4,adjust));
  }
  int cap=int.TryParse(v["FRAME_RATE"],out var c)?c:999;
  return Math.Min(cap,Math.Floor(mid*.72))+"–"+Math.Min(cap,Math.Ceiling(mid*1.24))+" FPS";
 }
 Border Scene(int k){
  int index=hour*6+k;
  var photo=new BitmapImage();
  using(var f=typeof(JHX).Assembly.GetManifestResourceStream("scene"+index+".image")){
   photo.BeginInit();photo.CacheOption=BitmapCacheOption.OnLoad;photo.StreamSource=f;
   photo.DecodePixelWidth=800;photo.EndInit();photo.Freeze();
  }
  var brush=new ImageBrush(photo){Stretch=Stretch.UniformToFill,ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
   Viewbox=index==4?new Rect(0,0,1,1):index==1?new Rect(.365,.14,.615,.66):new Rect(.192,.085,.74,.80)};
  var view=new Border{Height=104,Background=brush,CornerRadius=new CornerRadius(8)};
  RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.HighQuality);return view;
 }
 void MapPage(){
  FindSample();
  var clock=Select(new[]{T("Gündüz","Day"),T("Akşam","Evening")},hour,i=>{hour=i;Draw();});clock.Width=158;
  Add(Row(Txt(T("Tahmini temel FPS   /   FG kapalı","Estimated base FPS   /   FG off"),17,mint,true),clock));
  Add(Row(Txt(NameFor(v["console"])+"    ·    "+v["RESOLUTION"]+"    ·    "+NameFor(v["UPSCALER"])+" "+(v["UPSCALER"]=="off"?"":NameFor(v["UPSCALER_SCALE"])),14,ink,true),Txt(v["FRAME_RATE"]+" FPS",13,sub)));
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
  string[] names=T("Şehir merkezi|Sahil|Ada yolu|Liman yolu|Jason’ın evi|Hızlı sürüş","Downtown|Coast|Island road|Port road|Jason’s house|Fast drive").Split('|');
  for(int i=0;i<6;i++){
   var title=Txt(names[i],14,ink,true);title.Margin=M(0,5);
   var tile=Box(Stack(Scene(i),title,Row(Txt(Estimate(i),17,mint,true),Txt(T("Ref. ","Ref. ")+reference[i].ToString("0.0"),12,sub))),card,10);
   tile.Margin=M(0,0,9,9);grid.Children.Add(tile);
  }
  Add(grid);
  string source=sample==null?"RTX 5060 Ti  /  Series X  /  DLSS Quality":gpu+"  /  "+NameFor(sample[1])+"  /  "+sample[3]+"  /  "+NameFor(sample[2])+"  /  "+sample[4]+"T";
  Add(Txt(T("Referans sistem   /   ","Reference system   /   ")+source,12,violet,true));
  Note(T("FPS aralıkları tahminidir. Oyun kareleri örnektir. Görsel seçimi hesaplamayı değiştirmez.","FPS ranges are estimates. Gameplay images are illustrative and do not affect the estimates."));
 }
}
