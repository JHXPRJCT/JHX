using System;
using System.Text.RegularExpressions;
using System.Globalization;
partial class JHX {
 // Session review only. No extra polling or per-frame measurements.
 sealed class SessionSignals {
  public int Reports,Over,BusyDraws,RefusalWindows;
  public long Waiting=-1,PeakOver,Changes=-1,Near,RefusedRequests;
  public int DrawWarnings,HistoryResets,StreamingPauses;
  public int IndexedWarnings,MeshWarnings,DropIntervals,CompilingIntervals;
  public bool IntroSkipped;
  public bool? Hdr,MeshSupport;
  public bool SkodarPresented;
  public string LastFG;
  public bool MissingMesh,MissingBarriers,Partial;
  double lastP95=-1,sumP95;
  int samples95;
  public double MeanP95=>samples95==0?-1:sumP95/samples95;
  public bool Fault,DeviceLost,InvalidFG;
  public bool DeviceHung;
  public string ShortArchive;
  public static string ArchiveEof(string line){
   const string prefix="JHX archive EOF [";
   int i=line.IndexOf(prefix,StringComparison.Ordinal);
   if(i<0)return null;
   i+=prefix.Length;
   int end=line.IndexOf("] offset=",i,StringComparison.Ordinal);
   if(end<=i||end-i>255)return null;
   var name=line.Substring(i,end-i);
   return name.EndsWith(".rpf",StringComparison.OrdinalIgnoreCase)&&name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())<0?name:null;
  }
  public static bool Hung(string line)=>line.Contains("DXGI_ERROR_DEVICE_HUNG")||
    (line.Contains("device removed:")&&line.IndexOf("0x887A0006",StringComparison.OrdinalIgnoreCase)>=0);
  public static bool Lost(string line)=>!line.StartsWith("[advisor]")&&
   (line.Contains("host GPU device removed")||line.Contains("DXGI_ERROR_DEVICE_REMOVED")||
    line.Contains("host GPU failure:")&&line.Contains("device removed:")||Hung(line));
  public void ReadLine(string line){
   if(line.IndexOf((char)27)>=0)line=Regex.Replace(line,@"\x1B\[[0-9;]*m","");
   if(line.Contains("JHX dynamic residency")){
    var a=Regex.Match(line,@"\bchanges=(\d+)");var b=Regex.Match(line,@"\bnear_buffers=(\d+)");
    if(a.Success&&long.TryParse(a.Groups[1].Value,out var changes))Changes=changes;
    if(b.Success&&long.TryParse(b.Groups[1].Value,out var near))Near=near;
   }
   if(line.Contains("times between presents")){
    var p=Regex.Match(line,@"95th percentile ([0-9.]+),");
    lastP95=p.Success&&double.TryParse(p.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var ms)?ms:-1;
   }
   if(line.Contains("own in use ")){
    var m=Regex.Match(line,@"own in use (\d+) MB of a budget of (\d+) MB");
    if(m.Success&&long.TryParse(m.Groups[1].Value,out var used)&&long.TryParse(m.Groups[2].Value,out var max)&&max>0){
     Reports++;if(used>max){Over++;PeakOver=Math.Max(PeakOver,used-max);}
    }
   }
   if(line.Contains("streamed loads were refused"))RefusalWindows++;
   // The engine logs its period totals and a separate one-off advisory.
   // Count the totals only. Warnings are per signature, not per draw.
   if(line.Contains("refusals of ")){
    var m=Regex.Match(line,@"streamed memory: (\d+) refusals of ");
    if(m.Success&&long.TryParse(m.Groups[1].Value,out var n))RefusedRequests+=Math.Min(n,long.MaxValue-RefusedRequests);
   }
   if(line.Contains("the title's streaming pause is over"))StreamingPauses++;
   if(line.Contains("JHX temporal history reset"))HistoryResets++;
   if(line.Contains("Bink movie width=3840 height=2160 frames=450 ")&&line.Contains("skip=true"))IntroSkipped=true;
   if(line.Contains("indirect execution: dropped")&&line.Contains("host pipeline unavailable")){
    DrawWarnings++;
    if(line.Contains("args=[[1,"))IndexedWarnings++;
    if(line.Contains("args=[[10,"))MeshWarnings++;
   }
   // The engine rounds per-frame averages. Do not turn these into drop counts.
   if(line.Contains("dropped per frame: ")){
    var m=Regex.Match(line,@"dropped per frame: (\d+) without a host pipeline \((\d+) being made\), (\d+) indirect executions");
    if(m.Success&&(m.Groups[1].Value!="0"||m.Groups[3].Value!="0")){
     DropIntervals++;
     if(m.Groups[2].Value!="0")CompilingIntervals++;
    }
   }
   if(line.Contains("host device: mesh shaders supported=")){
    if(line.Contains("supported=false"))MeshSupport=false;
    else if(line.Contains("supported=true"))MeshSupport=true;
   }
   if(line.Contains("swap chain: HDR10 (")&&line.Contains("active"))Hdr=true;
   if(line.Contains("HDR:")&&line.Contains("falling back to SDR")||line.Contains("swap chain: SetColorSpace1(HDR10) failed"))Hdr=false;
   if(line.Contains("Skodar: driver reported multiple frames for one present"))SkodarPresented=true;
   // An enabled multiplier is not proof of extra frames on screen.
   if(line.Contains("frame generation:")&&line.Contains("generated_each=")){
    var m=Regex.Match(line,@"(DLSS|FSR|MVFG|DittoSR|Skodar|Apex ANR) frame generation: .*?\bgenerated_each=([0-5])\b");
    if(m.Success)LastFG=m.Groups[2].Value=="0"?"off":m.Groups[1].Value+" "+(1+int.Parse(m.Groups[2].Value))+"×";
   }
   if(line.Contains("frame generation: off; the title")||line.Contains("Skodar frame generation: off"))LastFG="off";
   if(line.Contains("the host GPU has no mesh shaders")||line.Contains("unsupported compute mesh conversion"))MissingMesh=true;
   if(line.Contains("the host device has no D3D12 enhanced barriers"))MissingBarriers=true;
   if(line.Contains("host device: selected high-performance adapter"))MissingBarriers=false;
   if(line.Contains("JHX_PIPE ")){
    var m=Regex.Match(line,@"JHX_PIPE [01] \d+ (\d+)");
    if(m.Success&&long.TryParse(m.Groups[1].Value,out var count))Waiting=count;
   }
   if(line.Contains("every queued one is made"))Waiting=0;
   if(line.Contains("unhandled exception"))Fault=true;
   if(ShortArchive==null&&line.Contains("JHX archive EOF ["))ShortArchive=ArchiveEof(line);
   if(Lost(line)){DeviceLost=true;DeviceHung|=Hung(line);}
   if(line.Contains("JHX FG invalid inputs"))InvalidFG=true;
   if(line.Contains("draws/frame")){
    var m=Regex.Match(line,@"(\d+) draws/frame");
    if(m.Success&&int.TryParse(m.Groups[1].Value,out var count)&&count>=3000){BusyDraws++;if(lastP95>=0){sumP95+=lastP95;samples95++;}}
    lastP95=-1;
   }
  }
  public string Summary(bool english){
   var text=Reports==0?(english?"No VRAM readings":"VRAM ölçümü yok"):
     (english?"Over VRAM budget ":"VRAM bütçesi aşımı ")+Over+"/"+Reports;
   if(Partial)text=(english?"Partial log · ":"Kısmi günlük · ")+text;
   if(RefusedRequests>0)text+=(english?"\nBudget rejections incl. retries ":"\nBütçe reddi, tekrarlar dahil ")+RefusedRequests.ToString("N0");
   if(ShortArchive!=null)text+=(english?"\nUnexpected end of archive · ":"\nArşiv beklenenden erken bitti · ")+ShortArchive;
   if(StreamingPauses>0)text+=(english?"\nStreaming pauses ":"\nÇevre beklemesi ")+StreamingPauses;
   if(DrawWarnings>0){
    text+=(english?"\nDraw pipeline warnings ":"\nÇizim uyarısı ")+DrawWarnings;
    if(IndexedWarnings>0)text+=(english?" · Indexed ":" · İndeksli ")+IndexedWarnings;
    if(MeshWarnings>0)text+=" · Mesh "+MeshWarnings;
   }
   if(DropIntervals>0)text+=(english?"\nIntervals with reported drops ":"\nÇizim atlanan aralık ")+DropIntervals+(english?" · Compiling ":" · Derleme aktif ")+CompilingIntervals;
   if(IntroSkipped)text+=english?"\nIntro skip triggered":"\nİntro atlama tetiklendi";
   if(HistoryResets>0)text+=(english?"\nTemporal history resets ":"\nGörüntü geçmişi sıfırlama ")+HistoryResets;
   if(MeshSupport==false)text+=english?"\nGPU lacks mesh shader support or SM 6.6":"\nGPU için Mesh Shader veya SM 6.6 desteği eksik";
   if(Hdr.HasValue)text+=Hdr.Value?(english?"\nHDR10 active":"\nHDR10 etkin"):(english?"\nHDR10 unavailable, using SDR":"\nHDR10 kullanılamadı, SDR etkin");
   if(LastFG!=null)text+=(english?"\nLast FG mode logged · ":"\nKaydedilen son FG modu · ")+(LastFG=="off"?(english?"Off":"Kapalı"):LastFG);
   if(SkodarPresented)text+=english?"\nSkodar · driver reported multiple frames":"\nSkodar · sürücü birden fazla kare bildirdi";
   if(MissingMesh)text+=english?"\nMesh shader path unavailable":"\nMesh Shader çizimi desteklenmiyor";
   if(MissingBarriers)text+=english?"\nEnhanced barriers unavailable":"\nEnhanced Barriers desteği yok";
   if(RefusalWindows>0&&RefusedRequests==0)text+=(english?" · Streaming warnings ":" · Akış uyarısı ")+RefusalWindows;
   if(Waiting>0)text+=(english?" · Last shader queue ":" · Son shader kuyruğu ")+Waiting;
   if(InvalidFG)text+=english?"\nInvalid FG input, original frame shown":"\nGeçersiz kare üretimi verisi nedeniyle asıl kare gösterildi";
   if(DeviceHung)text+=english?" · GPU hung (0x887A0006)":" · GPU kilitlendi (0x887A0006)";else if(DeviceLost)text+=english?" · GPU device error":" · GPU aygıt hatası";
   if(Fault)text+=english?" · Unhandled exception":" · İşlenmeyen hata";
   if(BusyDraws==0)text+=english?" · No high-draw sample":" · Yoğun çizim örneği yok";
   if(PeakOver>0)text+=(english?" · Peak excess ":" · En yüksek aşım ")+PeakOver+" MB";
   if(samples95>0)text+=(english?"\nMean interval p95 ":"\nAralık p95 ortalaması ")+MeanP95.ToString("F1")+" ms";
   if(Changes>=0)text+=(english?"\nDynamic VRAM switches ":"\nDinamik VRAM geçişi ")+Changes+(english?" · Nearby texture buffers ":" · Yakın doku tamponu ")+Near;
   return text;
  }
 }
}
