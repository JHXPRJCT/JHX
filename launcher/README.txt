JHXlauncher v1.3.8.1 Hotfix   /   JHX   /   Windows x64

Modlar → Homestead · Kur, güncelle ve kaldır. Oyun içinde yaya iken H. Kaldırmadan önce 38 araca inin.
Mods → Homestead · Install, update and remove. Press H on foot. Reduce your collection to 38 vehicles before removal.

Kontroller → Kontrol ve simgeler → Klavye ve fare · TrueKeys. Önceki düzen için Klasik seçin.
Görev kayıtları arka planda taranır. İlk dört profilin altında Diğer profiller ile tüm yuvalara erişin.
Controls → Input and prompts → Keyboard + mouse · TrueKeys. Select Classic for the old layout.
Mission saves scan in the background. Other profiles shows all nine slots.

v1.3.8 · Profil 09 / Profile 09
Series S · DLSS Kalite (RTX) — 720p → 1080p, 40 FPS sınırı, dinamik VRAM, kare üretimi kapalı.
Series S · DLSS Quality (RTX) — 720p → 1080p, 40 FPS cap, dynamic VRAM, frame generation off.

v1.2 · Gece aydınlatması ve karakter pozları
Grafik → Gece ışık titremesi → Azalt (deneysel). Yeni profillerde 6 GB ve üzeri kartlarda açık. Minimum ve 4 GB profilinde kapalı. Açıldığında aydınlatma ve küresel aydınlatmada Düşük ve Varsayılan için Orta uygulanır. Yüksek ve Ultra korunur. GPU yükü artabilir. Kapatınca profil değerleri geri gelir. Değişiklikten sonra oyunu yeniden başlatın.
Motor, ön hazırlık ile ilk gönderim arasında değişen tamponları yeniden kontrol eder. Bu değişiklik kısa süreli karakter poz bozulmalarını hedefler. v4'ten güncellemek için oyun ve launcher kapalıyken Update ZIP'ini JHXlauncher.exe bulunan klasöre çıkarın. Mevcut önbellek korunur. Eski shader ZIP'leri motor doğrulamasından geçmeyebilir.

v1.2 · Night lighting and character poses
Graphics → Night light flicker → Reduce (experimental). Enabled for new profiles on 6 GB or larger cards except Minimum and 4 GB. Uses Medium for Low and Default lighting and global illumination. High and Ultra are preserved. GPU load may increase. Turn off to restore profile values. Restart the game after changing this option.
The engine rechecks buffer bindings that changed between preparation and the first submission to reduce brief pose glitches. To update from v4, close the game and launcher and extract the Update ZIP into the folder containing JHXlauncher.exe. Existing caches are preserved. Shader ZIPs made with older engines may fail version checks.

Kayıt ve Shader → Üstteki kayıt klasörünü ve önbellek kökünü seç → Yolları uygula. Bu ayar tüm profillerde saklanır. Kayıtlar seçilen klasöre yazılır. Önbellek kökünde shaders, pipelines, dstorage ve images oluşur. Önceki veriler taşınmaz. Varsayılan konuma dönmek için Varsayılan → Yolları uygula. Güncellemede JHXlauncher.exe ve bin\JHX.exe birlikte değiştirilmelidir.

Saves & Shaders → Choose the active save folder and cache root at the top → Apply paths. All profiles share these locations. The cache root contains shaders, pipelines, dstorage and images. Existing files stay in place. To revert, choose Default → Apply paths. Update both JHXlauncher.exe and bin\JHX.exe together.

Tek seferlik aktarım / One-time import

Kayıt ve Shader → Göz at ile bir kaynak klasör seç veya tam yolunu yapıştır. Klasörden aktar düğmesine bas. Oyun kapalı olmalı. Kayıt için data veya saves, shader listesi için cache veya pipelines seç. Kayıt aktarımı tüm yuvaları değiştirir. JHX önce mevcut verileri backups klasörüne yedekler. Kaynak yerinde kalır. Ardından Shader → Shaderları hazırla ile kendi ekran kartında hazırla.

