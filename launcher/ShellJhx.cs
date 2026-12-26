using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Automation;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
partial class JHX {
 TextBox searchBox;
 StackPanel matches;
 FrameworkElement resultsBox,scrim;
 Button menuButton,notificationBell;
 Border notificationDot;
 int previousSection=-1;
 string[] tabNames;
 void CloseLayers(){
  if(resultsBox==null)return;
  resultsBox.Visibility=scrim.Visibility=Visibility.Collapsed;
  if(searchBox.Text!="")searchBox.Clear();
 }
 void ToggleMenu()=>NavigateJhx(18);
 void OpenSearch(){
  if(busy||resultsBox==null)return;
  if(page!=18){resultsBox.Visibility=scrim.Visibility=Visibility.Visible;Enter(resultsBox,true);}searchBox.Focus();searchBox.SelectAll();
 }
 void JhxKeys(object s,KeyEventArgs e){
  if(busy)return;
  if(e.Key==Key.Escape){
   if(scrim.Visibility==Visibility.Visible){CloseLayers();menuButton.Focus();}
   else if(page!=0)NavigateJhx(0);
   e.Handled=true;
  }
  if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){OpenSearch();e.Handled=true;}
 }
 FrameworkElement ShellJhx(DockPanel main,string[] tabs){
  tabNames=tabs;
  var shell=new Grid{Background=C(bg),ClipToBounds=true};
  var outer=new DockPanel();
  if(page!=0&&page!=16) {
   var art=new Border{VerticalAlignment=VerticalAlignment.Top,Height=181,Opacity=.38,IsHitTestVisible=false,
    Background=new ImageBrush(Beach.Value){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Top},OpacityMask=Blend("#FF000000","#00000000",90)};
   shell.Children.Add(art);
  }
  shell.Children.Add(outer);
  var bar=new Grid{Width=1672,Height=83,Background=Brushes.Transparent};
  var header=Fit(bar);DockPanel.SetDock(header,Dock.Top);outer.Children.Add(header);NativeCaption(header);
  var logo=Wordmark();
  var home=Flat(T("Ana Sayfa","Home"),()=>NavigateJhx(0),logo);home.HorizontalAlignment=HorizontalAlignment.Left;home.Margin=M(39);
  bar.Children.Add(home);
  var active=page==0?0:page==16?1:page==17?3:2;
  var tabsGrid=new Grid{Width=738,Height=49,HorizontalAlignment=HorizontalAlignment.Left,Margin=M(337)};
  var select=Pill(null,"#C3333247",16);select.Width=178;select.HorizontalAlignment=HorizontalAlignment.Left;
  select.BorderBrush=C("#66575575");var pos=new TranslateTransform(185*active,0);select.RenderTransform=pos;
  tabsGrid.Children.Add(select);var prior=previousSection;previousSection=active;
  if(prior>=0&&prior!=active&&MotionAllowed)pos.BeginAnimation(TranslateTransform.XProperty,Ease(prior*185,active*185,245));
  var labels=new[]{T("Ana Sayfa","Home"),"Online",T("Ayarlar","Settings"),T("Güncellemeler","Updates")};
  for(int n=0;n<4;n++){
   int i=n;var glyph=new[]{"\uE80F","\uE774","\uE713","\uE895"}[i];
   var btn=Flat(labels[i],()=>NavigateJhx(new[]{0,16,18,17}[i]),Pair(glyph,labels[i],18));
   btn.Height=48;btn.Width=178;btn.HorizontalAlignment=HorizontalAlignment.Left;btn.Margin=M(i*185);
   tabsGrid.Children.Add(btn);if(i==2)menuButton=btn;
  }
  bar.Children.Add(tabsGrid);
  Button Icon(string code,string text,Action go){
   var b=Flat(text,go,Glyph(code,22));b.Width=43;b.Height=48;return b;
  }
  var search=Icon("\uE721",T("Ayarlarda ara","Search settings")+" · Ctrl+F",OpenSearch);
  var bell=new Grid{Width=38,Height=38};bell.Children.Add(Glyph("\uEA8F",25));
  notificationDot=Box(null,"#EC2B98",0,6);notificationDot.Width=notificationDot.Height=11;
  notificationDot.VerticalAlignment=VerticalAlignment.Top;notificationDot.HorizontalAlignment=HorizontalAlignment.Right;
  bell.Children.Add(notificationDot);
  notificationBell=Flat(T("Bildirimler","Notifications"),()=>NavigateJhx(17),bell);SyncBell();
  var face=new Border{Width=44,Height=44,CornerRadius=new CornerRadius(22),BorderBrush=C("#DB8DCA"),BorderThickness=new Thickness(1.5),
    Background=new ImageBrush(Coast.Value){Stretch=Stretch.UniformToFill}};
  var nick=Txt(ProfileCaption,17,ink,true);nick.MaxWidth=145;
  var profile=Flat(ProfileTitle,ChooseProfile,Line(face,nick,Glyph("\uE70D",13,"#EDD7FF")));profile.IsEnabled=!busy;
  var end=Line(search,notificationBell,Rule(),profile);
  var keys=WindowKeys();keys.Margin=M(8,0,0,0);end.Children.Add(keys);
  end.HorizontalAlignment=HorizontalAlignment.Right;end.Margin=M(0,0,27);bar.Children.Add(end);
  foreach(UIElement el in new UIElement[]{home,tabsGrid,end})WindowChrome.SetIsHitTestVisibleInChrome(el,true);
  header.Loaded+=(s,e)=>{if(prior<0){Enter(bar,false,0,true);Enter(logo,true);}};
  var layer=new Grid();outer.Children.Add(layer);layer.Children.Add(main);
  var shield=new Border{Background=C("#AC090915")};scrim=shield;layer.Children.Add(shield);
  shield.MouseLeftButtonDown+=(s,e)=>{CloseLayers();e.Handled=true;};
  var field=searchBox=new TextBox{Background=C(card),Foreground=C(ink),CaretBrush=C(mint),BorderBrush=C("#565075"),Padding=M(12,11,12,11),FontSize=16,MaxLength=80};
  AutomationProperties.SetName(field,T("Ayarlarda ara","Search settings"));
  matches=Stack();
  var list=new ScrollViewer{Content=matches,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=348};
  resultsBox=Box(page==18?Stack(list):Stack(field,list),"#201F32",12,16);
  resultsBox.HorizontalAlignment=HorizontalAlignment.Center;resultsBox.Width=518;resultsBox.VerticalAlignment=VerticalAlignment.Top;resultsBox.Margin=M(0,page==18?64:12);if(page==18){shield.Margin=M(0,61);shield.Background=C("#72090915");}
  layer.Children.Add(resultsBox);CloseLayers();toastHost=new Grid{IsHitTestVisible=false};layer.Children.Add(toastHost);
  field.TextChanged+=(s,e)=>{
   if(!string.IsNullOrWhiteSpace(field.Text)){resultsBox.Visibility=scrim.Visibility=Visibility.Visible;SearchJhx(field.Text,tabs);}
   else {matches.Children.Clear();if(page==18)resultsBox.Visibility=scrim.Visibility=Visibility.Collapsed;}
  };
  field.PreviewKeyDown+= (s,e)=>{
   if(matches.Children.Count==0||!(matches.Children[0] is Button first)||resultsBox.Visibility!=Visibility.Visible)return;
   if(e.Key==Key.Enter){first.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}
   if(e.Key==Key.Down){first.Focus();e.Handled=true;}
  };
  return shell;
 }
 static string Term(string value)=>new string(value.ToLowerInvariant().Replace('ı','i').Replace('İ','i').Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray()).Replace('_',' ');
 void Jump(int dest,int group,string key){
  CloseLayers();page=dest;
  if(dest==2)category=group;
  if(dest==12){browsingMods=false;modCategory=0;onlyInstalled=false;}
  if(dest==11)perfGroup=group;
  Draw();
  if(key=="edition"&&edition!=null){edition.Focus();return;}
  if(key!=""){
   var row=(dest==12&&catalogGrid!=null?catalogGrid.Children:body.Children).OfType<FrameworkElement>().FirstOrDefault(c=>c.Tag as string==key);
   if(row!=null){
    if(row is Border border){border.BorderThickness=new Thickness(2);border.BorderBrush=C(violet);}
    Dispatcher.BeginInvoke(new Action(()=>row.BringIntoView()),System.Windows.Threading.DispatcherPriority.Loaded);
   }
  }
  RevealJhx(body);
 }
 void SearchJhx(string query,string[] tabs){
  matches.Children.Clear();
  if(matches.Parent is ScrollViewer host)host.ScrollToTop();
  var words=Term(query).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
  var items=new List<(string name,int dest,int group,string key,int rank)>();
  void Entry(string name,int dest,int group=0,string key="",string keywords="",bool searchKey=true){
   var label=Term(name);var full=label+" "+Term((searchKey?key:"")+" "+keywords);
   if(words.All(full.Contains))items.Add((name,dest,group,key,Term(key)==Term(query)?-2:key!=""&&label.StartsWith(Term(query))?-1:words.All(label.Contains)&&key!=""?0:key!=""?1:2));
  }
  Entry("Ultimate Edition",0,0,"edition","dlc vice city ek içerik");
  for(int i=0;i<tabs.Length;i++)if(i!=15)Entry(tabs[i],i,0,"",new[]{"home oyna play","display ekran çözünürlük","graphics grafik","controls klavye keyboard","advanced","setup kurulum oyun yolu","sessions log","save backup yedek","shader cache","fps map","fg frame generation","performance","mods","mission saves","language dil türkçe","","sunucu oyuncu multiplayer online server fluxer çevrimiçi","update sürüm","ayarlar settings","presets quick settings hızlı ayarlar hazır ayarlar profil","görünüm animasyon parallax"}[i]);
  Entry(T("Telefon fotoğrafları · F12","Phone photos · F12"),7,0,"Photos","telefon kamera fotoğraf phone camera photos gallery");
  foreach(var opt in options)Entry(opt[en?3:2],2,Category(opt[0]),opt[0],opt[2]+" "+opt[3]);
  foreach(var x in SearchTerms)Entry(en?x.english:x.tr,x.page,x.group,x.key,x.tr+" "+x.english);
  foreach(var x in MemoryFlags)Entry(en?x.english:x.tr,11,1,x.key,x.tr+" "+x.english,searchKey:false);
  foreach(var x in items.OrderBy(i=>i.rank).ThenBy(i=>i.name.Length)){
   var b=Btn("",()=>Jump(x.dest,x.group,x.key),"#302C44");b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   b.Content=Row(Txt(x.name,14,ink,true),Txt(x.key==""?"›":tabs[x.dest]+"    ›",12,violet));b.Margin=M(0,2,4,2);matches.Children.Add(b);
  }
  if(items.Count==0)matches.Children.Add(Txt(T("Eşleşen ayar yok","No matching settings")));
 }
}
