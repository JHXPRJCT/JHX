#if TEST
using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading.Tasks;
partial class JHX {
 static void Pump(int ms){
  var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
  timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
 }
 void BenchUI(){
  ShowInTaskbar=false;ShowActivated=false;WindowStartupLocation=WindowStartupLocation.Manual;Left=-14000;Top=-12000;
  Width=1280;Height=720;page=0;Draw();Show();Pump(1700);
  using(var proc=Process.GetCurrentProcess()){
   foreach(string phase in new[]{"idle","minimized"}){
    if(phase=="minimized"){WindowState=WindowState.Minimized;Pump(800);}
    GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();proc.Refresh();
    File.WriteAllText(P("phase"),phase);
    var watch=Stopwatch.StartNew();var start=proc.TotalProcessorTime;
    Pump(6000);proc.Refresh();
    File.AppendAllText(P("bench.txt"),phase+" cpuMS="+(proc.TotalProcessorTime-start).TotalMilliseconds+" elapsedMS="+watch.ElapsedMilliseconds+" privateMiB="+(proc.PrivateMemorySize64/1048576.0).ToString("F1")+" wsMiB="+(proc.WorkingSet64/1048576.0).ToString("F1")+"\n");
   }
  }
  Hide();File.WriteAllText(P("passed.txt"),File.ReadAllText(P("bench.txt")));
 }
}
#endif
