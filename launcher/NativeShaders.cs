using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
partial class JHX {
 const string NativeMarker=@"cache\shaders\jhx-dxil-v1.txt";
 ProcessStartInfo DxilPlan(){
  var p=Plan();
  p.Arguments="prepare-shaders \""+Path.GetFullPath(dir).TrimEnd('\\')+"\"";
  p.EnvironmentVariables["JHX_MODE"]="JHX / DXIL";
  p.EnvironmentVariables["LARP_NO_MODS"]="1";
  p.EnvironmentVariables.Remove("LARP_JHX_RT_GUARD");
  foreach(var k in new[]{"LARP_JHX_SAVE_DIR","LARP_JHX_TRUEKEYS","JHX_LIVE_FG","LARP_MFG_UNLOCKER_DLL"})p.EnvironmentVariables.Remove(k);
  return p;
 }
 string DxilKey(ProcessStartInfo plan){
  var key=new StringBuilder("v1|"+Fingerprint);
  foreach(var path in new[]{ActiveEngine,Path.Combine(dir,"shaders.rpf"),Path.Combine(dir,gameExe)}){
   var f=new FileInfo(path);if(!f.Exists||f.Length==0)throw new IOException(T("Dosya eksik · ","Missing file · ")+path);
   key.Append('|').Append(f.FullName).Append('|').Append(f.Length).Append('|').Append(f.LastWriteTimeUtc.Ticks);
  }
  foreach(string n in "BOUNDED_LOOPS F16_NATIVE FLM3 HEAP_FIRST_LANE INTERP_HIGH_HALF LICM_CBUF LOOP_REPORT MESH_EDGE_FLAGS MESH_EXACT NATIVE_F16 SHADER_D2 SHADER_LOOP_LIMIT SHADER_OPT SHADER_SINK_LCA TILED_SHADOWS TILE_ALLOC_PATCH TILE_BALANCE_CLAMP".Split(' '))
   key.Append('|').Append(plan.EnvironmentVariables["LARP_"+n]);
  key.Append('|').Append(Directory.GetLastWriteTimeUtc(P(@"bin\shader-replace")).Ticks);
  return key.ToString();
 }
 static bool AlreadyPrepared(string key){
  Local(NativeMarker);
  var marker=new FileInfo(P(NativeMarker));
  if(!marker.Exists||marker.Length>16384||Read(marker.FullName)!=key)return false;
  return Directory.EnumerateDirectories(P(@"cache\shaders")).Any(d=>Regex.IsMatch(Path.GetFileName(d),"^[a-f0-9]{2}$")&&
     (File.GetAttributes(d)&FileAttributes.ReparsePoint)==0&&Directory.EnumerateFiles(d).Any(f=>Regex.IsMatch(Path.GetFileName(f),"^[a-f0-9]{62}$")));
 }
 async Task PrepareDxil(){
  var plan=DxilPlan();
  string key=DxilKey(plan);
  if(AlreadyPrepared(key)&&HasDxilPack(key))return;
  string path=P(@"logs\jhx-dxil-"+Stamp+".log");
  if(HasDxilPack(key)){
   try{await Task.Run(()=>RestoreDxil(key));}catch(InvalidDataException){}catch(EndOfStreamException){}
  }
  var feed=new ArchiveFeed(this);
  try{await Task.Run(()=>Run(plan,path,feed.ReadLine));}
  finally{feed.End();}
  if(!feed.recorded||DxilKey(plan)!=key)throw new IOException(T("Hazırlık doğrulanamadı. Günlüğü incele. ","Preparation could not be verified. See log. ")+path);
  vice?.Indeterminate();
  await Task.Run(()=>BuildDxilPack(key));
  Local(NativeMarker);Write(P(NativeMarker),key);

 }
}