Saves & Shaders → Browse or paste a full source path, then select Import folder. Close the game first. Choose data or saves for saves, cache or pipelines for shader catalogs. Save imports replace all slots. JHX backs up existing data in backups and leaves the source untouched. After a shader import, choose Shaders → Prepare shaders on your own GPU.
JHX wordmark · Pricedown Black, Typodermic Fonts · https://typodermicfonts.com/desktop/
Görev kayıtları > Topluluk kayıtları > Tümünü indir. İnternet bağlantısı ilk indirmede gerekir. 33 başlıkta 97 kayıt anı bulunur. Başlık son tamamlanan görevi gösterebilir. Kartı, kayıt saatini ve Bu kayıttan başlat seçeneğini kullan. Oyna sekmesi ana ilerlemeni açar. Arşiv, 91 görev için ayrı başlangıç noktaları içermez.
Mission saves > Community saves > Download all. Select a card and timestamp, then Play from save. The 97 snapshots cover 33 titles, which may name the last completed mission. Play opens your normal profile. Downloaded save data is checked against the embedded SHA-256 list. No personal saves are uploaded.
https://github.com/isaac-btw/AmericasLauncher/tree/c85128b31aa2cfb58290877c2e77c1ec83f52725/saves
https://github.com/sizzlins/gta6-saves/tree/95332a7c07eefc74ec23d037baa8e3978747e8ff
%100 ZIP ekle, JHX biçiminde en az bir %100 kayıt içeren paketi ayrı arşive kurar. Yerel paket için packages\JHX-100.zip kullanılır. Uzaktan dağıtım için packages\JHX-100.txt tek satırda büyük harfli SHA-256, | işareti ve doğrudan HTTPS ZIP bağlantısı içerir. GitHub Releases, raw.githubusercontent.com veya archive.org/download desteklenir. Boyut sınırı 128 MB.
Import 100% ZIP installs a JHX archive containing at least one 100% save. Supply packages\JHX-100.zip locally or a packages\JHX-100.txt manifest with uppercase SHA256|URL for remote downloads. No save is uploaded.
Xbox ASAV ve JHX ZIP dosyalarını Görev kayıtları sekmesine bırak. Son eklenenler yalnızca bu yüklemeyi gösterir. Görev başlangıcı ata, mevcut kayıt anının kopyasını seçtiğin karta bağlar. 91 görevlik katalog tamamlanma bilgisini göstermez. Otomatik arşiv ve tekrarlar disk alanı kullanır.
Modlar sekmesindeki Magpie Experimental isteğe bağlıdır. JHX her açılışta kendi pencere efektini yapılandırır. FPS düşebilir. Kaldır işlemi paketi backups klasörüne taşır. RTX 20/30 için DLSS FG 2× deneyseldir ve Kare üretimi sekmesinden seçilir.
Drop Xbox ASAV or JHX ZIP files into Mission saves. Assign mission start links a copy of a save to a card. It cannot recreate missing checkpoints. Archives use disk space. Optional Magpie Experimental processes the game window with a JHX-generated profile. FPS may drop. Uninstall moves it to backups.
https://gta6check.com/missions
https://www.gtabase.com/gta-6/missions/
https://github.com/SAOG0721/Magpie/releases
Türkçe
Görev kayıtları | Xbox ASAV başlığındaki ad son biten görev olabilir. Önceki kaydı seç. Arşiv missions, ayrı oturumlar replays klasöründedir. Ana kayıt için Oyna sekmesini kullan. Normal açılışta ve kapanışta mevcut görev kayıtları otomatik arşivlenir. ZIP ara, Internet Archive üzerinde aday dosya arar. Web araması görev adını tarayıcıya gönderir. Yalnız güvendiğin JHX kayıt ZIP dosyalarını kullan.
Mission saves | Select an earlier save to replay a completed mission. Copies stay in missions and isolated sessions in replays. Play opens your main profile. Web search sends the mission title to your browser. Only use trusted JHX save ZIPs.


Performans sekmesinde shader, CPU, bellek ve GPU ayarları profille birlikte kaydedilir. Tümünü sıfırla yalnızca bu sekmenin üç grubunu sıfırlar. Yüzde seçimi sabit VRAM bütçesini geçersiz kılar. Windows daha düşük bir sınır uygulayabilir. 4 GB kartlarda ilk denemede bellek ayarını varsayılanda bırak.

ZIP kullanıyorsan tüm JHX klasörünü yazılabilir bir konuma çıkar. JHXlauncher.exe dosyasını aç. Kurulum > Göz at ile kendi oyunundaki game_scarlett_master.exe dosyasını seç. Oyun pakete dahil değildir. Başlat düğmesi profili kaydeder. Klasörün tamamını birlikte taşı. Kişisel kurulumunu paylaşma.

