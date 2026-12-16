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
 FrameworkElement drawer,resultsBox,scrim;
 Button menuButton;
 void CloseLayers(){
  if(drawer==null)return;
  drawer.Visibility=resultsBox.Visibility=scrim.Visibility=Visibility.Collapsed;
  if(searchBox.Text!="")searchBox.Clear();
 }
 void ToggleMenu(){
  bool open=drawer.Visibility!=Visibility.Visible; CloseLayers();
  if(open){drawer.Visibility=scrim.Visibility=Visibility.Visible;RevealJhx(drawer);}
 }
 void JhxKeys(object s,KeyEventArgs e){
  if(e.Key==Key.Escape&&(scrim.Visibility==Visibility.Visible||searchBox.IsKeyboardFocused)){
   CloseLayers();menuButton.Focus();e.Handled=true;
  }
  if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){CloseLayers();searchBox.Focus();e.Handled=true;}
 }
 FrameworkElement ShellJhx(DockPanel main,DockPanel menu,ComboBox lang,string[] tabs){
  var outer=new DockPanel{Background=C(bg)};
  var bar=new DockPanel{Height=55,Background=C("#1A1929"),LastChildFill=true};
  DockPanel.SetDock(bar,Dock.Top);outer.Children.Add(bar);
  Button Icon(string glyph,string label,Action action,string tint="#E4D9F8"){
   var b=Btn("",action,"#302D43");b.Content=JhxSymbol(glyph,15,tint);b.Width=37;b.Height=37;b.Padding=M();
   b.ToolTip=label;AutomationProperties.SetName(b,label);return b;
  }
  menuButton=Icon("\uE700",T("Menü","Menu"),ToggleMenu);
  var logo=new Image{Source=Brand.Value,Width=121,Height=33,Stretch=Stretch.Uniform};
  var home=Btn("",()=>NavigateJhx(0),"Transparent");home.Content=logo;home.Padding=M(6,0,6);home.ToolTip=T("Ana sayfa","Home");
  var left=Line(menuButton,home);left.Margin=M(19,0,12);WindowChrome.SetIsHitTestVisibleInChrome(left,true);bar.Children.Add(left);
  var end=Line(lang);lang.Width=153;end.Margin=M(12,0,11);WindowChrome.SetIsHitTestVisibleInChrome(end,true);
  if(WindowChrome.GetWindowChrome(this)!=null){
   var minimize=Icon("\uE921",T("Küçült","Minimize"),()=>SystemCommands.MinimizeWindow(this));
   zoom=Btn("",()=>{if(WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(this);else SystemCommands.MaximizeWindow(this);},"#302D43");
   zoom.Width=zoom.Height=37;zoom.Padding=M();zoom.FontFamily=new FontFamily("Segoe MDL2 Assets");zoom.FontSize=13;SyncCaption();
   var close=Icon("\uE8BB",T("Kapat","Close"),Close,"#FFB6CE");close.Background=C("#472838");
   foreach(var b in new[]{minimize,zoom,close}){b.Margin=M(5,0);end.Children.Add(b);}
  }
  DockPanel.SetDock(end,Dock.Right);bar.Children.Add(end);
  var search=new DockPanel();
  var glass=JhxSymbol("\uE721",16,violet);glass.Margin=M(14,0,11);search.Children.Add(glass);
  var shortcut=Txt("Ctrl F",11,sub);shortcut.Margin=M(9,0,15);DockPanel.SetDock(shortcut,Dock.Right);search.Children.Add(shortcut);
  var hint=Txt(T("Ayarlarda ara","Search settings"),14,sub);
  var entry=new Grid();entry.Children.Add(hint);search.Children.Add(entry);
  var field=searchBox=new TextBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=C(ink),CaretBrush=C(violet),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center,MaxLength=80};
  AutomationProperties.SetName(field,hint.Text);entry.Children.Add(field);
  var pill=Box(search,"#29263B",0,20);pill.Height=39;pill.MaxWidth=462;pill.Margin=M(8,0,20);
  pill.BorderThickness=new Thickness(1);pill.BorderBrush=C("#433C57");
  WindowChrome.SetIsHitTestVisibleInChrome(pill,true);bar.Children.Add(pill);
  var layer=new Grid();outer.Children.Add(layer);layer.Children.Add(main);
  var shield=new Border{Background=C("#88090513")};scrim=shield;layer.Children.Add(shield);
  shield.MouseLeftButtonDown+=(s,e)=>{CloseLayers();e.Handled=true;};
  drawer=Box(menu,"#191A26",6,22);drawer.HorizontalAlignment=HorizontalAlignment.Left;drawer.Margin=M(10,8,0,10);layer.Children.Add(drawer);
  matches=Stack();
  resultsBox=Box(new ScrollViewer{Content=matches,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=367},"#252236",10,19);
  resultsBox.HorizontalAlignment=HorizontalAlignment.Center;resultsBox.Width=518;resultsBox.VerticalAlignment=VerticalAlignment.Top;resultsBox.Margin=M(0,5);
  layer.Children.Add(resultsBox);CloseLayers();
  field.GotKeyboardFocus+=(s,e)=>{if(drawer.Visibility==Visibility.Visible)CloseLayers();};
  field.TextChanged+=(s,e)=>{
   hint.Visibility=field.Text.Length==0?Visibility.Visible:Visibility.Hidden;
   drawer.Visibility=Visibility.Collapsed;
   bool show=!string.IsNullOrWhiteSpace(field.Text);
   resultsBox.Visibility=scrim.Visibility=show?Visibility.Visible:Visibility.Collapsed;
   if(show)SearchJhx(field.Text,tabs);
  };
  field.PreviewKeyDown+=(s,e)=>{
   if(matches.Children.Count==0||!(matches.Children[0] is Button first)||resultsBox.Visibility!=Visibility.Visible)return;
   if(e.Key==Key.Enter){first.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}
   if(e.Key==Key.Down){first.Focus();e.Handled=true;}
  };
  return outer;
 }
 static string Term(string value)=>new string(value.ToLowerInvariant().Replace('ı','i').Replace('İ','i').Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray()).Replace('_',' ');
 void Jump(int dest,int group,string key){
  CloseLayers();page=dest;
  if(key=="Photos"){ViewPhonePhotos();return;}
  if(dest==2)category=group;
  if(dest==11)perfGroup=group;
  Draw();
  if(key!=""){
   var row=body.Children.OfType<FrameworkElement>().FirstOrDefault(c=>c.Tag as string==key);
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
  void Entry(string name,int dest,int group=0,string key="",string keywords=""){
   var label=Term(name);var full=label+" "+Term(key+" "+keywords);
   if(words.All(full.Contains))items.Add((name,dest,group,key,Term(key)==Term(query)?-2:key!=""&&label.StartsWith(Term(query))?-1:words.All(label.Contains)&&key!=""?0:key!=""?1:2));
  }
  for(int i=0;i<tabs.Length;i++)Entry(tabs[i],i,0,"",new[]{"home oyna play","display ekran çözünürlük","graphics grafik","controls klavye keyboard","advanced","setup kurulum oyun yolu","sessions log","save backup yedek","shader cache","fps map","fg frame generation","performance","mods","mission saves","language dil türkçe","dlc ultimate vice city"}[i]);
  Entry(T("Fotoğraflar · F12","Photos · F12"),0,0,"Photos","kamera fotoğraf camera photos gallery");
  foreach(var opt in options)Entry(opt[en?3:2],2,Category(opt[0]),opt[0],opt[2]+" "+opt[3]);
  foreach(var x in SearchTerms)Entry(en?x.english:x.tr,x.page,x.group,x.key,x.tr+" "+x.english);
  foreach(var x in items.OrderBy(i=>i.rank).ThenBy(i=>i.name.Length)){
   var b=Btn("",()=>Jump(x.dest,x.group,x.key),"#302C44");b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   b.Content=Row(Txt(x.name,14,ink,true),Txt(x.key==""?"›":tabs[x.dest]+"    ›",12,violet));b.Margin=M(0,2,4,2);matches.Children.Add(b);
  }
  if(items.Count==0)matches.Children.Add(Txt(T("Eşleşen ayar yok","No matching settings")));
 }
}
