using System;
using System.Collections.Generic;
partial class JHX {
 static readonly Dictionary<string,string[]> MapLabels=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase){
  {"tr",new[]{"Shaderlar yükleniyor","Shaderlar hazır","Yeni güncelleme var","Bu turdan sonra dur","Hızlı Ayarlar","TOPLULUK","JHX oyuncularıyla tanış, ayarlarını paylaş ve birlikte oyna.","Topluluğa katıl"}},
  {"en",new[]{"Loading shaders","Shaders ready","Update available","Stop after this pass","Quick Settings","COMMUNITY","Meet other JHX players, share your settings and play together.","Join the community"}},
  {"de",new[]{"Shader werden geladen","Shader bereit","Update verfügbar","Nach diesem Durchlauf stoppen","Schnelleinstellungen","COMMUNITY","Triff JHX-Spieler, teile deine Einstellungen und spiel mit.","Community beitreten"}},
  {"fr",new[]{"Chargement des shaders","Shaders prêts","Mise à jour disponible","Arrêter après cette passe","Réglages rapides","COMMUNAUTÉ","Retrouve les joueurs JHX, partage tes réglages et joue avec eux.","Rejoindre la communauté"}},
  {"es",new[]{"Cargando shaders","Shaders listos","Actualización disponible","Parar después de esta pasada","Ajustes rápidos","COMUNIDAD","Conoce a otros jugadores de JHX, comparte ajustes y juega en grupo.","Únete a la comunidad"}},
  {"pt",new[]{"Carregando shaders","Shaders prontos","Atualização disponível","Parar após esta etapa","Ajustes rápidos","COMUNIDADE","Conheça jogadores de JHX, compartilhe ajustes e jogue junto.","Entrar na comunidade"}},
  {"it",new[]{"Caricamento shader","Shader pronti","Aggiornamento disponibile","Ferma dopo questo passaggio","Impostazioni rapide","COMMUNITY","Incontra altri giocatori JHX, condividi le impostazioni e gioca con loro.","Unisciti alla community"}},
  {"ru",new[]{"Загрузка шейдеров","Шейдеры готовы","Доступно обновление","Остановить после этого прохода","Быстрые настройки","СООБЩЕСТВО","Знакомься с игроками JHX, делись настройками и играй вместе с ними.","Вступить в сообщество"}},
  {"uk",new[]{"Завантаження шейдерів","Шейдери готові","Доступне оновлення","Зупинити після цього проходу","Швидкі налаштування","СПІЛЬНОТА","Знайомся з гравцями JHX, ділися налаштуваннями та грай разом.","Приєднатися до спільноти"}},
  {"pl",new[]{"Ładowanie shaderów","Shadery gotowe","Dostępna aktualizacja","Zatrzymaj po tym przebiegu","Szybkie ustawienia","SPOŁECZNOŚĆ","Poznaj graczy JHX, dziel się ustawieniami i grajcie razem.","Dołącz do społeczności"}},
  {"nl",new[]{"Shaders laden","Shaders gereed","Update beschikbaar","Stop na deze ronde","Snelle instellingen","COMMUNITY","Ontmoet JHX-spelers, deel je instellingen en speel samen.","Word lid van de community"}},
  {"lt",new[]{"Įkeliami šešėliuokliai","Šešėliuokliai paruošti","Yra atnaujinimas","Stabdyti po šio etapo","Spartieji nustatymai","BENDRUOMENĖ","Susipažink su JHX žaidėjais, dalykis nustatymais ir žaisk kartu.","Prisijungti prie bendruomenės"}},
  {"vi",new[]{"Đang tải shader","Shader đã sẵn sàng","Có bản cập nhật","Dừng sau lượt này","Cài đặt nhanh","CỘNG ĐỒNG","Gặp gỡ người chơi JHX, chia sẻ cài đặt và cùng nhau chơi.","Tham gia cộng đồng"}},
  {"ar",new[]{"جارٍ تحميل المظللات","المظللات جاهزة","يتوفر تحديث","التوقف بعد هذه الجولة","الإعدادات السريعة","المجتمع","تعرّف على لاعبي JHX وشارك إعداداتك والعب معهم.","انضم إلى المجتمع"}},
  {"ja",new[]{"シェーダーを読み込み中","シェーダーの準備完了","アップデートがあります","今回の処理後に停止","クイック設定","コミュニティ","JHXの仲間と設定を共有して、一緒にプレイしよう。","コミュニティに参加"}},
  {"ko",new[]{"셰이더 불러오는 중","셰이더 준비 완료","업데이트 가능","이번 단계 후 중지","빠른 설정","커뮤니티","JHX 플레이어를 만나 설정을 공유하고 함께 플레이하세요.","커뮤니티 참여"}},
  {"zh",new[]{"正在加载着色器","着色器已就绪","有可用更新","本轮完成后停止","快速设置","社区","结识其他 JHX 玩家，分享设置，一起游戏。","加入社区"}},
  {"zh-Hant",new[]{"正在載入著色器","著色器已就緒","有可用更新","本輪完成後停止","快速設定","社群","認識其他 JHX 玩家，分享設定，一起遊玩。","加入社群"}},
 };
 static string QuickLabel=>SystemCopy(WindowsTag,4);
 static string SystemCopy(string tag,int index){
  string code=LanguageCode(tag);
  if(code=="zh"&&System.Text.RegularExpressions.Regex.IsMatch(tag,@"(?i)[-_](Hant|TW|HK|MO)([-_]|$)"))code="zh-Hant";
  return (MapLabels.TryGetValue(code,out var row)?row:MapLabels["en"])[index];
 }
}
