# CyberHeist — Yapay Zekâ Prompt Günlüğü ve Geliştirme Kayıtları (`PROMPTS.md`)

Bu belge, **CyberHeist (Veri Merkezi Sızma Oyunu)** projesinin **Antigravity IDE** çoklu ajan ortamında geliştirilmesi sürecinde kullanılan kritik promptları, slash komutlarını, üretilen çıktıları ve tarafımızca yapılan manuel değerlendirme/düzeltmeleri kayıt altına alır.

---

## 1. Kullanılan Antigravity Slash Komutları

| # | Slash Komutu | Kullanım Aşaması | Kullanım Amacı ve Etkisi |
| :-: | :--- | :--- | :--- |
| 1 | **`/plan`** | Mimari Planlama (Başlangıç) | Kod yazmadan önce Clean Architecture katmanları, veritabanı şeması, FSM + A\* + Öğrenen Devriye algoritmaları, zorluk matrisleri ve doğrulama planını içeren `implementation_plan.md` dokümanının üretilip onaylanması. |
| 2 | **`/grill-me`** | Faz 4 — Canlı Yayın & Güvenlik Kararları | Bulut platformu (Render.com), kalıcı veritabanı (Neon.tech PostgreSQL), canlı Swagger erişimi ve CORS/JWT ortam değişkeni politikalarının etkileşimli soru-cevapla kesinleştirilmesi. |
| 3 | **`/boost`** | Faz 4 — Son Güvenlik, Hijyen & Deploy Denetimi | Salt okunur `guvenlik-denetcisi` ajanı + Git depo hijyen taraması ile XSS, gizli bilgi, Clean Architecture, Docker ve Render+Neon üretim CORS/config denetiminin yapılması. |

> Tüm 3 slash komutu (`/plan`, `/grill-me`, `/boost`) aktif geliştirme ve son denetim aşamalarında bizzat çalıştırılmış ve çıktıları aşağıda belgelenmiştir.

---

## 2. Kritik Promptlar, Çıktılar ve Manuel Müdahaleler

### Prompt #1 — Mevcut Ajan ve Yeteneklerin İncelenmesi
**Birebir Prompt:**
> `proje içerisindeki tüm yetenek ve ajanları gözden geçir`

**Üretilen Çıktının Özeti:**
- `.agents/` dizinindeki tüm ajan, yetenek ve kural dosyaları tarandı; yetki izolasyonu, frontmatter geçerliliği ve eksik yetenekler raporlandı.

**Manuel Müdahale / Değerlendirme:**
- Hazır şablonların eksiklerini gördükten sonra önce kural dosyalarının düzeltilmesi, ardından tamamen CyberHeist'e özgü 6 ajanlı bir mimariye geçilmesi kararı verildi.

---

### Prompt #2 — Kural Dosyalarının Gözden Geçirilmesi ve Hataların Düzeltilmesi
**Birebir Prompt:**
> `Tüm kuralalrı gözden geçir ve hataları düzelt`

**Üretilen Çıktının Özeti:**
- C# kodlama standartları (`**/*.cshtml`, `async void` yasağı, `CancellationToken`, `IDisposable`), EF Core veritabanı kuralları (`FromSqlInterpolated`, `BeginTransactionAsync`, sayfalama, `HasQueryFilter`) ve güvenlik kuralları (`(MarkupString)` XSS, `.env*`, PII loglama yasağı) düzeltildi.

---

### Prompt #3 — `/plan` ile CyberHeist Oyun ve Mimari Planının Oluşturulması
**Kullanılan Slash Komutu:** `/plan`  
**Birebir Prompt:**
> `1. 🕵️‍♂️ CyberHeist (Veri Merkezi Sızma Oyunu — Pac-Man + Gizlilik) ... /plan bu oyunu text tabanlı geliştirmek istiyorum. oyunun hem kendi içinde zorluk seviyesi hem de oynanıyorsa 2 kişilik/bilgisayara karşı zorluk seviyeleri olsun, kullanıcı girişi içersin (identity), kullanıcı girişi kaydedebilsin. Bootstrap kullanılsın. bana bu projenin planını oluşturur musun?`

**Üretilen Çıktının Özeti:**
- Sistem Mimarı ajanı Clean Architecture katman yapısını, EF Core veritabanı şemasını, zorluk matrislerini ve A\*/FSM/Rakip YZ arayüzlerini tasarladı (`implementation_plan.md`).
- Onay sonrası `.NET 10` üzerinde `Domain`, `Application`, `Infrastructure`, `Web` ve `UnitTests` katmanları hayata geçirildi.

**Manuel Müdahale / Değerlendirme:**
- Güvenlik/kod denetimi sonrası Blazor Server `DbContext` eşzamanlılık riski (`IServiceScopeFactory`), NuGet `10.0.15` ➔ `10.0.16` güvenlik yaması, `PeriodicTimer` dispose sırası ve `RestoreFromSnapshot` sınır doğrulamaları uygulatıldı.

---

