---
description: CyberHeist Blazor + Bootstrap 5 arayüz, XSS koruması, mobil dokunmatik D-Pad uyumluluğu ve xUnit test standartları.
globs: ["**/*.razor", "**/*.cshtml", "**/*.css", "**/*.js", "tests/**/*.cs"]
---

# Arayüz, Mobil Uyumluluk ve Test Kuralları

## XSS Koruması ve Bootstrap 5 Responsive Standartları
- Razor/Blazor çıktılarında kesinlikle `@Html.Raw` veya `(MarkupString)` kullanmayın; metin/ASCII harita sembollerini saf Razor ve CSS sınıflarıyla oluşturun.
- Arayüz hem masaüstü hem mobil (`360px+`) ekranlarda yatay taşma veya bozulma olmadan çalışmalıdır; mobil kullanıcılar için oyun ekranında dokunmatik **D-Pad (↑ ↓ ← →)** kontrolleri bulunmalıdır.
- Klavye dinleyicisi (`keyboardInterop.js`) yalnızca oyun tuşlarını yakalamalı, metin giriş (`input`/`textarea`) alanlarını ve erişilebilirlik tuşlarını (örn. `Tab`, kullanılmayan `Space`) engellememelidir.

## Blazor Server Devre ve Etkileşim Güvenliği
- Asenkron API/kayıt/silme butonlarında işlem sürerken `disabled` kilidi ve `try/catch` + `ILogger` + kullanıcıya güvenli Türkçe hata bildirimi kullanın.
- `PeriodicTimer`, `CancellationTokenSource` ve `DotNetObjectReference` kaynaklarını `IAsyncDisposable.DisposeAsync()` içinde sırasıyla `CancelAsync()` ➔ `await loopTask` ➔ `Dispose()` düzeninde kapatın.

## xUnit Test Standartları
- İş mantığı, yapay zekâ (A\*, FSM, Heatmap, Rakip YZ), Snapshot doğrulama ve API/RBAC için xUnit testleri **AAA (Arrange–Act–Assert)** deseninde, deterministik ve birbirinden bağımsız yazılmalıdır.
- Her değişiklik sonrası `dotnet build CyberHeist.sln --nologo` (**0 Hata, 0 Uyarı**) ve `dotnet test CyberHeist.sln` (tüm testler yeşil) doğrulanmadan görev kapatılmaz.
