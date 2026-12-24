using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class JHX {
 string modMessage="";
 void ApplyMenu(string stage,string tag){
  CheckModOwner();
  Directory.CreateDirectory(P("mods"));Local("backups");
  string backup=P(@"backups\Menyoo-"+Stamp);
  var files=new List<string>();
  if(stage!=null){
   foreach(string file in Directory.GetFiles(Path.Combine(stage,"menyooStuff"),"*",SearchOption.AllDirectories)){
    string key=file.Substring(stage.Length+1);
    if(File.Exists(P(@"mods\"+key))&&(key.EndsWith(".ini")||key.EndsWith("names.json")))continue;
    files.Add(key);
   }
   Write(Path.Combine(stage,"JHX-Menyoo.txt"),tag+"|"+Digest(Path.Combine(stage,"MenyooDX12.dll")));
   files.Add("JHX-Menyoo.txt");
  }
  files.Add("MenyooDX12.dll");
  var changed=new Stack<string>();
  try{
   foreach(string key in files){
    string rel=@"mods\"+key;Local(rel);
    var target=P(rel);var original=Path.Combine(backup,key);
    Directory.CreateDirectory(Path.GetDirectoryName(target));
    if(File.Exists(target)){Directory.CreateDirectory(Path.GetDirectoryName(original));File.Move(target,original);}
    changed.Push(key);
    if(stage!=null)File.Move(Path.Combine(stage,key),target);
   }
  }catch{
   foreach(string key in changed){
    string target=P(@"mods\"+key),original=Path.Combine(backup,key);
    if(stage!=null&&File.Exists(target))File.Move(target,Path.Combine(stage,key));
    if(File.Exists(original))File.Move(original,target);
   }
   throw;
  }
 }
 bool InstallMenu(MenuRelease release,Action<int> report){
  CheckModOwner();var a=Package(release);var info=ModInfo();
  if(info!=null&&File.Exists(P(menuDll))&&Version.Parse(info[0].Substring(1))>=Version.Parse(release.tag_name.Substring(1)))return false;
  string stage=P(".jhx-menu-"+Stamp);Directory.CreateDirectory(stage);
  try{
   string zip=Path.Combine(stage,"download.zip");
   using(var output=File.Open(zip,FileMode.CreateNew))Fetch(a.browser_download_url,output,a.size,report);
   StageMenu(zip,release,stage);
   ApplyMenu(stage,release.tag_name);return true;
  }finally{if(Directory.Exists(stage)){Tree(stage);Directory.Delete(stage,true);}}
 }
 async void ModAction(string action){
  if(busy||!IsEnabled)return;
  try{
   Idle();IsEnabled=false;status.Text=T("İşleniyor…","Working…");
   if(action=="remove"){
    await Task.Run(()=>ApplyMenu(null,null));modMessage=T("Menyoo kaldırıldı. Ayarlar korundu.","Menyoo removed. Settings preserved.");
   }else{
    var rel=await Task.Run(LatestMenu);Package(rel);
    if(action=="check")modMessage=T("Son kararlı sürüm  ·  ","Latest stable release  ·  ")+rel.tag_name;
    else{
     IProgress<int> progress=new Progress<int>(pct=>{if(!IsEnabled)status.Text="Menyoo   /   "+pct+"%";});
     bool changed=await Task.Run(()=>InstallMenu(rel,progress.Report));
     modMessage=changed?T("Kurulum tamamlandı. Oyunda F7’ye bas.","Installed. Press F7 in game."):T("Menyoo zaten güncel.","Menyoo is up to date.");
    }
   }
  }catch(Exception e){modMessage=T("İşlem tamamlanamadı.","Action failed.");IsEnabled=true;Error(e);}
  finally{IsEnabled=true;Draw();}
 }
 void ModsPage(){
  var info=ModInfo();bool installed=File.Exists(P(menuDll));
  Section(T("MOD YÖNETİMİ","MOD MANAGER"));
  HomesteadCard();
  NeuralCard();
  var badge=Txt(installed?(info==null?T("Elle kuruldu","Manual install"):info[0]):T("Kurulu değil","Not installed"),14,installed?mint:sub,true);
  var title=Row(Txt("Menyoo DX12",23,ink,true),badge);
  var desc=Txt(T("Tek oyunculu mod menüsü   /   Windows x64","Single-player trainer   /   Windows x64"),14,sub);
  desc.Margin=M(0,5,0,19);
  var buttons=Line(Btn(installed?T("Güncelle","Update"):T("İndir ve kur","Download & install"),()=>ModAction("install"),violet,bg),Btn(T("Sürümü kontrol et","Check version"),()=>ModAction("check")));
  if(installed)buttons.Children.Add(Btn(T("Kaldır","Uninstall"),()=>ModAction("remove"),"#412936","#FFBAD0"));
  Add(Box(Stack(title,desc,buttons),card,20));
  if(modMessage!="")Note(modMessage);
  Add(Box(Row(Txt(T("Menüyü aç / kapat","Toggle menu")),Txt("F7    ·    RB / R1 + ↓",14,mint,true))));
  Note(T("Kur ve Güncelle, GitHub’daki son kararlı Trainer paketini indirip SHA-256 değerini kontrol eder. Kaldır, mod dosyasını yedeklere taşır ve ayarlarını saklar. İşlemler için oyunu kapat.","Install and Update download the latest stable Trainer from GitHub and verify its SHA-256. Uninstall moves the mod to backups and keeps your settings. Close the game first."));
  Add(Line(Btn(T("Mod klasörü","Mods folder"),()=>Open("mods")),Btn(T("Sürüm notları","Release notes"),()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/joeplenty/menyoo-dx12/releases"){UseShellExecute=true}))));
 }
}
