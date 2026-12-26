using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
partial class JHX {
 string SelectedDlc(){
  var ids=new List<string>();
  if(v["dlcUltimate"]=="1")ids.Add("9PN4LLBR8RCH");
  if(v["dlcVice"]=="1")ids.Add("9PLVSSH8849X");
  return string.Join(",",ids);
 }
 CheckBox edition;
 CheckBox EditionBox(){
  var box=new CheckBox{Content="Ultimate Edition",Style=(Style)Resources["EditionCheck"],IsThreeState=false,
   IsEnabled=!busy,IsChecked=v["dlcUltimate"]==v["dlcVice"]?(bool?)(v["dlcUltimate"]=="1"):null};
  box.ToolTip=T("Ultimate Edition Upgrade ve Vintage Vice City Pack birlikte açılır. Yalnızca sahip olduğun ve kurulu paketler için kullan.",
    "Enables Ultimate Edition Upgrade and Vintage Vice City Pack together. Use only for installed packs you own.");
  bool reverting=false;
  RoutedEventHandler change=(s,e)=>Guard(()=>{
   if(reverting||busy||box!=edition)return;
   var prior=v["dlcUltimate"];var priorVice=v["dlcVice"];bool wasDirty=dirty;
   try{
    v["dlcUltimate"]=v["dlcVice"]=box.IsChecked==true?"1":"0";
    if(!wasDirty)Save();
    Update();
   }catch{v["dlcUltimate"]=prior;v["dlcVice"]=priorVice;dirty=wasDirty;reverting=true;try{box.IsChecked=prior==priorVice?(bool?)(prior=="1"):null;}finally{reverting=false;}throw;}
  });
  box.Checked+=change;box.Unchecked+=change;
  return box;
 }
}