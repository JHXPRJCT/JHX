using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Windows.Media.Imaging;
using System.Security.Cryptography;
partial class JHX {
 // Extract embedded JPEG bytes only on explicit request. Never change the save container.
 static int RecoverPhonePhotos(){
  const string dir=@"data\7952987A\storage";
  Local(dir);Local("Photos");Directory.CreateDirectory(P("Photos"));
  if(!Directory.Exists(P(dir)))return 0;
  int written=0;
  foreach(string file in Directory.EnumerateFiles(P(dir),"GA*")){
   var name=System.IO.Path.GetFileName(file);
   if(!Regex.IsMatch(name,@"^GA[48]\d{1,8}_\d{1,20}\z"))continue;
   Plain(file);
   byte[] jpg;
   using(var reader=new BinaryReader(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read))){
    if(reader.BaseStream.Length<400||reader.BaseStream.Length>64L*1024*1024)continue;
    var head=reader.ReadBytes(396);
    if(Encoding.ASCII.GetString(head,0,4)!="ASAV"||Encoding.Unicode.GetString(head,40,10)!="PHOTO"||
       BitConverter.ToUInt32(head,20)!=368||Encoding.ASCII.GetString(head,384,4)!="JPEG")continue;
    int count=BitConverter.ToInt32(head,392);
    if(count<4||count>16*1024*1024||count>reader.BaseStream.Length-396)continue;
    jpg=reader.ReadBytes(count);
    if(jpg.Length!=count||jpg[0]!=255||jpg[1]!=216||jpg[count-2]!=255||jpg[count-1]!=217)continue;
   }
   string hash;
   using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(jpg),0,10).Replace("-","");
   var dest=P(@"Photos\Phone-"+hash+".jpg");
   if(File.Exists(dest))continue;
   string temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    using(var stream=File.Open(temp,FileMode.CreateNew))stream.Write(jpg,0,jpg.Length);
    File.Move(temp,dest);written++;
   }finally{if(File.Exists(temp))File.Delete(temp);}
  }
  return written;
 }
 void ViewPhonePhotos(){
  Idle();int count=RecoverPhonePhotos();
  status.Text=T("Yeni telefon fotoğrafı","New phone photos")+" · "+count;
  Open("Photos");
 }
#if TEST
 void VerifyPhotos(System.Collections.Generic.List<string> results){
  string fixtures=Environment.GetEnvironmentVariable("JHX_TEST_PHOTOS");
  if(string.IsNullOrEmpty(fixtures))return;
  var dir=P(@"data\7952987A\storage");Directory.CreateDirectory(dir);
  foreach(var file in Directory.GetFiles(fixtures,"GA*"))File.Copy(file,System.IO.Path.Combine(dir,System.IO.Path.GetFileName(file)));
  Write(System.IO.Path.Combine(dir,"GA888_123"),"bad data");
  if(RecoverPhonePhotos()!=2||RecoverPhonePhotos()!=0)throw new IOException("Phone recovery");
  foreach(var path in Directory.GetFiles(P("Photos"),"*.jpg")){
   var image=new BitmapImage(new Uri(path));
   if(image.PixelHeight!=536||!(image.PixelWidth==536||image.PixelWidth==960))throw new IOException("Photo size");
  }
  results.Add("2 exported phone JPEGs decoded. Duplicate and corrupt file skipped.");
 }
#endif
}
