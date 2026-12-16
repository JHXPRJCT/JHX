using System.Collections.Generic;
using System.Windows;
partial class JHX {
 string SelectedDlc(){
  var ids=new List<string>();
  if(v["dlcUltimate"]=="1")ids.Add("9PN4LLBR8RCH");
  if(v["dlcVice"]=="1")ids.Add("9PLVSSH8849X");
  return string.Join(",",ids);
 }
 void DlcCard(string key,string title,string description){
  var select=Select(new[]{T("Kapalı","Off"),T("Açık","On")},v[key]=="1"?1:0,i=>{
   v[key]=i==1?"1":"0";dirty=true;Update();
  });
  select.Width=121;
  var details=Txt(description,14,sub);
  details.TextWrapping=TextWrapping.Wrap;details.LineHeight=22;details.Margin=M(0,12);
  Add(Box(Stack(Row(Txt(title,18,ink,true),select),details),card,20));
 }
 void DlcPage(){
  Section(T("BU PROFİLİN EK İÇERİKLERİ","ADD-ONS FOR THIS PROFILE"));
  Note(T("Yalnızca sahip olduğun paketleri seç. JHX çevrimdışı çalışır, hesap doğrulamaz ve içerik indirmez. Gerekli dosyalar oyunda bulunmalıdır.",
   "Select only packs you own. JHX works offline, does not verify accounts and downloads no content. The required files must already be in the game."));
  DlcCard("dlcUltimate","Ultimate Edition Upgrade",
   T("Jason ve Lucia’nın hikâyesine özel araçlar, kıyafetler, silahlar ve ek etkinlikler.",
   "Premium vehicles, outfits, weapons and extra activities throughout Jason and Lucia’s story."));
  DlcCard("dlcVice","Vintage Vice City Pack",
   T("1955 Vapid Stanier, Ocean Beach yakınındaki Shore Court garajı, Jason ve Lucia için kıyafetler ve saç stilleri ile bir silah deseni.",
   "The 1955 Vapid Stanier, Shore Court Garage near Ocean Beach, outfits and hairstyles for Jason and Lucia, and a weapon pattern."));
  Note(T("İki seçenek de başlangıçta kapalıdır. Kaydet’e bastıktan sonra seçimlerin bu profille bir sonraki açılışta uygulanır.",
   "Both options start off. Save your choices for the next launch with this profile."));
 }
}
