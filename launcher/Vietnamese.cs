using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
partial class JHX {
 class ViMeta { public ViStream[] files{get;set;} }
 class ViStream { public string data_member{get;set;} public object[][] ops{get;set;} }
 // Windows libarchive supports the LZMA zip entries. Only stdout is consumed.
 static byte[] ReadViEntry(string archive,string name,int limit){
  string tar=Path.Combine(Environment.SystemDirectory,"tar.exe");
  if(!File.Exists(tar))throw new IOException("Windows tar.exe");
  var si=new ProcessStartInfo(tar,"-xOf \""+archive+"\" \""+name+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
  using(var proc=Process.Start(si))using(var ms=new MemoryStream()){
   var buf=new byte[65536];int n;
   while((n=proc.StandardOutput.BaseStream.Read(buf,0,buf.Length))>0){
    if(ms.Length+n>limit){proc.Kill();throw new InvalidDataException();}
    ms.Write(buf,0,n);
   }
   proc.WaitForExit();if(proc.ExitCode!=0)throw new InvalidDataException(name);
   return ms.ToArray();
  }
 }
 static void Vietnamese(string archive,string dest){
  var json=new JavaScriptSerializer{MaxJsonLength=8000000};
  var meta=json.Deserialize<ViMeta>(Encoding.UTF8.GetString(ReadViEntry(archive,"manifest.json",7000000)));
  var result=new Dictionary<uint,string>();
  foreach(var part in meta.files.Take(3)){
   if(!new[]{"data/data_concat.rpf.bin","data/pack_story000_story000_concat.rpf.bin","data/pack_shared_minigame000_shared_minigame000_concat.rpf.bin"}.Contains(part.data_member))throw new InvalidDataException();
   byte[] bytes=ReadViEntry(archive,part.data_member,54000000);
   var data=new byte[bytes.Length+32000000];int src=0,dst=0;
   foreach(var op in part.ops){
    var mode=(string)op[0];if(mode=="c")continue;
    int length=Convert.ToInt32(op[1]);
    if(mode=="d"){Buffer.BlockCopy(bytes,src,data,dst,length);src+=length;}
    dst=checked(dst+length);
   }
   if(src!=bytes.Length)throw new InvalidDataException();
   ReadViTables(data,dst,result);
  }
  if(result.Count!=575074)throw new InvalidDataException("VI count "+result.Count);
  using(var w=new StreamWriter(dest,false,new UTF8Encoding(false,true))){
   foreach(var h in result.Keys.OrderBy(x=>x)){
    w.Write(h.ToString("x8"));w.Write('\t');
    w.Write(result[h].Replace("\\","\\\\").Replace("\t","\\t").Replace("\r","").Replace("\n","\\n"));w.Write('\n');
   }
  }
 }
 static void ReadViTables(byte[] b,int length,Dictionary<uint,string> result){
  uint Read32(int p)=>p>=0&&p<=length-4?BitConverter.ToUInt32(b,p):0;
  bool VietnameseLetter(char c)=>(c>='Ạ'&&c<='ỹ')||"ĐđƠơƯưĂă".IndexOf(c)>=0;
  for(int p=0;p<length-56;p++){
   if(b[p]!=48||Read32(p)!=0x50524430||Read32(p+4)!=112)continue;
   int Ref(int i)=>p+(int)(Read32(i)&0xfffffff);
   int a=Ref(p+40)-8;
   if(Read32(a+24)!=257||Read32(a+12)!=16)continue;
   int ix=Ref(a),hashes=Ref(a+32),limit=hashes+(int)Read32(a+28);
   var chunks=new List<int>();
   for(int j=a+40;j<a+104&&Read32(j)==16;j+=16)chunks.Add(j);
   var table=new Dictionary<uint,string>();bool vi=false;
   for(int r=hashes;r<limit&&r<=length-16;r+=16){
    uint h=Read32(r);if(h==0||Read32(r+4)!=0||b[r+8]!=1)continue;
    int k=ix+16*(int)(Read32(r+11)&0xffffff)-8,ci=(int)(Read32(k)&3);
    if(ci>=chunks.Count)continue;
    int chunk=chunks[ci];long rel=(Read32(k)>>20)+4096L*Read32(k+4);
    if(rel>=Read32(chunk+4))continue;
    int lo=Ref(chunk+8)-16,begin=lo+(int)rel;
    if(begin<0||begin>=length)continue;
    int end=Array.IndexOf(b,(byte)0,begin);
    if(end<=begin||end>=lo+Read32(chunk+4))continue;
    string value=Encoding.UTF8.GetString(b,begin,end-begin);if(value.Contains("\uFFFD"))continue;
    table[h]=value;if(!vi&&value.Any(VietnameseLetter))vi=true;
   }
   if(vi)foreach(var pair in table)result[pair.Key]=pair.Value;
  }
 }
}