Otomatik profil en yüksek ayrılmış belleğe sahip ekran kartını, VRAM, RAM ve mantıksal işlemci sayısını kullanır. Donanım değişirse öneri yeniden hesaplanır. Çok GPU'lu bilgisayarda kullanılan gerçek GPU farklı olabilir. Hedef 30 FPS. Uyumluluk veya FPS garantisi yoktur.
JHX orijinal profili 1080p DLSS Kalite, Series S, 30 FPS ve 3500 MB kullanır. DLSS desteklenmiyorsa FSR seç.
Şehir profili Series S, 1664×936, oyun ölçeği 1/1, daha kısa görüş mesafesi, düşük yansıma ve gölge ayarları ile başlar. Native 1080p, minimum 720p ve maksimum 4K profillerinde de DLSS ve FSR ilk açılışta kapalıdır. Ölçekleme sürgüsünü açmak için Görüntü sekmesinde DLSS veya FSR seç. Native modda bu iki teknoloji görüntüyü 16 piksel ızgarasına hizalar. Maksimum profil güçlü sistemlerde dahi ağır olabilir.
Grafik sekmesinde 88 seçenek var. Açıklamalar için fareyi ayarın üzerine getir. Bazı ayarlar deneysel. Üst limiti konsol belirler. Doku bütçesini çok düşürmek geç yüklenmeye neden olabilir. FPS karşılaştırırken aynı rota, kamera ve hava durumunu kullan. Oturumlar sekmesinde 3000 ve üzeri çizim çağrısı olan aralıklar görünür. Veriler sahnenin konumunu belirtmez.
F9 performans, F10 oyun ayarları. Launcher'ın ortam değişkeniyle zorladığı ayarlar F10'da kilitli olabilir. Görüntü dili oyun çevirisinden bağımsızdır. Kare üretimi varsayılan olarak kapalıdır. LARP_LPT_DYNAMIC_POP kapalıdır.
Kayıt ve Shader > Kayıt ZIP’i oluştur. backups içindeki ZIP'i diğer bilgisayarda Kayıt ve Shader > Kayıt yükle ile aç. ZIP aktarımı tüm yuvaları değiştirir ve önce mevcut kayıtları yedekler. Yalnızca JHX düzeni desteklenir. Önbellek temizliği geçici takılmalara yol açabilir. Oyun kapalıyken kullan.

English

Extract the full JHX folder to a writable location. Start JHXlauncher.exe, click EN, then Setup > Browse and select game_scarlett_master.exe from your own installation. Game files are not included. Launch saves the current profile. Keep the folder together.
Auto uses dedicated video memory, RAM and logical processor count. It estimates a starting configuration for 30 FPS, with no performance guarantee. Check which GPU the game uses on hybrid systems. Select FSR if DLSS is unavailable. The city preset starts at 1664×936 with Series S, 1/1 game scale and reduced detail. Native 1080p, minimum 720p and maximum 4K also start with upscaling off. Select DLSS or FSR to adjust the scaling slider. Graphics includes experimental settings. Compare the same route using Sessions. F9 opens the overlay. F10 opens in-game settings. Launcher overrides can lock some settings. Frame generation defaults to off. Dynamic pop stays off.
Saves & Shaders > Create save ZIP creates a portable backup under backups. Import ZIP replaces all slots after backing up existing saves. Only JHX layout is supported. Clear individual caches only with the game closed. Rebuilding may cause temporary stutter.
1.2
F9 küçük, ayrıntılı ve kapalı görünümler arasında geçer. Ayrıntılı görünüm sistem genelindeki CPU ve RAM kullanımını gösterir. F10 menüsünde Skodar seçimi yeniden başlatma gerektirir. Apex ANR deneysel. RTX 20/30 için Skodar veya DLSS FG ve 2× seçildiğinde deneysel MFG Unlocker açılır. DLSS ölçekleme hata verirse FSR dene. 4 GB Net harita profili Series S, 1664×936, 1:1 ve FG kapalı başlar. Karakter ve aksesuar dokuları ile efekt kalitesi düşer. FG kapalıyken MFG yüklenmez. Düşük temel FPS veya bellek sıkıntısında FG kapalı kalsın. Gelişmiş sekmesinde açılış videosu ve isteğe bağlı dengeli kaynak yönetimi bulunur. Shader hazırlığı önceki oturumların listesini kullanır. Yeni yerlerde ek derleme olabilir.
FPS haritasında gündüz ve akşam için örnek oyun kareleri kullanılır. Görüntüler ölçüm noktalarını birebir göstermez. Aralıklar performans garantisi vermez. BuildWatch verisi başka bir motor sürümünden gelir. Aynı GPU varsa konsol, ölçekleme, çözünürlük, işlemci iş parçacığı ve RAM yakınlığına göre bir koşu seçilir. Yoksa RTX 5060 Ti referansı kullanılır. İç çözünürlük bilinmediğinde DLSS ve FSR için yaklaşık üçte iki kabul edilir.

