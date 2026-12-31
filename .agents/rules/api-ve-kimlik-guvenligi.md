---
description: CyberHeist zorunlu RESTful API erişimi, ASP.NET Core Identity, JWT/RBAC, OWASP güvenliği, CORS ve gizli bilgi koruma kuralları.
globs: ["**/*.cs", "**/*.razor", "**/*.cshtml", "**/*.json", "**/*.config", "**/.env*"]
---

# API ve Kimlik Güvenliği Kuralları

## Zorunlu RESTful API ve DTO İzolasyonu
- Frontend (`CyberHeist.Web` ve olası mobil istemciler) doğrudan `DbContext` veya veritabanı ile değil, **yalnızca `CyberHeist.Api`** uç noktaları üzerinden iletişim kurmalıdır.
- Veritabanı Entity sınıfları hiçbir zaman API yanıtı olarak döndürülmez; yalnızca DTO modelleri kullanılır.
- Tüm API uç noktaları Swagger / OpenAPI ile belgelenmeli ve merkezi hata yönetimi (`IExceptionHandler` / `ProblemDetails`) üzerinden tutarlı hata yanıtları üretmelidir.

## Kimlik Doğrulama, Roller (RBAC) ve Yetkilendirme
- ASP.NET Core Identity + JWT Bearer ile kayıt, giriş ve çıkış akışları eksiksiz çalışmalı; en az `Admin` ve `User` rolleri ile `[Authorize(Roles = "Admin")]` tabanlı yetkilendirme uygulanmalıdır.
- **IDOR Koruması:** Kullanıcıya ait oyun kayıtları ve ısı haritası işlemlerinde `userId` istemci gövdesinden değil, yalnızca doğrulanmış JWT/Identity claim'inden okunmalıdır.
- Parolalar asla düz metin, `MD5` veya `SHA1` ile saklanmaz; yalnızca Identity `PasswordHasher` kullanılır.

## Gizli Bilgi, Girdi Doğrulama ve CORS
- Connection string, JWT secret, API anahtarı veya gerçek parolalar kaynak koda, `appsettings.json`, `appsettings.*.json` veya `.env` dosyalarına yazılıp Git'e gönderilmez. Yerel şablon için `appsettings.example.json` (veya `.env.example`) tutulur.
- Tüm dış girdiler sunucu tarafında `DataAnnotations` veya `FluentValidation` ile doğrulanır.
- CORS politikası canlı ortamda yalnızca izinli Frontend URL'sine açılır.
- Son kullanıcıya stack trace veya iç sistem yolları döndürülmez; loglara (`ILogger`) parola, JWT token veya kişisel veri (PII) yazılmaz.
