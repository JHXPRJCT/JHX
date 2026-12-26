#if TEST
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class JHX {
 void TestOnline(List<string> report){
  void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
  void Reject(Action fn){try{fn();}catch(IOException){return;}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new Exception("invalid input accepted");}
  string archive=Environment.GetEnvironmentVariable("JHX_TEST_PACKAGE");
  string engine=Environment.GetEnvironmentVariable("JHX_TEST_BINARY");
  string directory=Environment.GetEnvironmentVariable("JHX_TEST_DIRECTORY");
  Reject(()=>RequireSaveSupport("LARP_JHX_ONLINE"));
  File.Copy(engine,P(@"bin\JHX.exe"),true);
  Reject(()=>InstallOnline(P("game-dir.txt")));
  if(!string.IsNullOrEmpty(archive))InstallOnline(archive);
  CheckOnlineClient();
  var sums=ClientHash+"  sixm.dll\n"+HostHash+"  sixm_host.dll\n";VerifyOnlinePair(OnlineMods,sums);
  Reject(()=>VerifyOnlinePair(OnlineMods,sums+sums));Reject(()=>VerifyOnlinePair(OnlineMods,sums.Replace(ClientHash,HostHash)));
  var host=P(OnlineMods+@"\sixm_host.dll");
  File.AppendAllText(host,"!");Reject(()=>VerifyOnlinePair(OnlineMods));
  using(var f=File.OpenWrite(host))f.SetLength(f.Length-1);
  VerifyOnlinePair(OnlineMods);
  report.Add("Verified archive, DLL pair, corrupt host and old engine rejection.");
  var rows=directory==null?ReadDirectory():ParseDirectory(File.ReadAllText(directory));
  Check(rows.Length>0,"directory empty");
  string pin=new string('a',64);
  var row=new PublicServer{name="Trial (FREE ROAM)",fingerprint=pin,version=11,max_players=12,join="play.example.org:30120"};
  Check(row.Valid()&&row.Mode=="free","free");
  row.name="Trial (story mode)";Check(row.Mode=="story","story");
  row.name="Trial";Check(row.Mode=="any","any");
  foreach(string bad in new[]{"127.0.0.1:42","a.b:55\njoin","test.org:65536","1.2.3.4:0","test.org:20 cmd","10.0.0.1:12","a.b:2/path"}){
   row.join=bad;Check(!row.Valid(),"unsafe join");
  }
  row.join="play.example.org:30120";row.version=10;Check(!row.Valid(),"protocol");
  row.version=11;row.fingerprint="fake";Check(!row.Valid(),"pin");
  row.fingerprint=pin;row.name="Trial (free roam)";
  Environment.SetEnvironmentVariable("SIXM_LAUNCH_JOIN","1");
  Environment.SetEnvironmentVariable("LARP_JHX_ONLINE","1");
  var cold=Plan(true);Reject(()=>PrepareOnline(row,cold));
  activeSaves=P("online-test-saves");Directory.CreateDirectory(P(Saves));
  var testSave=P(Saves+@"\test");Write(testSave,"story");
  foreach(var n in new[]{"","AB","Player","UNNAMED","a  b","özz","ab-","_Hi","abcdefghijklmno00","ab\nc"})Reject(()=>StorePlayerName(n));
  StorePlayerName("JHX One_1");Reject(()=>StorePlayerName("ab"));Check(LastPlayerName()=="JHX One_1","name overwritten");
  StorePlayerName("Test-Pilot");Check(LastPlayerName()=="Test-Pilot","name update");
  report.Add("Name validation, persistence and updates OK.");
  var start=Plan();var cache=start.EnvironmentVariables["LARP_CACHE_DIR"];
  string originalIni=Digest(P(ini));PrepareOnline(row,start);ApplyIni(false,@"online\"+ini);
  Check(Digest(P(ini))==originalIni,"story settings changed");
  var env=start.EnvironmentVariables;
  Check(Read(Path.Combine(env["LOCALAPPDATA"],@"larp\mods-data\sixm\name.txt"))=="Test-Pilot","online identity");
  Check(env["SIXM_LAUNCH_JOIN"]=="1"&&env["LARP_JHX_ONLINE"]=="1"&&env["LARP_CACHE_DIR"]==cache,"online vars");
  Check(env["LARP_JHX_SAVE_DIR"]==P(OnlineStore)&&env["LARP_DATA_DIR"]==P(@"online\data"),"separate saves");
  Check(File.ReadAllText(Path.Combine(env["LOCALAPPDATA"],@"larp\mods-data\sixm\launch-join.txt"))==row.join+" "+pin+" free","join file");
  string clone=P(OnlineStore+@"\test");Check(Read(clone)=="story","first copy");Write(clone,"online");
  PrepareOnline(row,Plan());Check(Read(clone)=="online"&&Read(testSave)=="story","save isolation");
  File.Delete(P(JoinFile));CheckOnlineResult();
  foreach(var plan in new[]{cold,Plan(),Plan(true)}){
   var e=plan.EnvironmentVariables;
   Check(e["SIXM_LAUNCH_JOIN"]==null&&e["LARP_JHX_ONLINE"]==null&&e["SIXM_CLIENT_DLL"]==null&&e["LARP_DATA_DIR"]==P("data"),"offline isolation");
  }
  report.Add("One-shot request, modes, pins, protocol, endpoints, isolated story saves, shared shader cache and preload OK.");
  activeSaves=null;directoryRows=rows;lastDirectory=DateTime.UtcNow;
  page=16;en=false;Draw();nameEditor.Text="Pilot-TR";var originalField=nameEditor;
  refreshDirectoryView();Check(nameEditor==originalField,"refresh focus");Pump(550);
  Check(LastPlayerName()=="Pilot-TR"&&!pendingWrite.IsEnabled,"name autosave");
  nameEditor.Text="_";FlushChanges();Check(LastPlayerName()=="Pilot-TR","reject invalid draft");
  nameEditor.Text="JHX One";FlushChanges();
  directoryRows=new[]{row};refreshDirectoryView();serverChoice=null;PlayOnline();
  Check(testLaunchCount==0,"no fallback to story");
  serverChoice=row.Choice;row.max_players=1;row.players=new[]{"full"};PlayOnline();
  Check(testLaunchCount==0,"full server");row.players=null;refreshDirectoryView();
  serverSearch.Text="no-such-server";Check(SelectedServer()==null,"filter clears hidden server");
  serverSearch.Clear();serverChoice=row.Choice;play.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
  Check(testLaunchCount==1&&testLaunchServer==row,"direct Online session");
  Check(page==16&&nameEditor.Text=="JHX One"&&SelectedServer()==row,"online selection");
  report.Add("Online name, refresh, filter, full/empty server, direct launch with selected server OK");
  serverChoice=null;directoryRows=rows;
  foreach(bool english in new[]{false,true}){
   en=english;page=16;Draw();searchBox.Text="online";Check(matches.Children.Count>0,"search");CloseLayers();
   foreach(int w in new[]{880,1080,1672,1920,3840}){
    var ui=(FrameworkElement)Content;
    int h=w==880?580:(int)Math.Round(w*9/16d);var size=new Size(w,h);ui.Measure(size);ui.Arrange(new Rect(size));ui.UpdateLayout();
    var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
    bmp.Render(ui);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
    using(var file=File.Create(P((en?"en":"tr")+w+".png")))png.Save(file);
   }
   page=0;Draw();
   if(!english){
    var home=(FrameworkElement)Content;var size=new Size(880,700);home.Measure(size);home.Arrange(new Rect(size));home.UpdateLayout();
    var bmp=new RenderTargetBitmap(880,700,96,96,PixelFormats.Pbgra32);bmp.Render(home);
    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(P("home.png")))png.Save(f);
   }
  }
  report.Add("TR/EN, sidebar search and layout, "+rows.Length+" servers / "+rows.Sum(s=>s.Count)+" players. No game or mod code executed.");
 }
}
#endif
