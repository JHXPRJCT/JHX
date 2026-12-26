using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
partial class JHX {
 const string PackFile="JHX.pack";
 static readonly byte[] PackMagic=Encoding.ASCII.GetBytes("JHXDXIL1");
 static byte[] KeyBytes(string key){
  using(var sha=SHA256.Create())return sha.ComputeHash(Encoding.UTF8.GetBytes(key));
 }
 static bool IsDxil(byte[] b){
  if(b.Length<48||BitConverter.ToUInt32(b,0)!=0x31485356||BitConverter.ToUInt32(b,4)>=8)return false;
  uint size=BitConverter.ToUInt32(b,8);
  if(size<36||size>b.Length-12||BitConverter.ToUInt32(b,12)!=0x43425844||BitConverter.ToUInt32(b,36)!=size)return false;
  uint n=BitConverter.ToUInt32(b,40);
  if(n>(size-32)/4)return false;
  for(int i=0;i<n;i++){
   uint p=BitConverter.ToUInt32(b,44+i*4);
   if(p<=size-8&&BitConverter.ToUInt32(b,12+(int)p)==0x4C495844)return true;
  }
  return false;
 }
 static bool HasDxilPack(string key){
  Local(PackFile);if(!File.Exists(P(PackFile)))return false;
  using(var r=new BinaryReader(File.OpenRead(P(PackFile)))){
   if(r.BaseStream.Length<52||!r.ReadBytes(8).SequenceEqual(PackMagic))return false;
   return r.ReadBytes(32).SequenceEqual(KeyBytes(key))&&r.ReadInt64()==r.BaseStream.Length&&r.ReadInt32()>0;
  }
 }
 static int BuildDxilPack(string key){
  Local(PackFile);Local(@"cache\shaders");
  string path=P(PackFile),tmp=path+"."+Guid.NewGuid().ToString("N")+".part";
  int count=0;
  if(File.Exists(path))using(var check=new BinaryReader(File.OpenRead(path))){
   if(!check.ReadBytes(8).SequenceEqual(PackMagic))throw new IOException("JHX.pack · Unknown file, move it first.");
  }
  try{
   using(var sha=SHA256.Create())
   using(var w=new BinaryWriter(new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))){
    w.Write(PackMagic);w.Write(KeyBytes(key));w.Write(0L);w.Write(0);
    foreach(var subdir in Directory.EnumerateDirectories(P(@"cache\shaders"))){
     string prefix=Path.GetFileName(subdir);
     if(!Regex.IsMatch(prefix,"^[0-9a-f]{2}$"))continue;
     Plain(subdir);
     foreach(var file in Directory.EnumerateFiles(subdir)){
      string name=Path.GetFileName(file);
      if(!Regex.IsMatch(name,"^[0-9a-f]{62}$"))continue;
      Plain(file);
      if(new FileInfo(file).Length>64*1024*1024)continue;
      var data=File.ReadAllBytes(file);
      if(!IsDxil(data))continue;
      w.Write(Encoding.ASCII.GetBytes(prefix+name));w.Write(data.Length);
      w.Write(sha.ComputeHash(data));w.Write(data);count++;
     }
    }
    if(count==0)throw new InvalidDataException("JHX.pack · DXIL");
    long length=w.BaseStream.Position;w.BaseStream.Position=40;w.Write(length);w.Write(count);w.Flush();
   }
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
   return count;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 // Only restore locally built packs that match this installation. Never replace a live entry.
 static int RestoreDxil(string key){
  if(!HasDxilPack(key))return 0;
  Local(@"cache\shaders");
  using(var sha=SHA256.Create())
  using(var r=new BinaryReader(File.OpenRead(P(PackFile)))){
   r.BaseStream.Position=48;
   int count=r.ReadInt32(),restored=0;
   if(count>1000000||count<1)return 0;
   for(int i=0;i<count;i++){
    string name=Encoding.ASCII.GetString(r.ReadBytes(64));
    if(!Regex.IsMatch(name,@"\A[0-9a-f]{64}\z"))throw new InvalidDataException(PackFile);
    int size=r.ReadInt32();if(size<48||size>64*1024*1024)throw new InvalidDataException(PackFile);
    var hash=r.ReadBytes(32);var data=r.ReadBytes(size);
    if(data.Length!=size||!IsDxil(data)||!sha.ComputeHash(data).SequenceEqual(hash))throw new InvalidDataException(PackFile);
    string rel=@"cache\shaders\"+name.Substring(0,2)+"\\"+name.Substring(2);
    Local(rel);string dest=P(rel);if(File.Exists(dest))continue;
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    string tmp=dest+"."+Guid.NewGuid().ToString("N")+".part";
    try{File.WriteAllBytes(tmp,data);File.Move(tmp,dest);restored++;}
    finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(PackFile);
   return restored;
  }
 }
}
