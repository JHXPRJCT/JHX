using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shell;
using System.IO;
using System.Collections.Generic;
partial class JHX {
 sealed class Counters{
  public long finished,waiting,compiled,loaded,baseC,baseL,used,limit,shared,missing,unwritten=-1;
  public bool hold,input,complete,pressure;
  int excess;
  public long New=>input?Math.Max(0,compiled-baseC):0;
  public long Reload=>input?Math.Max(0,loaded-baseL):0;
  static long ReadField(string line,string key,long fallback){
   var m=Regex.Match(line,@"\b"+key+@"=(\d+)");
   return m.Success&&long.TryParse(m.Groups[1].Value,out var n)?n:fallback;
  }
  public void Feed(string line){
   line=Regex.Replace(line,@"\x1B\[[0-9;]*m","");
   var m=Regex.Match(line,@"JHX_PIPE ([01]) (\d+) (\d+) (\d+) (\d+)");
   if(m.Success){
    hold=m.Groups[1].Value=="1";finished=long.Parse(m.Groups[2].Value);waiting=long.Parse(m.Groups[3].Value);
    compiled=long.Parse(m.Groups[4].Value);loaded=long.Parse(m.Groups[5].Value);
   }
   if(line.Contains("every queued one is made")&&!input){
    compiled=baseC=ReadField(line,"created_without_blob",compiled);loaded=baseL=ReadField(line,"loaded_with_blob",loaded);
    input=true;waiting=0;
   }
   if(line.Contains("without_a_stored_shader="))missing=ReadField(line,"without_a_stored_shader",0);
   if(line.Contains("preload done, leaving")){complete=true;unwritten=ReadField(line,"blobs_not_written",-1);}
   m=Regex.Match(line,@"own in use (\d+) MB of a budget of (\d+) MB, .*?in use (\d+) MB");
   if(m.Success){
    used=long.Parse(m.Groups[1].Value);limit=long.Parse(m.Groups[2].Value);shared=long.Parse(m.Groups[3].Value);
    excess=limit>0&&used>limit?excess+1:0;
    if(excess>=3)pressure=true;
   }
  }
 }
 Counters stats=new Counters();
 int rounds=1,pass,warmed;bool warming,stopAfter,cleaning,failed;
 ProgressBar progress;TextBlock info,detail,notice,memInfo;string cacheText="…";
 bool HaveList=>File.Exists(P(pipes+@"\created-pipelines.bin"))&&new FileInfo(P(pipes+@"\created-pipelines.bin")).Length>8;
 string CountFile=>P(@"cache\jhx-prepared.txt");
 void ReadWarm(){warmed=0;if(HaveList)int.TryParse(Read(CountFile),out warmed);}
 string StatsText()=>String.Format(T("Derlenen {0:N0}    ·    Önbellekten {1:N0}    ·    Sırada {2:N0}","Compiled {0:N0}    ·    Cached {1:N0}    ·    Queued {2:N0}"),stats.compiled,stats.loaded,stats.waiting);
 string Late()=>String.Format(T("Açılış sonrası  ·  {0:N0} yeni derleme, {1:N0} önbellekten yükleme","After startup  ·  {0:N0} new, {1:N0} loaded from cache"),stats.New,stats.Reload);
 string Message(){
   if(cleaning)return T("Önbellek temizleniyor…","Clearing cache…");
   if(failed)return T("İşlem tamamlanamadı. Günlüğü kontrol et.","Incomplete. Check the log.");
   if(warming)return T("Hazırlık turu ","Warm-up pass ")+pass+" / "+rounds+(stats.input?T("   ·   Diske yazılıyor","   ·   Saving to disk"):"");
   if(stats.complete)return stats.unwritten!=0||stats.missing>0?T("Kısmi hazırlık","Partially prepared"):stats.loaded+stats.compiled>0?T("Hazırlık tamamlandı","Warm-up complete"):T("Hazırlanacak kayıt yok","No cached entries to prepare");
   if(busy)return stats.input?T("Oyun çalışıyor","Game running"):T("Oyun açılıyor…","Starting…");
   return stats.input?T("Oturum sona erdi","Session ended"):T("Shader hazırlığı","Shader warm-up");
 }
 void RefreshStats(){
   bool late=!warming&&!stats.complete&&stats.input&&(stats.New+stats.Reload>0);
   string msg=Message();
   if(warming||stats.input||failed||cleaning){
    status.Text=stats.pressure?T("VRAM bütçesi aşıldı · Shader","VRAM over budget · Shaders"):late?Late():msg;
    status.Foreground=C(late||stats.pressure?"#FFCE85":mint);
    Title=late?DisplayName+"   /   "+Late():DisplayName;
   }
   if(page!=8||progress==null)return;
   info.Text=msg;detail.Text=StatsText();
   memInfo.Text=stats.limit>0?MemoryLine()+(stats.pressure?T("   ·   Bütçe aşıldı","   ·   Over budget"):""):T("Bellek ölçümü oyun sırasında görünür.","Memory readings appear during play.");
   notice.Text=late?Late():stats.complete?String.Format(T("Eksik shader {0}   ·   Yazılamayan {1}","Missing shaders {0}   ·   Not written {1}"),stats.missing,stats.unwritten):T("Ön hazırlık yeni bölgelerdeki tüm derlemeleri önleyemez.","New areas may still need additional compilation.");
   long total=stats.finished+stats.waiting;
   progress.IsIndeterminate=busy&&!stats.input&&total==0;
   progress.Value=stats.complete&&stats.unwritten==0&&total>0?100:total>0?Math.Min(100,100.0*stats.finished/total):0;
 }
 void Observe(string line){
  if(line.Contains("JHX_WINDOW_READY")){
   Dispatcher.BeginInvoke(new Action(ReleaseGameWindow));
   return;
  }
  if(line.Contains("JHX_GAME_HWND ")){
   var match=Regex.Match(line,@"JHX_GAME_HWND (\d+)");
   if(match.Success&&long.TryParse(match.Groups[1].Value,out long handle))
    Dispatcher.BeginInvoke(new Action(()=>{GameWindowReady(new IntPtr(handle));}));
   return;
  }
  if(!(line.Contains("JHX_PIPE ")||line.Contains("every queued one is made")||line.Contains("preload done, leaving")||line.Contains("without_a_stored_shader")||line.Contains("own in use")))return;
  Dispatcher.BeginInvoke(new Action(()=>{
   bool before=stats.pressure;stats.Feed(line);
   if(stats.pressure&&!before&&!warming)Guard(MarkPressure);
   if(warming||launchStage==3&&!stats.input||vice!=null)PipelineUI(line);
   if(launchStage!=3)RefreshStats();
  }));
 }
 static long Bytes(string root){
  if(!Directory.Exists(root))return 0;
  Plain(root);long size=0;
  foreach(var f in new DirectoryInfo(root).EnumerateFiles())size+=f.Length;
  foreach(var sub in Directory.EnumerateDirectories(root))size+=Bytes(sub);
  return size;
 }
 async void SizeAsync(TextBlock label){
  try{long bytes=await Task.Run(()=>Bytes(P(@"cache\shaders"))+Bytes(P(pipes)));
   _ = Dispatcher.BeginInvoke(new Action(()=>{cacheText=(bytes/1048576.0).ToString("N0")+" MiB";label.Text=cacheText;}));
  }catch{_ = Dispatcher.BeginInvoke(new Action(()=>label.Text="—"));}
 }
 static void RebuildOnly(){
  Local(pipes);string dir=P(pipes);
  if(Directory.Exists(dir))foreach(string b in Directory.GetDirectories(dir,"blobs*")){
   string name=Path.GetFileName(b);
   if(!name.StartsWith("blobs-windows-v1-",StringComparison.Ordinal))continue;
   Tree(b);Directory.Delete(b,true);
  }
  // Keep translated shader inputs for the pipeline rebuild.
 }
 void OpenWarmMap(){
  if(rounds>1)OpenMap(()=>stopAfter=true);else OpenMap();
 }
 ProcessStartInfo WarmPass(int n){
  pass=n;stats=new Counters();RefreshStats();
  if(pass==rounds)vice.HideOption();
  if(pass>1)vice.Indeterminate();
  return MapPlan(true);
 }
 async void Warm(bool reset){
  if(busy)return;
  if(!HasGame){Guard(Browse);return;}
  try{
   Idle();CheckLocations(true);if(!Ready)throw new IOException(T("Kurulumu kontrol et.","Check setup."));
   if(reset&&!Ask(T("JHX’in yerel pipeline önbelleği silinip yeniden hazırlansın mı? Öğrenilen liste korunur.","Clear and rebuild JHX pipeline cache? The learned list is kept.")))return;
   Save();ApplyIni(true);Directory.CreateDirectory(P("logs"));Directory.CreateDirectory(P(pipes));
   busy=warming=true;stopAfter=failed=false;pass=1;stats=new Counters();cleaning=reset;Draw();
   OpenWarmMap();
   await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
   if(reset){Write(CountFile,"0");warmed=0;await Task.Run(RebuildOnly);cleaning=false;}
   for(int n=1;n<=rounds;n++){
    var plan=WarmPass(n);
    log=P(@"logs\warm-"+Stamp+"-"+pass+".log");string path=log;
    await Task.Run(()=>Run(plan,path,Observe));
    if(!stats.complete||stats.unwritten!=0)throw new IOException(T("Hazırlık doğrulanamadı. Günlük: ","Warm-up not confirmed. Log: ")+path);
    if(stats.loaded+stats.compiled==0)break;
    if(HaveList&&stats.missing==0)Write(CountFile,(++warmed).ToString());
    if(stopAfter||stats.missing!=0)break;
   }
   CloseMap(stats.complete&&stats.unwritten==0&&stats.missing==0);
  }catch(Exception e){CloseMap(false);failed=true;Error(e);}
  finally{busy=warming=cleaning=false;ReadWarm();page=8;Draw();}
 }
 void ShaderPage(){
  var size=Txt(cacheText,14,mint,true);
  Add(Row(Txt(T("Önbellek   ·   Tam hazırlık sayısı  ","Cache   ·   Completed passes  ")+warmed,14,sub,true),size));
  if(!busy)SizeAsync(size);
  info=Txt("",17,ink,true);detail=Txt("",13,sub);notice=Txt("",13,"#FFCF94");memInfo=Txt("",13,mint);
  progress=new ProgressBar{Height=7,Margin=M(0,14,0,13),Maximum=100,BorderThickness=new Thickness(0),Background=C("#353446"),Foreground=C(violet)};
  notice.Margin=M(0,10,0,7);
  Add(Box(Stack(info,progress,detail,notice,memInfo)));
  var passes=Select(new[]{"1","2","3"},rounds-1,i=>rounds=i+1);passes.Width=120;passes.IsEnabled=!busy;
  Add(Box(Row(Txt(T("Hazırlık turu","Warm-up passes")),passes),card,11));
  Field("PRELOAD_THREADS",T("İşlemci yükü","CPU load"),"low|medium|high").IsEnabled=!busy;
  if(!busy){
   Add(Line(Btn(HasGame?T("Shaderları hazırla","Prepare shaders"):T("Oyun seç","Select game"),()=>Warm(false),violet,bg),Btn(T("Temizle ve hazırla","Clear and rebuild"),()=>Warm(true)),Btn(T("Günlükler","Logs"),()=>Open("logs"))));
  }else if(warming&&!stopAfter&&pass<rounds)Add(Btn(T("Bu turdan sonra dur","Stop after this pass"),()=>{stopAfter=true;Draw();}));
  Note(HaveList?T("Önceki oturumların listesi bulundu. Çubuk o anda bilinen kuyruğu gösterir. Tek tur genelde yeterlidir.","Previous pipeline list found. Progress covers the current queue. One pass usually suffices."):T("Önceki liste yok. İlk çalıştırma sınırlı olabilir. Oyunda farklı bölgeleri gezip normal çıkış yaptıktan sonra tekrar hazırla.","No previous list. The first pass can be limited. Explore in game, exit normally, then prepare again."));
  if(!busy&&File.Exists(P(PackFile)))Add(Btn(T("JHX.pack klasörünü aç","Open JHX.pack folder"),()=>Open(".")));
  if(!busy)Add(Btn(T("Shader ZIP aktarımı","Shader ZIP transfer"),()=>{page=7;Draw();}));
  RefreshStats();
 }
}
