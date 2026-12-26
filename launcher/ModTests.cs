#if TEST
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using IO=System.IO.Path;
partial class JHX {
 void TestCatalog(List<string> report){
  void Check(bool success,string label){if(!success)throw new Exception(label);}
  void Reject(Action fn){try{fn();}catch(IOException){return;}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new Exception("accepted bad input");}
  void Snap(string name,int width){
   var ui=(FrameworkElement)Content;
   var size=new Size(width,760);ui.Measure(size);ui.Arrange(new Rect(size));ui.UpdateLayout();
   var bmp=new RenderTargetBitmap(width,760,96,96,PixelFormats.Pbgra32);
   bmp.Render(ui);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
   using(var f=File.Create(P(name+".png")))png.Save(f);
  }
  Check(new FileInfo(P(@"bin\JHX.exe")).Length==0&&!Directory.Exists(P(StoryFolder)),"test only");
  page=12;
  Check(typeof(JHX).Assembly.GetManifestResourceNames().Count(x=>x.StartsWith("mod-")&&x.EndsWith(".jpg"))==30,"covers");
  foreach(bool lang in new[]{false,true}){
   en=lang;modCategory=0;Draw();Check(catalogGrid.Children.Count==29,"visible cards "+catalogGrid.Children.Count);Snap("catalog-"+en,lang?880:1080);
   for(int i=1;i<=7;i++){modCategory=i;Draw();Check(catalogGrid.Children.Count>=1,"category "+i);}
   modCategory=9;Draw();Check(catalogGrid.Children.Count==6,"six trainers");
   foreach(var query in new[]{"Menyoo DX12","WorldSmith Trainer VI","Kerosene","drone"}){searchBox.Text=query;Check(matches.Children.Count>0,query);searchBox.Text="";CloseLayers();}Snap("trainers-"+en,1000);
   onlyInstalled=true;Draw();Check(catalogGrid.Children.Count==0,"installed filter");onlyInstalled=false;
  }
  var index=ModIndex.Value;
  Check(index.Length==528&&index.Select(x=>x.id).Distinct().Count()==528,"all community listings");
  Check(index.Select(x=>x.cat).Distinct().Count()==18&&index.Count(x=>x.cat==1)==24,"community groups");
  Check(index.Count(x=>x.key!="")==25&&index.Count(x=>x.hint==""&&x.key=="")==61,"known dependencies");
  using(var photos=PhotoArchive()){
   Check(photos.Entries.Count==index.Length,"community cover count");
   foreach(var m in index){
    var bitmap=ReadPhoto(photos,m.id,720);
    Check(bitmap.PixelWidth==720&&bitmap.PixelHeight==405&&bitmap.IsFrozen,"preview "+m.id);
   }
  }
  report.Add("All 528 embedded covers decoded successfully at 720x405.");
  var sample=index.Single(x=>x.id==8548);
  Check(sample.Download("href=\""+sample.Url+"telechargement/9672/#actuelle\"")==sample.Url+"telechargement/9672/","current package");
  Check(sample.Download("href=\"https://example.com/telechargement/123/\"")==sample.Url&&sample.Download("href=\""+sample.Url+"telechargement/123/../../x\"")==sample.Url,"reject other links");
  modCategory=0;Draw();foreach(var m in index.Where(m=>m.key!=""))Check(catalogGrid.Children.OfType<FrameworkElement>().Any(x=>(string)x.Tag==m.key||(m.key=="voices"&&(string)x.Tag=="voicesAlt")),"mapping "+m.id);
  foreach(bool lang in new[]{false,true}){
   en=lang;browsingMods=true;browseOffset=browseCat=0;browseQuery="";Draw();
   Check(browseList.Children.Count==BrowsePageSize,"lazy page");Snap("community-"+en,lang?880:1080);
   Check(browseList.Columns==(en?2:3),"responsive grid");
   if(!en){Snap("wide",1900);Check(browseList.Columns==4,"wide grid");}
   browseInput.Text="Kerosene";Check(browseList.Children.Count>0,"component search");Snap("requirements-"+en,880);
   browseInput.Text="LeonidaFPV";Check(browseList.Children.Count==1,"FPV listing");
   browseInput.Text="";browseCat=1;Draw();Snap("community-trainers-"+en,1080);
   Check(browseList.Children.Count==BrowsePageSize,"trainer page");
   browseOffset=3;Draw();Check(browseOffset==1,"last page");
   Jump(12,0,"kerosene");Check(!browsingMods&&catalogGrid.Children.Count==29,"managed link");
  }
  en=false;
  if(Environment.GetEnvironmentVariable("JHX_SITE_TEST")=="1"){
   var link=ResolveCommunity(sample);Check(link.StartsWith(sample.Url+"telechargement/"),"live current download");
   report.Add("Live site release lookup "+link);
  }
  report.Add("528 listings, 18 categories, 24 trainer listings, 25 JHX mappings, paging, dependency search and download link checks passed.");
  modCategory=0;en=false;
  Directory.CreateDirectory(P(Saves));Write(P(Saves+@"\manifest"),"save");
  Directory.CreateDirectory(P("mods"));Write(P(@"mods\Gloves.dll"),"manual");
  Reject(()=>InstallExtra(ExtraBy("glove"),null));Check(Read(P(@"mods\Gloves.dll"))=="manual","manual file");File.Move(P(@"mods\Gloves.dll"),P("manual.sample"));
  report.Add("TR/EN cards, categories, installed filter, manual ownership guard passed.");
  var mods=ExtraCatalog.Value.Values.ToArray();
  var local=Environment.GetEnvironmentVariable("JHX_CATALOG_FIXTURE");
  foreach(var e in mods){
   if(local!=null){
    string file=IO.Combine(local,e.id);
    string folder=P(@"packages\"+e.id+@"\"+e.tag);Directory.CreateDirectory(folder);
    File.Copy(file,IO.Combine(folder,IO.GetFileName(new Uri(e.url).LocalPath)));
   }
   if(e.mode=="setup")ExtraArchive(e,null);
  }
  InstallExtra(ExtraBy("taxi"),null);
  Check(StoryModsEnabled()&&ExtraBy("core").Managed,"dependency");
  Reject(()=>ApplyExtra(ExtraBy("core"),null,true));
  foreach(var e in mods.Where(m=>m.mode!="setup")){
   InstallExtra(e,null);VerifyExtra(e);InstallExtra(e,null);
   Check(e.version==e.tag,"installed "+e.id);
   File.AppendAllText(P("catalog.log"),e.id+" "+e.version+" "+e.files.Count+"\n");
  }
  Check(File.Exists(P(@"mods\LeonidaFPV.dll"))&&File.Exists(P(@"mods\LeonidaFPV\mods\leonida_fpv.dll"))&&File.Exists(P(@"story-runtime\plugins\Kerosene.asi"))&&Read(P(@"story-runtime\ViceHook.ini")).Contains("reload_key=145")&&Read(P(@"story-runtime\vise.ini")).Contains("enable_overlay = true"),"drone and Kerosene files");
  Check(File.Exists(P(@"story-runtime\plugins\fight_club.dll"))&&File.Exists(P(@"story-runtime\plugins\trainer.asi"))&&File.Exists(P(@"story-runtime\plugins\Southpaw.asi"))&&File.Exists(P(@"story-runtime\plugins\TAMED.asi"))&&File.Exists(P(@"story-runtime\plugins\SideMissionMarkers.asi")),"story add-ons");
  Draw();Snap("installed",1080);onlyInstalled=true;modCategory=3;Draw();Snap("character",880);
  var boat=ExtraBy("boat");string scratch=P("scratch");Directory.CreateDirectory(scratch);
  Reject(()=>ApplyExtra(boat,scratch,false));VerifyExtra(boat);
  var glove=ExtraBy("glove");File.AppendAllText(P(@"mods\Gloves.dll"),"!");
  Reject(()=>ApplyExtra(glove,null,true));using(var f=File.OpenWrite(P(@"mods\Gloves.dll")))f.SetLength(f.Length-1);
  Write(P(@"mods\HomeSweetHome.ini"),"my settings");VerifyExtra(ExtraBy("beach"));
  var saved=P(@"story-runtime\scripts\.data\taxi-leonida-service.json");Write(saved,"my stats");
  Directory.CreateDirectory(P(@"bin\D3D12"));
  foreach(string file in new[]{"msvcp140.dll","SDL3.dll","vcruntime140.dll","vcruntime140_1.dll",@"D3D12\D3D12Core.dll",@"D3D12\d3d12SDKLayers.dll"})Write(P(@"bin\"+file),"fixture");
  var test=Plan();UseStoryEngine(test);Check(test.FileName==P(StoryEngine),"isolated engine path");
  Reject(()=>UseStoryEngine(Plan(true)));var online=Plan();online.EnvironmentVariables["LARP_JHX_ONLINE"]="1";Reject(()=>UseStoryEngine(online));
  Check(!File.Exists(P(@"bin\xinput1_4.dll"))&&Read(P(Saves+@"\manifest"))=="save","clean engine");
  foreach(var e in mods.Where(m=>m.mode=="addon"||m.mode=="native"))ApplyExtra(e,null,true);
  Check(!StoryModsEnabled(),"story engine disabled");
  ApplyExtra(ExtraBy("core"),null,true);
  Check(Read(saved)=="my stats"&&Read(P(@"mods\HomeSweetHome.ini"))=="my settings","preserve settings");
  Check(!Directory.EnumerateFiles(P("mods"),"*.dll").Any(),"uninstall");
  var menu=LatestMenu();Check(InstallMenu(menu,null),"menu install");Check(!InstallMenu(menu,null),"menu current");ApplyMenu(null,null);
  Check(!File.Exists(P(menuDll)),"menu removal");
  Check(Directory.GetFiles(P("mods"),"*.dll",SearchOption.TopDirectoryOnly).Length==0&&File.Exists(P(stuff+@"\languages\tr-TR.json")),"offline trainer only");report.Add("Live menu "+menu.tag_name+" verified, installed and removed.");
  report.Add("28 package hashes, 22 installs and removals, repeated install, rollback, altered DLL, story saves, shared runtime, preload and Online isolation passed. No mod code ran.");
 }
}
#endif