### Prompt #4 — Ödev Yönergesine Göre Eksik Analizi ve Özgün 6 Ajanlı Mimariye Geçiş
**Birebir Prompt:**
> `Faz 1 ile başla yalnız burada hocanın hazır verdiği yonetici gelistirici kod inceleyici mimar zart zort kısaca agents var ama hoca bizden kendimizin detaylı oluşturmasını istiyor. bu yüzden varolan agentsi değiştir ek bişeyler falan ekle. şu mimar olsun geliştirici vs. onların da hepsinin isimleri değişecek ve hocadan hocadan farklı olsun diye detaylandırıp ek öxzellikler ekleeyebilirsin.`

**Üretilen Çıktının Özeti:**
- Eski genel şablonların tamamı kaldırıldı; kök dizine `AGENTS.md` ve `.agents/` altına projeye özgü **6 Ajan** (`operasyon-komutani`, `sistem-tasarimcisi`, `motor-muhendisi`, `arayuz-mimari`, `guvenlik-denetcisi`, `test-ve-kalite-uzmani`), **5 Yetenek** ve **5 Kural** oluşturuldu.

---

### Prompt #5 — Zorunlu RESTful API, RBAC, Seed Data, Deploy Altyapısı ve v2.0 / v3.0 Yükseltmeleri
**Birebir Promptlar (Özet Zincir):**
> `olur geçelim` (Faz 2: `CyberHeist.Api`, JWT, `Admin`/`User` RBAC, `DbSeeder`, Mobil D-Pad, Postman)  
> `oyun güzel de bence biraz daha geliştrmemiz gerekiyor önce. bence oyuna ek özellikler ekleyip görsel olarak ek şeyler ekleyelim... görsel olarak da geliştirelim mesela harfler yerine oluşturulmuş özel görseller olsun tasarıma uygun`  
> `oyun çok zor daha başlamadan hata mı var bilmiyorum hemen güvenlikler bizi buluveriyor ölüyoruz. 2. si oyun niye 6 eviye ya en az 50 seviye olsun...`  
> `şu kısımda 1. leveli gemeden diğer levelleri oynayamayayım (bu tüm seviyeler için geçerli olsun)... toplam 100 level olsun oyun gitgide zorlaşsın...`  
> `bir de 2 kişilik oyanındığında lider tablosunda gözükmesi için 2. kişiye oyuncu kullanıcı adı girme özelliği ekleyelim`

**Üretilen Çıktının Özeti:**
- `src/CyberHeist.Api` (JWT + Identity, `Admin`/`User` RBAC, Swagger/OpenAPI, `GlobalExceptionHandler` `ProblemDetails`, CORS, `DbSeeder`), `Dockerfile.api`/`Dockerfile.web`/`render.yaml`/PostgreSQL+SQLite çift sağlayıcı desteği eklendi.
- **19 adet özel gradyanlı neon SVG oyun görseli** (+ tek tıkla Klasik ASCII geçişi), **100 seviyeli progresif kampanya** (10 tematik bölge, sıralı bölüm kilit sistemi `GET /api/leaderboard/progress`), **EMP Şoku, Siber Portal, Periyodik Lazer Bariyeri, Turbo Overclock**, **Canlı Isı Haritası**, **2P Asimetrik Mod**, **2. Oyuncu Kullanıcı Adı** (`AddSecondPlayerNameToGameScores` migration), **yüzen yetenek bildirimleri**, **kısa siber güvenlik açılış introsu** ve **prosedürel yankılı karanlık gerilim Web Audio motoru** (her 10 bölümde değişen tema + anında müzik kesen uzun ölüm/zafer sesleri) eklendi.

**Manuel Müdahale / Düzeltmeler:**
- Gerçek çalışma günlüğünde yakalanan ASP.NET Core 10 positional `record` `[property: ...]` doğrulama istisnası (`RecordScoreRequestDto`, `SaveGameRequestDto`, `HeatmapCellDto`) düzeltildi.
- `GridBoard` bulanık overlay'in oyun sürerken aktif kalması (`ShowOverlay="isGameOver"`), harita kenar kaydırma çubukları, kırmızı alarm şeridinin haritayı aşağı kaydırması (layout-shift) ve 2. Oyuncu renginin yeşil botlarla karışması (Elektrik Magenta `rival.svg`) canlı test sırasında tespit edilip giderildi.
- Toplam **57 / 57 xUnit birim testi** ve **0 Uyarı / 0 Hata** ile tüm çözüm doğrulandı.

---

### Prompt #6 — 10 Bölge Tema/Engel Mekaniği, VPN Geri Sayım Çubuğu, Özel İmza Açılışı ve Mobil 60 FPS Optimizasyonu
**Birebir Promptlar (Özet Zincir):**
> `bir de her 10 bölümde bir renk teması değişip yeni özellikler gelsin...`  
> `vpn çok iyi olmuş yalnız ben hani eksien bi çzigi oluyor ya sağdan sola. ondan istiyom. hatta iyice azaldığında vpniniz bitiyor diyip uyarı versin... bi de yeni levellere geçince yeni özellikler geldiği kadar yeni engeller de gelsin ve bu her 10 levele aklensin.`  
> `olmamış ya arayüz çok karışık, aşşırı kasıyo ve çok garip duruyo baksana oynayamadım bile. düzelt bütün hepsini`  
> `hala çok kasıyor ve yan çevirince saçmasapan bişeye dönüyo. bi de hareket ettiğimiz tuşları sağa alalım ya sol çok zor. tuş düzeni dikeyde 2 ele göre ayarlansın yatayda da saüa alalım`

