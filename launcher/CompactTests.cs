#if TEST
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
partial class JHX {
 void VerifyBudget(List<string> results){
  var snapshot=v;bool wasEn=en,wasDirty=dirty,detail=detailedHome;
  int wasPage=page,wasSlot=slot;
  void Check(bool ok,string what){if(!ok)throw new Exception("Budget UI "+what);}
  Border Card(string key)=>body.Children.OfType<Border>().SingleOrDefault(x=>Equals(x.Tag,key));
  Slider SliderFor(string key)=>((StackPanel)Card(key).Child).Children.OfType<Slider>().Single();
  Button ButtonFor(string name)=>((StackPanel)((DockPanel)Card("Quick1080").Child).Children[0]).Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name);
  void Press(string name)=>ButtonFor(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  void Capture(string name,int width,int height){
   var view=(FrameworkElement)Content;var size=new Size(width,height);
   view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
   var image=new RenderTargetBitmap(width,height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
   image.Render(view);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
   using(var output=System.IO.File.Create(P((en?"en":"tr")+name+".png")))enc.Save(output);
  }
  try{
   slot=0;ResetSlot();if(System.IO.File.Exists(P("fixture135.ini"))){Write(Profile,Read(P("fixture135.ini")));LoadProfile();System.IO.File.Delete(Profile);}var start=new Dictionary<string,string>(v);
   foreach(bool english in new[]{false,true}){
    en=english;
    foreach(int tab in new[]{0,0,4}){
     page=tab;detailedHome=!detailedHome;Draw();
     Check(Card("Quick1080")==null,"1080 shortcut position");
     var slide=SliderFor("budget");Check(slide.Value==4&&v["budget"]=="3500","initial value");
     if(tab==0)Capture(detailedHome?"Detail":"Budget",1080,788);
     var choices=StreamChoices.Split('|');
     for(int i=0;i<choices.Length;i++){
      slide.Value=i;var test=Plan();var mb=choices[i];var words=test.Arguments.Split(' ');
      Check(v["budget"]==mb,"request "+mb);
      Check(mb=="default"?!words.Contains("--stream-budget"):words.Count(s=>s=="--stream-budget")==1&&words[Array.IndexOf(words,"--stream-budget")+1]==mb,"command "+mb);
      Check(start.All(x=>x.Key=="budget"||x.Value==v[x.Key]),"isolated edit");
     }
     slide.Value=4;
    }
    page=7;Draw();Check(Card("Photos")!=null,"photos");Capture("Files",1080,788);
    page=1;Draw();Check(Card("Quick1080")!=null&&Card("budget")==null,"display placement");
    Press("FSR");Check(Fast1080&&HasRestore&&v["budget"]=="3500","shortcut");
    Capture("Display",1080,788);
    SliderFor("UPSCALER_SCALE").Value=3;
    Check(!Fast1080&&ButtonFor("FSR").Content.ToString()=="FSR","manual quality");
    Press(T("Geri al","Restore"));Check(start.All(x=>x.Value==v[x.Key]),"undo");
   }
   results.Add("Budget on compact/detailed home and advanced, TR/EN x 10 choices. Display FSR, manual quality and restore OK");
  }finally{v=snapshot;en=wasEn;dirty=wasDirty;detailedHome=detail;page=wasPage;slot=wasSlot;Draw();}
 }
 void VerifyQuick(List<string> results){
  VerifyBudget(results);
  var originalGpu=gpu;int index=slot;
  var before=new Dictionary<string,string>(v);
  bool changed=dirty;
  int tested=0;
  foreach(string model in new[]{"NVIDIA GeForce RTX 3070","AMD Radeon RX 6500M","NVIDIA GTX 1650","Intel Arc A750"}){
   gpu=model;
   for(slot=0;slot<Slots.Length;slot++){
    ResetSlot();
    var start=new Dictionary<string,string>(v);
    Change1080("dlss");
    if(!CanUseDLSS&&start.Any(x=>v[x.Key]!=x.Value))throw new Exception("DLSS selection on "+gpu);
    if(CanUseDLSS){
     if(!Fast1080||v["UPSCALER"]!="dlss")throw new Exception("DLSS selection");
     var plan=Plan().EnvironmentVariables;
     if(plan["LARP_UPSCALER"]!="dlss"||plan["LARP_UPSCALER_SCALE"]!="performance"||plan["LARP_RESOLUTION"]!="1920x1080")throw new Exception("DLSS plan");
    }
    Change1080("fsr");
    var args=Plan().EnvironmentVariables;
    if(!Fast1080||!HasRestore||args["LARP_UPSCALER"]!="fsr"||args["LARP_UPSCALER_SCALE"]!="performance"||args["LARP_RESOLUTION"]!="1920x1080")throw new Exception("FSR plan");
    if(start.Any(x=>!x.Key.StartsWith("restore")&&x.Key!="UPSCALER"&&x.Key!="UPSCALER_SCALE"&&x.Key!="RESOLUTION"&&x.Value!=v[x.Key]))throw new Exception("unexpected visual settings");
    Change1080("undo");
    if(start.Any(x=>v[x.Key]!=x.Value))throw new Exception("restore");
    tested++;
   }
  }
  slot=index;gpu=originalGpu;v=new Dictionary<string,string>(before);
  Change1080("fsr");Save();LoadProfile();
  if(!Fast1080||!HasRestore)throw new Exception("persistent restore");
  Change1080("undo");Save();
  if(before.Any(x=>v[x.Key]!=x.Value))throw new Exception("persistent settings");
  dirty=changed;
  results.Add("1080p selected and restored, "+tested+" profile/device simulations, persistent restore OK");
 }
}
#endif
