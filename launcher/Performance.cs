using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
partial class JHX {
 int perfGroup;
 const string flags="default|1|0";
 static readonly Dictionary<string,string> tuning=new Dictionary<string,string>{
  {"JHX_HISTORY_GAP",flags},{"roadPreset","default|1"},{"MESH_COMPAT","default|1"},
  {"PERF_OVERLAY","default|0|mini|1"},
  {"CORES","default|fast|spread|free|title"},{"startShaders","default|nowait|demand"},
  {"PIPELINE_WAIT_MS","default|0|2|4|8|12|16|24|32"},
  {"prepCap","default|1|2|3|4|6|8|10|12|16|24|32"},{"IN_PLAY_WORKERS","default|1|2|3|4|6|8"},
  {"gpuStrict","default|1"},{"diagnoseGpu","default|1"},{"CULL_FIRST",flags},{"SHADOW_WAIT",flags},{"D3D_BG_WORK",flags},
  {"KEPT_MIPS_MB","default|64|96|128|160|256|384|512|768|1024|1536|2048"},
  {"cardPercent","default|70|75|80|85|90"},{"cardMB","default|2560|3072|3584|4096|5120|6144|7168|8192|10240|12288|14336|16384"},
  {"RESIDENCY_PRIORITY",flags},{"WC_KEEP",flags},{"FAST_HEAP_TABLES",flags},
  {"OPT_COPY_BATCH",flags},{"OPT_VIEW_MIRROR",flags},{"OPT_LIST_REUSE",flags},{"OPT_RELEASE_HELD",flags},
  {"JHX_DYNAMIC",flags},{"JHX_LOOM",flags},{"JHX_STREAM",flags},{"JHX_FRONTIER",flags},{"JHX_ROOM",flags},{"JHX_ATLAS",flags},{"JHX_TRIM",flags},{"WDDM_BATCH",flags},{"INPLACE",flags},{"UPLOAD_POOL",flags}
 };
 void ValidatePerf(){
  foreach(var kv in tuning)if(!kv.Value.Split('|').Contains(v[kv.Key]))v[kv.Key]="default";
 }
 long VideoLimit(){
  if(vram>0&&int.TryParse(v["cardPercent"],out var pct))return vram*pct/100;
  if(int.TryParse(v["cardMB"],out var mb))return vram>0?Math.Min(mb,vram):mb;
  return 0;
 }
 void PerfPlan(ProcessStartInfo si,bool preload){
  var env=si.EnvironmentVariables;
  if(!preload&&v["diagnoseGpu"]=="1")env["LARP_D3D12_DRED"]="1";
  if(!preload&&v["gpuStrict"]=="1"){env["LARP_SMART_SPLIT"]="0";env["LARP_RT_PARALLEL_BLAS"]="0";}
  env["LARP_PANEL_OPACITY"]="50";
  if(preload||v["UPSCALER"]!="dlss")env.Remove("LARP_JHX_HISTORY_GAP");
  else if(v["JHX_HISTORY_GAP"]=="default")env["LARP_JHX_HISTORY_GAP"]="1";
  if(!preload && v["roadPreset"]=="1"){
   // Only the opt-in driving preset. Respect manual limits, including explicit opt-outs.

   env["LARP_JHX_STORE_BATCH"]="1";
   env["LARP_JHX_HOLD_IO"]="1";
   if(v["prepCap"]=="default"&&v["PRELOAD_THREADS"]!="low"&&FreeMB()>=8192)
    env["LARP_JHX_WARM"]="1";
   if(v["JHX_DYNAMIC"]!="0"&&v["JHX_ATLAS"]!="0"){
    env["LARP_JHX_CORRIDOR"]="1";
    if(vram>=7500&&VideoLimit()==0&&v["JHX_ROOM"]!="1"&&!Limited)
     env["LARP_JHX_ROAD_ROOM"]="1";
   }
  }
  if(preload||v["startShaders"]!="default"){
   env["LARP_PIPELINE_WAIT"]=preload?"1":"0";
   env["LARP_PIPELINE_DEMAND_ONLY"]=!preload&&v["startShaders"]=="demand"?"1":"0";
  }
  if(v["PIPELINE_WAIT_MS"]=="0")env["VIKING_PIPELINE_DROP_MS"]="0";
  var limit=VideoLimit();
  if(limit>0)si.Arguments+=" --card-budget "+limit;
 }
 void PerfPage(){
  var names=T("Shader ve CPU|Bellek|GPU hızlandırma","Shaders and CPU|Memory|GPU fast paths").Split('|');
  var group=new System.Windows.Controls.WrapPanel();
  for(int i=0;i<names.Length;i++){
   int n=i;var button=Btn(names[n],()=>{perfGroup=n;Draw();},n==perfGroup?"#42305F":"#20212E",n==perfGroup?ink:sub);
   button.Margin=M(0,0,6,4);button.Padding=M(12,9,12,9);group.Children.Add(button);
  }
  Add(Row(group,Btn(T("Tümünü sıfırla","Reset all three"),()=>{
   foreach(var k in tuning.Keys)v[k]="default";dirty=true;Draw();
  })));
  void Flag(string key,string tr,string eng){
   Field(key,T(tr,eng),flags,T("Motor varsayılanı|Açık|Kapalı","Engine default|On|Off")).ToolTip="LARP_"+key;
  }
  if(perfGroup==0){
   Field("MESH_COMPAT",T("Mesh uyumluluğu · deneysel","Mesh compatibility · experimental"),tuning["MESH_COMPAT"],T("Kapalı|Destek yoksa dene","Off|Try if unsupported"));
   Field("PERF_OVERLAY",T("Oyun içi panel · F9","In-game panel · F9"),tuning["PERF_OVERLAY"],T("Varsayılan|Kapalı|Mini|Ayrıntılı","Default|Off|Mini|Detailed"));
   Note(T("F9 ile FPS, kare süresi ve bellek panelini değiştir.","Press F9 to cycle FPS, frame time and memory views."));
   Section(T("SHADER HAZIRLIĞI","SHADER PREPARATION"));
   Field("startShaders",T("Oyun açılışında","On startup"),tuning["startShaders"],T("Motor varsayılanı|Beklemeden devam et|Yalnız gerektiğinde derle","Engine default|Continue without waiting|Compile on demand"));
   Note(T("Beklemeyi atlamak oyun sırasında takılmalara yol açabilir. Shader sekmesindeki ön hazırlık her zaman kuyruğu bekler.","Skipping the initial wait can cause stutter. Manual warm-up always waits for the queue."));
   Slide("PIPELINE_WAIT_MS",T("Geç kalan shader için bekleme","Late shader wait"),tuning["PIPELINE_WAIT_MS"],T("Varsayılan|Tam bekle","Default|Full wait")+"|2 ms|4 ms|8 ms|12 ms|16 ms|24 ms|32 ms");
   Note(T("Kısa bekleme sürelerinde bazı nesneler derleme tamamlanana kadar görünmeyebilir.","Short waits can hide objects until compilation finishes."));
   Flag("CULL_FIRST","Görünürlük hesaplarına öncelik","Prioritize visibility checks");
   Field("gpuStrict",T("GPU kilitlenmesi · uyumluluk denemesi","GPU hang · compatibility test"),"default|1",T("Kapalı|Açık","Off|On"));
   Note(T("Tekrarlayan GPU hatalarında deneyin. RT yapılarını sırayla oluşturur ve dolaylı komut sınırlarını korur. FPS etkilenebilir.","Try after repeated device loss. Serializes RT builds and retains indirect dispatch clamps. May affect FPS."));
   Field("diagnoseGpu",T("GPU çökme kaydı · DRED","GPU crash diagnostics · DRED"),"default|1",T("Kapalı|Açık","Off|On"));
   Note(T("0x887A0005 tekrarlanıyorsa bir oturum için açın. Ek kayıt FPS’yi düşürebilir. Testten sonra kapatın.","Enable for one session if 0x887A0005 repeats. Logging can affect FPS. Turn it off afterwards."));
   Flag("SHADOW_WAIT","Gölge shader’larını bekle","Wait for shadow shaders");
   Flag("D3D_BG_WORK","Sürücünün arka plan çalışması","Driver background work");
   Section(T("İŞLEMCİ","CPU"));
   Field("CORES",T("Çekirdek seçimi","CPU placement"),tuning["CORES"],T("Varsayılan|Hızlı çekirdekler|Çekirdeklere dağıt|Windows seçsin|Oyun düzeni","Default|Fast cores|Spread|Windows scheduling|Game layout"));
   Slide("prepCap",T("Hazırlık işçisi üst sınırı","Warm-up worker cap"),tuning["prepCap"]);
   Slide("IN_PLAY_WORKERS",T("Oyun içi derleme işçisi","In-game compiler workers"),tuning["IN_PLAY_WORKERS"]);
   Note(T("İşçi sayısını boş RAM ve Shader sekmesindeki işlemci yükü de sınırlar.","Available RAM and the CPU load on the Shaders page also limit workers."));
   Add(Line(Btn(T("Shader hazırlığı","Prepare shaders"),()=>{page=8;Draw();}),Btn(T("Ses işçileri ve kaynaklar","Audio workers and resources"),()=>{page=4;Draw();})));
  }else if(perfGroup==1){
   Section(T("VİDEO BELLEĞİ","VIDEO MEMORY"));
   var value=Txt("",14,mint,true);
   void Amount(){long n=VideoLimit();value.Text=n>0?n+" MiB   ·   "+T("Windows daha düşük bir sınır uygulayabilir.","Windows may impose a lower limit."):T("Windows bütçesi","Windows budget");}
   Amount();Add(value);
   var pct=Field("cardPercent",T("VRAM bütçesi","VRAM budget"),tuning["cardPercent"],T("Varsayılan","Default")+"|70%|75%|80%|85%|90%");
   var cardMb=Slide("cardMB",T("Sabit VRAM bütçesi (MiB)","Fixed VRAM budget (MiB)"),tuning["cardMB"],null,Amount);
   void Sync(){cardMb.IsEnabled=v["cardPercent"]=="default"||vram==0;Amount();}
   pct.IsEnabled=vram>0;pct.SelectionChanged+=(s,e)=>Sync();Sync();
   Note(T("Yüzde seçimi sabit bütçenin önüne geçer. Bu ayar belleği ayırmaz. Çok düşük değerler dokuların geç netleşmesine yol açabilir.","Percentage takes priority over the fixed budget. This does not reserve VRAM. Low limits can delay detailed textures."));
   Slide("KEPT_MIPS_MB",T("Tutulan doku seviyeleri (MiB)","Cached texture levels (MiB)"),tuning["KEPT_MIPS_MB"]);
   Section(T("JHX 1.3 · DENEYSEL","JHX 1.3 · EXPERIMENTAL"));
   Field("roadPreset",T("Hızlı sürüş · deneysel","Fast driving · experimental"),tuning["roadPreset"],T("Kapalı|Açık","Off|On"));
   Note(T("İleri yöndeki dokulara öncelik verir. Bellek sınırlarını ve elle kapattığın seçenekleri korur.","Prioritizes textures ahead. Respects memory limits and manual opt-outs."));
   Flag("JHX_DYNAMIC","Dinamik VRAM ve doku önceliği","Dynamic VRAM and texture priority");
   Note(T("Bellek sıkıştığında yalnızca boşta kalan kaynakları azaltır. Kamera verisi varsa ATLAS hareket yönündeki dokulara öncelik verir. ATLAS elle kapatılabilir.","Reduces idle resources under pressure. With camera data, ATLAS prioritizes textures along the direction of travel. You can turn ATLAS off separately."));
   Flag("JHX_ATLAS","ATLAS · Yakın dokuları önceliklendir","ATLAS · Prioritize nearby textures");
   Flag("JHX_TRIM","VODKA · Meşgulken önbellek temizliğini ertele","VODKA · Defer cache trimming when busy");
   Flag("JHX_LOOM","Loom · Eşzamanlı tampon sorguları","Loom · Concurrent buffer lookups");
   Flag("JHX_STREAM","VODKA · Eksik doku yüklemelerini kurtar","VODKA · Recover incomplete texture loads");
   Flag("JHX_FRONTIER","Frontier · Yer varsa oyun bütçesini koru (8 GB+)","Frontier · Keep title budget if room permits (8 GB+)");
   Flag("JHX_ROOM","SHADDER · Ek VRAM payı (4–6 GB)","SHADDER · Extra VRAM headroom (4–6 GB)");
   Note(T("Deneysel seçenekler varsayılan olarak kapalıdır. ATLAS kamera verisi gerektirir. Ek VRAM payı sistem belleği trafiğini artırabilir.","Experimental options default to off. ATLAS requires camera data. Extra VRAM headroom may increase system memory traffic."));
   Flag("RESIDENCY_PRIORITY","GPU kaynaklarına öncelik ver","GPU residency priorities");
   Flag("WC_KEEP","Boşalan RAM sayfalarını yeniden kullan","Reuse freed memory pages");
   Add(Btn(T("Doku akış bütçesini düzenle","Edit streaming budget"),()=>{page=4;Draw();}));
  }else{
   Section(T("GPU VE KOMUT LİSTELERİ","GPU AND COMMAND LISTS"));
   Note(T("Sorun giderirken tek bir seçeneği değiştirip aynı sahneyi karşılaştır. Motor değişiklikleri sonraki açılışta uygular.","Change one option at a time and compare the same scene. Changes apply on the next launch."));
   Flag("FAST_HEAP_TABLES","Hızlı tanımlayıcı tabloları","Fast heap tables");
   Flag("OPT_COPY_BATCH","Kopyaları grupla","Batch copies");
   Flag("OPT_VIEW_MIRROR","Tanımlayıcı görünüm aynası","Descriptor view mirror");
   Flag("OPT_LIST_REUSE","Komut listelerini yeniden kullan","Reuse command lists");
   Flag("OPT_RELEASE_HELD","Tutulan belleği serbest bırak","Release held memory");
   Flag("WDDM_BATCH","Grafik komutlarını toplu gönder","Batch graphics submissions");
   Flag("INPLACE","Veriyi yerinde oku","Read copies in place");
   Flag("UPLOAD_POOL","Yükleme havuzu","Upload pool");
  }
 }
}
