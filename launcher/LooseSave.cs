using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Windows;
using System.Threading.Tasks;
partial class JHX {
 static uint StoryHash(byte[] data,int offset,int length,uint value=0){
  unchecked{
   for(int i=offset;i<offset+length;i++){
    value+=(uint)(sbyte)data[i];value+=value<<10;value^=value>>6;
   }
   value+=value<<3;value^=value>>11;return value+(value<<15);
  }
 }
 static byte[] StoryIndex(byte[] data){
  byte[] b=new byte[296];
  BitConverter.GetBytes(6).CopyTo(b,0);BitConverter.GetBytes(data.Length).CopyTo(b,4);
  BitConverter.GetBytes(StoryHash(data,0,data.Length)).CopyTo(b,8);
  Buffer.BlockCopy(data,32,b,16,8);Buffer.BlockCopy(data,340,b,24,4);
  Buffer.BlockCopy(data,24,b,28,8);Buffer.BlockCopy(data,40,b,36,256);
  uint sum=0;foreach(int i in new[]{16,36,24,28,32,8})sum=StoryHash(b,i,i==16?8:i==36?256:4,sum);
  BitConverter.GetBytes(sum).CopyTo(b,12);return b;
 }
 static string AddLoose(string input,string archive=null){
  Plain(input);
  if(Path.GetExtension(input).Equals(".zip",StringComparison.OrdinalIgnoreCase))return AddPoints(input);
  var error=new InvalidDataException("Xbox ASAV / JHX ZIP · "+Path.GetFileName(input));
  byte[] raw;
  using(var f=new BinaryReader(File.OpenRead(input))){
   if(f.BaseStream.Length<416||f.BaseStream.Length>33554432||f.BaseStream.Length%16!=0)throw error;
   raw=f.ReadBytes((int)f.BaseStream.Length);
  }
  int at(int i)=>BitConverter.ToInt32(raw,i);
  string slotName=Encoding.ASCII.GetString(raw,296,8);
  if(Encoding.ASCII.GetString(raw,0,4)!="ASAV"||at(4)!=2||at(8)!=1||at(12)!=3||at(16)!=384||at(20)!=368||
     at(360)!=raw.Length||at(24)<=368||at(24)>raw.Length-32||at(28)<=368||at(28)>67109232||
     !Regex.IsMatch(slotName,@"^SARC[0-9]{4}$")||raw[304]!=0)throw error;
  var head=raw.Take(368).ToArray();Array.Clear(head,352,4);
  if(StoryHash(head,0,368,0x4bf672ed)!=BitConverter.ToUInt32(raw,352))throw error;
  ulong hash=14695981039346656037UL;
  foreach(char c in slotName)hash=unchecked((hash^c)*1099511628211UL);
  Local("missions");var root=archive??(@"missions\"+Stamp);Local(root);
  var tail=@"\"+StoryRoot+@"\"+slotName+"~"+hash.ToString("x16")+@"\v1";
  var dir=root+".tmp"+tail;
  Directory.CreateDirectory(P(dir));
  try{
   using(var w=new BinaryWriter(File.Create(P(dir+@"\manifest")))){
    foreach(string label in new[]{slotName,"","Save Game Data","Save Game Header"}){
     var bytes=Encoding.UTF8.GetBytes(label);w.Write(bytes.Length);w.Write(bytes);
    }
   }
   File.WriteAllBytes(P(dir+@"\0"),raw);File.WriteAllBytes(P(dir+@"\1"),StoryIndex(raw));
   if(ReadPoint(dir,"")==null)throw error;
   Directory.Move(P(root+".tmp"),P(root));return root+tail;
  }finally{if(Directory.Exists(P(root+".tmp"))){Tree(P(root+".tmp"));Directory.Delete(P(root+".tmp"),true);}}
 }
 string imports="";
 async void ImportMany(string[] files){
  if(busy||!IsEnabled)return;
  try{
   Idle();if(files.Length>64)throw new IOException(T("En fazla 64 dosya seç.","Select up to 64 files."));
   IsEnabled=false;status.Text=T("Kayıtlar okunuyor…","Reading saves…");
   int ok=0;string first=null,bad="";var paths=new System.Collections.Generic.List<string>();
   await Task.Run(()=>{
    foreach(string f in files){
     try{var dir=AddLoose(f);paths.Add(dir);if(first==null)first=dir;ok++;}
     catch(Exception ex)when(ex is IOException||ex is InvalidDataException||ex is UnauthorizedAccessException){if(bad=="")bad=Path.GetFileName(f);}
    }
   });
   if(first!=null){currentPoint=first;Recent(paths);}
   imports=T("Eklenen dosya sayısı","Files imported")+"  "+ok+" / "+files.Length+(bad!=""?T("    ·    Okunamadı  ","    ·    Could not read  ")+bad:"");
  }catch(Exception e){IsEnabled=true;Error(e);}
  finally{IsEnabled=true;Draw();}
 }
 void PickSaves(){
  var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Xbox ASAV / JHX ZIP |*.*"};
  if(dialog.ShowDialog(this)==true)ImportMany(dialog.FileNames);
 }
 void DropSaves(bool installed){
  var box=Box(Row(Txt(T("Xbox kaydını veya ZIP’i buraya bırak","Drop Xbox saves or ZIPs here"),14,ink,true),Line(Btn(T("Kayıt seç","Choose saves"),PickSaves),Btn(PackLabel(installed),CompleteAction,violet,bg))),card,12);
  box.AllowDrop=true;
  box.PreviewDragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
  box.Drop+=(s,e)=>{if(e.Data.GetData(DataFormats.FileDrop) is string[] paths)ImportMany(paths);e.Handled=true;};
  Add(box);if(imports!="")Note(imports);
 }
}
