using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
partial class JHX {
 string Fingerprint=>gpu+"|"+vram+"|"+ram+"|"+threads;
 List<string[]> options=new List<string[]>();
 void ReadOptions(){
  using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("options.tsv"))){
   string l;while((l=sr.ReadLine())!=null){
    var a=l.Split('\t');if(a.Length<6)continue;
    options.Add(a);defaults[a[0]]="default";
   }
  }
 }
 Slider Slide(string key,string label,string values,string labels=null,Action changed=null,string tip=null){
  string[] vals=values.Split('|');string[] names=labels==null?vals.Select(x=>x=="0"?"0":NameFor(x)).ToArray():labels.Split('|');
  int i=Math.Max(0,Array.IndexOf(vals,v[key]));
  var readout=Txt(names[i],14,violet,true);var h=Row(Txt(label,14,ink,true),readout);
  var sl=new Slider{Minimum=0,Maximum=vals.Length-1,Value=i,IsSnapToTickEnabled=true,TickFrequency=1,SmallChange=1,LargeChange=1,IsMoveToPointEnabled=true,Margin=M(0,9,0,1),Foreground=C(violet)};
  sl.ValueChanged+=(s,e)=>{int n=(int)Math.Round(sl.Value);v[key]=vals[n];readout.Text=names[n];if(MotionAllowed)readout.BeginAnimation(OpacityProperty,Ease(.65,1,145));ProfileEdited();Update();changed?.Invoke();};
  var b=Box(Stack(h,sl));b.Tag=key;b.ToolTip=tip;b.Padding=M(17,11,17,10);Add(b);return sl;
 }
 const string scales="ultra performance|performance|balanced|quality|ultra quality|native";
 string ScaleText=>en?"Ultra Performance|Performance|Balanced|Quality|Ultra Quality|Native 1:1":"Ultra Performans|Performans|Dengeli|Kalite|Ultra Kalite|Native 1:1";
 void Display(){
  Field("console",T("Konsol","Console"),"series-s|series-x");
  var resCb=Field("RESOLUTION",T("Çıktı çözünürlüğü","Output resolution"),res);
  Field("DISPLAY_MODE",T("Ekran modu","Display mode"),"borderless|windowed");
  Field("FRAME_RATE",T("FPS sınırı","Frame limit"),fps);
  var up=Field("UPSCALER",T("Ölçekleme","Upscaler"),"off|dlss|fsr|xess");
  var xeReady=new Lazy<bool>(()=>XeFolder()!=null);
  var hint=Txt("",13,mint,true);
  Slider scale=null,sharpness=null;
  ComboBox history=null;
  Action sync1080=null;
  Action update=()=>{
    sync1080?.Invoke();
    bool active=v["UPSCALER"]!="off";scale.IsEnabled=active;
    if(sharpness!=null)sharpness.IsEnabled=active&&v["UPSCALER"]!="xess";
    if(history!=null)history.IsEnabled=v["UPSCALER"]=="dlss";
    var dim=v["RESOLUTION"].Split('x');
    int i=Array.IndexOf(scales.Split('|'),v["UPSCALER_SCALE"]);
    if(i<0||dim.Length!=2)return;
    double ratio=new[]{1.0/3,.5,.58,2.0/3,.77,1}[i];
    Func<string,string> pixels=x=>(16*Math.Min(int.Parse(x)/16,Math.Floor(int.Parse(x)*ratio/16+.5))).ToString();
    hint.Text=active?T("Tahmini iç çözünürlük   ","Estimated render size   ")+pixels(dim[0])+" × "+pixels(dim[1])+"    →    "+v["RESOLUTION"]:T("Ölçekleme kapalı. İç çözünürlüğü Grafik bölümünden seç.","Upscaler off. Set the game render scale in Graphics.");
    if(v["UPSCALER"]=="xess")hint.Text+="\n"+(xeReady.Value?T("Intel XeSS bulundu · Keskinliği oyun yönetir.","Intel XeSS found · Game-managed sharpening."):T("XeSS eksik · bin/xess/libxess.dll","XeSS missing · bin/xess/libxess.dll"));
  };
  scale=Slide("UPSCALER_SCALE",T("Görüntü kalitesi","Image quality"),scales,ScaleText,update);
  Add(hint);sync1080=Quick1080();resCb.SelectionChanged+=(s,e)=>update();up.SelectionChanged+=(s,e)=>update();
  sharpness=Slide("SHARPENING",T("Keskinlik","Sharpening"),"off|0.1|0.2|0.3|0.4|0.5|0.6|0.7|0.8|0.9|1",T("Kapalı|0,1|0,2|0,3|0,4|0,5|0,6|0,7|0,8|0,9|1","Off|0.1|0.2|0.3|0.4|0.5|0.6|0.7|0.8|0.9|1"));
  history=Field("JHX_HISTORY_GAP",T("DLSS · Duraklama sonrası iz","DLSS · Trails after a pause"),flags,T("Otomatik|Geçmişi sıfırla|Kapalı","Auto|Reset history|Off"));
  history.ToolTip=T("250 ms ve üzerindeki karelerden sonra eski görüntünün taşınmasını azaltır.","Resets temporal history after frames of 250 ms or longer.");
  update();
  Field("REFLEX","NVIDIA Reflex","off|on|boost");
  Field("TEXTURE_DETAIL",T("Doku ayrıntısı","Texture detail"),"default|full|1 level down|2 levels down",T("Varsayılan|Tam|1 seviye düşük|2 seviye düşük","Default|Full|1 level down|2 levels down"));
  Slide("EXPOSURE",T("Pozlama","Exposure"),"default|-2.0|-1.5|-1.0|-0.75|-0.5|-0.25|0.0|+0.25|+0.5|+0.75|+1.0|+1.5|+2.0");
  Note(T("DLSS, FSR ve XeSS iç boyutları 16 piksele hizalar. Tam 1080p için ölçeklemeyi kapatıp oyun işleme ölçeğini 1/1 seç.","DLSS, FSR and XeSS align render dimensions to 16 pixels. For full 1080p, disable upscaling and set the game render scale to 1/1."));
 }
 int category;
 int Category(string k){
   if(Regex.IsMatch(k,"^(rt_|shadow_|directional_|local_shadow|world_height|global_illumination|lighting_)"))return 1;
   if(Regex.IsMatch(k,"^(tex_|texture_|max_tex|manual_mip)"))return 2;
   if(Regex.IsMatch(k,"^(water_|volumetrics|tree_|grass_|vehicle_|ped_|lod_|imposter|decoration|hair_)"))return 3;
   return 0;
 }
 void GraphicsPage(){
  var cats=en?new[]{"Image & effects","Lighting & shadows","Textures","World & traffic","All settings"}:new[]{"Görüntü ve efektler","Işık ve gölgeler","Dokular","Dünya ve trafik","Tüm ayarlar"};
  var filter=Select(cats,category,i=>{category=i;Draw();});filter.Width=230;
  Add(Row(Txt(T("OYUN İÇİ AYARLAR","IN-GAME SETTINGS"),12,violet,true),filter));
  if(category==0||category==1||category==4){
   var night=Field("nightLighting",T("Gece ışık titremesi","Night light flicker"),"0|1",T("Kapalı|Azalt (deneysel)","Off|Reduce (experimental)"));
   night.SelectionChanged+=(s,e)=>Draw();
   Note(T("Açıkken aydınlatma ve küresel aydınlatmada Düşük ve Varsayılan yerine Orta uygulanır. GPU yükü artabilir. Oyunu yeniden başlat.","Uses Medium for Low or Default lighting and global illumination. GPU load may increase. Restart the game."));
  }
  Note(T("Açıklama için ayarın üzerinde bekle. Deneysel seçeneklerin etkisi sahneye göre değişebilir.","Hover for details. Experimental settings may have no visible effect in some scenes."));
  foreach(var a in options){
   if(category!=4&&category!=Category(a[0]))continue;
   var title=a[en?3:2];var tip=a[en?5:4];
   if(a[0]=="rt_local_shadows"){
    Note(T("Yerel RT gölgeleri bir sonraki oyun açılışında değişir.","Local RT shadows change at the next game launch."));
    var guard=Field("localShadowGuard",T("RT yerel gölge koruması","Local RT shadow guard"),"0|1",T("Kapalı|Otomatik","Off|Auto"));
    guard.SelectionChanged+=(s,e)=>Draw();
    if(v["localShadowGuard"]=="1")
     Note(T("RT yerel gölgeler Orta seçildiğinde oyun Varsayılan değerini kullanır. Ayrıntı düzeyi konsol profiline göre değişebilir. Kayıtlı seçiminiz korunur.",
      "Medium ray-traced local shadows use the game default, whose detail depends on the console profile. Your saved selection is preserved."));
   }
   if(LightKey(a[0])&&v["nightLighting"]=="1"){
    Add(Box(Row(Txt(title,14,ink,true),Txt(NameFor(EffectiveQuality(a[0]))+T("  ·  Gece","  ·  Night"),14,mint,true))));body.Children[body.Children.Count-1].SetValue(FrameworkElement.TagProperty,a[0]);
    continue;
   }
   if(a[1]=="default|off|on")Field(a[0],title,a[1]).ToolTip=tip;
   else Slide(a[0],title,a[1],null,null,tip);
  }
 }
 const string KeyFile=@"TrueKeys\truekeys.ini";
 static void EnsureTrueKeys(){
  Local(KeyFile);
  if(File.Exists(P(KeyFile)))return;
  Directory.CreateDirectory(P("TrueKeys"));
  using(var resource=typeof(JHX).Assembly.GetManifestResourceStream("truekeys.ini")){
   if(resource==null)throw new IOException("TrueKeys configuration missing");
   using(var output=File.Open(P(KeyFile),FileMode.CreateNew,FileAccess.Write,FileShare.None))resource.CopyTo(output);
  }
 }
 void ControlsPage(){
  Section(T("GİRİŞ","INPUT"));
  var device=Field("input",T("Kontrol ve simgeler","Input and prompts"),"auto|playstation|ps4|ps5|xbox|keys|classic",T("Otomatik|PlayStation|PS4 · DualShock 4|PS5 · DualSense|Xbox|Klavye ve fare · JHX|Klavye ve fare · Klasik","Automatic|PlayStation|PS4 · DualShock 4|PS5 · DualSense|Xbox|Keyboard + mouse · JHX|Keyboard + mouse · Classic"));
  device.SelectionChanged+=(sender,args)=>Draw();
  if(v["input"]=="keys"){
   Add(Row(Txt("JHX Input",15,mint,true),Btn(T("Tuş ayarlarını aç","Open bindings folder"),()=>{
    Idle();EnsureTrueKeys();System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(P("TrueKeys")){UseShellExecute=true});
   })));
   Note(T("Yaya, araç ve menü tuşları ayrı ayarlanır. Oyun kapalıyken truekeys.ini dosyasını düzenle. Eski düzen için Klasik seç.","Separate bindings for walking, vehicles and menus. Edit truekeys.ini with the game closed. Choose Classic for the previous layout."));
  }
  Toggle("DS_TRIGGERS",T("DualSense tetikleri","DualSense triggers"));
  if(v["input"]=="auto"||v["input"]=="ps5"||v["input"]=="playstation"){
   Toggle("DS_BT_HAPTICS",T("DualSense · Bluetooth dokunsal geri bildirim","DualSense · Bluetooth haptics"));
   Field("DS_SPEAKER",T("DualSense hoparlörü","DualSense speaker"),"0|both|pad",T("Kapalı|Kol ve bilgisayar|Yalnızca kol","Off|Controller and PC|Controller only"));
   Field("DS_SPEAKER_VOLUME",T("Kol ses düzeyi","Controller volume"),"10|25|50|75|100","10%|25%|50%|75%|100%");
   Note(T("Deneysel · Telefon, GPS ve polis telsizi seslerini kola aktarır. Kol kullanılamazsa ses bilgisayarda kalır. Değişiklikler sonraki açılışta uygulanır.","Experimental · Plays phone, GPS and police radio through the controller. Sound stays on the PC if unavailable. Changes apply at next launch."));
  }
  if(v["input"]!="keys")Toggle("KEYBOARD_DRIVING",T("Klavyeyle sürüş","Keyboard driving"));
  Field("FIRST_PERSON",T("Birinci şahıs kamerası","First-person camera"),"off|on");
  Section(T("ARAYÜZ","INTERFACE"));
  Field("language",T("F10 menü dili","F10 menu language"),"default|tr|en",T("Varsayılan|Türkçe|English","Default|Türkçe|English"));
  Slide("HUD_SCALE",T("Gösterge boyutu","HUD scale"),"default|50%|75%|100%|125%|150%");
  Field("HUD_PLACEMENT",T("Gösterge konumu","HUD placement"),"default|centered|screen edges",T("Varsayılan|Ortada|Ekran kenarları","Default|Centered|Screen edges"));
 }
 void Toggle(string k,string title)=>Switch(k,title,v[k]=="1",on=>{v[k]=on?"1":"0";ProfileEdited();Update();});
 void Advanced(){
  Toggle("SKIP_INTRO",T("Açılış videosunu atla","Skip intro movie"));
  Section(T("BELLEK VE SES","MEMORY AND AUDIO"));
  StreamBudget();
  Note(T("Konsolun üst sınırı geçerlidir. Düşük bütçe, dokuların geç netleşmesine yol açabilir.","The console limit still applies. A small budget may delay sharp textures."));
  Toggle("AUDIO_LOCK",T("Ses belleğini RAM’de tut","Keep audio memory resident"));
  Field("AUDIO_PRIO",T("Mikser önceliği","Mixer priority"),"0|1|2",T("Normal|Normal üstü|Yüksek","Normal|Above normal|High"));
  Toggle("ASYNC_OPUS",T("Paralel Opus çözme","Async Opus decoding"));Toggle("ASYNC_DSP",T("Paralel DSP işleme","Async DSP processing"));
  Toggle("ALIAS_OVERLAP_LIMIT",T("Doku belleği çakışma sınırı","Texture memory overlap limit"));
  ResourcePage();
  Add(Btn(T("Profili başlangıç ayarlarına döndür","Reset profile to initial values"),()=>{ResetSlot();ProfileEdited();Draw();}));
  Note(T("Sıfırlama yalnızca bu profile uygulanır ve otomatik kaydedilir.","Reset applies to this profile only and saves automatically."));
 }
 void Check(string name,bool ok){Add(Box(Row(Txt(name),Txt(ok?T("Hazır","Ready"):T("Eksik","Missing"),13,ok?mint:"#FFBE7D",true)),card,12));}
 void Setup(){
  Section(T("OYUN KLASÖRÜ","GAME LOCATION"));
  var path=Txt(HasGame?dir:T("Oyun seçilmedi","No game selected"),13,sub);path.ToolTip=dir;
  Add(Box(Row(path,Btn(T("Göz at","Browse"),Browse))));
  Check("JHX   /   JHX.exe",File.Exists(P(@"bin\JHX.exe")));
  Check("DirectX 12   /   SDL3",File.Exists(P(@"bin\D3D12\D3D12Core.dll"))&&File.Exists(P(@"bin\SDL3.dll")));
  Check("NVIDIA DLSS",File.Exists(P(@"bin\dlss\nvngx_dlss.dll")));


  Check("AMD FSR",File.Exists(P(@"bin\fsr\amd_fidelityfx_loader_dx12.dll")));
  Check(T("Derlenmiş shader’lar","Compiled shaders"),Directory.Exists(P(@"bin\shader-replace"))&&Directory.EnumerateFiles(P(@"bin\shader-replace"),"*.dxil",SearchOption.AllDirectories).Any());
  Add(Btn(T("Kurulum klasörünü aç","Open install folder"),()=>Open("")));
 }
 void Sessions(){
  string[] logs=Directory.Exists(P("logs"))?Directory.GetFiles(P("logs"),"jhx-*.log").OrderByDescending(x=>x).Take(5).ToArray():new string[0];
  Add(Row(Txt(T("SON OTURUMLAR","RECENT SESSIONS"),12,violet,true),Line(Btn(T("Yenile","Refresh"),Draw),Btn(T("Günlükler","Logs"),()=>Open("logs")))));
  Note(T("En az 3000 çizim çağrısı olan aralıklar hesaba katılır. FPS değerleri aralık ortalamalarıdır.","Includes intervals with at least 3,000 draws per frame. FPS values are interval averages."));
  foreach(string file in logs){
   var signals=new SessionSignals();var values=new List<double>();var loads=new List<int>();
   using(var fs=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
    if(fs.Length>12000000){signals.Partial=true;fs.Seek(-12000000,SeekOrigin.End);}
    using(var reader=new StreamReader(fs)){
     string s;while((s=reader.ReadLine())!=null){
      signals.ReadLine(s);
      if(!s.Contains("draws/frame"))continue;
      var m=Regex.Match(Regex.Replace(s,@"\x1B\[[0-9;]*m",""),@"host: ([0-9.]+) fps,.{0,360}? (\d+) draws/frame;.*?card about (\d+)% busy");
      if(m.Success&&int.Parse(m.Groups[2].Value)>=3000){values.Add(double.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture));loads.Add(int.Parse(m.Groups[3].Value));}
     }
    }
   }
   var desc=values.Count==0?T("Yeterli veri yok","No samples yet"):String.Format(T("{0:F1} FPS ort.   /   {1:F1} en düşük   /   GPU %{2:F0}   /   {3} ölçüm","{0:F1} avg FPS   /   {1:F1} low   /   GPU {2:F0}%   /   {3} samples"),values.Average(),values.Min(),loads.Average(),values.Count);
   var headline=Txt(desc,15,ink,true);
   var details=Txt(signals.Summary(en),12,sub);
   headline.TextWrapping=details.TextWrapping=TextWrapping.Wrap;
   headline.TextTrimming=details.TextTrimming=TextTrimming.None;
   Add(Box(Stack(Txt(System.IO.Path.GetFileName(file),13,sub),headline,details)));
  }
  if(logs.Length==0)Note(T("İlk oturumdan sonra sonuçlar burada görünecek.","Your results will appear here after the first session."));
 }
}

