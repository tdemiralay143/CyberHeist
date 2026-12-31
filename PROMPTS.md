# CyberHeist — Yapay Zekâ Prompt Günlüğü ve Geliştirme Kayıtları (`PROMPTS.md`)

Bu belge, **CyberHeist (Veri Merkezi Sızma Oyunu)** projesinin **Antigravity IDE** çoklu ajan ortamında geliştirilmesi sürecinde kullanılan kritik promptları, slash komutlarını, üretilen çıktıları ve tarafımızca yapılan manuel değerlendirme/düzeltmeleri kayıt altına alır.

---

## 1. Kullanılan Antigravity Slash Komutları

| # | Slash Komutu | Kullanım Aşaması | Kullanım Amacı ve Etkisi |
| :-: | :--- | :--- | :--- |
| 1 | **`/plan`** | Mimari Planlama (Başlangıç) | Kod yazmadan önce Clean Architecture katmanları, veritabanı şeması, FSM + A\* + Öğrenen Devriye algoritmaları, zorluk matrisleri ve doğrulama planını içeren `implementation_plan.md` dokümanının üretilip onaylanması. |
| 2 | **`/grill-me`** | Faz 4 — Canlı Yayın & Mimari Doğrulama *(Planlandı / Uygulanacak)* | Bulut dağıtımı (PostgreSQL / CORS / JWT ortam değişkenleri) ve son güvenlik kararlarını etkileşimli soru-cevapla netleştirmek için kullanılacaktır. |
| 3 | **`/boost`** | Faz 4 — Deploy & Performans Optimizasyonu *(Planlandı / Uygulanacak)* | Çok aşamalı Docker/Cloud dağıtım yapılandırması ve canlı ortam doğrulamasında derin analiz ve doğrulama akışı için kullanılacaktır. |

> **Not:** Faz 4 (Canlı Yayın / Deploy) aşamasında `/grill-me` ve `/boost` komutları çalıştırıldığında ilgili birebir promptlar ve çıktılar bu tabloya ve aşağıdaki günlüğe eklenecektir.

---

## 2. Kritik Promptlar, Çıktılar ve Manuel Müdahaleler

### Prompt #1 — Mevcut Ajan ve Yeteneklerin İncelenmesi
**Birebir Prompt:**
> `proje içerisindeki tüm yetenek ve ajanları gözden geçir`

**Üretilen Çıktının Özeti:**
- `.agents/` dizinindeki tüm ajan, yetenek ve kural dosyaları tarandı; yetki izolasyonu, frontmatter geçerliliği, eksik `blazor-ui` yeteneği, alt ajan etiket eksikleri ve `gelistirici.md` içindeki yazım hatası raporlandı.

**Manuel Müdahale / Değerlendirme:**
- Hazır şablonların eksiklerini gördükten sonra tüm kural dosyalarının düzeltilmesi ve ardından projenin kendi özgün ajan mimarisine geçirilmesi kararı verildi.

---

### Prompt #2 — Kural Dosyalarının Gözden Geçirilmesi ve Hataların Düzeltilmesi
**Birebir Prompt:**
> `Tüm kuralalrı gözden geçir ve hataları düzelt`

**Üretilen Çıktının Özeti:**
- `csharp-standards.md` dosyasına `**/*.cshtml` glob'u, `async void` yasağı, `CancellationToken` ve `IDisposable`/`IAsyncDisposable` kuralları eklendi.
- `database-rules.md` içindeki hatalı `+$"{}"` ifadesi EF Core `FromSql`/`FromSqlInterpolated` ayrımıyla düzeltildi; `BeginTransactionAsync` atomiklik kapsamı, sayfalama ve `HasQueryFilter` kuralları eklendi.
- `security-rules.md` dosyasına Blazor `(MarkupString)` XSS kuralı, `**/.env*` glob'u ve loglarda PII/token yasağı eklendi.

**Manuel Müdahale / Değerlendirme:**
- Kural değişiklikleri satır satır incelendi ve geliştirme sürecinde tüm ajanların bu kırmızı çizgilere uyması zorunlu kılındı.

