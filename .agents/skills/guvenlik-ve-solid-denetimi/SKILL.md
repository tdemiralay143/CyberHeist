---
name: guvenlik-ve-solid-denetimi
description: CyberHeist projesinin tüm katmanlarını SOLID prensipleri, OWASP/API güvenliği, EF Core sorgu performansı, Blazor eşzamanlılık/bellek yönetimi ve mimari sınırlar açısından salt okunur olarak denetlemek için kullanılan inceleme yeteneğidir.
---

# CyberHeist Güvenlik, Performans ve SOLID Denetim Protokolü

Bu yetenek çalıştırıldığında hiçbir dosyayı değiştirmeden aşağıdaki 6 boyutu denetle ve bulguları **Kritik / Uyarı / Öneri** önceliğiyle raporla.

## 1. SOLID ve Katman Sızıntısı
- **SRP / OCP / LSP / ISP / DIP:** Aşırı büyüyen sınıflar, somut bağımlılıklar (`new Concrete()`), `NotImplementedException` veya şişkin arayüzler var mı?
- **Mimari Sınırlar:** `CyberHeist.Web` doğrudan `DbContext`/Repository çağırıyor mu (yalnızca API üzerinden gitmeli)? Entity sınıfları doğrudan API/UI yanıtı olarak dönüyor mu?

## 2. API ve OWASP Güvenliği
- **Kimlik & RBAC:** `Admin` uç noktaları `[Authorize(Roles = "Admin")]` ile korunuyor mu?
- **IDOR:** Kayıt yükleme/silme işlemlerinde `userId` yalnızca doğrulanmış JWT/Identity claim'inden mi alınıyor?
- **Enjeksiyon & XSS:** Ham SQL birleştirmesi (`FromSqlRaw($"...")` veya `+`), `@Html.Raw`, `(MarkupString)` veya doğrulanmamış kullanıcı girdisi var mı?
- **Gizli Bilgi & CORS:** Hardcoded şifre/connection string/JWT secret var mı? `appsettings.example.json` güncel mi? CORS güvenli yapılandırılmış mı?

## 3. Veritabanı ve EF Core Performansı
- Salt okunur sorgularda `.AsNoTracking()` ve `.Select()` DTO projeksiyonu kullanılıyor mu?
- Döngü içinde sorgu (N+1) veya sınırsız `.ToListAsync()` (sayfalama/üst sınır eksikliği) var mı?
- Soft-delete için `HasQueryFilter(!IsDeleted)` ve `UnitOfWork` içinde `RollbackAsync(CancellationToken.None)` uygulanmış mı?

## 4. Oyun Motoru ve Yapay Zekâ Sağlamlığı
- `StepTick` içinde DB/HTTP çağrısı yok mu?
- `RestoreFromSnapshot` oyuncu sayısı, harita sınırları ve `TileType` enum geçerliliğini doğruluyor mu?

## 5. Blazor Eşzamanlılık, Asenkron ve Bellek Yönetimi
- `.Result` / `.Wait()` veya `async void` kullanımı var mı?
- `PeriodicTimer`, `CancellationTokenSource` ve JS interop referansları doğru sırayla (`CancelAsync` ➔ `await` ➔ `Dispose`) temizleniyor mu?
- UI butonlarında çift tıklama kilidi ve `try/catch` + `ILogger` var mı?

## 6. Rapor Formatı
Özet tablo (**Kritik / Uyarı / Öneri** sayıları) + her bulgu için:
- **Seviye:** Kritik | Uyarı | Öneri
- **Konum:** `DosyaAdı.cs` (satır / metot)
- **Sorun ve Somut Çözüm:** Kısa teknik gerekçe ve uygulanabilir düzeltme adımı.
