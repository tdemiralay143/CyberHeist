---
name: neon-blazor-arayuz
description: CyberHeist için Blazor ve Bootstrap 5 tabanlı karanlık/neon veri merkezi arayüzü, XSS-güvenli metin/ASCII harita bileşeni, mobil dokunmatik D-Pad kontrolleri ve Blazor Server devre güvenliği kurmak için kullanılan UI/UX yeteneğidir.
---

# CyberHeist Neon Blazor ve Mobil Uyumlu Arayüz Rehberi

## 1. Karanlık/Neon Veri Merkezi Tasarım Dili
- Bootstrap 5 dark tema bileşenleri (`card`, `navbar`, `badge`, `modal`, `table-responsive`, `btn-outline-*`) üzerine `wwwroot/css/cyberheist.css` ile tutarlı neon vurgu renkleri uygulanır:
  - Camgöbeği (`#00f5d4`): Etik Hacker (`@`) ve aktif vurgu
  - Mor/Pembe: 2. Oyuncu / Rakip YZ (`&`) ve VPN Maskesi (`V`)
  - Yeşil (`#39ff14`): Açık Çıkış (`E`), Devriye Botu (`🟢`), Hacklenmiş Sunucu (`✓`)
  - Amber (`#ffb703`): Şüpheli Bot (`🟡`), Dijital Ayak İzi (`~`)
  - Kırmızı (`#ff3b5c`): Takip Botu (`🔴`), Kilitli Çıkış (`X`), Canlı A\* Rotası (`·`)

## 2. Güvenli Metin/ASCII Harita (`GridBoard.razor`)
- **XSS Koruması:** Kesinlikle `@Html.Raw` veya `(MarkupString)` kullanma; her hücreyi saf Razor (`<span>`) ve CSS sınıflarıyla çiz.
- **Taşma Kontrolü:** Harita konteyneri dar ekranlarda `overflow-x: auto` veya ölçeklenebilir hücre boyutlarıyla ekran dışına taşmadan görünmelidir.

## 3. Mobil Öncelikli ve Dokunmatik Kontroller
- Masaüstünde `WASD` + `Ok Tuşları` (`keyboardInterop.js` ile sayfa kaydırmadan, input alanlarına müdahale etmeden).
- Mobil/tablet ekranlarda (`d-lg-none` veya isteğe bağlı görünür) **Dokunmatik D-Pad (↑ ↓ ← →)** ve hızlı **Duraklat / YZ Yolu / Kaydet** butonları kolay dokunulabilir boyutta (en az `44x44px`) sunulur.

## 4. Blazor Server Devre ve Bellek Güvenliği
- `PeriodicTimer`, `CancellationTokenSource` ve `DotNetObjectReference` kaynaklarını `IAsyncDisposable.DisposeAsync()` içinde şu sırayla kapat: `CancelAsync()` ➔ `await loopTask` ➔ `Dispose()`.
- Asenkron API/kayıt/silme butonlarında işlem süresince `disabled` kilidi ve `try/catch` + kullanıcı dostu Türkçe uyarı mesajı kullan.

## 5. Doğrulama Adımları
- Değişiklik sonrası `motor-muhendisi` veya `test-ve-kalite-uzmani` ile `dotnet build` doğrulaması yaptır.
- Masaüstü (`1280px+`) ve mobil (`375px`) genişliklerde taşma ve erişilebilirlik kontrolü yap.
