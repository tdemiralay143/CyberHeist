# CyberHeist — Çoklu Ajan Orkestrasyon ve Proje Standartları (AGENTS.md)

Bu dosya, **CyberHeist (Veri Merkezi Sızma Oyunu — Pac-Man + Gizlilik)** projesinin mimarisini, derleme/test/çalıştırma komutlarını ve projeye özel tasarlanmış **6 ajanlı**, **5 yetenekli (skill)**, **5 kurallı (rule)** orkestrasyon sistemini tanımlar.

---

## 1. Proje Mimarisi (Clean Architecture)

Proje **.NET 10 (LTS)** üzerinde katı bağımlılık yönüne (dıştan içe) sahip Clean Architecture ile geliştirilmiştir:

```text
CyberHeist.sln
├── src/
│   ├── CyberHeist.Domain/          # Saf C#: Entity, Enum, ValueObject, DifficultyPresets, GridSymbols (0 dış bağımlılık)
│   ├── CyberHeist.Application/     # Oyun Motoru (A*, FSM, Rakip YZ, Heatmap, Snapshot), DTO'lar, Servisler ve Arayüzler
│   ├── CyberHeist.Infrastructure/  # EF Core (SQLite / PostgreSQL), Code-First Migrations, Identity + Roller, Seed Data, Repositories
│   ├── CyberHeist.Api/             # Zorunlu RESTful API: JWT/Identity, Admin/User RBAC, Swagger/OpenAPI, Global Exception Handler, CORS
│   └── CyberHeist.Web/             # Blazor Web App + Bootstrap 5 Karanlık/Neon UI, ASCII Harita, Mobil D-Pad (yalnızca API ile haberleşir)
├── tests/
│   └── CyberHeist.UnitTests/       # xUnit birim testleri (A*, FSM, Oyun Motoru, Snapshot, API/RBAC)
├── docs/                           # ER diyagramı (Mermaid), Postman/OpenAPI koleksiyonu
└── assets/                         # Masaüstü ve mobil ekran görüntüleri
```

---

## 2. Derleme, Test ve Çalıştırma Komutları

```powershell
# Tüm çözümü derle (0 hata, 0 uyarı hedefi)
dotnet build CyberHeist.sln --nologo

# Tüm xUnit birim testlerini çalıştır
dotnet test CyberHeist.sln --verbosity normal

# RESTful API katmanını başlat (Swagger: /swagger)
dotnet run --project src/CyberHeist.Api

# Blazor Web arayüzünü başlat
dotnet run --project src/CyberHeist.Web

# Yeni EF Core Migration ekle
dotnet ef migrations add <MigrationAdi> --project src/CyberHeist.Infrastructure --startup-project src/CyberHeist.Api
```

---

## 3. Ajan, Yetenek ve Kural Dizini (`.agents/`)

### Özel Ajan Ekibi (1 Yönetici + 5 Uzman Ajan — `.agents/agents/`)
1. 🎛️ **[OPERASYON KOMUTANI]** (`operasyon-komutani.md`, `subagent: false`): Ana orkestratör; niyet analizi, görev bölümü, alt ajan delegasyonu, kalite kapısı ve son raporlama.
2. 🏛️ **[SİSTEM TASARIMCISI]** (`sistem-tasarimcisi.md`, `subagent: true`, **salt okunur**): Clean Architecture sınırları, RESTful API sözleşmeleri, EF Core şeması ve FSM/A\*/Heatmap teknik tasarımı.
3. ⚙️ **[MOTOR MÜHENDİSİ]** (`motor-muhendisi.md`, `subagent: true`): C#/.NET 10 oyun motoru, A\*/FSM/Rakip YZ, RESTful API, Identity/RBAC, EF Core Migrations ve Seed Data geliştiricisi.
4. 🖥️ **[ARAYÜZ MİMARI]** (`arayuz-mimari.md`, `subagent: true`): Blazor + Bootstrap 5 karanlık/neon UI, ASCII harita ızgarası, mobil dokunmatik D-Pad, responsive tasarım ve erişilebilirlik uzmanı.
5. 🛡️ **[GÜVENLİK DENETÇİSİ]** (`guvenlik-denetcisi.md`, `subagent: true`, **salt okunur**): SOLID, OWASP/API güvenliği (JWT, RBAC, IDOR, CSRF, XSS), EF Core sorgu performansı ve Blazor bellek/eşzamanlılık denetçisi.
6. 🧪 **[TEST VE KALİTE UZMANI]** (`test-ve-kalite-uzmani.md`, `subagent: true`): xUnit birim/entegrasyon testleri, A\*/FSM/Snapshot uç senaryoları, Postman koleksiyonu ve regresyon doğrulaması.

