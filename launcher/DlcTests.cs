#if TEST
using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;
partial class JHX {
 void TestDlc(List<string> results){
  void Check(bool ok,string label){if(!ok)throw new Exception(label);}
  VerifyPhotos(results);
  int oldpage=page;bool olden=en;
  Check(SelectedDlc()=="","DLC defaults");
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
   foreach(int view in new[]{0,12,15,20,21,22,23,24,25,26}){
    if(view==26)Change1080("fsr");
    detailedHome=view==25;page=view>=20?0:view;backdrop=view>=20&&view<=22?view-20:0;Draw();
    if(view==23)ToggleMenu();
    if(view==24){searchBox.Text="golge";Check(matches.Children.Count>0,"shadow search");}
    Check(body.Children.Count>=4,"tab "+view);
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
  detailedHome=false;
  foreach(bool language in new[]{true,false}){
   en=language;page=0;Draw();
   foreach(var target in new[]{("dred",11,"diagnoseGpu"),("yerel golgeler",2,"rt_local_shadows"),("shadow guard",2,"localShadowGuard"),("resolution",1,"RESOLUTION")}){
    searchBox.Text=target.Item1;
    var button=matches.Children[0] as System.Windows.Controls.Button;
    Check(button!=null,"missing "+target.Item1);
    button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    bool tagged=false;foreach(FrameworkElement child in body.Children)if(child.Tag as string==target.Item3)tagged=true;
    Check(tagged&&page==target.Item2,"bad jump "+target.Item1);
   }
  }
  results.Add("Search TR/EN, ascii, DRED, RT and resolution direct links OK");
  v["gpuStrict"]="1";Check(Plan().EnvironmentVariables["LARP_RT_PARALLEL_BLAS"]=="0"&&Plan().EnvironmentVariables["LARP_SMART_SPLIT"]=="0"&&Plan(true).EnvironmentVariables["LARP_SMART_SPLIT"]==null,"strict optional");
  v["gpuStrict"]="default";Check(Plan().EnvironmentVariables["LARP_RT_PARALLEL_BLAS"]==null,"strict off");
  busy=true;page=0;Draw();Check(!play.IsEnabled&&!MotionAllowed,"idle visuals only");busy=false;
  backdrop=0;page=oldpage;en=olden;Draw();
  results.Add("DLC TR/EN, existing Mods TR/EN, default off, save/load, profile isolation, 4 combinations and shader isolation OK");
 }
}
#endif
