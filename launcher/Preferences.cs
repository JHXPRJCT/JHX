using System;
using System.Windows.Threading;

partial class JHX {
 bool profileChosen,namePending;
 string ProfileTitle=>profileChosen?Slots[slot]:T("Profil seçin","Select profile");
 string ProfileCaption{
  get{
   if(!profileChosen)return ProfileTitle;
   switch(slot){
    case 0:return T("JHX Orijinal","JHX Original");
    case 2:return "Native 1080p";
    case 5:return T("Otomatik","Auto");
    case QualityS:return T("DLSS Kalite","DLSS Quality");
    default:return ProfileTitle.Replace("  ·  "," ");
   }
  }
 }
 void RestoreProfile(string[] meta){
  int value=5;
  bool valid=meta.Length>1&&int.TryParse(meta[1],out value)&&value>=0&&value<Slots.Length&&(value!=QualityS||CanUseDLSS);
  slot=valid?value:5;
  // Older installations had no marker for the automatic hardware default.
  string tag=meta.Length>2?meta[2]:"";
  profileChosen=valid&&(tag=="chosen"||(tag!="auto"&&slot!=5));
  LoadProfile();
 }
 DispatcherTimer pendingWrite;
 void ProfileEdited(){
  dirty=true;QueueChanges();
 }
 void QueueChanges(){
  if(pendingWrite==null){
   pendingWrite=new DispatcherTimer(DispatcherPriority.Background,Dispatcher){Interval=TimeSpan.FromMilliseconds(320)};
   pendingWrite.Tick+=(s,e)=>Guard(FlushChanges);
  }
  pendingWrite.Stop();pendingWrite.Start();
 }
 void FlushChanges(){
  pendingWrite?.Stop();
  if(dirty){Save();Update();}
  if(namePending){
   if(PlayerNameValid(playerDraft))StorePlayerName(playerDraft);
   namePending=false;
  }
 }
}
