#if TEST
using System;
using System.Collections.Generic;
using System.Linq;
partial class JHX {
 void VerifyQuick(List<string> results){
  var originalGpu=gpu;int index=slot;
  var before=new Dictionary<string,string>(v);
  bool changed=dirty;
  int tested=0;
  foreach(string model in new[]{"NVIDIA GeForce RTX 3070","AMD Radeon RX 6500M","NVIDIA GTX 1650","Intel Arc A750"}){
   gpu=model;
   for(slot=0;slot<8;slot++){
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
