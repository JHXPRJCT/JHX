using System;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows;
partial class JHX{
 const string pipes=@"cache\pipelines";
 static long FreeMB(){
  var mem=new Mem{len=(uint)Marshal.SizeOf(typeof(Mem))};
  return GlobalMemoryStatusEx(ref mem)?(long)Math.Min(mem.avail,mem.pageFree)/1048576:2048;
 }
 class Limits {
  public int prep,play,io,mips;public string budget;
 }
 string PressureFile=>P(@"cache\jhx-pressure-"+slot+".txt");
 string DeviceKey=>Fingerprint+"|"+v["console"]+"|"+v["RESOLUTION"]+"|"+v["budget"];
 bool Limited=>v["balance"]=="1"&&Read(PressureFile)==DeviceKey;
 Limits Choose(long free,bool reduce){
  int max=ram<=16?4:ram<=24?6:ram<=32?8:12;
  max=Math.Max(1,Math.Min(max,(int)Math.Max(1,(free-2048)/640)));
  int workers=v["PRELOAD_THREADS"]=="low"?threads/4:v["PRELOAD_THREADS"]=="high"?threads*3/4:threads/2;
  var a=new Limits{prep=Math.Max(1,Math.Min(max,workers)),play=threads<=6||free<4096?1:2,
    io=Math.Max(1,Math.Min(max,threads/2)),mips=vram<6000?96:vram<10000?160:256,budget=v["budget"]};
  if(int.TryParse(v["prepCap"],out var pc))a.prep=Math.Min(a.prep,pc);
  if(int.TryParse(v["IN_PLAY_WORKERS"],out var live))a.play=live;
  a.play=Math.Min(a.prep,a.play);
  if(v["balance"]=="1"){
   int cap=vram<5000?2000:vram<6500?2600:vram<9500?3500:vram<13500?4600:6000;
   if(reduce){cap=Math.Max(1500,cap-500);a.mips=Math.Min(96,a.mips);}
   int requested;
   if(int.TryParse(v["budget"],out requested))cap=Math.Min(cap,reduce?Math.Max(1500,requested-500):requested);
   a.budget=cap.ToString(CultureInfo.InvariantCulture);
  }
  if(int.TryParse(v["KEPT_MIPS_MB"],out var mb))a.mips=reduce?Math.Min(mb,a.mips):mb;
  return a;
 }
 void Tune(ProcessStartInfo info,Limits a,bool preload){
  var env=info.EnvironmentVariables;
  env["JHX_SHADER_EVENTS"]="1";
  env["LARP_PRELOAD"]=preload?"1":"0";
  env["LARP_PRELOAD_THREADS"]=a.prep.ToString();
  if(v["balance"]=="1"||v["IN_PLAY_WORKERS"]!="default")env["LARP_IN_PLAY_WORKERS"]=a.play.ToString();
  if(preload)env["LARP_PIPELINE_HOLD_PRIORITY"]="below";
  env["LARP_PIPELINE_CACHE_DIR"]=P(pipes);
  if(v["balance"]=="1"){
   env["LARP_DSTORAGE_WORKERS"]=a.io.ToString();
   env["LARP_KEPT_MIPS_MB"]=a.mips.ToString();
   env["LARP_KEEP_GRAPHICS_PIPELINES"]="0";
   env["LARP_KEEP_DRAWN_PIPELINES"]=ram>=20&&FreeMB()>=6144?"1":"0";
  }
 }
 void MarkPressure(){
  if(v["balance"]=="1"){Local(@"cache");Directory.CreateDirectory(P("cache"));Write(PressureFile,DeviceKey);}
 }
 void ResourcePage(){
  Section(T("CPU, RAM VE GPU","CPU, RAM AND GPU"));
  var c=Field("balance",T("Kaynak yönetimi","Resource policy"),"1|0",T("Dengeli|Motor varsayılanı","Balanced|Engine defaults"));
  c.SelectionChanged+=(s,e)=>Draw();
  var a=Choose(FreeMB(),Limited);
  if(v["balance"]=="1")Add(Box(Stack(Txt(T("Shader işçisi   /   başlangıç ve oyun","Shader workers   /   startup and in-game"),13,sub),
   Txt(a.prep+"   /   "+a.play,21,mint,true))));
  if(v["balance"]=="1"){
   Add(Box(Row(Txt(T("Veri açma işçisi","Decompression workers")),Txt(a.io.ToString(),16,violet,true))));
   Add(Box(Row(Txt(T("Kullanılmayan doku önbelleği sınırı","Unused texture cache limit")),Txt(a.mips+" MiB",16,violet,true))));
   Add(Box(Row(Txt(T("Uygulanan doku bütçesi","Effective streaming budget")),Txt(a.budget+" MB",16,violet,true))));
   Note(T("Dengeli mod, işlemci ve boş belleğe göre başlangıç yükünü sınırlar. Doku bütçesi toplam VRAM sınırı değildir. Konsol daha düşük bir sınır uygulayabilir.","Balanced mode caps work based on processor and available memory. Streaming budget is not a total VRAM limit. Console limits also apply."));
   if(Limited)Add(Btn(T("Bütçe azaltmasını sıfırla","Reset budget reduction"),()=>{Write(PressureFile,"");Draw();}));
  }
  if(v["balance"]!="1")Note(T("Dengeli mod isteğe bağlıdır. Bellek sınırları doku yüklemeyi geciktirebilir.","Balanced mode is optional. Memory limits may delay texture streaming."));
  if(stats.limit>0)Note(MemoryLine());
 }
 string MemoryLine()=>String.Format(T("VRAM {0} / {1} MB   ·   Paylaşılan RAM {2} MB","VRAM {0} / {1} MB   ·   Shared RAM {2} MB"),stats.used,stats.limit,stats.shared);
}
