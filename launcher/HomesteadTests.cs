#if TEST
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using IOPath=System.IO.Path;
partial class JHX {
 void TestHomestead(List<string> report){
  void Check(bool ok,string m){if(!ok)throw new Exception(m);}
  void Reject(Action action,string m){
   try{action();}catch(InvalidDataException){return;}catch(IOException){return;}
   throw new Exception(m);
  }
  Check(File.Exists(P(@"test-game\game_scarlett_master.exe"))&&new FileInfo(P(@"bin\JHX.exe")).Length==0&&
        !Directory.Exists(HsMod(HsDir))&&!File.Exists(HsMod(HsDll))&&activeSaves==null,"fresh test folder only");
  foreach(string invalid in new[]{"../bad","Homestead/../save.tsv","Homestead/sub//x.tsv","Homestead/COn.txt","Homestead/also.dll",
     "Homestead/file:stream.txt","Homestead/file.txt.","Homestead/sub\\part.png","another.dll","C:/tmp.png"})
    Check(!HsPath(invalid),"unsafe file "+invalid);
  void Render(){
   foreach(var lang in new[]{true,false}){
    page=12;en=lang;Draw();
    Check(catalogGrid.Children.OfType<FrameworkElement>().Any(x=>x.Tag as string=="Homestead"),"mod card");
   }
  }
  Render();
  var release=Lookup<MenuRelease>(HsApi);
  var pkg=HsAsset(release);HsAsset(release,true);
  Check(!pkg.name.Contains("pengvin"),"Windows only");
  var original=pkg.browser_download_url;pkg.browser_download_url="https://example.org/a";
  Reject(()=>HsAsset(release),"untrusted URL");pkg.browser_download_url=original;
  release.prerelease=true;Reject(()=>HsAsset(release),"prerelease");release.prerelease=false;
  Reject(()=>HsChecksum(release,new string('0',64)+"  linux.zip"),"wrong hash row");
  string stage=P("sample");Directory.CreateDirectory(stage);
  string bad=P("broken.zip");Write(bad,"wrong");Reject(()=>HsStage(bad,stage,release,new string('0',64)),"bad download");
  Directory.CreateDirectory(P("mods"));Write(HsMod(HsDll),"manual");
  Reject(()=>HsRemove(),"manual removal");Check(Read(HsMod(HsDll))=="manual","manual file");File.Move(HsMod(HsDll),P("manual.sample"));
  report.Add("TR/EN card, Windows asset, path, host, release, checksum and manual install guards OK");
  activeSaves=P("custom-save");Directory.CreateDirectory(activeSaves);
  Write(P(Saves+@"\manifest"),"save");Write(P(@"data\homestead-owned.tsv"),"home");Write(P(@"mods\other.txt"),"other");
  Directory.CreateDirectory(HsMod(HsDir));
  Write(HsMod(HsDll),"old");Write(HsMod("Homestead/pause-key.txt"),"MOUSE3");
  var keys=new[]{HsDll,"Homestead/natives.tsv","Homestead/listings.tsv","Homestead/CREDITS.md","Homestead/THIRD-PARTY.txt"};
  var entries=new List<string>{"Homestead 0.0.1 | fixture"};
  foreach(var k in keys){Write(HsMod(k),"old");entries.Add(Digest(HsMod(k))+"  3  "+k);}
  Write(HsMod(HsManifest),String.Join("\n",entries));
  Write(HsMod(HsOwner),"v0.0.1|"+Digest(HsMod(HsDll))+"|"+Digest(HsMod(HsManifest)));
  Reject(()=>HsApply(stage,"v0.0.1",false),"broken stage");
  Check(HsInfo()[0]=="v0.0.1"&&Read(HsMod(HsDll))=="old"&&Read(HsMod("Homestead/pause-key.txt"))=="MOUSE3","rollback");
  int percent=0;Check(HsInstall(release,x=>percent=x)&&percent==100,"upgrade");
  Check(HsInfo()[0]==release.tag_name&&Read(HsMod("Homestead/pause-key.txt"))=="MOUSE3","upgrade settings");
  Check(!HsInstall(release,null),"already current");Render();
  report.Add("Live official Windows "+release.tag_name+" download, SHA-256, full manifest, update, no-op and rollback OK");
  HsRemove();
  Check(!File.Exists(HsMod(HsDll))&&!File.Exists(HsMod(HsManifest))&&HsInfo()==null,"uninstall");
  Check(Read(HsMod("Homestead/pause-key.txt"))=="MOUSE3"&&Read(P(@"mods\other.txt"))=="other"&&
        Read(P(@"data\homestead-owned.tsv"))=="home"&&Read(P(Saves+@"\manifest"))=="save","preservation");
  var backups=Directory.GetFiles(P("backups"),"records.zip",SearchOption.AllDirectories);
  Check(backups.Length>=2,"backup count");
  foreach(var backup in backups)using(var zip=ZipFile.OpenRead(backup)){
   Check(zip.GetEntry("data/homestead-owned.tsv")!=null&&zip.GetEntry("saves/manifest")!=null,"save backup");
  }
  activeSaves=null;Render();
  Check(HsInstall(release,null)&&HsInfo()[0]==release.tag_name,"install after uninstall");
  Check(Plan(true).EnvironmentVariables["LARP_NO_MODS"]=="1"&&Plan().EnvironmentVariables["LARP_NO_MODS"]!="1","preload isolation");
  HsRemove();Check(!File.Exists(HsMod(HsDll))&&Read(HsMod("Homestead/pause-key.txt"))=="MOUSE3","reinstall settings");
  report.Add("Install after removal, retained files and shader preload isolation OK");
  report.Add("Uninstall, custom saves, home records, settings, backups and unrelated mods OK. No game or mod code executed.");
 }
}
#endif
