using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Threading.Tasks;
using System.Diagnostics;
partial class JHX {
 void JoinFluxer(){if(!busy)Process.Start(new ProcessStartInfo(CommunityUrl){UseShellExecute=true});}
 Button CommunityLink(){
  var b=Btn("",JoinFluxer,"#373056");
  b.Content=Line(JhxSymbol("\uE8F2",15,mint),Txt("Fluxer",14,ink,true),JhxSymbol("\uE8A7",12,violet));
  b.ToolTip=T("JHX topluluğuna katıl","Join the JHX community")+" · "+CommunityUrl;
  b.Padding=M(12,8,4,8);AutomationProperties.SetName(b,"JHX Community · Fluxer");return b;
 }
 PublicServer[] directoryRows;
 bool readingServers,directoryFailed;
 string serverQuery="";
 int serverOffset;
 DateTime lastDirectory=DateTime.MinValue;
 async void RefreshServers(){
  if(readingServers||busy||page!=16)return;
  readingServers=true;directoryFailed=false;refreshDirectoryView?.Invoke();
  try{directoryRows=await Task.Run(ReadDirectory);lastDirectory=DateTime.UtcNow;serverOffset=0;}
  catch(Exception){directoryFailed=true;directoryRows=null;}
  finally{readingServers=false;if(page==16&&!busy&&IsLoaded)refreshDirectoryView?.Invoke();}
 }
 const string PlayerNameFile=OnlineLocal+@"\larp\mods-data\sixm\name.txt";
 string playerDraft;
 static bool PlayerNameValid(string s){
  return s!=null&&System.Text.RegularExpressions.Regex.IsMatch(s,@"\A[A-Za-z0-9][A-Za-z0-9_ -]{1,14}[A-Za-z0-9]\z")&&
    !s.Contains("  ")&&!s.Equals("player",StringComparison.OrdinalIgnoreCase)&&!s.Equals("unnamed",StringComparison.OrdinalIgnoreCase);
 }
 string PlayerHint=>T("3–16 karakter. A–Z, rakam, tek boşluk, _ veya - kullan. İlk ve son karakter harf veya rakam olmalı. Player ve Unnamed geçersiz.",
    "3–16 characters. Use A–Z, digits, single spaces, _ or -. Start and end with a letter or digit. Player and Unnamed are reserved.");
 static string LastPlayerName(){
  Local(PlayerNameFile);
  if(!File.Exists(P(PlayerNameFile))||new FileInfo(P(PlayerNameFile)).Length>128)return "";
  return Read(P(PlayerNameFile));
 }
 void StorePlayerName(string name){
  if(!PlayerNameValid(name))throw new InvalidOperationException(PlayerHint);
  Local(PlayerNameFile);
  if(LastPlayerName()==name)return;
  Directory.CreateDirectory(System.IO.Path.GetDirectoryName(P(PlayerNameFile)));
  Write(P(PlayerNameFile),name);
 }
}
