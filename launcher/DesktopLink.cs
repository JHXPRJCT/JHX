using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
partial class JHX {
 // Run once after a successful update. Never create a new link, overwrite one, or change another installation.
 static bool RenameDesktopLink(string folder,string exe,Version next){
  string oldPath=Path.Combine(folder,"JHX "+VersionLabel+".lnk");
  string updated=Path.Combine(folder,"JHX "+next.ToString(next.Revision>0?4:3)+".lnk");
  object shell=null,link=null;
  try{
   if(next<=InstalledVersion||!File.Exists(oldPath)||File.Exists(updated)||(File.GetAttributes(oldPath)&FileAttributes.ReparsePoint)!=0)return false;
   shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
   link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{oldPath});
   string target=(string)link.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null);
   if(!string.Equals(target,exe,StringComparison.OrdinalIgnoreCase))return false;
   var newExe=Path.Combine(Path.GetDirectoryName(exe),ReleaseExe(next));
   if(!File.Exists(newExe))return false;
   void Set(string key,string value)=>link.GetType().InvokeMember(key,BindingFlags.SetProperty,null,link,new object[]{value});
   Set("TargetPath",newExe);Set("IconLocation",newExe+",0");
   link.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);
   File.Move(oldPath,updated);return true;
  }catch(Exception){return false;}
  finally{
   if(link!=null&&Marshal.IsComObject(link))Marshal.ReleaseComObject(link);
   if(shell!=null&&Marshal.IsComObject(shell))Marshal.ReleaseComObject(shell);
  }
 }
}
