using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;
partial class JHX {
 static string activeSaves,activeCache;
 const string LocationsFile="JHX-folders.cfg";
 static bool UnderKey(string path,string key)=>path.Equals(key,StringComparison.OrdinalIgnoreCase)||path.StartsWith(key+"\\",StringComparison.OrdinalIgnoreCase);
 static string DefaultLocation(bool cache)=>Path.Combine(Root,cache?"cache":Saves);
 static void CheckParents(string path){
  for(var p=new DirectoryInfo(path);p!=null;p=p.Parent)
   if(Directory.Exists(p.FullName)||File.Exists(p.FullName))Plain(p.FullName);
 }
 static string CleanLocation(string input,bool cache,bool selecting=true){
  string raw=input.Trim().Trim('"').Replace('/','\\');
  if(raw.Length==0)return null;
  if(!System.Text.RegularExpressions.Regex.IsMatch(raw,@"^(?:[a-zA-Z]:\\|\\\\[^.?\\])")||raw.Any(char.IsControl))
   throw new IOException("Tam klasör yolu gerekli / Full folder path required");
  string path=Path.GetFullPath(raw).TrimEnd('\\');
  if(selecting&&cache&&caches.Contains(Path.GetFileName(path),StringComparer.OrdinalIgnoreCase)){
   var parent=new DirectoryInfo(path).Parent;
   if(parent!=null&&parent.Parent!=null&&
      (parent.Name.Equals("cache",StringComparison.OrdinalIgnoreCase)||
       caches.All(n=>Directory.Exists(Path.Combine(parent.FullName,n)))))
    path=parent.FullName;
  }
  if(selecting&&!cache){
   foreach(string sub in new[]{@"7952987A\saves","saves"}){
    string child=Path.Combine(path,sub);
    if(Directory.Exists(child)&&!Path.GetFileName(path).Equals("saves",StringComparison.OrdinalIgnoreCase)){path=child;break;}
   }
  }
  if(String.Equals(path,DefaultLocation(cache),StringComparison.OrdinalIgnoreCase))return null;
  if(string.IsNullOrWhiteSpace(path)||path.Length<=2||new DirectoryInfo(path).Parent==null||File.Exists(path)||
     path.Split('\\').Any(p=>p.EndsWith(".")||p.EndsWith(" "))||
     UnderKey(Root.TrimEnd('\\'),path)||UnderKey(path,DefaultLocation(!cache))||
     new[]{"bin","data","advanced","logs","source","mods","backups","missions","replays","online","story-runtime"}.Any(n=>UnderKey(path,Path.Combine(Root,n))))
   throw new IOException("Ayrı bir klasör seç / Select a dedicated folder\n"+path);
  return path;
 }
 static void SeparateLocations(string save,string cache){
  string s=save??DefaultLocation(false),c=cache??DefaultLocation(true);
  if(UnderKey(s,c)||UnderKey(c,s))throw new IOException("Kayıt ve önbellek ayrı olmalı / Keep saves and cache separate.");
 }
 static void LoadLocations(){
  Local(LocationsFile);
  if(!File.Exists(P(LocationsFile)))return;
  var lines=File.ReadAllLines(P(LocationsFile));
  if(lines.Length!=2)throw new InvalidDataException(LocationsFile);
  var save=CleanLocation(lines[0],false,false);var cache=CleanLocation(lines[1],true,false);
  SeparateLocations(save,cache);activeSaves=save;activeCache=cache;
 }
 static void WritableLocation(string path){
  CheckParents(path);
  Directory.CreateDirectory(path);
  using(var f=new FileStream(Path.Combine(path,".jhx-"+Guid.NewGuid().ToString("N")),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose))f.WriteByte(1);
 }
 static void RequireSaveSupport(string marker="LARP_JHX_SAVE_DIR"){
  // Reject an older engine paired with the new launcher before it can silently save locally.
  byte[] buffer=new byte[65536];
  using(var stream=File.OpenRead(P(@"bin\JHX.exe"))){
   int carry=0,n;
   while((n=stream.Read(buffer,carry,buffer.Length-carry))>0){
    int length=carry+n;
    if(System.Text.Encoding.ASCII.GetString(buffer,0,length).Contains(marker))return;
    carry=Math.Min(length,marker.Length-1);
    Buffer.BlockCopy(buffer,length-carry,buffer,0,carry);
   }
  }
  throw new IOException(@"v4 · bin\JHX.exe dosyasını da güncelle / Update bin\JHX.exe too.");
 }
 static void CheckLocations(bool warm=false){
  foreach(string path in new[]{activeCache,warm?null:activeSaves}){
   if(path==null)continue;
   CheckParents(path);
   if(!Directory.Exists(path))throw new DirectoryNotFoundException("Kayıt ve Shader / Saves & Shaders\n"+path);
  }
  if(activeCache!=null)foreach(string n in caches)Local(@"cache\"+n);
  if(!warm&&activeSaves!=null){RequireSaveSupport();Local(Saves+@"\"+StoryRoot);}
 }
 void SetLocations(string save,string cache){
  Idle();Local(LocationsFile);SeparateLocations(save,cache);
  if(save!=null){RequireSaveSupport();WritableLocation(save);CheckParents(Path.Combine(save,StoryRoot));}
  if(cache!=null){
   WritableLocation(cache);
   foreach(string n in caches)WritableLocation(Path.Combine(cache,n));
  }
  Write(P(LocationsFile),(save??"")+"\r\n"+(cache??"")+"\r\n");
  activeCache=cache;activeSaves=save;InvalidateLibrary();currentPoint=null;
  cacheText="…";stats=new Counters();failed=false;ReadWarm();
 }
 void LocationPanel(){
  TextBox FieldPath(bool cache){
   string label=cache?T("Önbellek kökü","Cache root"):T("Kayıt klasörü","Save folder");
   var t=new TextBox{Text=P(cache?"cache":Saves),Background=C(bg),Foreground=C(ink),CaretBrush=C(mint),BorderBrush=C("#393949"),Padding=M(8,6,8,6),FontSize=13,VerticalContentAlignment=VerticalAlignment.Center,Margin=M(0,0,8)};
   System.Windows.Automation.AutomationProperties.SetName(t,label);
   t.ToolTip=t.Text;t.TextChanged+=(s,e)=>t.ToolTip=t.Text;
   return t;
  }
  var save=FieldPath(false);var cache=FieldPath(true);
  FrameworkElement Pick(TextBox t,bool shader){
   var browse=Btn(T("Göz at","Browse"),()=>{
    using(var dialog=new Forms.FolderBrowserDialog{Description=shader?T("Önbellek kökünü seç","Select cache root"):T("Kayıt klasörünü seç","Select save folder"),ShowNewFolderButton=true}){
     if(Directory.Exists(t.Text))dialog.SelectedPath=t.Text;
     if(dialog.ShowDialog()==global::System.Windows.Forms.DialogResult.OK)t.Text=dialog.SelectedPath;
    }
   });
   var row=Row(t,Line(browse,Btn(T("Varsayılan","Default"),()=>t.Text=DefaultLocation(shader))));
   row.Margin=M(0,4,0,10);return row;
  }
  var apply=Btn(T("Yolları uygula","Apply paths"),()=>{
   Idle();
   string s=CleanLocation(save.Text,false),c=CleanLocation(cache.Text,true);
   SeparateLocations(s,c);
   if(!Ask(T("Oyun bu klasörlere yazacak. Eski dosyalar taşınmaz.","The game will write here. Existing files stay in place.")+
      "\n\n"+T("Kayıt","Saves")+"\n"+(s??DefaultLocation(false))+"\n\n"+T("Önbellek","Cache")+"\n"+(c??DefaultLocation(true))))return;
   SetLocations(s,c);Draw();status.Text=T("Yollar kaydedildi.","Paths saved.");
  },violet,bg);
  var tip=Txt(T("Tüm profillerde geçerli. Eski dosyalar taşınmaz. Önbelleğin dört alt klasörü burada oluşturulur.","Applies to all profiles. Existing files stay in place. The four cache folders are created here."),12,sub);
  tip.TextWrapping=TextWrapping.Wrap;tip.Margin=M(0,0,10,0);
  Add(Box(Stack(Txt(T("Kayıtların yazılacağı klasör","Active save folder"),14,mint,true),Pick(save,false),
   Txt(T("Önbellek kökü · Shaders, Pipelines, Dstorage, Images","Cache root · Shaders, Pipelines, Dstorage, Images"),14,mint,true),Pick(cache,true),Row(tip,apply))));
 }
}
