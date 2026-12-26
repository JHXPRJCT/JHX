# JHX v1.3.9 · Native Shaders, JHX Online & Launcher

## English

**Manual update required from 1.3.8.1.** The automatic updater cannot install the Online files and two additional shaders in this release. Close the game and launcher, back up your installation and merge the JHX folder from **JHX-v1.3.9-Update.zip** into your existing JHX folder. Replace matching files. Keep your saves and shader cache.

If you installed the first 1.3.9 build, apply the refreshed Update package manually. If your existing launcher is named **JHX 1.3.9.exe**, rename the incoming **JHXlauncher.exe** to match before merging. If you already installed the refreshed package, the checksums below let you verify your download.

**One Play button, from shader preparation to your next session.** Since 1.3.8.1, JHX has grown into a single home for story saves, graphics profiles, Online sessions and mod management.

### Native shaders
JHX checks your local files before launch and prepares shaders from your game installation when needed. JHX.pack lets it restore individual entries with integrity checks. A route map and live counter show preparation progress. In game, a compact coral-to-pink progress bar tracks additional pipeline work. The first launch after an update can take longer. Some compilation can still occur during play.

### Launcher and Online
- Redesigned home screen, navigation, transitions and icons. See play time, pick a profile, manage saves and backups, and return to your settings on the next launch.
- The full package uses JHX 1.3.9.exe. The engine keeps its JHX.exe filename. Six performance labels, F10 and search results now use consistent names.
- Set a player name, search servers and check occupancy from the new Online screen. Online shares graphics settings with single player and keeps separate session data. Required Online components are verified on download.
- Browse 528 community entries across 18 categories. Search, filter installed items, review dependencies and manage supported packages. Some entries require manual installation. Mods are separate downloads.

### Graphics, input and diagnostics
- Updated 16 compiled variants of eight shadow shaders for two heap sizes.
- Added 2560 × 1080 and manual memory budgets up to 20 GiB, subject to available memory. The default budget is unchanged.
- Optional smaller ray tracing build batches for RDNA 2 6000-series cards experiencing recurring GPU hangs. Off by default because frame rates can be affected.
- Session diagnostics can identify the first unexpectedly truncated archive. The launcher can show the filename after an error exit.
- The default B binding now also activates vehicle nitro. Custom bindings are preserved.

### Downloads
Choose Windows-x64 for a fresh installation or Update for 1.3.8.1. Back up your installation, close the game and launcher, then manually merge the JHX folders and replace matching files. Keep your existing saves and shader cache. The ZIP and tar.gz source archives are generated from the v1.3.9 Git tag. Game files are not included.

---

## Türkçe

**Bu sürüme geçişte bir defaya mahsus elle güncelleme gerekiyor.** Online dosyaları ve iki ek shader bu pakette. Otomatik güncelleyici bu dosyaları kabul etmiyor. İlk 1.3.9 paketini kurduysan oyun ve başlatıcı kapalıyken güncel Update ZIP’ini elle uygula. Klasöründe JHX 1.3.9.exe varsa ZIP’teki JHXlauncher.exe dosyasını önce JHX 1.3.9.exe olarak yeniden adlandır. Aynı sürüm için otomatik bildirim gelmez.

**Oyna’ya bastığında neler oluyor?** JHX artık önce bilgisayarında hangi shader’ların hazır olduğunu kontrol ediyor. Hazırlık gerekiyorsa oyuna girmeden önce başlatıyor. Sen haritadaki rotayı izlerken sayaç ilerliyor. Bir sonraki açılışta JHX kullanılabilir verileri tanıyıp hazır olan işi atlıyor.

1.3.8.1’de kayıt seçimi, klavye ve fare desteği ile tek tıkla mod yönetimini bir araya getirmiştik. **1.3.9 ile JHX’in kapsamı genişledi.** Oyuna hazırlanmak, hikâyeye kaldığın yerden dönmek, bir sunucu bulmak ve modlarını yönetmek artık aynı ana ekrandan başlıyor.

**JHX Online geldi.** Oyuncu adını yaz, sunucuları ara ve doluluklarını gör. Mod kataloğu da büyüdü. Artık 18 kategoride 528 topluluk kaydını başlatıcıdan inceleyebilirsin.

### Native Shader’lar ve JHX.pack

- **Tek Oyna düğmesi.** Çizici seçme adımı kalktı. JHX, hazırlık ve oyun için aynı motoru kullanıyor.
- **Yerel hazırlık.** Motor, gerekli shader verilerini bilgisayarındaki oyun dosyalarından hazırlıyor. İlk açılış veya bir güncelleme sonrasındaki hazırlık zaman alabilir.
- **JHX.pack.** Hazırlanan shader’lar yerel bir pakette saklanıyor. JHX, paketten geri yüklediği girdilerin bütünlüğünü tek tek kontrol ediyor. Geçerli hazırlık verileri varsa tüm süreci baştan çalıştırmıyor.
- **İlerlemeyi takip et.** Haritalı yükleme ekranındaki rota ve sayaç, hazırlığın hangi aşamada olduğunu gösteriyor. Oyun sırasında gereken ek derlemelerde ise üstteki kompakt göstergede solda işlem adı, sağda canlı sayaç var. Dört piksel kalınlığındaki çubuk mercandan pembeye geçiyor.
- Amaç, derleme işinin bir bölümünü oyundan önce tamamlamak. Bazı grafik işlemleri oyun sırasında hâlâ hazırlanabilir. Sonuçlar sisteme göre değişir.

