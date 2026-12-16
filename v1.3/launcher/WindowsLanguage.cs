using System;
using System.Globalization;
using System.Runtime.InteropServices;
partial class JHX {
 [DllImport("kernel32.dll")] static extern ushort GetUserDefaultUILanguage();
 static string ReadWindowsLanguage(){
  try{return CultureInfo.GetCultureInfo((int)GetUserDefaultUILanguage()).Name;}
  catch(CultureNotFoundException){return CultureInfo.CurrentUICulture.Name;}
 }
 static readonly string WindowsTag=ReadWindowsLanguage();
 static string LanguageCode(string tag)=>(tag??"").Split('-','_')[0].ToLowerInvariant();
 static string SystemLanguage=>LanguageCode(WindowsTag);
 static string MatchLanguage(string tag){
  string key=LanguageCode(tag);
  return key=="tr"||key=="ar"||Extra.ContainsKey(key)?key:"";
 }
 static string Recommended=>MatchLanguage(WindowsTag);
 static string PackName(string id)=>id=="tr"?"Türkçe":id=="ar"?"العربية":Extra[id].Native;
 string uiMode="auto";
 void SetUiMode(string mode){
  uiMode=mode=="en"||mode=="tr"?mode:"auto";
  en=uiMode=="auto"?SystemLanguage!="tr":uiMode=="en";
 }
}