---

### Prompt #3 — `/plan` ile CyberHeist Oyun ve Mimari Planının Oluşturulması
**Kullanılan Slash Komutu:** `/plan`  
**Birebir Prompt:**
> `1. 🕵️‍♂️ CyberHeist (Veri Merkezi Sızma Oyunu — Pac-Man + Gizlilik)`
> `Ekranda Ne Görürsün? Karanlık/neon bir veri merkezi haritası (karelerden oluşur). Haritada duvarlar, koridorlar, 5 tane parlayan Veri Sunucusu, 1 tane kilitli Çıkış Kapısı, senin Etik Hacker karakterin ve 2–3 tane Güvenlik Botu var.`
> `Nasıl Oynanır? WASD veya ok tuşlarıyla yürürsün. Botlara yakalanmadan 5 sunucudaki şifreli veriyi toplarsın. Hepsini toplayınca Çıkış Kapısı yeşile döner; oraya girersen bölümü kazanırsın! Haritada VPN Maskesi (Görünmezlik) bonusu var: alınca 4 saniye botlar seni göremez. Yürürken arkanda kısa süreli dijital ayak izi (log) kalır; bot bu izi görürse peşine düşer.`
> `Yapay Zeka Arkada Ne Yapıyor? FSM (Durum Makinesi): Botların 3 modu var → 🟢 Devriye (kendi rotasında gezer) ➔ 🟡 Şüpheli (ayak izini görünce oraya gider) ➔ 🔴 Takip (seni görünce kovalar). A* (A-Star) Yol Bulma: Bot duvarlara çarpmadan seni yakalayacak en kısa yolu sürekli hesaplar. (Hatta ekrana bir "YZ Yolunu Göster" butonu koyarız; hocaya botun çizdiği kırmızı rotayı canlı gösterebilirsin!) Öğrenen Devriye: Hangi koridordan çok geçersen bir sonraki bölümde botlar orayı daha sık kontrol eder.`
> `/plan bu oyunu text tabanlı geliştirmek istiyorum. oyunun hem kendi içinde zorluk seviyesi hem de oynanıyorsa 2 kişilik/bilgisayara karşı zorluk seviyeleri olsun, kullanıcı girişi içersin (identity), kullanıcı girişi kaydedebilsin. Bootstrap kullanılsın. bana bu projenin planını oluşturur musun?`

**Üretilen Çıktının Özeti:**
- Sistem Mimarı ajanı Clean Architecture katman yapısını, EF Core veritabanı şemasını (`GameSaves`, `GameScores`, `HeatmapEntries`, Identity), zorluk matrislerini ve A\*/FSM/Rakip YZ arayüzlerini tasarladı.
- `implementation_plan.md` oluşturuldu; onay sonrası `.NET 10` üzerinde `Domain`, `Application`, `Infrastructure`, `Web` ve `UnitTests` katmanları hayata geçirildi (16/16 xUnit testi).

**Manuel Müdahale / Değerlendirme:**
- 2 Kişilik Lokal mod için **2 Etik Hacker Veri Yarışı (`WASD` vs `Ok Tuşları`)** ve **Gerçek Zamanlı 120 ms Tick** varsayılanları onaylandı.
- Kod incelemesi sonucunda tespit edilen Blazor Server `DbContext` eşzamanlılık riski (`IServiceScopeFactory` ile çözüldü), NuGet `10.0.15` ➔ `10.0.16` güvenlik yaması, `PeriodicTimer` dispose sırası ve `RestoreFromSnapshot` sınır doğrulamaları uygulatıldı.

---

### Prompt #4 — Ödev Yönergesine Göre Eksik Analizi ve Yol Haritası
**Birebir Prompt:**
> `hocamız bize böyle bir ödev verdi ve bu projeyi bundan dolayı yaptık seninle. ben bu ödevde ne kadar şeyi yapmışım ne kadar şeyim eksik ve daha neler yapabilirim bana plan çıkar?` *(Ödev Yönergesi PDF ekiyle)*