### Yenilenen JHX Launcher

- Yeni ana ekran, üst çubuk, sahne geçişleri ve JX simgeleriyle başlatıcı ve motor aynı görsel kimliği taşıyor. Tam kurulumda başlatıcının adı **JHX 1.3.9.exe**. Motorun dosya adı uyumluluk için **JHX.exe** olarak kaldı.
- Hikâye, Online, görev kayıtları, yedekler ve mod yönetimine ana ekrandan erişebilirsin. Oyun süreni görebilir ve profilini seçebilirsin.
- Profil seçimin ve grafik ayarların kaydediliyor. Tek oyunculu moddan Online’a geçtiğinde aynı görüntü ayarlarını yeniden girmen gerekmiyor.
- Performans menüsündeki altı seçeneğin adı, F10 menüsü, uygulama bilgileri ve arama sonuçları birbiriyle uyumlu hâle getirildi.

### JHX Online

- Yeni Online ekranında pembe el yazısı başlık, yarı saydam alt çubuk ve daha belirgin uyarılar var. Başlık farklı çözünürlüklere ölçekleniyor ve sürekli animasyon çalıştırmıyor.
- Oyuncu adını belirleyip sunucuları arayabilir, doluluklarını kontrol edebilir ve uygun oturumu seçebilirsin. Geçersiz adlar için giriş kuralları ekranda gösteriliyor.
- Online bileşenleri gerektiğinde indiriliyor ve dosya bütünlüğü kontrol ediliyor. Online oturum verileri ayrı klasörlerde tutuluyor.

### Mod kataloğu

- **528 topluluk kaydı** 18 kategoriye ayrıldı. Arama ve sayfalama ile gezilebiliyor. Bir modun gereksinimlerini ve indirme yolunu kurulumdan önce inceleyebilirsin.
- Yönetilen modlarda kurulum durumunu kontrol edebilir, yalnızca kurulu olanları gösterebilir ve desteklenen paketleri güncelleyip kaldırabilirsin. Elle kurulum isteyen içeriklerde ilgili yönergeler gösteriliyor. 528 kayıt, 528 otomatik kurulum anlamına gelmiyor.
- Kaldırma öncesinde kayıt veya oyun içi hazırlık gerektiren modlar için özel uyarılar var. Modların kendileri kurulum paketine dahil değil.

### Görüntü, bellek ve uyumluluk

- Gölge işlemlerinde kullanılan sekiz shader’ın iki farklı bellek düzeni için derlenmiş toplam 16 dosyası güncellendi.

- Ultra geniş ekranlar için **2560 × 1080** eklendi.
- Sabit video belleği bütçesi elle **20 GiB** seviyesine kadar ayarlanabiliyor. Varsayılan bütçe değişmedi. Fiziksel bellek ve sistemin verdiği bütçe geçerliliğini koruyor.
- 6000 serisi RDNA 2 kartlarda tekrarlayan GPU kilitlenmeleri için isteğe bağlı koruma eklendi. **Performans → Shader ve CPU → GPU kilitlenmesi** seçeneği ışın izleme yapılarını daha küçük gruplar hâlinde hazırlıyor. Kare hızını etkileyebildiği için varsayılan olarak kapalı.
- Bir oyun arşivi beklenmedik şekilde sona ererse Oturumlar bölümünde ilk etkilenen dosyanın adını görebilirsin. Oyun hata koduyla kapanırsa başlatıcı da bu bilgiyi gösterebiliyor.
- Araç kullanırken varsayılan **B** tuşu artık nitroyu da çalıştırıyor. Özel tuş atamaları korunuyor.

### İndirme

- **JHX-v1.3.9-Windows-x64.zip** — İlk kurulum. Arşivi boş bir klasöre çıkar ve JHX klasöründeki JHX 1.3.9.exe dosyasını çalıştır.
- **JHX-v1.3.9-Update.zip** — 1.3.8.1 kullanıcıları için. Yedek al, oyunu ve başlatıcıyı kapat. Update ZIP’indeki JHX klasörünü mevcut JHX klasörüyle birleştir ve eşleşen dosyaların üzerine yaz. Mevcut kısayolun JHXlauncher.exe üzerinden çalışmaya devam eder.
- **Kaynak kodu** — ZIP ve tar.gz arşivleri v1.3.9 Git etiketinden otomatik oluşturulur.

Mevcut kayıtlarını ve shader önbelleğini silme. Oyun dosyaları pakete dahil değildir.

---

### SHA-256

    8243b2c936092f0244f849dee25ff4b146880a04c734239ec90cf5f74079c36f  JHX-v1.3.9-Update.zip
    216c1789930b5fb693dbbfee96db9227fe002030e1ffd34f0111ce43c4309265  JHX-v1.3.9-Windows-x64.zip

Thanks to **TrueKeys** for keyboard and mouse support and **Darner** for the TrueKeys integration.

Klavye ve fare desteği için **TrueKeys**’e, TrueKeys entegrasyonu için **Darner**’a teşekkürler.
