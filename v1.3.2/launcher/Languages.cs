using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Collections.Generic;
partial class JHX {
 const string LoaderName="winmm.dll",DataName="siriusceviri.com.bin",FontName="ar_font_ibm_plex.bin";
 const string OpenHash="6F33076315BF5707D3F198AD72FA96087CCEE9775639FE24E4D4AB7E3744B464";
 const string SiriusHash="FD72981024749BD781039D8DC146156B6B054AB3B0A465DD03F44EEF3AA97D5E";
 const string DataHash="5B0F1084A4088A2003B35B28D0AF105BCDE0D186372936092E4707AA452F2ED7";
 const string ArHash="DA3924179B33E5D9CB49CB12F38027C4978D8A1187743841986224BF8AB7E4AD";
 const string FontHash="379B07B93E0C4AAA1A8D47758C1BEB9CFEC40E049F46514F53F7710EBFF1116A";
 const string ArabicSource="https://github.com/Tetn5/GTA6-Arabic/releases/download/v0.6/GTA6-Arabic-v0.5.zip";
 const string TurkishSource="https://drive.usercontent.google.com/download?id=1ptesCSx8OqaYcO5r0WoIK7jh4uM3jeYQ&export=download&confirm=t";
 const string ArZipHash="84A3668E0BF1B3B391756677C04B982A1E83594CBDC66816B30BBAC6DF02A73D";
 const string TrZipHash="DAE131DC235FD790BE8D7AD75DCADAA7B6954F4E299348347CE48BE6671CC625";
 const string Marker=@"bin\JHX-language.txt";
 string languageStatus="";
 string ActiveTranslation(){
  string id=Read(P(Marker));
  return id==""?"off":id;
 }
 string PackageFolder(string id){
  if(id!="ar"&&id!="tr"&&!Extra.ContainsKey(id))throw new InvalidDataException();
  string key=@"packages\languages\"+id;Local(key);return P(key);
 }
 bool Installed(string id)=>Directory.Exists(PackageFolder(id));
 static string[] Parts(string id)=>Extra.ContainsKey(id)?new[]{@"tr_yama\01_"+id+".tsv",@"tr_yama\tr_yama.ini"}:id=="tr"?new[]{LoaderName,DataName}:new[]{@"tr_yama\01_ar.tsv",@"tr_yama\tr_yama.ini",@"tr_yama\"+FontName};
 static string Expected(string part){
  if(part==LoaderName)return SiriusHash;
  if(part==DataName)return DataHash;
  foreach(var pack in Extra)if(part.EndsWith("01_"+pack.Key+".tsv"))return pack.Value.Table;
  if(part.EndsWith("01_ar.tsv"))return ArHash;
  if(part.EndsWith(FontName))return FontHash;
  return "600DBAE97D45E6C6612EC76864D1EB7939253A5620129180EC349B1FF89A5DDC";
 }
 static void CheckPart(string file,string hash){
  Plain(file);if(Digest(file)!=hash)throw new InvalidDataException("SHA-256 / "+Path.GetFileName(file));
 }
 void VerifyPack(string id,string dir){
  Plain(dir);if(id!="tr")Plain(Path.Combine(dir,"tr_yama"));
  foreach(var part in Parts(id))CheckPart(Path.Combine(dir,part),Expected(part));
 }
 static void UnpackFile(ZipArchive zip,string name,string target,long length){
  var entry=zip.Entries.SingleOrDefault(x=>x.FullName==name);
  if(entry==null||entry.Length!=length)throw new InvalidDataException(name);
  using(var src=entry.Open())using(var dst=File.Open(target,FileMode.CreateNew))src.CopyTo(dst);
 }
 static void ConvertArabic(ZipArchive zip,string dest){
  var entry=zip.GetEntry("ar_strings_packed.bin");
  if(entry==null||entry.Length!=55326298)throw new InvalidDataException("Arabic data");
  byte[] b;
  using(var input=entry.Open())using(var m=new MemoryStream()){input.CopyTo(m);b=m.ToArray();}
  int count=BitConverter.ToInt32(b,8);
  if(Encoding.ASCII.GetString(b,0,4)!="LAR1"||count!=569068||BitConverter.ToInt32(b,4)!=1)throw new InvalidDataException("Arabic format");
  var utf=new UTF8Encoding(false,true);
  using(var output=new StreamWriter(dest,false,utf)){
   for(int i=0;i<count;i++){
    int k=16+12*i,offset=checked(16+count*12+BitConverter.ToInt32(b,k+4)),len=BitConverter.ToInt32(b,k+8);
    string value=utf.GetString(b,offset,len).Replace("\\","\\\\").Replace("\t","\\t").Replace("\r","").Replace("\n","\\n");
    output.Write(BitConverter.ToUInt32(b,k).ToString("x8"));output.Write('\t');output.Write(value);output.Write('\n');
   }
  }
 }
 void BuildPack(string id,string archive,string dir){
  if(Extra.TryGetValue(id,out var spec)){
   CheckPart(archive,spec.Hash);
   string table=Path.Combine(dir,"tr_yama");
   Directory.CreateDirectory(table);
   ConvertExtra(id,archive,Path.Combine(table,"01_"+id+".tsv"));
   File.WriteAllText(Path.Combine(table,"tr_yama.ini"),"[tr_yama]\nenabled=1\nsafe_font=0\nlog=1\ndump_en=0\ndump_banks=0\n",new UTF8Encoding(false));
   VerifyPack(id,dir);return;
  }
  CheckPart(archive,id=="tr"?TrZipHash:ArZipHash);
  Directory.CreateDirectory(dir);
  using(var z=ZipFile.OpenRead(archive)){
   if(id=="tr"){
    UnpackFile(z,LoaderName,Path.Combine(dir,LoaderName),329216);
    UnpackFile(z,DataName,Path.Combine(dir,DataName),89011634);
   }else{
    string t=Path.Combine(dir,"tr_yama");Directory.CreateDirectory(t);
    ConvertArabic(z,Path.Combine(t,"01_ar.tsv"));
    UnpackFile(z,"fonts/"+FontName,Path.Combine(t,FontName),926819);
    File.WriteAllText(Path.Combine(t,"tr_yama.ini"),"[tr_yama]\nenabled=1\nsafe_font=0\nlog=1\ndump_en=0\ndump_banks=0\n",new UTF8Encoding(false));
   }
  }
  VerifyPack(id,dir);
 }
 static void ClearParts(string dir,string id){
  if(!Directory.Exists(dir))return;
  Plain(dir);
  foreach(var part in Parts(id)){
   var file=Path.Combine(dir,part);
   if(File.Exists(file)){Plain(Path.GetDirectoryName(file));Plain(file);File.Delete(file);}
  }
  foreach(var d in new[]{Path.Combine(dir,"tr_yama"),dir})if(Directory.Exists(d)&&!Directory.EnumerateFileSystemEntries(d).Any())Directory.Delete(d);
 }
 string[] LiveItems(string id)=>id=="off"?new string[0]:id=="tr"?new[]{DataName,LoaderName,"JHX-language.txt"}:new[]{"tr_yama",LoaderName,"JHX-language.txt"};
 void ValidateLive(string id){
  if(id!="off"&&id!="tr"&&id!="ar"&&!Extra.ContainsKey(id))throw new InvalidDataException("JHX language");
  foreach(string file in new[]{"tr_yama",LoaderName,DataName,"JHX-language.txt"}){
   var key=@"bin\"+file;Local(key);
   if(!LiveItems(id).Contains(file)&&(File.Exists(P(key))||Directory.Exists(P(key))))throw new IOException(T("Başka yama bulundu. Dosyalar korundu. ","External patch found. Files preserved. ")+file);
  }
  if(id=="off")return;
  VerifyPack(id,P("bin"));
  if(id!="tr"){
   CheckPart(P(@"bin\winmm.dll"),OpenHash);
   var t=P(@"bin\tr_yama");Tree(t);
   if(Directory.GetDirectories(t).Length!=0||Directory.GetFiles(t).Any(x=>!Parts(id).Contains(@"tr_yama\"+Path.GetFileName(x))&&Path.GetFileName(x)!="tr_yama.log"))
    throw new IOException(T("Yama klasöründe başka dosyalar var.","Patch folder contains other files."));
  }
 }
 static void MoveItem(string src,string dst,string name){
  var a=Path.Combine(src,name);var b=Path.Combine(dst,name);
  if(name=="tr_yama")Directory.Move(a,b);else File.Move(a,b);
 }
 static void ClearLiveStage(string dir,string id){
  if(!Directory.Exists(dir))return;
  foreach(var item in new[]{LoaderName,DataName,"JHX-language.txt",@"tr_yama\tr_yama.log"}){var file=Path.Combine(dir,item);if(File.Exists(file))File.Delete(file);}
  ClearParts(dir,id);
 }
 void ChangeTranslation(string id,bool force=false){
  Idle();
  var current=ActiveTranslation();
  ValidateLive(current);
  if(id==current&&!force)return;
  var bin=P("bin");string old=Path.Combine(bin,"prior-"+Guid.NewGuid().ToString("N")),fresh=Path.Combine(bin,"new-"+Guid.NewGuid().ToString("N"));
  var saved=new Stack<string>();var placed=new Stack<string>();
  bool success=false;
  try{
   if(id!="off"){
    var pack=PackageFolder(id);VerifyPack(id,pack);Directory.CreateDirectory(fresh);
    if(id!="tr"){
     Directory.CreateDirectory(Path.Combine(fresh,"tr_yama"));
     Local(@"support\JHX-Text.dll");CheckPart(P(@"support\JHX-Text.dll"),OpenHash);
     File.Copy(P(@"support\JHX-Text.dll"),Path.Combine(fresh,LoaderName));
    }
    foreach(var file in Parts(id))File.Copy(Path.Combine(pack,file),Path.Combine(fresh,file));
    VerifyPack(id,fresh);
    File.WriteAllText(Path.Combine(fresh,"JHX-language.txt"),id);
   }
   Directory.CreateDirectory(old);
   foreach(var part in LiveItems(current)){MoveItem(bin,old,part);saved.Push(part);}
   foreach(var part in LiveItems(id)){MoveItem(fresh,bin,part);placed.Push(part);}
   success=true;
  }finally{
   if(!success){
    while(placed.Count>0)MoveItem(bin,fresh,placed.Pop());
    while(saved.Count>0)MoveItem(old,bin,saved.Pop());
   }
   ClearLiveStage(fresh,id);ClearLiveStage(old,current);
  }
 }
 bool GetLanguage(string id,Action<int> report){
  Idle();
  string folder=PackageFolder(id),work=folder+"-"+Guid.NewGuid().ToString("N"),archive=work+".zip",old=work+"-prior";
  Directory.CreateDirectory(Path.GetDirectoryName(folder));
  try{
      using(var dst=File.Open(archive,FileMode.CreateNew)){
    if(Extra.TryGetValue(id,out var spec))Fetch(spec.Url,dst,spec.Bytes,report);
    else Fetch(id=="tr"?TurkishSource:ArabicSource,dst,id=="tr"?89035693L:19904345L,report);
   }
   BuildPack(id,archive,work);
   if(Installed(id)){
    Tree(folder);
    try{VerifyPack(id,folder);return false;}catch(InvalidDataException){}catch(FileNotFoundException){}
    Directory.Move(folder,old);
   }
   try{
    Directory.Move(work,folder);
    if(ActiveTranslation()==id)ChangeTranslation(id,true);
   }catch{
    if(Directory.Exists(folder))Directory.Move(folder,work);
    if(Directory.Exists(old))Directory.Move(old,folder);
    throw;
   }
   ClearParts(old,id);return true;
  }finally{
   if(File.Exists(archive))File.Delete(archive);
   ClearParts(work,id);
  }
 }
 void RemoveLanguage(string id){
  Idle();var folder=PackageFolder(id);
  if(Directory.Exists(folder))Tree(folder);
  if(ActiveTranslation()==id)ChangeTranslation("off");
  ClearParts(folder,id);
  if(Directory.Exists(folder))throw new IOException(T("Ek dosyalar korundu.","Other files preserved."));
 }
 async void LanguageAction(string id,string action,string title){
  Idle();
  if(action=="remove"&&!Ask(title+Environment.NewLine+(ActiveTranslation()==id?
     T("Paket silinsin ve orijinal dile dönülsün mü?","Delete the pack and restore the original language?"):
     T("İndirilen paket silinsin mi?","Delete the downloaded pack?"))))return;
  IsEnabled=false;
  try{
   if(action=="remove"){RemoveLanguage(id);languageStatus=T("Paket kaldırıldı.","Package removed.");}
   else{
    bool updated=false;
    if(id!="off"&&(!Installed(id)||action=="update")){
     status.Text=T("Kaynağa bağlanılıyor…","Connecting…");
     var progress=new Progress<int>(n=>status.Text=n<100?T("İndiriliyor  %","Downloading  ")+n+(en?"%":""):T("Dosyalar doğrulanıyor…","Verifying files…"));
     updated=await Task.Run(()=>GetLanguage(id,n=>((IProgress<int>)progress).Report(n)));
    }
    if(action=="update")languageStatus=updated?T("Güncellendi.","Updated."):T("Doğrulanmış sürüm zaten kurulu.","Verified version already installed.");
    else{ChangeTranslation(id);languageStatus=T("Etkinleştirildi.","Enabled.");}
   }
   languageStatus=title+"   ·   "+languageStatus;
  }catch(Exception e){
   languageStatus=T("İşlem tamamlanamadı.","Action failed.");
   IsEnabled=true;
   Error(e is System.Net.WebException?new IOException(T("Kaynağa erişilemedi. İnternet bağlantını kontrol et.","Source unavailable. Check your internet connection.")):e is InvalidDataException?new IOException(T("Kaynak dosyası doğrulanamadı. Paket sürümü değişmiş olabilir.","Could not verify the source file. The version may have changed.")):e);
  }finally{IsEnabled=true;Draw();}
 }
 void LanguageCenter(){
  string active=ActiveTranslation();
  Section(T("OYUN DİLİ","GAME LANGUAGE"));
  string recommended=Recommended;
  var list=new List<string[]>();
  Action<string,string,string,string> pack=(code,title,meta,badge)=>list.Add(new[]{code,title,meta,badge});
  Action<string,string,string,string> render=(code,title,meta,badge)=>{
   bool suggested=recommended==code;
   if(suggested)badge=T("WINDOWS DİLİNİZE UYGUN","MATCHES WINDOWS")+"  ·  "+badge;
   bool selected=active==code,original=code=="off",installed=!original&&Installed(code);
   var name=Txt(title,20,ink,true);var details=Txt(meta,13,sub);details.Margin=M(0,5,0,0);
   var label=Txt(badge,12,suggested?mint:violet,true);label.Margin=M(0,0,0,5);
   var state=Txt(selected?T("✓  Etkin","✓  Active"):installed?T("Kurulu","Installed"):original?"":T("Kurulu değil","Not installed"),14,selected?mint:sub,true);
   var actions=Line();actions.HorizontalAlignment=HorizontalAlignment.Right;state.HorizontalAlignment=HorizontalAlignment.Right;
   Action<string,string,string,string> button=(text,op,color,fg)=>{
    var b=Btn(text,()=>LanguageAction(code,op,title),color,fg);
    b.Padding=M(10,7,10,7);b.FontSize=13;actions.Children.Add(b);b.Margin=M(6,0,0,0);
   };
   if(!selected)button(original||installed?T("Etkinleştir","Activate"):T("İndir ve etkinleştir","Download & enable"),"enable",violet,bg);
   if(installed){
    button(T("Güncelle","Update"),"update","#39334D",ink);
    button(T("Kaldır","Remove"),"remove","#412936","#FFBAD0");
   }
   var header=Row(Stack(label,name,details),Stack(state,actions));
   if(actions.Children.Count>0)actions.Margin=M(0,12,0,0);
   Add(Box(header,selected?"#272339":card,14));
  };
Note(T("İndirme ve güncelleme için internet gerekir. Kurulu dilleri çevrimdışı kullanabilirsiniz.","Downloads and updates require internet. Installed languages work offline."));
  if(languageStatus!="")Note(languageStatus);
  pack("ar","العربية   /   "+T("Arapça","Arabic"),"Tetn_5   ·   IBM Plex Arabic   ·   v0.5",T("ARAPÇA YAMA","ARABIC PATCH"));
  pack("tr","Türkçe   /   Turkish","Sirius Çeviri   ·   13.12.2026   ·   PC",T("TÜRKÇE YAMA","TURKISH PATCH"));
  foreach(var e in Extra){var v=e.Value;pack(e.Key,v.Native+"   /   "+T(v.Tr,v.En),v.Meta,T("DENEYSEL","EXPERIMENTAL"));}
  pack("off",T("Orijinal dil","Original language"),T("Kurulu paketler korunur.","Installed packs are kept."),T("OYUN VARSAYILANI","GAME DEFAULT"));
  foreach(var item in list.OrderByDescending(x=>x[0]==recommended))render(item[0],item[1],item[2],item[3]);
  
 }
}

