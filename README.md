# 🕵️‍♂️ CyberHeist — Veri Merkezi Sızma Oyunu (Pac-Man + Gizlilik)

> 🌐 **Canlı Demo (Frontend):** [https://cyberheist-web.onrender.com](https://cyberheist-web.onrender.com)  
> 🔌 **Canlı API / Swagger:** [https://cyberheist-api.onrender.com/swagger](https://cyberheist-api.onrender.com/swagger)  
> 🎬 **Demo Videosu:** [https://streamable.com/edqs6w](https://streamable.com/edqs6w)  
> *(Not: Render ücretsiz planında ilk açılışta uyku modundan uyanması 30–50 saniye sürebilir. Giriş ekranından **⚡ Misafir Olarak Tek Tıkla Gir** ile kayıt olmadan oynayabilirsiniz.)*

[![.NET 10](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Blazor Web App](https://img.shields.io/badge/Frontend-Blazor%20%2B%20Bootstrap%205-7952B3?logo=bootstrap)](https://getbootstrap.com/)
[![ASP.NET Core Web API](https://img.shields.io/badge/API-RESTful%20%2B%20JWT%20%2B%20Swagger-009688?logo=swagger)](https://swagger.io/)
[![xUnit Tests](https://img.shields.io/badge/Tests-62%20Passed-2ea44f)](tests/CyberHeist.UnitTests)
[![Campaign](https://img.shields.io/badge/Campaign-100%20Levels-00f0ff)](src/CyberHeist.Application/Engine/DataCenterMapGenerator.cs)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

---

## 1. Proje Özeti

**CyberHeist**, klasik **Pac-Man** temposunu **gizlilik (stealth)** ve **3 katmanlı yapay zekâ** mekanikleriyle birleştiren, **24 adet özel gradyanlı neon SVG oyun görseli** ile tek tıkla geçiş yapılabilen **Klasik ASCII** moduna sahip **100 seviyeli** bir veri merkezi sızma oyunudur.

Oyuncu bir **Etik Hacker (`@`)** olarak güvenlik botlarına (`B`) yakalanmadan veri merkezindeki **5 şifreli Veri Sunucusunu (`S`)** hackler; **VPN Maskesi (canlı geri sayım çubuklu)**, **EMP Şoku**, **Siber Portal**, **Periyodik Lazer Bariyeri**, **Turbo Overclock**, **Şifreli Veri Kasası**, **Hareket Sensörü**, **Firewall Yavaşlatma Bölgesi** ve **Elektrik Şok Tuzağı** mekaniklerini kullanarak tüm verileri topladıktan sonra yeşile dönen **Çıkış Kapısından (`E`)** kaçıp bölümü tamamlar.

---

## 2. Temel Özellikler

### 100 Seviyeli Progresif Kampanya, 10 Renk Teması & Bölüm Kilit Sistemi
- **10 Tematik Bölge × 10 Seviye = 100 Seviye** (`Kolay`, `Orta` ve `Zor` zorluklarının her birinde bağımsız 100 seviye!). Her 10 bölümde bir **harita renk teması** (`data-chapter="1..10"`), **arka plan müzik teması** ve **yeni engel/bonus mekanikleri** devreye girer.
- **Sıralı Kilit Sistemi (`GET /api/leaderboard/progress`):** 1. bölümü tamamlamadan 2. bölüme (ve kilitli hiçbir sonraki bölüme) geçilemez; ilerleme kullanıcı ve mod/zorluk bazında veritabanında kalıcı olarak saklanır ve kampanya haritası açıldığında oyuncunun kaldığı son bölüme otomatik odaklanır.
- **Gitgide Zorlaşan Denge:** İlk 3 saniye güvenli başlangıç koruması + botların oyuncudan en az 10 kare uzakta doğması; seviye ilerledikçe bot sayısı (`25+`, `65+`), görüş menzili (`20+`, `50+`, `80+`), bot hızı, lazer/şok temposu ve öğrenen devriye ağırlığı kademeli artar.

### Görsel Modlar & Harita Öğeleri (24 Özel Neon SVG İkonu ↔ Klasik ASCII)
| Sembol | Öğe | Açıklama |
| :---: | :--- | :--- |
| `#` | Duvar | Bölge rengine uyumlu geçilemez siber duvar ve görüş hattı engeli |
| `@` | Etik Hacker (P1) | Camgöbeği (`#00f0ff`) — `WASD` / `Ok Tuşları` / Mobil Sağ-El D-Pad + Swipe |
| `&` | 2. Oyuncu / Rakip YZ | Elektrik Magenta (`#ff2ea6`) — 2P modda `Ok Tuşları` + özel kullanıcı adı |
| `B` | Güvenlik Botu | FSM durumuna göre 🟢 Devriye / 🟡 Şüpheli / 🔴 Takip / ⚡ Sersem |
| `S` / `✓` | Veri Sunucusu | 5 adet şifreli sunucu; hepsi hacklenince çıkış kapısı açılır |
| `X` / `E` | Çıkış Kapısı | `X`: Kilitli · `E`: Açık çıkış portalı (bölüm zaferi) |
| `V` | VPN Maskesi | Zorluğa göre 4–6 sn bot görüşünü engeller; sol üstte azalan geri sayım çubuğu ve **`⚠ VPN'İNİZ BİTİYOR!`** uyarısı gösterir |
| `⚡` | EMP Şoku | `Space` / Mobil tuş ile 3 kare yarıçaptaki botları 3 sn sersemletir |
| `O` | Siber Portal | İki bağlı portal düğümü arasında anında kuantum ışınlanma |
| `=` | Lazer Bariyeri | Periyodik açılıp kapanan kırmızı plazma güvenlik bariyeri |
| `+` | Turbo Overclock | +200 bonus puan, +0.5x kombo artışı ve 5 sn güçlendirme |
| `$` | Şifreli Veri Kasası | Bölge 3+ (21+) bonus hazine; yüksek ekstra skor ve kombo kazandırır |
| `!` | Hareket Sensörü | Bölge 2+ (11+) güvenlik engeli; basıldığında tüm botları o noktaya çeker |
| `%` | Firewall Yavaşlatma | Bölge 3+ (21+) siber bölge; geçerken kısa süreli hız kısıtlaması uygular |
| `^` | Elektrik Şok Tuzağı | Bölge 5+ (41+) periyodik yüksek voltaj engeli; aktifken geçilemez |
| `~` / `·` | Ayak İzi & A\* Rotası | Dijital log izleri + **"YZ Yolunu Göster"** ve **"Isı Haritasını Göster"** |

### 3 Katmanlı Yapay Zekâ
1. **FSM (3 Durumlu Durum Makinesi):** 🟢 `Patrol` (Devriye) ➔ 🟡 `Suspicious` (Ayak izi veya son görülen noktayı araştırma) ➔ 🔴 `Chase` (Bresenham Line-of-Sight ile oyuncuyu kovalamaca).
2. **A\* (A-Star) Yol Bulma:** `PriorityQueue` + Manhattan sezgiseli + aktif lazer engeli farkındalığı; **"YZ Yolunu Göster"** ile haritada canlı izlenir.
3. **Öğrenen Devriye (Heatmap):** Oyuncunun sık geçtiği koridorlar `HeatmapEntries` tablosunda birikir; sonraki bölümlerde botlar bu bölgeleri daha sık kontrol eder ve **"Isı Haritasını Göster"** ile canlı görüntülenir.

### 4 Oyun Modu, Mobil El Konsolu Deneyimi, Ses Motoru & Başarımlar
- **Tek Kişilik (`SinglePlayer`)**, **2 Kişilik Lokal Veri Yarışı (`LocalTwoPlayer`)**, **2 Kişilik Asimetrik (`LocalAsymmetric` — Hacker vs Güvenlik Operatörü)** ve **Bilgisayara Karşı (`VsAi`)**.
- **2. Oyuncu Kullanıcı Adı:** 2 kişilik modlarda girilen 2. oyuncu adı oyun içi mesajlarda ve Liderlik Tablosunda neon magenta **`vs <Oyuncu2>`** rozetiyle görünür. Mobilde klavye gerektiren 2P modları için akıllı uyarı ve tek tıkla Tek Kişilik / Rakip YZ geçişi sunulur.
- **Mobil 60 FPS Turbo Modu & Yatay El Konsolu:** Telefonda ağır GPU/ses efektleri (`backdrop-filter`, `ConvolverNode`, gereksiz duvar `<img>` düğümleri) otomatik kapatılır; dikey ve yatay modda **2-el ergonomisi** (sol elde `⚡ EMP / ⏸ / 🧭 YZ`, sağ elde sıfır-gecikmeli JS D-Pad + haritada kaydırma/Swipe) ve **`⛶` Tam Ekran** desteği ile akıcı mobil oynanış sağlanır.
- **Karanlık Gerilim Web Audio Motoru (`soundInterop.js`):** Harici ses dosyası gerektirmeyen, masaüstünde prosedürel salon yankılı (`ConvolverNode`) 3 gerilim arka plan teması (her 10 bölümde otomatik değişir), ilk ziyaret siber güvenlik açılış animasyonu + özel imza sesi, site geneli mekanik tıklama sesleri ve ölüm/zafer anında müziği anında kesen sinematik efektler.
- **Görev Raporu, Rütbe (`S+ / A / B / C / F`) & Başarım Rozetleri:** Harita içi bulanık cam overlay (mobilde tam ekran modal) üzerinde *Hayalet Sızmacı*, *Hız Canavarı*, *Kombo Kralı*, *EMP Taktisyeni* ve *S+ Efsanesi* madalyaları.

---

## 3. Mimari ve Veritabanı Tasarımı

Proje **.NET 10 (LTS)** üzerinde katı bağımlılık yönüne (dıştan içe) sahip **Clean Architecture** ile geliştirilmiştir. Frontend (`CyberHeist.Web`) veritabanına doğrudan değil **yalnızca `CyberHeist.Api`** üzerinden erişir:

```mermaid
flowchart LR
    Web["CyberHeist.Web\n(Blazor Server + Bootstrap 5 + Mobil D-Pad)"]
    Api["CyberHeist.Api\n(RESTful API + JWT + RBAC + Swagger + ProblemDetails)"]
    App["CyberHeist.Application\n(GameEngine, A*, FSM, RivalAI, Services, DTOs)"]
    Infra["CyberHeist.Infrastructure\n(EF Core, Identity, Migrations, DbSeeder, Repositories)"]
    Domain["CyberHeist.Domain\n(Entities, Enums, ValueObjects, Presets)"]

    Web -->|HTTP + JWT| Api
    Web --> App
    Api --> App
    Api -.->|DI| Infra
    Infra --> App
    Infra --> Domain
    App --> Domain
```

- **Veritabanı ER Diyagramı:** Detaylı Mermaid diyagramı ve indeks açıklamaları için [docs/er-diagram.md](docs/er-diagram.md) dosyasına bakın.
- **Postman Koleksiyonu:** Tüm uç noktalar için hazır koleksiyon [docs/api-collection.json](docs/api-collection.json) dosyasındadır.
- **Canlı Yayın / Deploy Rehberi:** Neon/Supabase PostgreSQL + Render/Railway ve Docker Compose kurulumu için [docs/deploy-guide.md](docs/deploy-guide.md) dosyasına bakın.

### Başlıca RESTful API Uç Noktaları
| Metot | Uç Nokta | Yetki | Açıklama |
| :---: | :--- | :---: | :--- |
| `POST` | `/api/auth/register` | Herkes | Yeni kullanıcı kaydı (`User` rolü) + JWT üretimi |
| `POST` | `/api/auth/login` | Herkes | Kimlik doğrulama + JWT üretimi |
| `GET` | `/api/auth/me` | `Authorize` | Aktif kullanıcı profili ve roller |
| `GET/POST/DELETE` | `/api/saves`, `/api/saves/{id}` | `Authorize` | Kullanıcıya özel (IDOR korumalı) oyun kaydetme, yükleme, silme |
| `GET` / `POST` | `/api/leaderboard`, `/api/leaderboard/match-result` | Herkes / `Authorize` | Filtreli & sayfalı skor tablosu / atomik skor + heatmap kaydı |
| `GET` | `/api/leaderboard/progress` | `Authorize` | Kullanıcının mod/zorluk bazlı en yüksek tamamladığı bölüm |
| `GET` / `POST` | `/api/heatmap/{mapKey}` | `Authorize` | Öğrenen Devriye ısı haritası okuma ve toplu güncelleme |
| `GET` / `DELETE` | `/api/admin/overview`, `/api/admin/users`, `/api/admin/scores/{id}` | `Roles="Admin"` | Sistem istatistikleri, kullanıcı listesi ve skor moderasyonu |

---

## 4. Çoklu Ajan Orkestrasyonu

Proje kök dizinindeki [AGENTS.md](AGENTS.md) ve `.agents/` klasörü altında projeye özel tasarlanmış **6 Ajan** (`operasyon-komutani`, `sistem-tasarimcisi`, `motor-muhendisi`, `arayuz-mimari`, `guvenlik-denetcisi`, `test-ve-kalite-uzmani`), **5 Yetenek (`SKILL.md`)** ve **5 Kural (`.md`)** ile geliştirilmiştir. Tüm geliştirme promptları ve manuel müdahaleler [PROMPTS.md](PROMPTS.md) dosyasında belgelenmiştir.

---

## 5. Kullanılan Teknolojiler ve Yapay Zekâ Araçları

- **Backend & Oyun Motoru:** C# 13, .NET 10 (LTS), ASP.NET Core Web API, Entity Framework Core 10, ASP.NET Core Identity, JWT Bearer, Swashbuckle (Swagger/OpenAPI)
- **Frontend:** Blazor Web App (Interactive Server + Static SSR), Bootstrap 5.3, Özel Karanlık/Neon CSS (`cyberheist.css`), 24 Neon SVG Sprite, Web Audio API Ses/Müzik Motoru (`soundInterop.js`), Klavye + Mobil Swipe/D-Pad Interop (`keyboardInterop.js`)
- **Veritabanı:** SQLite (yerel geliştirme) / PostgreSQL (canlı dağıtım uyumlu), Code-First Migrations (`InitialCreate`, `AddSecondPlayerNameToGameScores`), Idempotent `DbSeeder`
- **Test & Kalite:** xUnit (**62 / 62** birim testi), Postman API Koleksiyonu
- **Yapay Zekâ Araçları:** Antigravity IDE çoklu ajan orkestrasyonu (6 özel ajan, 5 skill, 5 rule)

---

## 6. Yerel Kurulum ve Çalıştırma

### Ön Koşullar
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.x`)

### Adımlar
1. **Depoyu klonlayın:**
   ```powershell
   git clone https://github.com/tdemiralay/CyberHeist.git
   cd CyberHeist
   ```
2. **Yerel yapılandırma dosyalarını oluşturun:**
   - `src/CyberHeist.Api/appsettings.example.json` dosyasını `src/CyberHeist.Api/appsettings.Development.json` olarak kopyalayıp `Jwt:Key` alanına en az 32 karakterlik bir yerel geliştirme anahtarı girin.
   - *(Opsiyonel)* `src/CyberHeist.Web/appsettings.example.json` dosyasını `src/CyberHeist.Web/appsettings.Development.json` olarak kopyalayıp `ApiSettings:BaseUrl` değerini (`http://localhost:5218`) doğrulayın.
3. **Derleme ve Testleri Çalıştırın:**
   ```powershell
   dotnet build CyberHeist.sln --nologo
   dotnet test CyberHeist.sln --verbosity normal
   ```
4. **Tek Tıkla veya Ayrı Terminallerde Başlatın:**
   - Windows'ta proje kökündeki `baslat.bat` dosyasına çift tıklayarak hem API hem Web'i tek seferde başlatabilir, veya iki ayrı terminalde çalıştırabilirsiniz:
   ```powershell
   # Terminal 1 — RESTful API & Swagger (http://localhost:5218/swagger)
   dotnet run --project src/CyberHeist.Api

   # Terminal 2 — Blazor Web Arayüzü (http://localhost:5018)
   dotnet run --project src/CyberHeist.Web
   ```

---

## 7. Masaüstü ve Mobil Ekran Görüntüleri

### Masaüstü Görünümü (Web & RESTful API / Swagger)
| Açılış Ekranı (`tuççe PRESENTS · 2027`) | Ana Oyun Lobisi & Canlı Mini Arena |
| :---: | :---: |
| ![Açılış Ekranı](assets/desktop-splash.jpg) | ![Ana Oyun Lobisi](assets/desktop-home.jpg) |

| 100 Seviyeli Kampanya Haritası | Canlı Oynanış & EMP Bildirimi |
| :---: | :---: |
| ![Kampanya Haritası](assets/desktop-campaign.jpg) | ![Canlı Oynanış](assets/desktop-gameplay.jpg) |

| Görev Tamamlandı (Operasyon Raporu) | Liderlik Tablosu |
| :---: | :---: |
| ![Operasyon Raporu](assets/desktop-victory.jpg) | ![Liderlik Tablosu](assets/desktop-leaderboard.jpg) |

| Canlı RESTful API — Swagger / OpenAPI |
| :---: |
| ![Swagger UI](assets/desktop-swagger.png) |

### Mobil Görünümü (Dikey D-Pad & Yatay El Konsolu Modu)
| Mobil Ana Lobi | Mobil Dikey Oyun & Ortalanmış D-Pad | Mobil Yatay El Konsolu Modu |
| :---: | :---: | :---: |
| ![Mobil Ana Lobi](assets/mobile-home.jpg) | ![Mobil Dikey Oyun](assets/mobile-game-portrait.jpg) | ![Mobil Yatay Konsol](assets/mobile-game-landscape.jpg) |

---

## 8. Demo Videosu

- 🎬 **Canlı Oynanış, Yapay Zekâ (A\* + FSM + Isı Haritası) ve Swagger API Demo Videosu:** [https://streamable.com/edqs6w](https://streamable.com/edqs6w)

---

## 9. Yapay Zeka Kullanım Beyanı

Bu proje, **Antigravity IDE** üzerinde kurgulanan 6 ajanlı, 5 yetenekli ve 5 kurallı çoklu ajan mimarisi yardımıyla geliştirilmiştir. Mimari planlama, 100 seviyeli A\*/FSM/Öğrenen Devriye oyun motoru, RESTful API, Blazor + Bootstrap 5 neon masaüstü/mobil arayüzü, Web Audio ses motoru ve 62 adet xUnit testinin üretiminde yapay zekâ desteği alınmış; tüm kodlar güvenlik denetçisi ajanı ve tarafımızca yapılan manuel inceleme, gerçek cihaz (masaüstü + mobil) canlı testleri ve derleme süreçlerinden geçirilerek doğrulanmıştır. Geliştirme sürecindeki kritik promptlar ve müdahaleler [PROMPTS.md](PROMPTS.md) dosyasında eksiksiz paylaşılmıştır.

---

## 10. Lisans

Bu proje [MIT Lisansı](LICENSE) altında lisanslanmıştır.