### Yetenekler (5 Adet — `.agents/skills/*/SKILL.md`)
- `katmanli-oyun-mimarisi` — Clean Architecture katman sınırları, DTO ve DI rehberi.
- `yapay-zeka-ve-oyun-motoru` — A\*, 3 durumlu FSM, Bresenham LoS, Öğrenen Devriye (Heatmap) ve Snapshot rehberi.
- `api-kimlik-ve-rbac` — RESTful API, ASP.NET Core Identity, JWT, `Admin`/`User` RBAC, Swagger, Global Exception Handling ve Seed Data rehberi.
- `neon-blazor-arayuz` — Bootstrap 5 neon tema, XSS-güvenli ASCII ızgara, mobil D-Pad ve Blazor Server devre güvenliği.
- `guvenlik-ve-solid-denetimi` — Salt okunur 6 başlıklı SOLID, güvenlik, performans ve mimari denetim protokolü.

### Kurallar (5 Adet — `.agents/rules/*.md`)
- `kod-kalitesi-ve-asenkron.md` — C#/.NET 10 isimlendirme, SOLID, `async/await`, `CancellationToken`, kaynak temizliği.
- `veritabani-ve-efcore.md` — Migrations, Seed Data, `AsNoTracking`, N+1 önleme, sayfalama, Global Query Filter, transaction.
- `api-ve-kimlik-guvenligi.md` — Zorunlu REST API erişimi, JWT/Identity, RBAC, IDOR/CSRF/XSS koruması, `ProblemDetails`, CORS, gizli bilgi yasağı.
- `oyun-motoru-ve-yz-kurallari.md` — Bellek içi tick döngüsü, A\* erişilebilirlik, FSM/VPN kuralları, Snapshot sınır doğrulaması.
- `arayuz-mobil-ve-test.md` — Bootstrap 5 mobil D-Pad ve responsive, `@Html.Raw`/`(MarkupString)` yasağı, `IServiceScopeFactory`, xUnit standartları.

---

## 4. Standart Orkestrasyon Akışı ve Kalite Kapısı

Yeni bir özellik veya kritik değişiklik istendiğinde varsayılan akış şu sırayı izler:

```text
operasyon-komutani
  └─▶ sistem-tasarimcisi (salt okunur teknik plan)
        └─▶ motor-muhendisi / arayuz-mimari (uygulama)
              └─▶ test-ve-kalite-uzmani (xUnit testleri + dotnet build/test)
                    └─▶ guvenlik-denetcisi (salt okunur denetim raporu)
                          └─▶ [Kritik bulgu varsa düzeltme & yeniden doğrulama]
                                └─▶ operasyon-komutani (Türkçe sonuç raporu)
```

### Temel Çalışma İlkeleri
- **Doğrudan Yanıt:** Yalnızca basit bilgi, açıklama veya dosya inceleme taleplerinde gereksiz alt ajan çağrılmaz.
- **Salt Okunur İzolasyon:** `sistem-tasarimcisi` ve `guvenlik-denetcisi` hiçbir koşulda dosya yazmaz, silmez veya terminal komutu çalıştırmaz.
- **Kritik Bulgu Engeli:** `guvenlik-denetcisi` raporunda **Kritik** seviyesinde açık bulgu varken görev tamamlandı sayılmaz; ilgili uzman ajana düzelttirilir ve `dotnet build` + `dotnet test` ile yeniden doğrulanır.
- **Dil ve Tutarlılık:** Kullanıcı iletişimi, dokümantasyon ve commit özetleri **Türkçe**; C# tanımlayıcıları İngilizce (`PascalCase` / `camelCase` / `_camelCase`) tutulur.

---

## 5. Görsel Durum Göstergesi (Ajan Etiketleri)

Her ajan göreve başlarken veya rapor sunarken ilk satırda kendi etiketini kullanır:
- 🎛️ **[OPERASYON KOMUTANI]:** ...
- 🏛️ **[SİSTEM TASARIMCISI]:** ...
- ⚙️ **[MOTOR MÜHENDİSİ]:** ...
- 🖥️ **[ARAYÜZ MİMARI]:** ...
- 🛡️ **[GÜVENLİK DENETÇİSİ]:** ...
- 🧪 **[TEST VE KALİTE UZMANI]:** ...
