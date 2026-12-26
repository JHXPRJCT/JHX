#if TEST
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;
partial class JHX {
 void TestDlc(List<string> results){
  void Check(bool ok,string label){if(!ok)throw new Exception(label);}
  var oldV=v;int oldSlot=slot;bool wasDirty=dirty;string oldDir=dir;
  try{
   var names=typeof(JHX).Assembly.GetManifestResourceNames();
   Check(names.Contains("beach.png")&&!names.Contains("cover.jpg")&&!names.Contains("sunset.png"),"single cover");
   for(slot=0;slot<Slots.Length;slot++){
    ResetSlot();
    var before=Plan();var prep=Plan(true);
    Check(before.FileName==P(@"bin\JHX.exe")&&prep.FileName==before.FileName,"one executable");
    foreach(string key in new[]{"LARP_P11_SPLIT","LARP_LIGHTING_SPLIT","LARP_JHX_HEAT_HAZE","LARP_XESS_PATH"})
      Check(before.EnvironmentVariables[key]==null&&prep.EnvironmentVariables[key]==null,"unexpected override "+key);
   }
   slot=0;ResetSlot();
   if(File.Exists(P("fixture135.ini"))){Write(Profile,Read(P("fixture135.ini")));LoadProfile();}
   var original=Plan();var flags=original.EnvironmentVariables;
   Check(original.Arguments.EndsWith("--stream-budget 3500")&&!original.Arguments.Contains("--card-budget")&&flags["LARP_UPSCALER"]=="dlss"&&flags["LARP_UPSCALER_SCALE"]=="quality"&&flags["LARP_RESOLUTION"]=="1920x1080","stable 135 launch");
   if(File.Exists(P("fixture135.ini")))Check(flags["LARP_FRAME_RATE"]=="40"&&flags["LARP_SHARPENING"]=="0.5","desktop visual settings");
   Check(flags["JHX_CITY_PROFILE"]==null&&flags["LARP_JHX_WATER_RESOLVE"]==null,"no city or water");
   v["UPSCALER"]="xess";Save();LoadProfile();
   Check(v["UPSCALER"]=="xess","saved options");
   Change1080("fsr");Change1080("undo");Check(v["UPSCALER"]=="xess","XeSS restore");
   bool blocked=false;
   try{Plan();}catch(IOException ex){blocked=ex.Message.Contains("libxess.dll");}
   Check(blocked,"missing runtime");
   if(File.Exists(P("xe-test.txt"))){
    dir=Read(P("xe-test.txt"));var xe=Plan();
    Check(xe.EnvironmentVariables["LARP_UPSCALER"]=="xess"&&xe.EnvironmentVariables["LARP_XESS_PATH"]==Path.Combine(dir,"OptiScaler")&&xe.Arguments==Plan(true).Arguments,"local XeSS path");
    results.Add("Local XeSS SHA-256 match and upscaler request OK");
   }
   File.Delete(Profile);
   results.Add("Single cover, "+Slots.Length+" profiles with original engine selection, reloading, 3500 MB, no city overrides, missing XeSS and undo OK");
  }finally{v=oldV;slot=oldSlot;dirty=wasDirty;dir=oldDir;}
  VerifyPhotos(results);
  int oldpage=page;bool olden=en;
  Check(SelectedDlc()=="","DLC defaults");
  page=0;Save();Draw();
  var peer=new System.Windows.Automation.Peers.CheckBoxAutomationPeer(edition);
  var toggle=(System.Windows.Automation.Provider.IToggleProvider)peer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Toggle);
  toggle.Toggle();LoadProfile();Check(SelectedDlc()=="9PN4LLBR8RCH,9PLVSSH8849X"&&Plan(true).EnvironmentVariables["LARP_OWNED"]==null,"both on");
  toggle.Toggle();LoadProfile();Check(SelectedDlc()=="","both off");
  dirty=true;toggle.Toggle();Check(dirty&&SelectedDlc()=="9PN4LLBR8RCH,9PLVSSH8849X","keep pending edits");toggle.Toggle();LoadProfile();
  searchBox.Text="dlc";Check(matches.Children.Count==1,"one result");
  ((System.Windows.Controls.Button)matches.Children[0]).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));Check(page==0&&edition!=null,"DLC home");
  results.Add("Single Ultimate Edition checkbox, both packages, home search and persistence OK");
  foreach(int mask in new[]{1,2,3,0}){
   v["dlcUltimate"]=(mask&1).ToString();v["dlcVice"]=(mask>>1).ToString();
   Save();LoadProfile();
   var expected=new[]{null,"9PN4LLBR8RCH","9PLVSSH8849X","9PN4LLBR8RCH,9PLVSSH8849X"}[mask];
   Check(Plan().EnvironmentVariables["LARP_OWNED"]==expected&&Plan(true).EnvironmentVariables["LARP_OWNED"]==null,"DLC "+mask);
   if(mask==3){
    int prior=slot;slot=0;LoadProfile();Check(SelectedDlc()=="","separate profile");
    slot=prior;LoadProfile();Check(SelectedDlc()==expected,"return to profile");
   }
  }
  foreach(bool lang in new[]{false,true}){
   en=lang;
   foreach(int view in new[]{0,1,7,12,20,23,24,25,26}){
    if(view==26)Change1080("fsr");
    page=view==25||view==26?19:view>=20?0:view;Draw();
    if(view==23)ToggleMenu();
    if(view==24){searchBox.Text="golge";Check(matches.Children.Count>0,"shadow search");}
    Check(page==0?play!=null&&playHours!=null:body.Children.Count>=4,"tab "+view);
    var cards=body.Children.OfType<FrameworkElement>().Select(x=>x.Tag as string).ToArray();
    Check(cards.Contains("Quick1080")==(page==1)&&cards.Contains("Photos")==(page==7)&&cards.Contains("budget")==(page==19),"moved settings");
    var content=(FrameworkElement)Content;
    int w=view>=20?1080:880,h=view>=20?788:580;
    var size=new Size(w,h);
    content.Measure(size);content.Arrange(new Rect(size));content.UpdateLayout();
    var bmp=new RenderTargetBitmap(w,h,96,96,System.Windows.Media.PixelFormats.Pbgra32);
    bmp.Render(content);
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
    using(var output=File.Create(P((en?"en":"tr")+view+".png")))encoder.Save(output);
    if(view==26)Change1080("undo");
   }
  }

  foreach(bool language in new[]{true,false}){
   en=language;page=0;Draw();
   foreach(var oldName in new[]{"vod","atlas","loom","frontier","shadder"}){
    searchBox.Text=oldName;
    Check(!matches.Children.OfType<System.Windows.Controls.Button>().Any(),"unexpected search match "+oldName);
   }
   foreach(var option in MemoryFlags){
    var label=language?option.english:option.tr;
    searchBox.Text=label;
    var match=matches.Children.OfType<System.Windows.Controls.Button>().Single();
    var row=(System.Windows.Controls.DockPanel)match.Content;
    Check(row.Children.OfType<System.Windows.Controls.TextBlock>().Any(text=>text.Text==label&&text.Text.StartsWith("JHX · ")),"memory label "+option.key);
    match.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    Check(page==11&&perfGroup==1&&body.Children.OfType<FrameworkElement>().Any(child=>child.Tag as string==option.key),"memory jump "+option.key);
   }
   foreach(var target in new[]{("F12",7,"Photos"),("xess",1,"UPSCALER"),("dred",11,"diagnoseGpu"),("yerel golgeler",2,"rt_local_shadows"),("shadow guard",2,"localShadowGuard"),("resolution",1,"RESOLUTION")}){
    searchBox.Text=target.Item1;
    var button=matches.Children[0] as System.Windows.Controls.Button;
    Check(button!=null,"missing "+target.Item1);
    button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    bool tagged=false;foreach(FrameworkElement child in body.Children)if(child.Tag as string==target.Item3)tagged=true;
    Check(tagged&&page==target.Item2,"bad jump "+target.Item1);
   }
  }
  results.Add("Search TR/EN, JHX memory labels and links, ascii, DRED, RT and resolution direct links OK");
  v["gpuStrict"]="1";Check(Plan().EnvironmentVariables["LARP_RT_PARALLEL_BLAS"]=="0"&&Plan().EnvironmentVariables["LARP_SMART_SPLIT"]=="0"&&Plan(true).EnvironmentVariables["LARP_SMART_SPLIT"]==null,"strict optional");
  v["gpuStrict"]="default";Check(Plan().EnvironmentVariables["LARP_RT_PARALLEL_BLAS"]==null,"strict off");
  busy=true;page=0;Draw();Check(!play.IsEnabled&&!MotionAllowed,"idle visuals only");busy=false;
  page=oldpage;en=olden;Draw();
  results.Add("DLC TR/EN, existing Mods TR/EN, default off, save/load, profile isolation, 4 combinations and shader isolation OK");
 }
}
#endif
