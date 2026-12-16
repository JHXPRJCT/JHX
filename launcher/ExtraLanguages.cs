using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
partial class JHX {
 sealed class LangSource {
  public string Native,Tr,En,Meta,Url,Hash,Table;public long Bytes;
  public LangSource(string name,string tr,string en,string meta,string url,long bytes,string hash,string table){
   Native=name;Tr=tr;En=en;Meta=meta;Url="https://github.com/"+url;Bytes=bytes;Hash=hash.ToUpperInvariant();Table=table.ToUpperInvariant();
  }
 }
 static readonly Dictionary<string,LangSource> Extra=new Dictionary<string,LangSource>{
  {"lt",new LangSource("Lietuvių","Litvanca","Lithuanian","GTA Kaunas 2   ·   556.576   ·   CC BY-NC-SA 4.0","pauliusmed/gta-kaunas-2/releases/download/v0.4.14/lt_ui.bin",28768680,"a5931e520f34ec808c0625da4a4d324dc7fb9586804f9c3671ecf4f9196a110e","6c4b7de8d9102374f4d6dbcbb7dcc93a95dd8db2812c35ef9748c5f37315101b")},
  {"vi",new LangSource("Tiếng Việt","Vietnamca","Vietnamese","wisky3107   ·   575.074   ·   01.025.000","wisky3107/gta-vi-viethoa/releases/download/v01.025.000/GTA6_VIETHOA_01.025.000.vipatch",23109378,"739dc9401e0a404d0ee42d06140227a6a40515198468093b84b557b9a70e8a32","EDC6B49389813C35E23874083700ADEDEDFFD2192FB804B05C34004517991A3F")},
  {"uk",new LangSource("Українська","Ukraynaca","Ukrainian","brisoleg   ·   563.859   ·   v1.0.0","brisoleg/GTA-VI-PS5-Ukrainian-Patch/releases/download/v1.0.0/GTA6-Ukrainian-v1.0.0.elf",14728464,"1ef533b08d5fb63b404b4d02cca62f00c946cbdd16a3fad7b65dec95556648ef","c900615ab0885241092843145aff78340e3cda72cbb8376ba68f25a1519d1986")}
 };
 // Called only for a byte-for-byte verified release. Read language data only.
 static void ConvertExtra(string id,string file,string dest){
  if(id=="vi"){Vietnamese(file,dest);return;}byte[] input=File.ReadAllBytes(file),text=input;
  int count=556576,blob=16+count*12;
  bool uk=id=="uk";
  if(uk){
   const int start=2424752;
   if(Encoding.ASCII.GetString(input,start,4)!="UAZ1")throw new InvalidDataException();
   int cursor=start+160;count=563859;blob=0;
   using(var output=new MemoryStream(35338420)){
    for(int i=0;i<34;i++){
     int size=BitConverter.ToInt32(input,start+24+4*i);
     using(var src=new MemoryStream(input,cursor,size,false))using(var stream=new DeflateStream(src,CompressionMode.Decompress))stream.CopyTo(output);
     cursor+=size;
    }
    if(output.Length!=35338420)throw new InvalidDataException();
    text=output.ToArray();
   }
  }else if(id!="lt"||BitConverter.ToInt32(input,8)!=count||Encoding.ASCII.GetString(input,0,4)!="LAR1")throw new InvalidDataException();
  var utf=new UTF8Encoding(false,true);uint prev=0;
  using(var writer=new StreamWriter(dest,false,utf)){
   for(int i=0;i<count;i++){
    uint hash=BitConverter.ToUInt32(input,uk?98816+4*i:16+12*i);
    int k=uk?8*i:20+12*i;
    int p=checked(blob+BitConverter.ToInt32(text,k)),n=BitConverter.ToInt32(text,k+4);
    if(hash<=prev||n<=0||p<0||p>=text.Length-n||text[p+n]!=0)throw new InvalidDataException();
    prev=hash;
    var s=utf.GetString(text,p,n).Replace("\\","\\\\").Replace("\t","\\t").Replace("\r","").Replace("\n","\\n");
    writer.Write(hash.ToString("x8"));writer.Write('\t');writer.Write(s);writer.Write('\n');
   }
  }
 }
}
