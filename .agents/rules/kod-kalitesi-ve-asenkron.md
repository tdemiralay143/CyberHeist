---
description: CyberHeist C#/.NET 10 kodlama standartları, isimlendirme, SOLID, asenkron programlama ve kaynak yönetimi kuralları.
globs: ["**/*.cs", "**/*.razor", "**/*.cshtml"]
---

# Kod Kalitesi ve Asenkron Programlama Kuralları

## İsimlendirme ve Format
- **Sınıf, Metot, Property, Sabit (`const`), Namespace:** `PascalCase` kullanın.
- **Yerel Değişken ve Parametre:** `camelCase` kullanın.
- **Özel Alan (Private Field):** `_` ön eki ile `_camelCase` biçimini kullanın.
- **Arayüz (Interface):** `I` ön eki ile başlayın (ör. `IPathfinder`, `IGameSaveService`).
- **Asenkron Metotlar:** `Async` son eki ile bitirin (ör. `SaveGameAsync`).

## Temiz Kod, SOLID ve Kaynak Yönetimi
- İç içe derin `if-else` blokları yerine erken çıkış (Guard Clauses) uygulayın; bir metot tek bir sorumluluğa odaklanmalıdır.
- Somut sınıflar yerine arayüzlere (`interface`) bağımlılık kurun ve Dependency Injection (DI) kullanın.
- `IDisposable` ve `IAsyncDisposable` kaynakları (`Stream`, `PeriodicTimer`, `CancellationTokenSource`) `using` / `await using` veya `DisposeAsync` ile serbest bırakın; `HttpClient` için `IHttpClientFactory` kullanın.

## Asenkron Güvenlik ve Hata Yönetimi
- I/O, HTTP ve veritabanı işlemlerinde `async/await` kullanın; `.Result` veya `.Wait()` ile senkron bloklama yapmayın.
- Event handler'lar dışında `async void` yazmayın; `CancellationToken` parametresini tüm alt katmanlara iletin.
- Boş `catch` bloğu bırakmayın; yakalanan hataları `ILogger` ile kaydedin veya kontrollü biçimde yukarı iletin.
- Nullable referans uyarılarını `!` ile bastırmak yerine açık null kontrolleri (`is null`, `?.`, `??`) yazın.
