using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
partial class JHX {
 bool detailedHome;
 bool Fast1080 => v["RESOLUTION"]=="1920x1080" && v["UPSCALER_SCALE"]=="performance" && (v["UPSCALER"]=="dlss"||v["UPSCALER"]=="fsr");
 bool CanUseDLSS => gpu.IndexOf("RTX",StringComparison.OrdinalIgnoreCase)>=0;
 bool HasRestore => res.Split('|').Contains(v["restoreSize"]) &&
    new[]{"dlss","fsr","xess","off"}.Contains(v["restoreMethod"]) && scales.Split('|').Contains(v["restoreScale"]);
 void Change1080(string method){
  if(busy)return;
  if(method=="undo"){
   if(!HasRestore)return;
   v["RESOLUTION"]=v["restoreSize"];v["UPSCALER"]=v["restoreMethod"];v["UPSCALER_SCALE"]=v["restoreScale"];
   v["restoreSize"]=v["restoreMethod"]=v["restoreScale"]="none";
  }else{
   if(method!="fsr"&&!(method=="dlss"&&CanUseDLSS))return;
   if(Fast1080&&method==v["UPSCALER"])return;
   if(!Fast1080||!HasRestore){
    v["restoreSize"]=v["RESOLUTION"];v["restoreMethod"]=v["UPSCALER"];v["restoreScale"]=v["UPSCALER_SCALE"];
   }
   v["RESOLUTION"]="1920x1080";v["UPSCALER"]=method;v["UPSCALER_SCALE"]="performance";
  }
  dirty=true;
 }
 const string StreamChoices="default|2000|2500|3000|3500|4000|5000|6000|7000|8000";
 Slider StreamBudget(Action changed=null){
  var caption=T("Doku akış bütçesi","Texture streaming budget");
  var labels=string.Join("|",StreamChoices.Split('|').Select(x=>x=="default"?NameFor(x):x+" MB"));
  var slider=Slide("budget",caption,StreamChoices,labels,changed,
   T("Doku yüklemesi için istenen sınır. Dengeli mod ve oyun daha düşük sınırlar uygulayabilir.",
   "Requested texture streaming limit. Balanced mode and the game can apply lower limits."));
  AutomationProperties.SetName(slider,caption);
  return slider;
 }
 Action Quick1080(){
  var title=Txt("",15,ink,true);
  var hint=Txt(T("≈ 960 × 544 → 1920 × 1080   ·   İnce ayrıntılar yumuşayabilir.","≈ 960 × 544 → 1920 × 1080   ·   Fine detail may soften."),12,sub);
  hint.Margin=M(0,4);
  Button Choice(string label,string method){
   var b=Btn(label,()=>{Change1080(method);Draw();},"#36324A",ink);
   b.Padding=M(14,8,14,8);b.IsEnabled=!busy;
   AutomationProperties.SetName(b,label);
   return b;
  }
  var dlss=Choice("DLSS","dlss");dlss.IsEnabled=CanUseDLSS&&!busy;
  if(!CanUseDLSS)dlss.ToolTip=T("GeForce RTX gerekli","Requires GeForce RTX");
  var undo=Choice(T("Geri al","Restore"),"undo");undo.Visibility=HasRestore?Visibility.Visible:Visibility.Collapsed;
  var fsr=Choice("FSR","fsr");
  var box=Box(Row(Stack(title,hint),Line(undo,dlss,fsr)),"#242337",12);
  box.Tag="Quick1080";
  box.Padding=M(16,11,7,11);
  Add(box);
  void Mark(Button b,string method){
   bool active=Fast1080&&method==v["UPSCALER"];
   b.Content=(active?"✓  ":"")+method.ToUpperInvariant();
   b.Background=C(active?mint:"#36324A");b.Foreground=C(active?"#0B2020":ink);
  }
  return ()=>{
   title.Text=Fast1080?T("1080p etkin","1080p active"):T("1080p yükseltme","1080p upscaling");
   Mark(dlss,"dlss");Mark(fsr,"fsr");
  };
 }
 void HomeLinks(){
  var links=new UniformGrid{Rows=1,Columns=4};
  void Link(string icon,string title,Action click){
   var b=Btn("",click,card);b.Height=45;b.Padding=M(5,0,0,0);
   b.Content=Line(JhxSymbol(icon,15,violet),Txt(title,13,ink,true));
   AutomationProperties.SetName(b,title);
   b.Margin=M(links.Children.Count==0?0:4,0,links.Children.Count==3?0:4);links.Children.Add(b);
  }
  Link("\uE91B",T("Grafik","Graphics"),()=>NavigateJhx(2));
  Link("\uE7F8",T("Kare üretimi","Frame generation"),()=>NavigateJhx(10));
  Link("\uE823",T("Görev kayıtları","Mission saves"),()=>NavigateJhx(13));
  Link("\uE700",T("Tüm araçlar","All tools"),ToggleMenu);
  body.Children.Add(links);
  var shell=(FrameworkElement)Content;
  shell.SizeChanged+=(s,e)=>{
   double gap=e.NewSize.Height<620?5:11;
   foreach(FrameworkElement child in body.Children){
    if(child==links)break;
    child.Margin=M(0,0,0,gap);
   }
  };
 }
}