**Üretilen Çıktının Özeti:**
- 100 puanlık yönergeye göre 4 bölümlü gap analizi yapıldı; zorunlu RESTful API (`CyberHeist.Api`), `Admin`/`User` rolleri, Seed Data, mobil dokunmatik D-Pad, kök dizinde `AGENTS.md`, 5 Skill + 5 Rule, GitHub dokümantasyonu ve Canlı Deploy için 5 fazlık eylem planı çıkarıldı.

**Manuel Müdahale / Değerlendirme:**
- Önce proje-özgü ajan mimarisinin (Faz 1), ardından RESTful API + RBAC + Mobil D-Pad katmanının (Faz 2) ve detaylı GitHub standartlarının (Faz 3) sırayla uygulanmasına karar verildi.

---

### Prompt #5 — Özgün CyberHeist Ajan, Yetenek ve Kural Mimarisine Geçiş (Faz 1)
**Birebir Prompt:**
> `Faz 1 ile başla yalnız burada hocanın hazır verdiği yonetici gelistirici kod inceleyici mimar zart zort kısaca agents var ama hoca bizden kendimizin detaylı oluşturmasını istiyor. bu yüzden varolan agentsi değiştir ek bişeyler falan ekle. şu mimar olsun geliştirici vs. onların da hepsinin isimleri değişecek ve hocadan hocadan farklı olsun diye detaylandırıp ek öxzellikler ekleeyebilirsin.`

**Üretilen Çıktının Özeti:**
- Eski genel şablon dosyalarının tamamı kaldırıldı; kök dizine `AGENTS.md` ve `.agents/` altına projeye özgü **6 Ajan** (`operasyon-komutani`, `sistem-tasarimcisi`, `motor-muhendisi`, `arayuz-mimari`, `guvenlik-denetcisi`, `test-ve-kalite-uzmani`), **5 Yetenek** (`katmanli-oyun-mimarisi`, `yapay-zeka-ve-oyun-motoru`, `api-kimlik-ve-rbac`, `neon-blazor-arayuz`, `guvenlik-ve-solid-denetimi`) ve **5 Kural** dosyası oluşturuldu.

**Manuel Müdahale / Değerlendirme:**
- Salt okunur izolasyonun iki ajanda (`sistem-tasarimcisi` ve `guvenlik-denetcisi`) korunması ve test sorumluluğunun ayrı bir `test-ve-kalite-uzmani` ajanına verilmesi sağlandı.

---

### Prompt #6 — Zorunlu RESTful API, Roller, Seed Data, Mobil D-Pad ve Güvenlik Denetimi (Faz 2)
**Birebir Prompt:**
> `olur geçelim` *(Faz 2 onay talebine yanıt)*

**Üretilen Çıktının Özeti:**
- `src/CyberHeist.Api` (JWT Bearer + Identity, `Admin`/`User` RBAC, Swagger/OpenAPI, `GlobalExceptionHandler` `ProblemDetails`, CORS, `appsettings.example.json`) doğrulandı ve `DbSeeder` 5 demo skor + örnek `HeatmapEntry` kayıtlarıyla tamamlandı.
- `CyberHeist.Web` tamamen `CyberHeist.Api` istemcilerine (`Services/ApiClients/`) ayrıldı; `Admin.razor`, `MobileDPad.razor` ve `docs/api-collection.json` doğrulandı (`24/24` xUnit testi, `0 Uyarı / 0 Hata`).
- `guvenlik-denetcisi` raporundaki 5 uyarı (`Swagger:Enabled` varsayılanı `false`, Production CORS fallback kısıtı, `HeatmapController.Get` girdi doğrulaması, `Admin.razor` `CancellationTokenSource`/sayfa sınırı ve `ApiClientBase` debug loglama) kapatılıp tekrar derlendi.

**Manuel Müdahale / Değerlendirme:**
- `appsettings.Development.json` dosyalarının sürüm kontrolüne gitmemesi için `.gitignore` içine alınması ve yerine `appsettings.example.json` + `.env.example` şablonlarının tutulması sağlandı.
