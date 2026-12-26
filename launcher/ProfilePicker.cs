using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;
partial class JHX {
 string ProfileSummary(int index){
  // Preview the actual saved values. Keep pending edits intact, even on a read failure.
  var original=v;int active=slot;bool changed=dirty;
  try{
   if(index!=slot){slot=index;LoadProfile();}
   string mode=v["UPSCALER"]=="off"?T("Kapalı","Off"):v["UPSCALER"].ToUpperInvariant()+" "+CultureTitle(v["UPSCALER_SCALE"]);
   var limit=v["FRAME_RATE"];
   return (v["console"]=="series-x"?"Series X":"Series S")+"   ·   "+v["RESOLUTION"].Replace("x","×")+"   ·   "+(limit=="0"?T("Sınırsız","Uncapped"):limit+" FPS")+"\n"+
    mode+"   ·   FG "+(v["frame_generation"]=="off"?T("kapalı","off"):v["frame_generation"].Replace("x","×"));
  }finally{v=original;slot=active;dirty=changed;}
 }
 static string CultureTitle(string text)=>System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text);
 int[] MainSlots(){
  var main=new[]{5,CanUseDLSS?QualityS:0,2,CanUseDLSS?0:7};
  if(Array.IndexOf(main,slot)<0)main[3]=slot;
  return main;
 }
 Window ProfileDialog(){
  var dlg=new Window{Title=T("Profil seç","Choose a profile"),Owner=this,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
   Width=Math.Min(740,SystemParameters.WorkArea.Width-12),Height=Math.Min(440,SystemParameters.WorkArea.Height-12),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Background=C(bg),FontFamily=FontFamily,Resources=Resources};
  var wrap=new DockPanel{Margin=new Thickness(22,18,22,20)};
  var shell=Box(wrap,bg,0,0);shell.BorderThickness=new Thickness(1);shell.BorderBrush=C("#484552");dlg.Content=shell;DialogMotion(dlg);
  var cancel=Btn(T("Vazgeç","Cancel"),()=>dlg.Close());cancel.IsCancel=true;
  var heading=Row(Txt(dlg.Title,24,ink,true),cancel);
  heading.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)dlg.DragMove();};
  DockPanel.SetDock(heading,Dock.Top);wrap.Children.Add(heading);
  var chip=Box(Txt(Hardware,12,violet,true),"#292338",7,7);
  chip.HorizontalAlignment=HorizontalAlignment.Left;chip.Margin=M(0,9,0,12);
  DockPanel.SetDock(chip,Dock.Top);wrap.Children.Add(chip);
  var cards=new UniformGrid{Columns=dlg.Width>=660?2:1,Margin=M(-4,0,0,0)};
  var labels=Slots;
  var main=MainSlots();
  var scroll=new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  bool expanded=false;Button more=null;
  void RenderCards(){
   cards.Children.Clear();
   more.Content=expanded?T("Ana profiller","Main profiles"):T("Diğer profiller","Other profiles");
   dlg.Height=Math.Min(expanded?715:440,SystemParameters.WorkArea.Height-12);
   foreach(int i in expanded?System.Linq.Enumerable.Range(0,labels.Length):(System.Collections.Generic.IEnumerable<int>)main){
   int index=i;bool current=profileChosen&&i==slot;
   string accent=current?"#FF8DBB":sub;
   var headingRow=Row(Txt(labels[i],16,ink,true),Txt(current?"✓":(i+1).ToString("00"),14,accent,true));
   var detail=Txt(ProfileSummary(i),13,current?"#F3D7E6":"#C2C4D8");
   detail.LineHeight=20;detail.Margin=M(0,6,0,0);
   var key=Btn("",()=>{dlg.Tag=index;dlg.DialogResult=true;},current?"#392236":"#202230");
   if(index==QualityS&&!CanUseDLSS){
    key.IsEnabled=false;
    detail.Text=T("GeForce RTX gerekli","Requires GeForce RTX");
   }
   var border=Box(Stack(headingRow,detail),current?"#392236":"#202230",13,10);
   border.BorderThickness=new Thickness(1.5);border.BorderBrush=C(current?"#FF73AC":"#37394C");
   key.Content=border;key.Margin=new Thickness(4);key.Padding=new Thickness(0);key.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   key.GotKeyboardFocus+=(s,e)=>border.BorderBrush=C(ink);
   key.LostKeyboardFocus+=(s,e)=>border.BorderBrush=C(current?"#FF73AC":"#37394C");
   AutomationProperties.SetName(key,labels[i]+" "+detail.Text);
   if(current&&!expanded)dlg.ContentRendered+=(s,e)=>key.Focus();
   cards.Children.Add(key);
   }
   scroll.ScrollToTop();
  }
  more=Btn("",()=>{expanded=!expanded;RenderCards();});
  DockPanel.SetDock(more,Dock.Bottom);wrap.Children.Add(more);
  wrap.Children.Add(scroll);RenderCards();
  return dlg;
 }
 void ChooseProfile(){
  if(busy)return;
  var dlg=ProfileDialog();
  if(dlg.ShowDialog()!=true||busy)return;
  ApplyProfile((int)dlg.Tag);
 }
 void ApplyProfile(int index){
  if(busy||index<0||index>=Slots.Length||(index==QualityS&&!CanUseDLSS))return;
  FlushChanges();
  if(index==slot&&profileChosen)return;
  var previous=v;int old=slot;bool chosenBefore=profileChosen;
  try{if(index!=slot){slot=index;LoadProfile();}profileChosen=true;Meta();}
  catch{slot=old;v=previous;profileChosen=chosenBefore;throw;}
  Draw();
 }
}
