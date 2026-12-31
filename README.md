# 🕵️‍♂️ CyberHeist — Veri Merkezi Sızma Oyunu (Pac-Man + Gizlilik)

> **Canlı Demo (Frontend):** `[Canlı Frontend URL — Faz 4 Deploy sonrası eklenecek]` *(Yerel: `http://localhost:5018`)*  
> **Canlı API / Swagger:** `[Canlı API / Swagger URL — Faz 4 Deploy sonrası eklenecek]` *(Yerel: `http://localhost:5218/swagger`)*

[![.NET 10](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Blazor Web App](https://img.shields.io/badge/Frontend-Blazor%20%2B%20Bootstrap%205-7952B3?logo=bootstrap)](https://getbootstrap.com/)
[![ASP.NET Core Web API](https://img.shields.io/badge/API-RESTful%20%2B%20JWT%20%2B%20Swagger-009688?logo=swagger)](https://swagger.io/)
[![xUnit Tests](https://img.shields.io/badge/Tests-24%20Passed-2ea44f)](tests/CyberHeist.UnitTests)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

---

## 1. Proje Özeti

**CyberHeist**, klasik **Pac-Man** temposunu **gizlilik (stealth)** ve **3 katmanlı yapay zekâ** mekanikleriyle birleştiren, **metin/ASCII tabanlı karanlık-neon** temalı bir veri merkezi sızma oyunudur.

Oyuncu bir **Etik Hacker (`@`)** olarak güvenlik botlarına (`B`) yakalanmadan veri merkezindeki **5 şifreli Veri Sunucusunu (`S`)** hackler, **VPN Maskesi (`V`)** ile kısa süreli görünmezlik kazanır, arkasında bıraktığı **dijital ayak izlerine (`~`)** dikkat ederek tüm verileri topladıktan sonra yeşile dönen **Çıkış Kapısından (`E`)** kaçıp bölümü tamamlar.

---

## 2. Temel Özellikler

### Oyun Mekaniği & Metin/ASCII Harita Sembolleri
| Sembol | Anlamı | Açıklama |
| :---: | :--- | :--- |
| `#` | Duvar | Geçilemez veri merkezi duvarı ve görüş hattı engeli |
| `.` | Koridor | Hareket edilebilir alan |
| `@` | Etik Hacker (P1) | `WASD` (veya tek kişilikte `Ok Tuşları`) / Mobil D-Pad ile yönetilir |
| `&` | 2. Oyuncu / Rakip YZ | 2P Lokal modda `Ok Tuşları`, `VsAi` modunda otonom Rakip Hacker |
| `B` | Güvenlik Botu | FSM durumuna göre 🟢 Devriye / 🟡 Şüpheli / 🔴 Takip rengini alır |
| `S` / `✓` | Veri Sunucusu | `S`: Hacklenecek sunucu (5 adet) · `✓`: Hacklenmiş sunucu |
| `X` / `E` | Çıkış Kapısı | `X`: Kilitli · `E`: 5 sunucu toplanınca açılır (bölüm zaferi) |
| `V` | VPN Maskesi | Zorluğa göre 3–5 sn bot görüşünü engeller ve ayak izi bırakmayı durdurur |
| `~` | Dijital Ayak İzi | Kısa süreli log izi; bot görürse 🟡 Şüpheli moda geçip izi takip eder |
| `·` | Canlı A\* Rotası | **"YZ Yolunu Göster"** anahtarı açıldığında botların hesapladığı en kısa yol |

### 3 Katmanlı Yapay Zekâ
1. **FSM (3 Durumlu Durum Makinesi):** 🟢 `Patrol` (Devriye) ➔ 🟡 `Suspicious` (Ayak izi veya son görülen noktayı araştırma) ➔ 🔴 `Chase` (Bresenham Line-of-Sight ile oyuncuyu kovalamaca).
2. **A\* (A-Star) Yol Bulma:** `PriorityQueue` + Manhattan sezgiseli ile duvarlardan kaçınarak en kısa yolu hesaplar; **"YZ Yolunu Göster"** butonu ile canlı olarak haritada izlenebilir.
3. **Öğrenen Devriye (Heatmap):** Oyuncunun sık geçtiği koridorlar kullanıcı bazlı veritabanına (`HeatmapEntries`) kaydedilir; sonraki bölümlerde botlar bu koridorları zorluğa göre `%30 / %50 / %70` daha sık kontrol eder.

### Oyun Modları ve Zorluk Seviyeleri
- **Tek Kişilik (`SinglePlayer`):** `Kolay` / `Orta` / `Zor` (bot sayısı: 2/3/4, hız, görüş menzili: 5/7/9 kare, VPN süresi: 5/4/3 sn, ayak izi ömrü: 4/6/8 sn).
- **2 Kişilik Lokal (`LocalTwoPlayer`):** Aynı klavyede `WASD` vs `Ok Tuşları` ile 2 Etik Hacker Veri Yarışı + seçilebilir güvenlik zorluğu.
- **Bilgisayara Karşı (`VsAi`):** Bot çevrelerine ceza maliyeti (`extraTileCosts`) ekleyerek kaçınan **Rakip YZ Hacker** + bağımsız **Güvenlik Zorluğu** ve **Rakip YZ Zorluğu** (`Kolay` / `Orta` / `Zor`).
- **Kayıt/Yükleme (Save/Load), Liderlik Tablosu & Admin Paneli:** Kullanıcılar oyun ortasında durumunu kaydedip kaldığı yerden devam edebilir; `Admin` rolündeki kullanıcılar `/admin` ekranından kullanıcıları ve skorları yönetebilir.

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
| `GET` / `POST` | `/api/heatmap/{mapKey}` | `Authorize` | Öğrenen Devriye ısı haritası okuma ve toplu güncelleme |
| `GET` / `DELETE` | `/api/admin/overview`, `/api/admin/users`, `/api/admin/scores/{id}` | `Roles="Admin"` | Sistem istatistikleri, kullanıcı listesi ve skor moderasyonu |

---

## 4. Çoklu Ajan Orkestrasyonu

Proje kök dizinindeki [AGENTS.md](AGENTS.md) ve `.agents/` klasörü altında projeye özel tasarlanmış **6 Ajan** (`operasyon-komutani`, `sistem-tasarimcisi`, `motor-muhendisi`, `arayuz-mimari`, `guvenlik-denetcisi`, `test-ve-kalite-uzmani`), **5 Yetenek (`SKILL.md`)** ve **5 Kural (`.md`)** ile geliştirilmiştir. Tüm geliştirme promptları ve manuel müdahaleler [PROMPTS.md](PROMPTS.md) dosyasında belgelenmiştir.

---

## 5. Kullanılan Teknolojiler ve Yapay Zekâ Araçları

- **Backend & Oyun Motoru:** C# 13, .NET 10 (LTS), ASP.NET Core Web API, Entity Framework Core 10, ASP.NET Core Identity, JWT Bearer, Swashbuckle (Swagger/OpenAPI)
- **Frontend:** Blazor Web App (Interactive Server + Static SSR), Bootstrap 5.3, Özel Karanlık/Neon CSS (`cyberheist.css`), Minimal JS Klavye Interop (`keyboardInterop.js`)
- **Veritabanı:** SQLite (yerel geliştirme) / PostgreSQL (canlı dağıtım uyumlu), Code-First Migrations, Idempotent `DbSeeder`
- **Test & Kalite:** xUnit (`24/24` birim testi), Postman API Koleksiyonu
- **Yapay Zekâ Araçları:** Antigravity IDE çoklu ajan orkestrasyonu (6 özel ajan, 5 skill, 5 rule)

---

## 6. Yerel Kurulum ve Çalıştırma

### Ön Koşullar
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.x`)

### Adımlar
1. **Depoyu klonlayın:**
   ```powershell
   git clone <REPO_URL>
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
4. **API ve Web Katmanlarını Başlatın (iki ayrı terminalde):**
   ```powershell
   # Terminal 1 — RESTful API & Swagger (http://localhost:5218/swagger)
   dotnet run --project src/CyberHeist.Api

   # Terminal 2 — Blazor Web Arayüzü (http://localhost:5018)
   dotnet run --project src/CyberHeist.Web
   ```
   > **Not:** İlk başlatmada EF Core Migration (`InitialCreate`) ve `DbSeeder` otomatik çalışır; geliştirme ortamında demo `Admin` (`admin@cyberheist.local`) ve `User` (`hacker@cyberheist.local`) hesapları ile 5 demo liderlik skoru hazır yüklenir (şifreler `appsettings.example.json` şablonunda belgelenmiştir).

---

## 7. Masaüstü ve Mobil Ekran Görüntüleri

> Ekran görüntüleri canlı yayın sonrası `assets/` klasörüne eklenecektir ([assets/README.md](assets/README.md)):
> - Masaüstü Ana Sayfa: `assets/desktop-home.png`
> - Masaüstü Oyun & Canlı A\* Yolu: `assets/desktop-game-ai-path.png`
> - Admin Paneli & Swagger: `assets/desktop-admin-swagger.png`
> - Mobil Görünüm & Dokunmatik D-Pad: `assets/mobile-game-dpad.png`

---

## 8. Demo Videosu (60–90 Saniye)

- **Demo Video / GIF Bağlantısı:** `[YouTube Liste Dışı / Google Drive Demo Linki — Canlı yayın sonrası eklenecek]`

---

## 9. Yapay Zeka Kullanım Beyanı

Bu proje, **Antigravity IDE** üzerinde kurgulanan 6 ajanlı, 5 yetenekli ve 5 kurallı çoklu ajan mimarisi yardımıyla geliştirilmiştir. Mimari planlama, A\*/FSM/Öğrenen Devriye oyun motoru, RESTful API, Blazor + Bootstrap 5 arayüzü ve xUnit testlerinin üretiminde yapay zekâ desteği alınmış; tüm kodlar güvenlik denetçisi ajanı ve tarafımızca yapılan manuel inceleme, derleme ve test süreçlerinden geçirilerek doğrulanmıştır. Geliştirme sürecindeki kritik promptlar ve müdahaleler [PROMPTS.md](PROMPTS.md) dosyasında eksiksiz paylaşılmıştır.

---

## 10. Lisans

Bu proje [MIT Lisansı](LICENSE) altında lisanslanmıştır.
