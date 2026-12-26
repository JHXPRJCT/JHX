using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class JHX {
 Lazy<BitmapImage> onlineWall=EmbeddedImage("online-wall.png");
 TextBox nameEditor,serverSearch;
 Action refreshDirectoryView;
 string serverChoice;
 PublicServer SelectedServer()=>directoryRows?.FirstOrDefault(s=>s.Choice==serverChoice&&s.Count<s.max_players);
 void PlayOnline(){
  if(page!=16||busy||launchGuard)return;
  if(!PlayerNameValid(playerDraft)){
   nameEditor?.Focus();Toast(PlayerHint);return;
  }
  var selected=SelectedServer();
  if(readingServers||selected==null){
   serverSearch?.Focus();Toast(readingServers?T("Sunucular aranıyor…","Finding servers…"):T("Önce listeden bir sunucu seç.","Choose a server from the list first."));return;
  }
  if((DateTime.UtcNow-lastDirectory).TotalMinutes>2){
   RefreshServers();Toast(T("Sunucu listesi güncelleniyor. Seçimini kontrol edip yeniden OYNA’ya bas.","Refreshing servers. Check your selection and press PLAY again."));return;
  }
  StartSession(null,selected);
 }
 FrameworkElement IdentityCard(){
  if(playerDraft==null)playerDraft=LastPlayerName();
  var field=nameEditor=new TextBox{Text=playerDraft,MaxLength=16,FontSize=23,FontWeight=FontWeights.SemiBold,
   Background=Brushes.Transparent,Foreground=Brushes.White,CaretBrush=C(mint),BorderThickness=M(),Padding=M(),Height=36,VerticalContentAlignment=VerticalAlignment.Center};
  string label=T("Oyuncu adı","Player name");AutomationProperties.SetName(field,label);field.ToolTip=PlayerHint;
  var ghost=Txt(T("Adını yaz","Enter name"),22,"#D8C8EB");ghost.IsHitTestVisible=false;ghost.Margin=M(2);
  var input=new Grid();input.Children.Add(field);input.Children.Add(ghost);
  var edit=Glyph("\uE70F",17,"#D9B6FF");edit.Margin=M(10,0,0,0);edit.IsHitTestVisible=false;
  var caption=Txt(T("OYUNCU ADI","PLAYER NAME"),13,"#D7B5FF",true);caption.Margin=M(2);
  var entry=Stack(caption,input);entry.VerticalAlignment=VerticalAlignment.Center;
  var line=Row(entry,edit);
  var cardBox=Pill(line,"#C2110D2A",18);cardBox.Padding=M(16,0,18,0);cardBox.Height=86;
  cardBox.MouseLeftButtonDown+=(s,e)=>field.Focus();
  var hint=Txt("",17,ink,true);var advice=Advice(hint);advice.ToolTip=PlayerHint;
  void Show(){
   bool ok=PlayerNameValid(playerDraft);
   ghost.Visibility=playerDraft==""?Visibility.Visible:Visibility.Collapsed;
   hint.Text=ok?T("Sunucuda bu adla görüneceksin.","Other players will see this name."):
     playerDraft==""?T("3–16 karakter  ·  A–Z, 0–9, _ veya -","3–16 characters  ·  A–Z, 0–9, _ or -"):
     T("Geçersiz ad · Kurallar için üzerine gel","Invalid name · Hover for rules");
   hint.Foreground=C(ok?"#8DFFDA":playerDraft==""?ink:"#FFD28A");
   cardBox.BorderBrush=C(!ok&&playerDraft!=""?"#E59D7A":field.IsKeyboardFocused?"#DB99FF":"#7369629A");
  }
  field.TextChanged+=(s,e)=>{playerDraft=field.Text;namePending=PlayerNameValid(playerDraft);QueueChanges();Show();};
  field.GotKeyboardFocus+=(s,e)=>Show();field.LostKeyboardFocus+=(s,e)=>Show();
  field.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Guard(()=>{if(PlayerNameValid(playerDraft)){FlushChanges();serverSearch?.Focus();}else Toast(PlayerHint);});}};
  Show();var box=Stack(cardBox,advice);box.Width=344;return box;
 }
 static Border Advice(TextBlock text){
  var tag=Box(text,"#D20F0C24",0,10);tag.Margin=M(0,9);tag.Padding=M(11,5,11,6);
  tag.Height=37;tag.HorizontalAlignment=HorizontalAlignment.Left;tag.VerticalAlignment=VerticalAlignment.Top;return tag;
 }
 // Only the three outlines of the embedded title are needed. WPF shares one
 // frozen vector drawing between page visits, including the offset shadow.
 static readonly Lazy<DrawingImage> OnlineInk=new Lazy<DrawingImage>(()=>{
  var svg=new System.Xml.XmlDocument{XmlResolver=null};
  using(var src=typeof(JHX).Assembly.GetManifestResourceStream("online-title.svg"))svg.Load(src);
  var paths=svg.GetElementsByTagName("path").Cast<System.Xml.XmlElement>()
    .Select(p=>Geometry.Parse("F0 "+p.GetAttribute("d"))).ToArray();
  var fills=svg.GetElementsByTagName("linearGradient").Cast<System.Xml.XmlElement>().Select(node=>{
   var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
   foreach(System.Xml.XmlElement stop in node.GetElementsByTagName("stop"))
    gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(stop.GetAttribute("stop-color")),
     double.Parse(stop.GetAttribute("offset"),System.Globalization.CultureInfo.InvariantCulture)));
   return (Brush)gradient;
  }).ToList();
  fills.Add(C("#FF009D"));
  var drawing=new DrawingGroup();
  using(var dc=drawing.Open()){
   dc.DrawRectangle(Brushes.Transparent,null,new Rect(40,156,960,432));
   dc.PushTransform(new TranslateTransform(2,6));
   var shadow=C("#45140B26");
   foreach(var path in paths)dc.DrawGeometry(shadow,null,path);
   dc.Pop();
   for(int i=0;i<paths.Length;i++)dc.DrawGeometry(fills[i],null,paths[i]);
  }
  var image=new DrawingImage(drawing);image.Freeze();return image;
 });
 static FrameworkElement OnlineWordmark(){
  var title=new Image{Source=OnlineInk.Value,Width=662,Height=222,Stretch=Stretch.Uniform,
   VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Left,IsHitTestVisible=false};
  AutomationProperties.SetName(title,"Online");return title;
 }
 void OnlinePage(DockPanel main){
  var wall=new Grid{IsHitTestVisible=false,Background=new ImageBrush(onlineWall.Value){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right,AlignmentY=AlignmentY.Top}};
  wall.Children.Add(new Border{Background=C(bg),Opacity=1-brightness/100*(1-shade/500)});
  wall.Children.Add(new Border{Background=Blend("#A50B081B","#000B081B",90),Height=153,VerticalAlignment=VerticalAlignment.Top});
  ((Grid)Content).Children.Insert(0,wall);
  var form=new Grid{Width=662,Height=780};
  form.Children.Add(OnlineWordmark());
  var identity=IdentityCard();identity.HorizontalAlignment=HorizontalAlignment.Right;identity.VerticalAlignment=VerticalAlignment.Top;identity.Margin=M(0,241);form.Children.Add(identity);
  play.HorizontalAlignment=HorizontalAlignment.Left;play.VerticalAlignment=VerticalAlignment.Top;play.Margin=M(0,244);form.Children.Add(play);
  var selectedText=Txt("",17,"#FFE3A0",true);selectedText.MaxWidth=270;
  var selectedHint=Advice(selectedText);selectedHint.Margin=M(0,336);form.Children.Add(selectedHint);
  var servers=ServerPanel(selectedText);servers.VerticalAlignment=VerticalAlignment.Bottom;form.Children.Add(servers);
  var host=Fit(form);host.HorizontalAlignment=HorizontalAlignment.Left;host.VerticalAlignment=VerticalAlignment.Bottom;
  var scene=new Grid();scene.Children.Add(host);main.Children.Add(scene);
  scene.SizeChanged+=(s,e)=>{
   double w=e.NewSize.Width,h=e.NewSize.Height,k=Math.Min(w/1672,h/858);
   host.Width=Math.Min(Math.Min(w*.51,Math.Max(662*k,535)),Math.Max(0,h-45*k)*662/780);
   host.Margin=M(34*k,0,0,24*k);
  };
  scene.Loaded+=(s,e)=>{
   Enter(form);
   if(!directoryFailed&&!readingServers&&(directoryRows==null||(DateTime.UtcNow-lastDirectory).TotalMinutes>2))RefreshServers();
  };
 }
 Border ServerPanel(TextBlock selectedText){
  var total=Txt("",15,mint,true);
  var search=serverSearch=new TextBox{Text=serverQuery,Background=Brushes.Transparent,Foreground=C(ink),CaretBrush=C(mint),BorderThickness=M(),Padding=M(4,0,4,0),FontSize=16,MaxLength=70,VerticalContentAlignment=VerticalAlignment.Center};
  string prompt=T("Sunucu ara","Find a server");AutomationProperties.SetName(search,prompt);
  var hint=Txt(prompt,16,"#C5BBD6");hint.Margin=M(6);hint.IsHitTestVisible=false;
  var field=new Grid();field.Children.Add(search);field.Children.Add(hint);
  var find=new DockPanel();find.Children.Add(Glyph("\uE721",16,sub));find.Children.Add(field);
  var filter=Pill(find,"#902F284D",10);filter.Width=185;filter.Height=38;filter.Padding=M(10,0,6,0);
  var refresh=Flat(T("Yenile","Refresh"),RefreshServers,Glyph("\uE72C",19));refresh.Width=refresh.Height=37;
  var privacy=T("Online ayrı kayıt kullanır. Sunucu IP adresini ve oyuncu adını görür. İstemcinin hata raporları varsayılan olarak açıktır. Yalnızca güvendiğin sunuculara katıl. Oyun içinde sunucular için F8’e bas.",
    "Online uses separate saves. Servers see your IP and player name. Client crash reports are on by default. Only join servers you trust. Press F8 in game for servers.");
  if(!File.Exists(P(OnlineMods+@"\sixm.dll")))privacy+=T("\nİlk katılımda istemci indirilir ve doğrulanır (17 MB).","\nThe client is downloaded and verified on first join (17 MB).");
  var infoButton=Flat(T("Bağlantı bilgisi","Connection info"),()=>MessageBox.Show(this,privacy,"JHX Online"),Glyph("\uE946",17,sub));infoButton.ToolTip=privacy;
  var heading=Row(Line(Txt(T("Sunucular","Servers"),23,ink,true),total),Line(filter,refresh));
  heading.Height=46;heading.Margin=M(0,0,0,8);
  var list=Stack();list.Height=256;
  var pos=Txt("",15,sub,true);
  Button prev=null,next=null;
  prev=Flat(T("Önceki","Previous"),()=>{serverOffset--;Render();},Glyph("\uE76B",15));
  next=Flat(T("Sonraki","Next"),()=>{serverOffset++;Render();},Glyph("\uE76C",15));
  prev.Height=next.Height=36;prev.Width=next.Width=36;
  var note=Txt(T("Sunucu, adını ve IP adresini görür.","Servers see your name and IP."),15,"#F5E9FF",true);
  var foot=Row(Line(infoButton,note),Line(prev,pos,next));foot.Margin=M(0,6);
  var box=Pill(Stack(heading,list,foot),"#DA100E24",22);box.BorderBrush=C("#635F558B");box.Padding=M(20,14,12,10);box.Height=383;
  void Render(){
   var q=Term(serverQuery.Trim());
   hint.Visibility=serverQuery==""?Visibility.Visible:Visibility.Collapsed;
   var all=directoryRows??new PublicServer[0];
   var rows=all.Where(x=>q.Length==0||Term(x.name+" "+x.join).Contains(q)).ToArray();
   const int perPage=4;
   int last=Math.Max(0,(rows.Length-1)/perPage);
   serverOffset=Math.Max(0,Math.Min(serverOffset,last));
   var chosenServer=SelectedServer();
   if(chosenServer==null||!rows.Contains(chosenServer)){serverChoice=null;chosenServer=null;}
   selectedText.Text=chosenServer?.name??T("Aşağıdan bir sunucu seç","Choose a server below");
   selectedText.Foreground=C(chosenServer==null?"#FFE3A0":"#8DFFDA");
   selectedText.ToolTip=chosenServer==null?null:chosenServer.name+" · "+chosenServer.join;
   refresh.IsEnabled=!readingServers;
   total.Text=readingServers?T("Aranıyor…","Searching…"):directoryFailed?"":all.Length+"  ·  "+all.Sum(x=>x.Count)+T(" oyuncu"," players");
   prev.IsEnabled=serverOffset>0;next.IsEnabled=serverOffset<last;
   pos.Text=(serverOffset+1)+" / "+(last+1);
   list.Children.Clear();
   if(rows.Length==0){
    var empty=Txt(readingServers?T("Sunucular aranıyor…","Finding servers…"):directoryFailed?T("Liste alınamadı. Yenile düğmesiyle tekrar dene.","Directory unavailable. Use Refresh to try again."):T("Eşleşen sunucu yok.","No matching servers."),17,sub);
    empty.Margin=M(8,28);list.Children.Add(empty);return;
   }
   foreach(var server in rows.Skip(serverOffset*perPage).Take(perPage)){
    bool full=server.Count>=server.max_players,active=server==chosenServer;
    var name=Txt(server.name,17,ink,true);
    var mode=server.Mode=="story"?T("Hikâye","Story"):server.Mode=="free"?T("Serbest","Free roam"):T("Topluluk","Community");
    var line=Txt(mode+"   ·   "+server.join,13,sub);line.Margin=M(0,2);
    var count=Txt(full?T("Dolu","Full"):server.Count+" / "+server.max_players,15,full?sub:mint,true);
    var mark=Glyph(active?"\uE73E":"\uE76C",15,active?mint:sub);
    var row=Row(Stack(name,line),Line(count,mark));
    var item=Flat(server.name,()=>{serverChoice=server.Choice;Render();play.Focus();},row);
    item.IsEnabled=!full&&!readingServers;item.Height=58;item.Margin=M(0,2,7,4);item.Padding=M(13,3,7,3);
    item.HorizontalContentAlignment=HorizontalAlignment.Stretch;item.Background=C(active?"#844B87":"#B32A2744");
    if(active){item.BorderBrush=C("#ED93EB");item.BorderThickness=new Thickness(1);}
    list.Children.Add(item);
   }
  }
  search.TextChanged+=(s,e)=>{serverQuery=search.Text;serverOffset=0;Render();};
  refreshDirectoryView=Render;Render();return box;
 }
}
