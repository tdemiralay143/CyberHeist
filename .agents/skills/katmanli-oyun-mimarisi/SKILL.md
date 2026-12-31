---
name: katmanli-oyun-mimarisi
description: CyberHeist projesinde Clean Architecture katman sınırlarını (Domain, Application, Infrastructure, Api, Web), bağımlılık yönünü, DTO izolasyonunu ve Dependency Injection (DI) kurulumunu yönetmek için kullanılan mimari yetenektir.
---

# CyberHeist Katmanlı Oyun Mimarisi Rehberi

## 1. Katman Sorumlulukları ve Bağımlılık Yönü
Bağımlılıklar her zaman dıştan içe (merkeze) doğru akar; döngüsel bağımlılık yasaktır:

- **`CyberHeist.Domain` (Çekirdek — 0 dış bağımlılık):**
  - Entity'ler (`GameSave`, `GameScore`, `HeatmapEntry`), ValueObject (`GridPosition`), Enum'lar (`BotState`, `DifficultyLevel`, `GameMode`, `TileType`), sabitler (`DifficultyPresets`, `GridSymbols`) ve `DomainException`.
  - EF Core, ASP.NET Core veya JSON kütüphanelerine bağımlı olamaz.
- **`CyberHeist.Application` (Yalnızca `Domain` referansı):**
  - Oyun motoru (`CyberHeistGameEngine`), YZ bileşenleri (`AStarPathfinder`, `BotAiController`, `RivalAiController`, `DataCenterMapGenerator`), soyutlamalar (`Abstractions/Engine`, `Persistence`, `Services`), DTO'lar ve uygulama servisleri.
- **`CyberHeist.Infrastructure` (`Application` + `Domain` referansı):**
  - `CyberHeistDbContext`, `ApplicationUser`, EF Core Fluent Configurations, Code-First Migrations, `DbSeeder`, somut Repository'ler ve `UnitOfWork`.
- **`CyberHeist.Api` (`Application` + DI için `Infrastructure` referansı):**
  - Zorunlu RESTful API katmanı: Controller/Endpoint'ler, JWT/Identity, `Admin`/`User` RBAC, Swagger/OpenAPI, Global Exception Handling (`ProblemDetails`) ve CORS.
- **`CyberHeist.Web` (Sunum — Doğrudan DB erişimi YOK):**
  - Blazor + Bootstrap 5 arayüzü. Kalıcı veriler (`Auth`, `Saves`, `Leaderboard`, `Heatmap`, `Admin`) için `DbContext` yerine yalnızca `HttpClient` üzerinden `CyberHeist.Api` ile haberleşir.

## 2. Veri Transferi ve Bağımlılık Enjeksiyonu
- Veritabanı Entity sınıflarını doğrudan API yanıtı veya Razor bileşenine döndürme; her zaman DTO (`GameStateDto`, `LeaderboardEntryDto`, `SaveGameSummaryDto` vb.) kullan.
- Her katman kendi `DependencyInjection.cs` uzantı metodunu (`AddApplication()`, `AddInfrastructure(...)`) sunar.
- İş sınıfları içinde `new ConcreteRepository()` yazma; tüm bağımlılıkları constructor injection ile al.

## 3. Uygulama ve Doğrulama Adımları
1. Yeni sınıfı doğru katmana ve alt klasöre yerleştir (`Abstractions/`, `DTOs/`, `Engine/`, `Services/`).
2. `.csproj` proje referanslarının dıştan içe yönü bozmadığını doğrula (`Web` projesinin doğrudan `DbContext` çağrısı olmamalı).
3. `dotnet build CyberHeist.sln --nologo` ile derleme temizliğini doğrula.
