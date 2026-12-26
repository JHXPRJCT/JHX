using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class JHX {
 class Hits { public Documents response{get;set;} }
 class Documents {public Entry[] docs{get;set;}}
 class Entry {public string identifier{get;set;}}
 class Listing {public ArchiveFile[] files{get;set;}}
 class ArchiveFile {public string name{get;set;} public string size{get;set;}}
 static TJson Lookup<TJson>(string uri){
  using(var stream=new MemoryStream()){
   Fetch(uri,stream,2000000);
   return new JavaScriptSerializer().Deserialize<TJson>(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
  }
 }
 static string FindZip(string title){
  var term=Regex.Replace(title,@"[^\p{L}\p{N} ]"," ").Trim();
  if(term.Length<2)throw new InvalidDataException("GTA VI / "+title);
  string query="(title:\"GTA VI\" OR title:\"GTA 6\" OR title:\"Grand Theft Auto VI\") AND (savegame OR \"save files\" OR \"mission saves\" OR \"save pack\") AND \""+term+"\"";
  var result=Lookup<Hits>("https://archive.org/advancedsearch.php?q="+Uri.EscapeDataString(query)+"&fl%5B%5D=identifier&rows=3&output=json");
  foreach(var doc in result.response.docs.Take(3)){
   if(!Regex.IsMatch(doc.identifier??"",@"^[a-zA-Z0-9_-]{1,100}\z"))continue;
   var listing=Lookup<Listing>("https://archive.org/metadata/"+doc.identifier);
   foreach(var item in listing.files){
    long bytes;
    if(!long.TryParse(item.size,out bytes)||bytes<=0||bytes>64*1024*1024||
       !Regex.IsMatch(item.name??"",@"^[\p{L}\p{N}_ .()-]{1,160}\.zip\z",RegexOptions.IgnoreCase)||
       !Regex.IsMatch(item.name,"save|jhx|larp|sarc|"+Regex.Escape(term),RegexOptions.IgnoreCase))continue;
    return "https://archive.org/download/"+doc.identifier+"/"+Uri.EscapeDataString(item.name);
   }
  }
  return "";
 }
 async void SearchZip(TextBox input,TextBox link,TextBlock hint){
  var title=input.Text.Trim();if(title==""){input.Focus();return;}
  IsEnabled=false;hint.Text=T("Internet Archive taranıyor…","Searching Internet Archive…");
  try{
   var url=await Task.Run(()=>FindZip(title));
   if(url=="")hint.Text=T("ZIP bulunamadı. Web’de ara seçeneğini deneyebilirsin.","No ZIP found. Try Search web.");
   else{link.Text=url;hint.Text=T("Olası kayıt bulundu. Kaynağı kontrol edip indirmeyi seçebilirsin.","Possible match. Check the source before downloading.");}
  }catch(Exception){hint.Text=T("Arama servisine ulaşılamadı. Web’de ara seçeneğini deneyebilirsin.","Search unavailable. Try Search web.");}
  finally{IsEnabled=true;}
 }
 static readonly object historyLock=new object();
 static FileSystemWatcher WatchStory(string source){
  try{
   Local(source);Directory.CreateDirectory(P(source));
   var w=new FileSystemWatcher(P(source)){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.DirectoryName};
   FileSystemEventHandler onChange=(sender,e)=>{if(Regex.IsMatch(e.Name??"", @"SARC[0-9]{4}~[0-9a-f]{16}\\v[1-9][0-9]*$"))KeepHistory(source);};
   w.Renamed+=(s,e)=>onChange(s,e);w.Created+=onChange;w.EnableRaisingEvents=true;return w;
  }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
 }
 static void KeepHistory(string source=Saves){
  lock(historyLock)
  try{
   foreach(var p in ScanPoints(source,"")){
    if(p.time<=0)continue;
    string root=@"missions\auto-"+p.slot.Substring(4,4)+"-"+p.time;
        Local(root);if(Directory.Exists(P(root)))continue;
    string stage=root+"-"+Stamp+".tmp";
    try{var dir=CopyPoint(p,stage);if(ReadPoint(dir,"")!=null)Directory.Move(P(stage),P(root));}
    finally{if(Directory.Exists(P(stage))){Tree(P(stage));Directory.Delete(P(stage),true);}}
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
}
