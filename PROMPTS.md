# CyberHeist — Yapay Zekâ Prompt Günlüğü ve Geliştirme Kayıtları (`PROMPTS.md`)

Bu belge, **CyberHeist (Veri Merkezi Sızma Oyunu)** projesinin **Antigravity IDE** çoklu ajan ortamında geliştirilmesi sürecinde kullanılan kritik promptları, slash komutlarını, üretilen çıktıları ve tarafımızca yapılan manuel değerlendirme/düzeltmeleri kayıt altına alır.

---

## 1. Kullanılan Antigravity Slash Komutları

| # | Slash Komutu | Kullanım Aşaması | Kullanım Amacı ve Etkisi |
| :-: | :--- | :--- | :--- |
| 1 | **`/plan`** | Mimari Planlama (Başlangıç) | Kod yazmadan önce Clean Architecture katmanları, veritabanı şeması, FSM + A\* + Öğrenen Devriye algoritmaları, zorluk matrisleri ve doğrulama planını içeren `implementation_plan.md` dokümanının üretilip onaylanması. |
| 2 | **`/grill-me`** | Faz 4 — Canlı Yayın & Güvenlik Kararları *(Önerilen Son Kontrol)* | Bulut dağıtımı (PostgreSQL / CORS / JWT ortam değişkenleri) ve son teslim kararlarını etkileşimli soru-cevapla doğrulamak için kullanılır. |
| 3 | **`/boost`** | Faz 4 — Son Performans & Deploy Doğrulaması *(Önerilen Son Kontrol)* | Çok aşamalı Docker/Render dağıtım yapılandırması ve kapsamlı doğrulama akışı için kullanılır. |

> **Not:** Teslim öncesi `/grill-me` ve `/boost` komutlarını sohbette çalıştırdığınızda ilgili birebir çıktılar da bu tabloya eklenecektir.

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
