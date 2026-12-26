#if TEST
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using System.Text;
partial class JHX {
 void WaitForLibrary(){
  if(libraryScan!=null){
   var frame=new DispatcherFrame();
   var time=Stopwatch.StartNew();
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};
   timer.Tick+=(s,e)=>{if(libraryScan==null||time.Elapsed.TotalSeconds>75)frame.Continue=false;};
   timer.Start();try{Dispatcher.PushFrame(frame);}finally{timer.Stop();}
  }
  if(pagePoints==null)throw new Exception(libraryError??"library timeout");
 }
 void TestInputLibrary(List<string> report){
  void Check(bool ok,string message){if(!ok)throw new Exception(message);}
  foreach(var card in new[]{"NVIDIA GeForce RTX 3070","AMD Radeon RX 6600"}){
   gpu=card;
   for(slot=0;slot<Slots.Length;slot++){
    if(slot==QualityS&&!CanUseDLSS)continue;
    ResetSlot();var order=MainSlots();
    Check(order.Distinct().Count()==4&&order.Contains(slot)&&order.Contains(5)&&order.Contains(QualityS)==CanUseDLSS,"compact picker");
   }
  }
  gpu="NVIDIA GeForce RTX 3070";slot=QualityS;ResetSlot();
  foreach(bool english in new[]{false,true}){
   en=english;
   var dlg=ProfileDialog();dlg.Content.ToString();dlg.Close();
   foreach(string input in new[]{"auto","keys","classic","ps4","ps5","xbox","playstation"}){
    v["input"]=input;Save();LoadProfile();page=3;Draw();
    var launch=Plan().EnvironmentVariables;
    Check(launch["LARP_DS_SPEAKER"]=="0"&&launch["LARP_DS_BT_HAPTICS"]=="0","opt in");
    v["DS_SPEAKER"]="both";v["DS_BT_HAPTICS"]="1";v["DS_SPEAKER_VOLUME"]="75";
    Save();LoadProfile();
    var pad=Plan().EnvironmentVariables;
    bool supported=input=="ps5"||input=="auto"||input=="playstation";
    Check(pad["LARP_DS_SPEAKER"]==(supported?"both":"0")&&pad["LARP_DS_BT_HAPTICS"]==(supported?"1":"0"),"output route "+input);
    Check(pad["LARP_DS_SPEAKER_VOLUME"]=="75"&&pad["LARP_UPSCALER_SCALE"]=="quality","volume and quality");
    var warm=Plan(true).EnvironmentVariables;
    Check(warm["LARP_DS_SPEAKER"]=="0"&&warm["LARP_DS_BT_HAPTICS"]=="0","offline sound isolation");
    v["DS_SPEAKER"]="invalid";v["DS_BT_HAPTICS"]="invalid";v["DS_SPEAKER_VOLUME"]="900";
    Save();LoadProfile();
    Check(v["DS_SPEAKER"]=="0"&&v["DS_BT_HAPTICS"]=="0"&&v["DS_SPEAKER_VOLUME"]=="50","invalid profile");

    Check(v["input"]==input&&(launch["LARP_JHX_TRUEKEYS"]=="1")== (input=="keys"),"selection "+input);
    Check(Plan(true).EnvironmentVariables["LARP_JHX_TRUEKEYS"]==null,"preload");
    if(input=="keys")Check(launch["LARP_CONTROLS"]=="pad"&&launch["LARP_PROMPTS"]=="xbox"&&launch["LARP_KEYBOARD_DRIVING"]=="0","exclusive");
    if(input=="classic")Check(launch["LARP_CONTROLS"]=="mnk"&&launch["LARP_PROMPTS"]=="keys","classic");
    Check(launch["LARP_SHARPENING"]=="0.3"&&launch["LARP_JHX_DYNAMIC"]=="1"&&launch["LARP_UPSCALER_SCALE"]=="quality","unchanged graphics");
   }
  }
  EnsureTrueKeys();Check(Read(P(KeyFile)).Contains("[mouse]"),"stock settings");
  File.AppendAllText(P(KeyFile),"\n# test\n");EnsureTrueKeys();Check(Read(P(KeyFile)).EndsWith("# test"),"preserve settings");
  report.Add("TR/EN, 4 main profiles, 9 stored slots, 14 input routes, DualSense opt-in/volume, invalid profile and preload isolation OK");
  const string id="SARC0001";ulong hash=14695981039346656037UL;
  foreach(char c in id)hash=unchecked((hash^c)*1099511628211UL);
  string tail=@"\"+StoryRoot+@"\"+id+"~"+hash.ToString("x16")+@"\v1";
  var a=new byte[368];Encoding.ASCII.GetBytes("ASAV").CopyTo(a,0);a[4]=2;a[8]=1;
  BitConverter.GetBytes(368).CopyTo(a,20);Encoding.Unicode.GetBytes("Day Release").CopyTo(a,40);
  Encoding.ASCII.GetBytes(id).CopyTo(a,296);BitConverter.GetBytes(7.5f).CopyTo(a,344);
  void Fake(int i){
   string folder=P(@"missions\auto-0001-"+i+tail);Directory.CreateDirectory(folder);
   using(var w=new BinaryWriter(File.Create(folder+@"\manifest")))foreach(var key in new[]{id,"","save"}){w.Write(key.Length);w.Write(Encoding.ASCII.GetBytes(key));}
   BitConverter.GetBytes(1760000000L+i).CopyTo(a,32);File.WriteAllBytes(folder+@"\0",a);
  }
  const int count=1857;
  for(int n=0;n<count;n++)Fake(n);
  var sw=Stopwatch.StartNew();var old=Points();long before=sw.ElapsedMilliseconds;
  Check(old.Count==count,"fixture count");
  page=13;sw.Restart();Draw();long initial=sw.ElapsedMilliseconds;
  Check(chosen==null&&!play.IsEnabled&&libraryScan!=null,"asynchronous first paint");
  var first=libraryScan;Draw();Check(first==libraryScan,"single scan");
  page=0;Draw();Check(libraryScan==null&&first.IsCancellationRequested,"leave page");
  page=13;Draw();WaitForLibrary();var list=pagePoints;
  Check(list.Count==count&&chosen!=null,"loaded");
  var durations=new List<long>();
  for(int i=1;i<=12;i++){
   offset=i;currentPoint=list[3*i+1].dir;sw.Restart();Draw();durations.Add(sw.ElapsedMilliseconds);
   Check(list==pagePoints&&libraryScan==null&&chosen.dir==currentPoint,"cached selection");
  }
  Fake(count);InvalidateLibrary(true);Draw();WaitForLibrary();
  Check(pagePoints.Count==count+1&&chosen.dir==list[37].dir,"refresh");
  currentPoint=pagePoints.Last().dir;Recent(new[]{currentPoint});Draw();WaitForLibrary();
  Check(chosen.dir==currentPoint&&InBatch(chosen),"import focus");
  en=false;Draw();WaitForLibrary();Check(chosen.source=="Arşiv","language refresh");
  report.Add("Synthetic saves "+count+" | synchronous scan "+before+" ms | first Draw "+initial+" ms | cached Draw median "+durations.OrderBy(x=>x).ElementAt(6)+" ms | max "+durations.Max()+" ms");
  report.Add("Cancel, single scan, selection, refresh, import focus and language change OK");
 }
}
#endif
