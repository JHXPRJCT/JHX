using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
partial class JHX {
 string NoticeText=>SystemCopy(WindowsTag,2)+" · "+newerTag;
 void SyncBell(){
  if(notificationDot==null||notificationBell==null)return;
  bool active=!string.IsNullOrEmpty(newerTag);
  notificationDot.Visibility=active?Visibility.Visible:Visibility.Collapsed;
  var hint=active?NoticeText:T("Bildirimler","Notifications");
  notificationBell.ToolTip=hint;AutomationProperties.SetName(notificationBell,hint);
 }
 FrameworkElement SettingsHeading(TextBlock title,Button pick){
  var h=new Grid();
  title.HorizontalAlignment=HorizontalAlignment.Left;pick.HorizontalAlignment=HorizontalAlignment.Right;
  h.Children.Add(title);h.Children.Add(pick);
  var field=searchBox;
  field.BorderThickness=M();field.Background=System.Windows.Media.Brushes.Transparent;
  field.FontSize=15;field.Padding=M(4,8,2,8);field.VerticalContentAlignment=VerticalAlignment.Center;
  var hint=Txt(T("Ayarlarda ara","Search settings"),14,sub);hint.Margin=M(6);hint.IsHitTestVisible=false;
  var entry=new Grid();entry.Children.Add(field);entry.Children.Add(hint);
  var key=Flat("Ctrl+F",OpenSearch,Txt("Ctrl+F",12,sub));
  var wrap=Row(entry,key);var icon=Glyph("\uE721",16,violet);icon.Margin=M(0,0,6);DockPanel.SetDock(icon,Dock.Left);wrap.Children.Insert(1,icon);
  var border=Pill(wrap,"#191B2C",13);border.Padding=M(13,0,13,0);border.Height=43;
  border.HorizontalAlignment=HorizontalAlignment.Center;h.Children.Add(border);
  h.SizeChanged+=(s,e)=>{double w=e.NewSize.Width;border.Width=Math.Min(518,Math.Max(160,w-2*Math.Max(214,pick.ActualWidth+10)));};
  field.TextChanged+=(s,e)=>hint.Visibility=field.Text==""?Visibility.Visible:Visibility.Collapsed;
  field.GotKeyboardFocus+=(s,e)=>border.BorderBrush=C(violet);
  field.LostKeyboardFocus+=(s,e)=>border.BorderBrush=C("#473F4058");
  border.MouseLeftButtonDown+=(s,e)=>field.Focus();
  return h;
 }
 void SettingsPage(string[] glyphs){
  var lang=Select(new[]{T("Otomatik","Automatic")+" · "+(SystemLanguage=="tr"?"TR":"EN"),"Türkçe","English"},uiMode=="auto"?0:uiMode=="tr"?1:2,
   i=>Guard(()=>{SetUiMode(new[]{"auto","tr","en"}[i]);Meta();languageStatus="";Draw();}));
  lang.Width=165;lang.ToolTip=T("Başlatıcı dili","Launcher language")+" · Windows "+WindowsTag;
  Add(Row(Txt(T("Başlatıcı dili","Launcher language"),14,sub),lang));
  void Group(string name,params int[] indices){
   Section(name);var tiles=new UniformGrid{Columns=3};
   foreach(int id in indices){
    var icon=Glyph(id<glyphs.Length?glyphs[id]:id==17?"\uE895":id==19?"\uE8F1":"\uE790",19,violet);
    var b=Btn("",()=>NavigateJhx(id),card);b.Margin=M(0,0,9,9);b.Padding=M(16,16,16,16);
    b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
    var nameView=Fit(Line(icon,Txt(tabNames[id],15,ink,true)));nameView.StretchDirection=StretchDirection.DownOnly;nameView.HorizontalAlignment=HorizontalAlignment.Left;
    b.Content=Row(nameView,Glyph("\uE76C",12,sub));
    AutomationProperties.SetName(b,tabNames[id]);tiles.Children.Add(b);
   }
   Add(tiles);
  }
  Group(T("OYUN AYARLARI","GAME SETTINGS"),19,1,2,3,10,11,4,8,9);
  Group(T("KÜTÜPHANE VE BAŞLATICI","LIBRARY & LAUNCHER"),13,7,12,16,14,5,6,20,17);
 }
 void ReleasePage(){
  var releases=Btn(T("Tüm sürümler","All releases"),()=>Process.Start(new ProcessStartInfo("https://github.com/"+RepoId+"/releases"){UseShellExecute=true}));
  Add(Box(Row(Txt("JHX   v"+VersionLabel,22,ink,true),Line(upgrade,releases))));
  Section(T("BU SÜRÜMDE","IN THIS VERSION"));
  void Item(string icon,string title,string text){
   var p=Txt(text,14,sub);p.TextWrapping=TextWrapping.Wrap;p.Margin=M(0,8);
   Add(Box(Stack(Pair(icon,title,16),p)));
  }
  Item("\uE80F",T("Yeni ana sayfa","New home screen"),T("Hızlı ayarlar, görev kayıtları ve oyun süren artık ana sayfada. Animasyonları Görünüm bölümünden kapatabilirsin.","Find quick settings, mission saves and playtime on Home. Turn off animations under Appearance."));
  Item("\uE9F9",T("Shader hazırlığı","Shader preparation"),T("JHX grafik efektlerini ilk açılışta bilgisayarın için hazırlar. Hazır dosyalar sonraki açılışlarda yeniden kullanılır.","JHX prepares graphics effects for your PC on first launch. Prepared files are reused on subsequent launches."));
  Item("\uE774","Online",T("Oyuncu adını seçip sunuculara katıl. Hikâye kayıtların ayrı tutulur.","Choose your player name and join servers. Story saves stay separate."));
  Item("\uE74C",T("Topluluk modları","Community mods"),T("Modları kategoriye göre incele, gerekli bileşenleri kontrol et ve kurulumlarını yönet.","Browse mods by category, check requirements and manage installations."));
 }
}
