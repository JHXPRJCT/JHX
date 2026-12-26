using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

partial class JHX {
 [StructLayout(LayoutKind.Sequential)]
 struct VideoInfo { public ulong budget,usage,reservationAvailable,reservation; }
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]
 delegate int ReadVideoInfo(IntPtr a,uint node,int segment,out VideoInfo info);

 long CurrentBudgetMiB(){
  IntPtr factory=IntPtr.Zero;
  try {
   Guid id=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
   if(CreateDXGIFactory1(ref id,out factory)!=0)return 0;
   var next=Method<EnumAdapter>(factory,12);
   for(uint i=0;i<32;i++){
    IntPtr adapter,video=IntPtr.Zero;
    if(next(factory,i,out adapter)!=0)break;
    try {
     Desc d;
     if(Method<GetDesc>(adapter,10)(adapter,out d)!=0||(adapterLuid.HasValue?d.luid!=adapterLuid.Value:d.name!=gpu)||(d.flags&2)!=0)continue;
     Guid iid=new Guid("645967a4-1392-4310-a798-8053ce3e93fd");
     if(Marshal.QueryInterface(adapter,ref iid,out video)!=0)return 0;
     VideoInfo info;
     // IDXGIAdapter3::QueryVideoMemoryInfo, node 0, local memory.
     if(Method<ReadVideoInfo>(video,14)(video,0,0,out info)==0)return (long)(info.budget>>20);
    } finally {if(video!=IntPtr.Zero)Marshal.Release(video);Marshal.Release(adapter);}
   }
  } catch(ExternalException){} catch(EntryPointNotFoundException){}
  finally {if(factory!=IntPtr.Zero)Marshal.Release(factory);}
  return 0;
 }
 static long ReadFreeMiB(string data,string adapter){
  long found=0;
  foreach(var row in data.Split('\n')){
   int comma=row.LastIndexOf(',');
   if(comma<=0||!String.Equals(row.Substring(0,comma).Trim(),adapter.Trim(),StringComparison.OrdinalIgnoreCase))continue;
   long mb;
   if(found!=0||!long.TryParse(row.Substring(comma+1).Trim(),out mb)||mb<0||mb>131072)return 0;
   found=Math.Max(1,mb);
  }
  return found;
 }
 long NvidiaFreeMiB(){
  if(!gpu.StartsWith("NVIDIA ",StringComparison.OrdinalIgnoreCase))return 0;
  string smi=System.IO.Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
  if(!System.IO.File.Exists(smi))return 0;
  try {
   var info=new ProcessStartInfo(smi,"--query-gpu=name,memory.free --format=csv,noheader,nounits"){
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Environment.SystemDirectory
   };
   using(var p=Process.Start(info)){
    var read=p.StandardOutput.ReadToEndAsync();
    if(!p.WaitForExit(1500)||p.ExitCode!=0||!read.Wait(100))return 0;
    return ReadFreeMiB(read.Result,gpu);
   }
  }catch(Exception){return 0;}
 }
 static bool BudgetWarning(long physical,long budget){
  return physical>=7500 && physical<=8500 && budget>0 && budget<6700;
 }
 static void TightSession(ProcessStartInfo plan){
  var env=plan.EnvironmentVariables;
  int cap;
  if(!int.TryParse(env["LARP_KEPT_MIPS_MB"],out cap)||cap>96)env["LARP_KEPT_MIPS_MB"]="96";
  env["LARP_KEPT_FLOOR_MB"]="0";
  env["LARP_KEEP_DRAWN_PIPELINES"]="0";
  env.Remove("LARP_JHX_ROAD_ROOM");
  env.Remove("LARP_JHX_WARM");
  if(env["LARP_JHX_ROOM"]==null)env["LARP_JHX_ROOM"]="1";
 }
 bool CheckBudget(out bool tight){
  tight=false;
  if(vram<7500||vram>8500)return true;
  long budget=CurrentBudgetMiB(),free=NvidiaFreeMiB();
  if(free>0&&(budget==0||free<budget))budget=free;
  bool heavy=v["console"]=="series-x"||v["RESOLUTION"]=="2560x1440"||v["RESOLUTION"]=="3840x2160";
  if(!BudgetWarning(vram,budget)&&!(heavy&&budget>0&&budget<Math.Min(7400,vram*92/100)))return true;
  var text=T("Şu an kullanılabilecek ekran belleği yaklaşık {0} MiB. Bu profilde ciddi FPS düşüşü olabilir.\n\nEvet: Bu oturumda önbellek kullanımını azaltarak dene.\nHayır: Mevcut ayarlarla başlat.\nİptal: Bellek boşaltıp tekrar dene.",
             "Estimated available video memory is {0} MiB. FPS may drop sharply with this profile.\n\nYes: Try reduced cache retention for this session.\nNo: Launch unchanged.\nCancel: Free memory and try again.");
  var answer=MessageBox.Show(this,String.Format(text,budget),"JHX",MessageBoxButton.YesNoCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel);
  tight=answer==MessageBoxResult.Yes;
  return answer!=MessageBoxResult.Cancel;
 }
}
