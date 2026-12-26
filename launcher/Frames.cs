using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
partial class JHX {
 bool Modern=>Regex.IsMatch(gpu,@"RTX\s*[45]\d{3}",RegexOptions.IgnoreCase);
 bool Legacy=>Regex.IsMatch(gpu,@"RTX\s*[23]\d{3}",RegexOptions.IgnoreCase);
 bool Apex=>File.Exists(P(@"bin\anr\anr_fg.dll"))&&File.Exists(P(@"bin\anr\path_table.json"))&&Directory.Exists(P(@"bin\anr\programs"));
 string Suggest(long gb)=>gb<8?NameFor("off"):Modern?"DLSS 2×":"FSR 2×";
 const string CompatFile=@"bin\rtx-compat\MFGUnlocker.dll";
 bool NeedsCompat=>Legacy&&(v["frame_generator"]=="dlss"||v["frame_generator"]=="skodar");
 bool StreamlineReady=>System.Linq.Enumerable.All(new[]{"sl.interposer.dll","sl.dlss_g.dll","sl.common.dll","sl.pcl.dll","sl.reflex.dll","nvngx_dlssg.dll"},n=>File.Exists(P(@"bin\streamline\"+n)));
 const string Generators="default|fsr|mvfg|dlss|skodar|anr|ditto";
 const string Multipliers="off|2x|3x|4x|5x|6x";
 bool TwoOnly=>v["frame_generator"]=="fsr"||v["frame_generator"]=="ditto"||NeedsCompat;
 bool StartupProvider=>v["frame_generator"]=="skodar"||v["frame_generator"]=="anr"||NeedsCompat;
 void NormalizeFG(string generator,string count){
  generator=(generator??"").Trim().ToLowerInvariant();
  count=(count??"").Trim().ToLowerInvariant();
  bool valid=Array.IndexOf(Generators.Split('|'),generator)>=0;
  if(valid)v["frame_generator"]=generator;
  if(!valid||Array.IndexOf(Multipliers.Split('|'),count)<0)count="off";
  v["frame_generation"]=TwoOnly&&count!="off"?"2x":count;
 }
 void ValidateFG(){
  if(v["frame_generation"]=="off"||v["frame_generation"]=="default")return;
  if(v["UPSCALER"]=="off")throw new Exception(T("Görüntü sekmesinde DLSS, FSR veya XeSS seç.","Select DLSS, FSR or XeSS on Display."));
  if(v["frame_generator"]=="ditto"&&!Directory.Exists(P(@"bin\dittosr")))throw new Exception("DittoSR · bin\\dittosr");
  if(v["frame_generator"]=="anr"&&!Apex)throw new Exception(T("Apex dosyaları eksik.","Missing Apex files."));
  if(v["frame_generator"]=="skodar"||v["frame_generator"]=="dlss"){
   if(!Modern&&!Legacy)throw new Exception(T("NVIDIA RTX gerekiyor.","NVIDIA RTX required."));
   if((NeedsCompat||v["frame_generator"]=="skodar")&&!StreamlineReady)throw new Exception("Streamline · bin/streamline");
   if(NeedsCompat&&!File.Exists(P(CompatFile)))throw new Exception("RTX 20/30 · "+CompatFile);
   if(NeedsCompat&&v["frame_generation"]!="2x")throw new Exception("RTX 20/30 · 2×");
  }
  if(v["frame_generator"]=="fsr"&&v["frame_generation"]!="2x")throw new Exception("FSR · 2×");
 }
 // The list names the actual provider before switching. Never send more
 // than one intermediate frame to single-output runtimes.
 bool AlternateFG=>TwoOnly||(v["frame_generator"]=="default"&&!Modern);
 void SelectMultiplier(string count){
  if(AlternateFG&&(count=="4x"||count=="6x"))v["frame_generator"]="mvfg";
  NormalizeFG(v["frame_generator"],count);
 }
 void QuickFg(){
  bool off=v["frame_generator"]=="dlss"&&v["frame_generation"]=="2x";
  if(!off&&Legacy&&(!StreamlineReady||!File.Exists(P(CompatFile))))throw new IOException("RTX 20/30 · Streamline / MFG Unlocker");
  if(!off){v["frame_generator"]="dlss";if(v["UPSCALER"]=="off")v["UPSCALER"]="dlss";}
  v["frame_generation"]=off?"off":"2x";ProfileEdited();Draw();
 }
 void FramePage(){
  long gb=ClearProfile?4:(long)Math.Round(vram/1024d);
  Add(Row(Txt(ClearProfile?T("4 GB profili","4 GB profile"):gpu,16,ink,true),Txt(gb+" GB   ·   "+T("Öneri  ","Suggested  ")+Suggest(gb),13,mint,true)));
  if(Modern||Legacy){bool on=v["frame_generator"]=="dlss"&&v["frame_generation"]=="2x";Add(Box(Row(Txt("DLSS FG  2×"+(Legacy?T("   ·   Deneysel","   ·   Experimental"):""),15,ink,true),Btn(on?T("Kapat","Disable"):T("Aç","Enable"),QuickFg,violet,bg)),card,12));}
  var gen=Field("frame_generator",T("Kare üretici","Generator"),Generators,T("Otomatik|FSR|MVFG|DLSS FG|Skodar  ·  Streamline|Apex ANR  ·  Beta|DittoSR","Automatic|FSR|MVFG|DLSS FG|Skodar  ·  Streamline|Apex ANR  ·  Beta|DittoSR"));
  gen.SelectionChanged+=(s,e)=>{NormalizeFG(v["frame_generator"],v["frame_generation"]);Draw();};
  var count=Field("frame_generation",T("Kare üretimi","Frame generation")+"    ·    "+Suggest(gb),
   TwoOnly?"off|2x|4x|6x":Multipliers,TwoOnly?T("Kapalı|2×|4× · MVFG|6× · MVFG","Off|2×|4× · MVFG|6× · MVFG"):AlternateFG?T("Kapalı|2×|3×|4× · MVFG|5×|6× · MVFG","Off|2×|3×|4× · MVFG|5×|6× · MVFG"):null);
  if(AlternateFG)Note(T("4× ve 6× seçersen kare üretici MVFG olur. Görüntü ölçekleyici aynı kalır.","Selecting 4× or 6× switches frame generation to MVFG and keeps your upscaler."));
  else Note(T("Çarpan sınırı karta ve sürücüye bağlıdır. Gerçek çarpanı F10 üzerinden kontrol et.","The GPU and driver limit the multiplier. Check the effective setting in F10."));
  count.SelectionChanged+=(s,e)=>{SelectMultiplier(v["frame_generation"]);Draw();};
  Note(T("F10 → Kareler menüsünde desteklenen üretici ve çarpanları değiştirebilirsin. Skodar ve Streamline için yeniden başlatma gerekebilir.","Use F10 → Frames to change supported generators and multipliers. Skodar and Streamline may require a restart."));
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=7};
  foreach(int n in new[]{4,6,8,10,12,14,16}){
   var b=Box(Stack(Txt(n+" GB",12,sub),Txt(Suggest(n),13,n==gb?mint:ink,true)),n==gb?"#303A44":card,9);
   b.Margin=M(0,0,4,0);grid.Children.Add(b);
  }
  Add(grid);
  Note(T("Bu GPU için yaklaşık başlangıç önerileri. Bellek tek başına uyumluluğu belirlemez. Düşük temel FPS veya VRAM uyarısında kapalı tut. 4× ve 6× temel FPS’yi düşürebilir, kare süresini artırabilir.","Starting points for this GPU. VRAM alone cannot determine support. Leave off at low base FPS or under memory pressure. 4× and 6× can reduce base FPS and increase frame times."));
  if(gb==4)Note(T("4 GB için FG kapalı önerilir. Temel FPS kararlıysa ve VRAM boşluğu varsa önce FSR 2× dene. Takılma veya geç yüklenen dokular görürsen kapat.","Leave FG off at 4 GB. With stable base FPS and spare VRAM, try FSR 2× first. Disable it if you notice stutter or late texture loading."));
  Add(Box(Row(Txt(NameFor(v["UPSCALER"])+"  /  "+NameFor(v["UPSCALER_SCALE"]),14,mint,true),Btn(T("Ölçekleme ayarları","Scaling settings"),()=>{page=1;Draw();}))));
  if(Legacy){
   Add(Txt("RTX 20/30   ·   "+(File.Exists(P(CompatFile))&&StreamlineReady?T("Uyumluluk dosyaları hazır","Compatibility files present"):T("Eksik uyumluluk dosyası","Missing compatibility files")),13,violet,true));
   Note(T("Skodar ve DLSS FG 2× seçildiğinde deneysel MFG Unlocker yüklenir. Yeniden başlatman gerekir. DLSS ölçekleme hata verirse FSR seç. Apex ANR bağımsız çalışır.","Skodar and DLSS FG 2× load the experimental MFG Unlocker on restart. If DLSS scaling fails, select FSR. Apex ANR runs independently."));
  }else if(Modern){
   Toggle("MFG_UNLOCKER","MFG Unlocker  ·  "+T("Deneysel","Experimental"));
   Note(T("Skodar değişiklikleri yeniden başlatma gerektirir.","Restart after switching Skodar."));
  }
  Check("Apex ANR  /  Beta",Apex);Check("Skodar  /  Streamline",StreamlineReady);
  Note(Apex?T("Apex ANR  ·  Dosyalar bulundu. Uyumluluk açılışta kontrol edilir.","Apex ANR  ·  Files detected. Compatibility checked at runtime."):@"Apex ANR  ·  bin\anr\anr_fg.dll + models");
 }
}
