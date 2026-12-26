using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Threading.Tasks;
partial class JHX {
 int modCategory;
 bool onlyInstalled;
 string packMessage="";
 UniformGrid catalogGrid;
 string[] Categories=>en?new[]{"All","Homes","Vehicles","Character","Jobs","Economy","Gameplay","Graphics","Tools","Trainers"}:
   new[]{"Tümü","Ev ve yaşam","Araçlar","Karakter","Görevler","Ekonomi","Oynanış","Grafik","Destek","Trainer"};
 readonly Dictionary<string,Lazy<BitmapImage>> ModPhotos=new Dictionary<string,Lazy<BitmapImage>>();
 string ModWarning(string id){
  if(id=="beach"||id=="hotel")return T("Kaldırmadan önce oyunda Ctrl+Shift+F12’ye bas, harita simgesi kaybolunca kaydet ve çık. Bunları yaptın mı?",
   "Before removing, press Ctrl+Shift+F12 in game, check that the map icon disappears, save and exit. Have you done this?");
  if(id=="Homestead")return T("Önce araçlarını 38’e indir ve kaydet. 40 üzerindeki araçlar silinebilir. Devam edilsin mi?",
   "Reduce your collection to 38 vehicles and save first. Vehicles over 40 may be lost. Continue?");
  return "";
 }
 async void ManagePack(ModPack e,bool remove){
  if(!IsEnabled||busy)return;
  try{
   Idle();IsEnabled=false;packMessage="";status.Text=T("Dosyalar denetleniyor…","Checking files…");
   IProgress<int> bar=new Progress<int>(n=>{if(!IsEnabled)status.Text=T("İndiriliyor","Downloading")+"   "+n+"%";});
   if(e.mode=="setup"){
    var latest=await Task.Run(()=>LatestExtra(e));
    string path=await Task.Run(()=>ExtraArchive(latest,bar.Report));
    Process.Start(new ProcessStartInfo(System.IO.Path.GetDirectoryName(path)){UseShellExecute=true});
    packMessage=T("ZIP doğrulandı. Kurulum için paketin içindeki yönergeleri izle.","ZIP verified. Follow the setup instructions in the archive.");
   }else if(remove){
    await Task.Run(()=>ApplyExtra(e,null,true));packMessage=T("Kaldırıldı. Kayıtlar ve ayarlar korundu.","Removed. Saves and settings preserved.");
   }else{
    var prior=e.version;
    var target=e.Managed?await Task.Run(()=>LatestExtra(e)):e;
    await Task.Run(()=>InstallExtra(target,bar.Report));
    packMessage=(prior==target.tag?T("Güncel","Up to date"):T("Kuruldu","Installed"))+"  ·  "+target.tag;
   }
  }catch(Exception err){IsEnabled=true;Error(err);packMessage=T("İşlem tamamlanamadı.","Could not complete the action.");}
  finally{IsEnabled=true;Draw();}
 }
 void CatalogAction(string id,bool remove){
  Idle();
  var warning=ModWarning(id);
  if(remove&&warning!=""&&MessageBox.Show(this,warning,"JHX",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  packMessage=modMessage=hsMessage=nrMessage="";
  string action=remove?"remove":"install";
  if(id=="Homestead")HsAction(action);
  else if(id=="menu")ModAction(action);
  else if(id=="nr")ManageNr(action);
  else ManagePack(ExtraBy(id),remove);
 }
 string ModNeeds(string id){
  if(id=="core")return T("JHX · Hikâye modu","JHX · Story mode");
  if(id=="nr")return "NVIDIA RTX";
  if(id=="Homestead"||id=="menu")return T("JHX · Ek trainer gerekmez","JHX · No extra trainer");
  var m=ExtraBy(id);
  if(m.mode=="native")return T("JHX · Ek trainer gerekmez","JHX · No extra trainer");
  if(id=="wardrobe")return T("ViceHook veya VISE","ViceHook or VISE");
  if(id=="voices"||id=="voicesAlt")return T("ViceHook + servis + API anahtarı","ViceHook + service + API key");
  if(m.mode=="setup")return T("ViceHook · Elle kurulum","ViceHook · Manual setup");
  if(id=="chiev")return "VISE · ScriptHook VI";
  if(new[]{"kerosene","side","pets","fight","punch"}.Contains(id))return "VISE · ViceHook";
  return "VISE";
 }
 void ModsPage(){
  if(busy){ModPhotos.Clear();catalogGrid=null;browseList=null;browseInput=null;return;}
  if(browsingMods){BrowseMods();return;}
  browseList=null;browseInput=null;
  var categories=Categories;
  var chips=new WrapPanel();
  int shown=0,installedCount=0;
  if(modCategory==8&&!ExtraBy("core").Managed)modCategory=0;
  var summary=Txt("",14,mint,true);
  var installedOnly=Btn(T("Yalnızca kurulu","Installed only"),()=>{onlyInstalled=!onlyInstalled;Draw();},onlyInstalled?"#46395D":card,onlyInstalled?mint:ink);
  installedOnly.Padding=M(12,8,12,8);
  var folder=Btn(T("Mod klasörü","Mods folder"),()=>Open("mods"));folder.Padding=M(12,8,12,8);
  var browse=Btn(T("Topluluk","Community")+" · "+ModIndex.Value.Length+"  ›",()=>{browsingMods=true;Draw();},"#39314E",violet);
  browse.Padding=M(12,8,12,8);
  Add(Row(summary,Line(browse,installedOnly,folder)));
  for(int n=0;n<categories.Length;n++){
   if(n==8&&!ExtraBy("core").Managed)continue;
   int index=n;bool active=n==modCategory;
   var b=Btn(categories[n],()=>{modCategory=index;if(index==0)onlyInstalled=false;Draw();},active?violet:"#252539",active?bg:sub);
   b.FontSize=13;b.Padding=M(12,8,12,8);b.Margin=M(0,0,6,5);chips.Children.Add(b);
  }
  Add(chips);
  var message=new[]{packMessage,hsMessage,modMessage,nrMessage}.FirstOrDefault(s=>!string.IsNullOrEmpty(s));
  if(message!=null)Note(message);
  var grid=catalogGrid=new UniformGrid{Columns=Width>=1010?3:2};
  grid.SizeChanged+=(s,e)=>{int cols=e.NewSize.Width>=925?3:2;if(cols!=grid.Columns)grid.Columns=cols;};
  var colors=new[]{"",mint,"#FFBC84","#FF9CBE","#AAC6FF","#F8D679",violet,"#8AE1FA","#DFBDFF","#D5B6FF"};
  void Tile(string id,int cat,string name,string desc){
   ModPack e=null;bool manual=false,installed=false,available=true;
   string version="",note="";
   if(id=="Homestead"){
    note=T("H · Serbest dolaşım","H · Free roam");
    var info=HsInfo();version=info?[0];installed=info!=null||File.Exists(HsMod(HsDll))||File.Exists(HsMod(HsManifest))||File.Exists(HsMod(HsOwner));manual=installed&&info==null;
   }else if(id=="menu"){
    note=T("Tek oyunculu","Single player");
    var info=ModInfo();version=info?[0];installed=File.Exists(P(menuDll));manual=info==null&&(installed||Directory.Exists(P(stuff)));
   }else if(id=="nr"){
    var info=NrInfo();version=info?[0];installed=info!=null;available=Legacy||Modern;
    note=available?"RTX · 610 MB":T("RTX gerekli","RTX required");
   }else{
    e=ExtraBy(id);Local(e.state);
    manual=e.Manual;installed=e.Managed||manual;version=e.version;
    note=e.mode=="setup"?T("Ek kurulum","Extra setup"):e.mode=="addon"?T("VISE otomatik · Deneysel","Auto VISE · Experimental"):e.tag;
    if(e.mode=="base"&&!installed)return;
   }
   if(modCategory!=0&&cat!=modCategory)return;
   if(installed)installedCount++;
   if(onlyInstalled&&!installed)return;
   shown++;
   var photoKey="mod-"+(id=="voicesAlt"?"voices":id)+".jpg";
   if(!ModPhotos.TryGetValue(photoKey,out var picture))ModPhotos.Add(photoKey,picture=EmbeddedImage(photoKey));
   var photo=new Border{Height=128,CornerRadius=new CornerRadius(12,12,0,0),Background=new ImageBrush(picture.Value){Stretch=Stretch.UniformToFill,AlignmentY=cat==9?AlignmentY.Top:AlignmentY.Center}};
   var fade=new Border{CornerRadius=photo.CornerRadius,Background=new LinearGradientBrush(Color.FromArgb(0,21,19,32),Color.FromArgb(205,19,18,30),90)};
   var badge=Box(Txt(categories[cat],11,colors[cat],true),"#E2191928",6,7);
   badge.HorizontalAlignment=HorizontalAlignment.Left;badge.VerticalAlignment=VerticalAlignment.Bottom;badge.Margin=M(10,0,0,8);
   fade.Child=badge;photo.Child=fade;
   photo.Cursor=System.Windows.Input.Cursors.Hand;photo.ToolTip=T("Görseli büyüt","Enlarge preview");
   photo.MouseLeftButtonUp+=(s,a)=>{
    var view=new Window{Owner=this,Title=name,Width=Math.Min(990,Width),Height=Math.Min(650,Height),WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=C(bg),Content=new Image{Source=picture.Value,Stretch=Stretch.Uniform}};
    view.KeyDown+=(w,k)=>{if(k.Key==System.Windows.Input.Key.Escape)view.Close();};DialogMotion(view);view.ShowDialog();
   };
   var heading=Txt(name,16,ink,true);heading.ToolTip=name;
   var meta=Txt(manual?T("Elle kuruldu","Manual install"):installed?T("Kurulu · ","Installed · ")+version:note,11,installed?mint:sub,true);
   meta.Margin=M(0,4,0,5);
   var descText=Txt(desc,13,sub);descText.TextWrapping=TextWrapping.Wrap;descText.Height=56;descText.LineHeight=18;descText.ToolTip=desc;
   var actions=Line();actions.Height=37;
   Button ActionButton(string caption,Action handler,bool primary=false,bool danger=false){
    var btn=Btn(caption,handler,primary?violet:danger?"#432835":"#302F44",primary?bg:danger?"#FFBACE":ink);
    btn.MinWidth=primary?86:62;btn.Padding=M(11,7,11,7);btn.FontSize=13;btn.Margin=M(0,0,6,0);AutomationProperties.SetName(btn,name+" · "+caption);
    actions.Children.Add(btn);return btn;
   }
   if(manual)ActionButton(T("Klasörü aç","Open folder"),()=>Open(e?.folder??"mods"));
   else{
    string label=e?.mode=="setup"?T("Paketi indir","Download ZIP"):installed?T("Güncelle","Update"):T("Kur","Install");
    var go=ActionButton(label,()=>CatalogAction(id,false),!installed);go.IsEnabled=available;
    if(e?.mode=="addon")go.ToolTip=T("Ortak mod desteğini gerekirse otomatik kurar. Yalnızca hikâye modunda çalışır.","Automatically installs shared support when needed. Story mode only.");
    if(installed&&id=="nr"){
     var on=Read(P(NrSwitch))=="1";
     ActionButton(on?T("Kapat","Off"):T("Aç","On"),()=>{Idle();Write(P(NrSwitch),on?"0":"1");Draw();}).IsEnabled=available||on;
    }
    if(installed)ActionButton(T("Kaldır","Remove"),()=>CatalogAction(id,true),false,true);
   }
   var needs=Txt(T("Gereken · ","Needs · ")+ModNeeds(id),12,mint,true);
   needs.ToolTip=needs.Text;needs.Margin=M(0,0,0,7);
   var details=Stack(heading,meta,descText,needs,actions);details.Margin=M(14,11,14,10);
   var tile=Box(Stack(photo,details),card,0,12);tile.Tag=id;tile.Margin=M(5,3,5,8);grid.Children.Add(tile);
  }
  Tile("Homestead",1,T("Ev ve garaj","Homes and garages"),T("Serbest dolaşımda yaya iken H ile ev al, döşe ve garajını düzenle. Sonra elle kaydet.","Press H on foot to buy and furnish homes and manage garages. Save manually."));
  Tile("kerosene",9,"Kerosene · F4",T("Araç, karakter ve ışınlanma seçenekleri için F4’e bas. Türkçe menü desteği var.","Press F4 for vehicle, character and teleport options. Includes Turkish menus."));
  Tile("fpv",2,T("FPV drone","FPV drone"),T("Uçuş menüsü için 2’ye bas. Kalkış için 1’i basılı tut. Kamerayı değiştirip şehri yukarıdan izle.","Press 2 for the flight menu. Hold 1 to take off. Switch cameras to explore from above."));
  Tile("taxi",4,T("Taksi şoförü","Taxi driver"),T("Uyumlu bir araca bin ve T ile vardiyaya başla. Yolcuları zamanında bırakıp bahşiş kazan.","Press T in a supported car to pick up passengers and earn tips for smooth driving."));
  Tile("boat",2,T("Tekne ve marina","Boats and marina"),T("İskelede tekneni kaydet, boya veya sat. Sakladığın tekneyi telefonla geri çağır.","Register, paint or sell boats at the marina. Call a stored vessel from your phone."));
  Tile("makeup",3,T("Kalıcı makyaj","Lasting makeup"),T("Makyajın yüzme, duş ve uykudan sonra da kalır. Aynadan değiştirebilirsin.","Keep your makeup after a swim, a shower or sleep. Change it at a mirror."));
  Tile("flames",2,T("Egzoz alevleri","Exhaust flames"),T("Egzoz patladığında seçtiğin renkte alev çıkar. Shift + K ile aç veya kapat.","See flames in your chosen colour when the exhaust pops. Toggle with Shift + K."));
  Tile("market",5,T("Telefon borsası","Stock market"),T("Telefondan fiyatları takip et ve oyun içi paranla hisse alıp sat.","Follow prices on your phone and trade shares using in-game money."));
  Tile("contract",4,T("Sözleşmeler · Beta","Contracts · Beta"),T("Telefonuna gelen görevlerde kılık değiştir ve dört bölümlük bir hikâyeyi tamamla.","Take contracts on your phone and use disguises through a four-chapter story."));
  Tile("world",9,"WorldSmith Trainer VI · F8",T("Araç çağır, havayı ve saati değiştir. Güç antrenmanı da F8 kullanır.","Spawn vehicles and change the weather or time. Strength training also uses F8."));
  Tile("muscle",3,T("Güç antrenmanı","Strength training"),T("Spor salonunda iki karakteri ayrı ayrı 10. seviyeye kadar geliştir. Menü için F8.","Train both characters up to level 10 at the gym. Press F8 for the menu."));
  Tile("rent",5,T("Kira geliri","Rental income"),T("Dükkân satın al, telefonundan mülklerini takip et ve her oyun günü kira topla.","Buy businesses, track properties on your phone and collect rent each game day."));
  Tile("beach",1,T("Key Lento evi","Key Lento house"),T("İlk bölümden sonra evi, yatağı ve depoyu yeniden kullan. Kaldırmadan önce Ctrl + Shift + F12.","Use the home, bed and stash again after chapter one. Ctrl + Shift + F12 before removal."));
  Tile("hotel",1,T("Starlet Motel","Starlet Motel"),T("İkinci bölümden sonra 06 numaralı odaya geri dön. Kaldırmadan önce Ctrl + Shift + F12.","Reopen room 06 after chapter two. Press Ctrl + Shift + F12 before removal."));
  Tile("mirror",3,T("Ayna ve saç stilleri","Mirror hairstyles"),T("Kaydettiğin saç stilleri arasında aynadan geçiş yap.","Switch between your saved hairstyles at a mirror."));
  Tile("glove",3,T("Eldivenler","Gloves"),T("Gardıropta Aksesuarlar bölümünden iş, spor ve taktik eldivenleri dene.","Try work, sports and tactical gloves under Accessories in your wardrobe."));
  Tile("bag",3,T("Çanta koleksiyonu","Bag collection"),T("Gardıropta 19 çanta arasından seçim yap. Her kombine ayrı bir çanta kaydet.","Choose from 19 bags in the wardrobe and save a different bag with each outfit."));
  Tile("wardrobe",3,T("Geniş gardırop","Expanded wardrobe"),T("Kıyafetler, saçlar ve dövmeler. Paket indirilir. Ayrı kurulumda bir sürüm seçmen gerekir.","Clothes, hairstyles and tattoos. Download the ZIP and choose a version in its setup."));
  Tile(CanUseDLSS?"voices":"voicesAlt",6,T("Sesli sohbet · NPC","Voice chat · NPCs"),T("Karakterlerle konuş. Ayrı servis, API anahtarı ve ek disk alanı gerekir.","Talk to characters. Requires a separate service, API key and additional disk space."));
  Tile("menu",9,"Menyoo DX12 · F7",T("F7 veya R1 + ↓ ile tek oyunculu araç ve karakter seçeneklerine ulaş.","Press F7 or R1 + ↓ for single-player character and vehicle options."));
  Tile("nr",7,T("Görüntü filtresi","Image filter"),T("Harici RTX filtresi. Kurulumdan sonra ayrıca açılır. FPS düşebilir, VRAM kullanımı artabilir.","External RTX filter. Enable separately after install. May lower FPS and increase VRAM use."));
  Tile("fight",6,T("Dövüş kulübü","Fight Club VI"),T("Saat 22.00’den sonra ringe çık. Euphoria ile birlikte kullanma.","Join a fight after 10 PM. Avoid combining with Euphoria."));
  Tile("pets",6,T("Evcil hayvanlar","Pet companions"),T("Silah çarkından hayvanını çağır, komut ver ve görünüşünü değiştir.","Call your pet from the weapon wheel, issue commands and change its coat."));
  Tile("punch",6,T("Yakın dövüş","Combat styles"),T("Yumruk ve tekme hareketlerini değiştir. Tekme mesafesini ayarlardan düzenle.","Change unarmed moves and adjust kick range in settings."));
  Tile("side",4,T("Yan görev haritası","Side mission markers"),T("57 konumu haritada göster. Ctrl + Alt + 7 ile aç, Ctrl + Alt + 8 ile ayarla.","Show 57 mission locations. Toggle with Ctrl + Alt + 7 and configure with Ctrl + Alt + 8."));
  Tile("chiev",9,"Chiev VI · F4",T("Araç, hava ve karakter menüsü. Kerosene ile aynı tuşu kullanır. Birini seç.","Control vehicles, weather and your character. Shares F4 with Kerosene. Choose one."));
  Tile("mango",9,"MangoMenu · F11",T("Araç seçenekleri ve favori çarkı. ZIP içindeki kurulum adımlarını izle.","Vehicle options and a favorites wheel. Follow the ZIP instructions."));
  Tile("nmod",9,"nModMenu · F2",T("Karakter ve araç menüsü. Paketteki eşleşen ViceHook sürümüyle elle kurulur.","Character and vehicle menu. Manual setup with its matching ViceHook."));
  Tile("race",2,T("FPV drone yarışı","Vice City FPV"),T("F3 ile uç, F1 ile parkur seç. Ayrı model kurulumu için paketteki kılavuzu izle.","Fly with F3, choose a track with F1. Follow the included model setup guide."));
  Tile("core",8,T("Hikâye mod desteği","Story mod support"),T("Diğer modlarla otomatik kurulur. Kaldırmak için önce bağlı modları kaldır.","Installed with story add-ons. Remove dependent mods before removing support."));
  summary.Text=shown+T(" mod"," mods")+"    /    "+installedCount+T(" kurulu"," installed");
  if(shown==0)Note(T("Bu filtrede mod yok. Tümü ile bütün listeyi görebilirsin.","No matching mods. Select All to see the full library."));
  else Add(grid);
  Note(T("Kapaklarda mod sayfalarından görüntüler ve özel çizimler kullanıldı. Modlar tek oyunculu içindir. Deneysel modlar ortak desteği otomatik indirir. Değişiklikten önce oyunu kapat.","Previews include mod screenshots and custom artwork. Mods are for single player. Experimental mods download shared support automatically. Close the game before changes."));
 }
}