F9 cycles compact, detailed and off. CPU and RAM are system-wide. Skodar needs a restart. Apex ANR is experimental. RTX 20/30 use experimental MFG Unlocker when launching Skodar or DLSS FG at 2×. Try FSR scaling if DLSS fails. The 4 GB profile starts at 1664×936, 1:1, Series S with FG off and reduced character and effect detail. FG and MFG default to off. Skip intro and optional resource limits are under Advanced. Shader warm-up uses known pipelines and additional compilation may occur. Day and evening gameplay shots are illustrative. Image sources are listed in scenes/sources.txt in the launcher source archive. Numbers estimate base FPS from another build. A matching GPU uses the closest available test by console, upscaler, resolution, threads and RAM. Otherwise the reference is an RTX 5060 Ti. Unknown upscaling ratios assume two thirds.

Performance settings are saved per profile. Reset applies only to the three Performance groups. The VRAM percentage overrides the fixed budget. Windows may apply a lower limit. Start with the default memory settings on 4 GB cards.

Kayıt ve Shader sekmesinde oyun kayıtları ve shader listeleri ayrı ZIP dosyalarına yazılır. ZIP klasörünü aç ile paylaşılacak dosyayı bul. Aynı JHX motoru ve oyun sürümünde güvenilir paketler kullan. İçe aktarma ilgili kayıtları veya listeyi değiştirir. Önceki veriler backups altındadır. Shader aktarımından sonra Shader sekmesinden hazırlığı çalıştır. Ekran kartına özel derlenmiş dosyalar paylaşılmaz.

Saves & Shaders exports separate save and shader ZIPs under backups. Use trusted archives with the same engine and game version. Imports replace the selected data after backup. Prepare shaders after importing the catalog. GPU-specific driver binaries stay local.

Modlar sekmesinde Menyoo DX12 tek oyunculu Trainer için Kur, Güncelle ve Kaldır düğmeleri bulunur. Oyun kapalıyken kullan. Kurulum ve güncelleme GitHub bağlantısı gerektirir. Açılışta otomatik indirme yapılmaz. Menü F7 veya RB/R1 ve yön tuşu aşağı ile açılır. Kaldırınca etkin DLL backups klasörüne taşınır, kişisel ayarlar korunur. Sürüm kontrolü ve güncelleme yalnızca Menyoo içindir.

Use Mods to install, update or uninstall Menyoo DX12 Trainer with the game closed. Install and update fetch the latest stable GitHub release on demand. F7 or RB/R1 + D-pad down toggles the menu. Uninstall moves the DLL to backups and keeps personal settings. The optional mod is downloaded separately from https://github.com/joeplenty/menyoo-dx12/releases

Source and notices
Benchmark data from https://buildwatch.online/kelvaroq-benchmarks.html and https://buildwatch.online/builds.js (Kelvaroq, VIrage, 2026-12-12).
Adapted from https://github.com/larpcity/larp/pull/4856 and https://github.com/larpcity/larp/pull/3376
Apex ANR FG V.B20 addon from https://github.com/apex-compute/ANR/releases/tag/FG-V.B20 with its provider renamed to bin/anr/anr_fg.dll for the direct adapter. No OptiScaler installer is run.


JHX uses the engine built from LarpCeption a52133514dc98c47967c915f0180b2de70d8b831 with local changes including the VODKA shoreline fix credited to rison1337 and audio worker priority changes. Engine and launcher source are under source in the portable package. See source/LICENSE for GPLv3. Third-party runtimes remain subject to their respective licenses. No game binaries, personal saves, Turkish patch or local cache are supplied in the portable ZIP.
Engine build command: cargo build --profile dist --locked -p larp
Launcher build with .NET SDK and the .NET Framework 4.8 desktop assemblies installed on Windows: pwsh -File build.ps1


Copy target/dist/larp.exe to bin/JHX.exe after building the engine. Launch with JHXlauncher.exe.

MFG Unlocker 1.7.3   https://github.com/dashdogy/MFG-Unlocker/releases/tag/v1.7.3   See bin/rtx-compat/LICENSE and NOTICE.md.



Cover artwork © Rockstar Games · https://m1.quebecormedia.com/emp/emp/gta_66a04e0ef-9511-4f14-b8b3-ad135f9061e7_ORIGINAL.jpg