**Üretilen Çıktının Özeti:**
- **10 Bölge Progresif Tema & Engel Sistemi:** `TileType` ve `DataCenterMapGenerator` genişletilerek 10 bölgede değişen renk temaları (`data-chapter="1..10"`), **Şifreli Veri Kasası**, **Hareket Sensörü**, **Firewall Yavaşlatma Bölgesi** ve **Elektrik Şok Tuzağı** eklendi; **62 / 62 xUnit testi** geçirildi.
- **Sıfır-Kaymalı VPN Geri Sayım Çubuğu:** Harita sol üst köşesinde sağdan sola daralan VPN süre çubuğu ve son 1.8 saniyede **`⚠ VPN'İNİZ BİTİYOR!`** uyarısı eklendi.
- **Mobil 60 FPS Turbo Modu & 2-El Konsol Düzeni:** Gerçek telefon testlerinde tespit edilen kasma kaynakları (mobilde 2.4 sn `ConvolverNode` yankı filtresi, 130+ duvar `<img>` DOM düğümü, Blazor `pointer` gidiş-gelişleri ve `backdrop-filter`) kaldırıldı; sağ elde JS tabanlı D-Pad, sol elde EMP/Duraklat/YZ ve yatay `100dvh` tam ekran düzeni kuruldu.

**Manuel Müdahale / Düzeltmeler:**
- Gerçek akıllı telefon ekran görüntüleri üzerinden (dikey ve yatay) 3 tur UX/performans testi yapılarak kesilen görev sonucu modalı tam ekran (`position: fixed`) haline getirildi, kampanya seçicinin son kalınan bölüme otomatik odaklanması sağlandı ve mobilde klavye gerektiren 2 kişilik mod için uyarı/hızlı geçiş eklendi.

---

### Prompt #7 — `/grill-me` ile Canlı Yayın ve Güvenlik Kararlarının Kesinleştirilmesi
**Kullanılan Slash Komutu:** `/grill-me`  
**Birebir Prompt:**
> `/grill-me canlı yayın ve teslim öncesi güvenlik/deploy kararlarını kontrol et`

**Üretilen Çıktının Özeti ve Alınan Kararlar:**
- **Canlı Platform:** `Render.com` (Docker tabanlı `CyberHeist.Api` + `CyberHeist.Web` servisleri, `render.yaml` ile uyumlu).
- **Kalıcı Veritabanı:** `Neon.tech` ücretsiz PostgreSQL (`Database__Provider=PostgreSQL`, URI bağlantı dizesi `DatabaseConnectionHelper` ile güvenli ayrıştırma).
- **API & Güvenlik Politikası:** Hocanın `README.md` üzerinden tek tıkla test edebilmesi için canlıda `Swagger__Enabled=true`, CORS yalnızca canlı Web URL'sine açık (`Cors__AllowedOrigins__0`), JWT gizli anahtarı ve bağlantı dizesi yalnızca Render Environment Variables içinde saklanır.

**Manuel Müdahale / Değerlendirme:**
- 3 kritik mimari karar etkileşimli soru-cevapla onaylandı ve `render.yaml` / `deploy-guide.md` ile tam uyumluluk teyit edildi.

---

### Prompt #8 — `/boost` ile Son Teslim Güvenlik, Depo Hijyeni ve Deploy Denetimi
**Kullanılan Slash Komutu:** `/boost`  
**Birebir Prompt:**
> `/boost teslim öncesi son güvenlik, hijyen ve deploy hazırlık denetimini yap`

**Üretilen Çıktının Özeti:**
- Salt okunur `guvenlik-denetcisi` ajanı tüm mobil/JS/Razor dosyaları, `Dockerfile.api`/`Dockerfile.web`, `render.yaml`, `Program.cs` ve katman referanslarını denetledi: **0 Kritik, 0 Yüksek** bulgu.
- Git depo hijyen taraması `204` izlenen dosyada **0 hijyen sorunu** (sıfır `bin/`, `obj/`, `*.db`, `.env`, `appsettings.Development.json`) ve **6 Ajan / 5 Skill / 5 Rule** yapısını doğruladı.

**Manuel Müdahale / Düzeltmeler:**
- Denetçinin yakaladığı üretim CORS dizi birleştirme riski (`src/CyberHeist.Api/appsettings.json` içindeki `localhost` kalıntısı) `"AllowedOrigins": []` yapılarak giderildi; böylece Render ortamında yalnızca `Cors__AllowedOrigins__0` canlı URL'sine izin verilmesi garanti altına alındı.
