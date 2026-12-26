using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Net;
partial class JHX {
 const string OnlineMods=@"online\mods", OnlineLocal=@"online\local", OnlineStore=@"online\data\7952987A\saves";
 const string JoinFile=OnlineLocal+@"\larp\mods-data\sixm\launch-join.txt";
 const string OnlineSite="https://fastermp.app", CommunityUrl="https://fluxer.gg/pTC2DuSV";
 const string ClientHash="011AB590F6DE11C913B9CA41EE59827A468F60F3318C949AC69821641C511DE3";
 const string HostHash="E24E3FC7BF353195D1CA037FC806887F07387B90DB08BEB0B78E3434D37BCE11";
 const string ArchiveHash="A69724FAC250C3A6831D8137439A1FEDAAC550FD9A140BC5DE4DE3A814F8CDC6";
 sealed class ServerList {public PublicServer[] servers{get;set;}}
 sealed class PublicServer {
  public string name{get;set;} public string join{get;set;} public string fingerprint{get;set;}
  public int version{get;set;} public int max_players{get;set;} public string[] players{get;set;}
  public int Count=>players==null?0:players.Length;
  public string Mode=>name.EndsWith(" (free roam)",StringComparison.OrdinalIgnoreCase)?"free":
    name.EndsWith(" (story mode)",StringComparison.OrdinalIgnoreCase)?"story":"any";
  public string Choice=>join+" "+fingerprint+" "+Mode;
  public bool Valid(){
   if(version!=11||string.IsNullOrWhiteSpace(name)||name.Length>160||name.Any(char.IsControl)||
      !Regex.IsMatch(fingerprint??"",@"\A[a-fA-F0-9]{64}\z")||max_players<1||max_players>100000)return false;
   var m=Regex.Match(join??"",@"\A([a-zA-Z0-9.-]{1,253}):([0-9]{1,5})\z");
   if(!m.Success||!ushort.TryParse(m.Groups[2].Value,out var port)||port==0)return false;
   string host=m.Groups[1].Value;
   if(host.Split('.').Any(x=>x.Length==0||x.Length>63||x.StartsWith("-")||x.EndsWith("-")))return false;
   if(IPAddress.TryParse(host,out var ip)){
    var a=ip.GetAddressBytes();
    return a.Length==4&&ip.ToString()==host&&a[0]!=0&&a[0]!=10&&a[0]!=127&&a[0]<224&&
     !(a[0]==169&&a[1]==254)&&!(a[0]==192&&a[1]==168)&&!(a[0]==172&&a[1]>=16&&a[1]<=31);
   }
   return host.Contains(".")&&char.IsLetter(host.Split('.').Last()[0])&&!host.EndsWith(".local",StringComparison.OrdinalIgnoreCase);
  }
 }
 static PublicServer[] ParseDirectory(string json){
  var data=new JavaScriptSerializer{MaxJsonLength=4194304,RecursionLimit=12}.Deserialize<ServerList>(json);
  if(data?.servers==null||data.servers.Length>5000)throw new InvalidDataException("Online");
  return data.servers.Where(s=>s!=null&&s.Valid()).GroupBy(s=>s.Choice,StringComparer.OrdinalIgnoreCase)
   .Where(g=>g.Count()==1).Select(g=>g.First()).OrderByDescending(s=>s.Count).ThenBy(s=>s.name).ToArray();
 }
 static PublicServer[] ReadDirectory(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var request=(HttpWebRequest)WebRequest.Create(OnlineSite+"/api/servers");
  request.Timeout=request.ReadWriteTimeout=15000;request.UserAgent="JHX/1.3.9";request.AllowAutoRedirect=false;
  request.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
  using(var response=(HttpWebResponse)request.GetResponse())
  using(var stream=response.GetResponseStream())
  using(var ms=new MemoryStream()){
   var buf=new byte[32768];int n;
   while((n=stream.Read(buf,0,buf.Length))>0){
    if(ms.Length+n>4194304)throw new InvalidDataException("Online");
    ms.Write(buf,0,n);
   }
   return ParseDirectory(Encoding.UTF8.GetString(ms.ToArray()));
  }
 }
 static string PublishedOnlineHash(string sums,string filename){
  var matches=Regex.Matches(sums,@"(?m)^([a-fA-F0-9]{64})[ \t]+\*?"+Regex.Escape(filename)+@"[ \t]*\r?$");
  if(matches.Count!=1)throw new InvalidDataException("JHX Online · SHA-256");
  return matches[0].Groups[1].Value.ToUpperInvariant();
 }
 static string OnlineHashes(){
  using(var bytes=new MemoryStream()){
   Fetch(OnlineSite+"/downloads/SHA256SUMS.txt",bytes,65536);
   return Encoding.ASCII.GetString(bytes.ToArray());
  }
 }
 static void VerifyOnlinePair(string relative,string sums=null){
  foreach(string dll in new[]{"sixm.dll","sixm_host.dll"}){
   string file=relative+@"\"+dll;Local(file);
   string hash=sums==null?(dll=="sixm.dll"?ClientHash:HostHash):PublishedOnlineHash(sums,dll);
   if(!File.Exists(P(file))||Digest(P(file))!=hash)
    throw new InvalidDataException("JHX Online · İstemci sürümünü doğrulayamadım / Could not verify client version.");
  }
 }
 static void InstallOnline(string archive,string sums=null){
  if(Digest(archive)!=(sums==null?ArchiveHash:PublishedOnlineHash(sums,"sixm-mod-p11.zip")))throw new InvalidDataException("JHX Online · SHA-256");
  Local(OnlineMods);
  string stage=@"online\install-"+Stamp;
  Local(stage);Directory.CreateDirectory(P(stage));
  try{
   using(var zip=ZipFile.OpenRead(archive)){
    foreach(string name in new[]{"sixm.dll","sixm_host.dll"}){
     var entry=zip.Entries.Single(e=>e.FullName==name);
     entry.ExtractToFile(Path.Combine(P(stage),name));
    }
   }
   VerifyOnlinePair(stage,sums);
   if(Directory.Exists(P(OnlineMods))){
    if(Directory.EnumerateFileSystemEntries(P(OnlineMods)).Any())throw new IOException("JHX Online · mods");
    Directory.Delete(P(OnlineMods));
   }
   Directory.Move(P(stage),P(OnlineMods));
  }finally{if(Directory.Exists(P(stage))){Tree(P(stage));Directory.Delete(P(stage),true);}}
 }
 static void CheckOnlineClient(){
  RequireSaveSupport("LARP_JHX_ONLINE");Local(OnlineMods);
  if(!Directory.Exists(P(OnlineMods))||!Directory.EnumerateFileSystemEntries(P(OnlineMods)).Any()){
   Directory.CreateDirectory(P("online"));
   string path=P(@"online\"+Stamp+".zip");
   try{
    using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
     Fetch(OnlineSite+"/downloads/sixm-mod-p11.zip",f,32000000);
    InstallOnline(path,Digest(path)==ArchiveHash?null:OnlineHashes());
   }finally{if(File.Exists(path))File.Delete(path);}
  }
  // A signed in-game update can replace the original client. Confirm both files
  // against the current official protocol-11 manifest before another start.
  try{VerifyOnlinePair(OnlineMods);}catch(InvalidDataException){VerifyOnlinePair(OnlineMods,OnlineHashes());}
 }
 static void SeedOnlineSaves(){
  Local(OnlineStore);Local(Saves);
  if(Directory.Exists(P(OnlineStore)))return;
  string dest=P(OnlineStore),src=P(Saves),stage=dest+"-"+Stamp;
  if(UnderKey(src,P("online"))||UnderKey(P("online"),src))throw new IOException("JHX Online · saves");
  Directory.CreateDirectory(stage);
  try{
   if(Directory.Exists(src)){
    Tree(src);
    foreach(var file in Directory.EnumerateFiles(src,"*",SearchOption.AllDirectories)){
     string target=Path.Combine(stage,file.Substring(src.TrimEnd('\\').Length+1));
     Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(file,target);
    }
   }
   Directory.Move(stage,dest);
  }finally{if(Directory.Exists(stage)){Tree(stage);Directory.Delete(stage,true);}}
 }
 static void PrepareOnline(PublicServer server,ProcessStartInfo plan){
  var env=plan.EnvironmentVariables;
  if(!server.Valid()||server.Count>=server.max_players||env["LARP_NO_MODS"]=="1"||!plan.Arguments.StartsWith("run ",StringComparison.Ordinal))
   throw new InvalidOperationException("JHX Online");
  Local(JoinFile);Local(@"online\"+ini);Local(@"online\"+ini+".bak");Local(@"logs\jhx-online.log");
  SeedOnlineSaves();
  File.Copy(P(ini),P(@"online\"+ini),true);
  env["LOCALAPPDATA"]=P(OnlineLocal);env["LARP_JHX_ONLINE"]="1";
  env["LARP_MODS"]=env["LARP_MODS_DIR"]=P(OnlineMods);
  env["LARP_DATA_DIR"]=P(@"online\data");env["LARP_JHX_SAVE_DIR"]=P(OnlineStore);
  env["SIXM_RUNNER"]="larp";env["SIXM_CLIENT_DLL"]=P(OnlineMods+@"\sixm.dll");
  env["SIXM_HOST_LOG"]=P(@"logs\jhx-online.log");
  Directory.CreateDirectory(Path.GetDirectoryName(P(JoinFile)));
  Write(P(JoinFile),server.Choice);
  env["SIXM_LAUNCH_JOIN"]="1";
 }
 void CheckOnlineResult(){
  Local(JoinFile);
  if(File.Exists(P(JoinFile)))throw new IOException(T("Online bağlantı isteği okunmadı. Günlüğü kontrol et.","The online join request was not read. Check the log.")+@"  logs\jhx-online.log");
 }
}
