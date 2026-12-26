using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

partial class JHX {
 StackPanel FolderRow(bool shader){
  var input=new TextBox{Background=C(bg),Foreground=C(ink),CaretBrush=C(mint),BorderBrush=C("#393949"),Padding=M(8,6,8,6),FontSize=13,VerticalContentAlignment=System.Windows.VerticalAlignment.Center,Margin=M(0,0,8)};
  string hint=shader?T("Aktarım kaynağı · cache veya pipelines","Import source · cache or pipelines"):T("Aktarım kaynağı · data veya saves","Import source · data or saves");
  input.ToolTip=hint;
  System.Windows.Automation.AutomationProperties.SetName(input,hint);
  var browse=Btn(T("Göz at","Browse"),()=>{
   using(var dlg=new Forms.FolderBrowserDialog{Description=hint,ShowNewFolderButton=false}){
    if(dlg.ShowDialog()==global::System.Windows.Forms.DialogResult.OK)input.Text=dlg.SelectedPath;
   }
  });
  var copy=Btn(T("Klasörden aktar","Import folder"),()=>Transfer(shader,true,input.Text),violet,bg);
  var row=Row(input,Line(browse,copy));row.Margin=M(0,5,0,12);
  return Stack(Txt(hint,13,mint,true),row);
 }

 string SourceFolder(string source,bool shader){
  string raw=source.Trim().Trim('"');
  if(!Regex.IsMatch(raw,@"^(?:[a-zA-Z]:[\\/]|\\\\[^.?\\])"))
   throw new IOException(T("Tam klasör yolunu yapıştır veya Göz at’ı kullan.","Paste a full folder path or use Browse."));
  string root=Path.GetFullPath(raw);
  if(!Directory.Exists(root))throw new DirectoryNotFoundException(root);
  var candidates=shader?new[]{"","pipelines",pipes}:new[]{"","saves",@"7952987A\saves",Saves};
  if(shader&&String.Equals(Path.GetFileName(root.TrimEnd('\\')),"shaders",StringComparison.OrdinalIgnoreCase))
   candidates=new[]{"",@"..\pipelines"};
  foreach(string rel in candidates){
   string dir=Path.GetFullPath(Path.Combine(root,rel)).TrimEnd('\\');
   if(dir.Length<=2||!Directory.Exists(dir))continue;
   if(shader?!Catalog.Take(2).All(n=>File.Exists(Path.Combine(dir,n))):
      !Directory.EnumerateDirectories(dir).Any(p=>Regex.IsMatch(Path.GetFileName(p),@"^[a-fA-F0-9]{16}$")))continue;
   string dest=P(shader?pipes:Saves);
   if((dir+"\\").StartsWith(dest+"\\",StringComparison.OrdinalIgnoreCase)||
      (dest+"\\").StartsWith(dir+"\\",StringComparison.OrdinalIgnoreCase))
    throw new IOException(T("Başka bir kurulumun klasörünü seç.","Select a folder from another installation."));
   for(var p=new DirectoryInfo(dir);p!=null;p=p.Parent)Plain(p.FullName);
   return dir;
  }
  throw new InvalidDataException(shader?T("Uyumlu shader listesi bulunamadı. created-pipelines.bin ve created-shaders.bin içeren pipelines klasörünü seç.","Select a pipelines folder containing created-pipelines.bin and created-shaders.bin."):
   T("Uyumlu kayıt bulunamadı. Oyunun data veya saves klasörünü seç.","No compatible saves found. Select the game's data or saves folder."));
 }

 static void StageFolder(string source,string stage,bool shader){
  long total=0;int count=0;
  void Copy(string file,string target,long limit){
   Plain(file);
   using(var input=File.OpenRead(file)){
    long size=input.Length;
    if(++count>5000||size==0||size>limit||(total+=size)>(shader?3L<<30:1L<<30))throw new InvalidDataException("JHX · "+Path.GetFileName(file));
    Directory.CreateDirectory(Path.GetDirectoryName(target));
    using(var output=File.Open(target,FileMode.CreateNew))CopyLimited(input,output,size);
   }
  }
  Plain(source);
  if(shader){
   foreach(string name in Catalog){
    string file=Path.Combine(source,name);
    if(!File.Exists(file)||(name.EndsWith(".txt")&&new FileInfo(file).Length==0))continue;
    Copy(file,Path.Combine(stage,name),name.EndsWith(".txt")?32L<<20:2L<<30);
   }
   CheckCatalog(stage);
   return;
  }
  string[] levels={@"^[0-9a-fA-F]{16}$",@"^[0-9a-fA-F-]{36}$",@"^[a-zA-Z0-9_~-]+$",@"^v[0-9]+$"};
  int folders=0;
  void Visit(string dir,string dest,int depth){
   Plain(dir);
   if(++folders>10000)throw new InvalidDataException("JHX · saves");
   if(depth<levels.Length){
    foreach(string subdir in Directory.EnumerateDirectories(dir)){
     string name=Path.GetFileName(subdir);
     if(!Regex.IsMatch(name,levels[depth]))throw new InvalidDataException("JHX · "+name);
     Visit(subdir,Path.Combine(dest,name),depth+1);
    }
    return;
   }
   foreach(string file in Directory.EnumerateFiles(dir)){
    string name=Path.GetFileName(file);
    if(Regex.IsMatch(name,@"^(manifest|[0-9]+)$"))Copy(file,Path.Combine(dest,name),128L<<20);
   }
   if(!File.Exists(Path.Combine(dest,"manifest"))||!File.Exists(Path.Combine(dest,"0")))throw new InvalidDataException("JHX · manifest / 0");
  }
  Visit(source,stage,0);
  ValidateStagedSaves(stage,count>0);
 }
}
