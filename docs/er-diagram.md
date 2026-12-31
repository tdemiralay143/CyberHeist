# CyberHeist — Veritabanı ER Diyagramı ve Şema Dokümantasyonu

CyberHeist veritabanı **EF Core Code-First Migrations** ile yönetilir (`CyberHeistDbContext : IdentityDbContext<ApplicationUser>`). Yerel geliştirmede **SQLite**, canlı ortamda ise kalıcı **PostgreSQL** / kalıcı disk ile tam uyumludur.

---

## 1. Varlık-İlişki (ER) Diyagramı

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "has"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned_to"
    AspNetUsers ||--o{ GameSaves : "owns"
    AspNetUsers ||--o{ GameScores : "records"
    AspNetUsers ||--o{ HeatmapEntries : "generates"

    AspNetUsers {
        string Id PK "GUID string"
        string UserName "Unique"
        string Email "Unique"
        string PasswordHash "Identity PasswordHasher"
        string DisplayName "nvarchar(50)"
        datetime CreatedAtUtc
    }

    AspNetRoles {
        string Id PK
        string Name "Admin | User"
        string NormalizedName "ADMIN | USER"
    }

    AspNetUserRoles {
        string UserId PK,FK
        string RoleId PK,FK
    }

    GameSaves {
        guid Id PK
        string UserId FK "Index + IDOR Filtresi"
        string SlotName "max 60"
        int GameMode "SinglePlayer | LocalTwoPlayer | VsAi"
        int Difficulty "Easy | Medium | Hard"
        int RivalDifficulty "Nullable"
        int LevelNumber
        string MapKey "max 40 (dc-alpha/beta/omega)"
        string SerializedStateJson "Versiyonlu Snapshot JSON"
        int SchemaVersion "Default: 1"
        datetime UpdatedAtUtc
        bool IsDeleted "Global Query Filter"
    }

    GameScores {
        guid Id PK
        string UserId FK
        int GameMode "Composite Index"
        int Difficulty "Composite Index"
        int RivalDifficulty "Nullable"
        int LevelNumber "1..100"
        int Score "Composite Index DESC"
        int ElapsedSeconds
        int ServersHacked
        bool IsVictory
        string SecondPlayerName "Nullable, max 50 (2P Modları)"
        datetime PlayedAtUtc
        bool IsDeleted "Global Query Filter"
    }

    HeatmapEntries {
        guid Id PK
        string UserId FK "Unique Index (UserId,MapKey,X,Y)"
        string MapKey "max 40"
        int X "Grid X"
        int Y "Grid Y"
        int VisitCount "Koridor Ziyaret Sayacı"
        datetime LastVisitedAtUtc
        bool IsDeleted "Global Query Filter"
    }
```

---

## 2. İndeksler ve Performans Tasarımı

| Tablo | İndeks / Kısıt | Amaç |
| :--- | :--- | :--- |
| `GameSaves` | `(UserId, IsDeleted, UpdatedAtUtc DESC)` | Kullanıcının kayıt slotlarını hızlı ve `.AsNoTracking()` ile listeleme (üst sınır: 50) |
| `GameScores` | `(GameMode, Difficulty, Score DESC)` | Mod ve zorluk filtreli, sayfalı Liderlik Tablosu sorguları |
| `HeatmapEntries` | **Unique:** `(UserId, MapKey, X, Y)` | Öğrenen Devriye için aynı koridor hücresinde tekil sayaç ve N+1'siz toplu upsert |

---

## 3. Veri Bütünlüğü ve Seed Data

- **Mantıksal Silme (Soft Delete):** `GameSaves`, `GameScores` ve `HeatmapEntries` tablolarının tamamında `IsDeleted` alanı üzerinde EF Core Global Query Filter (`HasQueryFilter(e => !e.IsDeleted)`) etkindir.
- **Atomik İşlemler:** Maç bitiminde skor kaydı (`GameScores`) ve oturum ısı haritası güncellemesi (`HeatmapEntries`) `UnitOfWork.ExecuteInTransactionAsync` ile tek transaction içinde işlenir; hata/iptal durumunda `RollbackAsync(CancellationToken.None)` ile güvenle geri alınır.
- **Seed Data (`DbSeeder`):** İlk çalıştırmada idempotent olarak `Admin` ve `User` rollerini, demo Admin & User hesaplarını, 5 demo liderlik tablosu skorunu ve örnek Öğrenen Devriye ısı haritası kayıtlarını yükler.
