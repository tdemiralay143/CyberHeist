---
name: api-kimlik-ve-rbac
description: CyberHeist.Api katmanında RESTful API uç noktaları, ASP.NET Core Identity + JWT Bearer kimlik doğrulaması, Admin/User rol tabanlı yetkilendirme (RBAC), Swagger/OpenAPI, Global Exception Handling, CORS ve Seed Data kurulumu için kullanılan yetenektir.
---

# CyberHeist RESTful API, Identity ve RBAC Rehberi

## 1. Zorunlu API Mimari Standardı
- Frontend (`CyberHeist.Web` veya mobil istemci) doğrudan `DbContext`'e değil **yalnızca `CyberHeist.Api`** uç noktalarına HTTP üzerinden erişir.
- Standart rota grupları:
  - `/api/auth/register`, `/api/auth/login`, `/api/auth/me`
  - `/api/saves` (`GET`, `GET /{id}`, `POST`, `DELETE /{id}`) — `[Authorize]`, IDOR korumalı (`UserId` yalnızca JWT claim'inden okunur).
  - `/api/leaderboard` (`GET` filtreli/sayfalı, `POST` `[Authorize]`)
  - `/api/heatmap/{mapKey}` (`GET`, `POST` `[Authorize]`)
  - `/api/admin/users`, `/api/admin/scores/{id}` — **`[Authorize(Roles = "Admin")]`**

## 2. Kimlik Doğrulama, Roller ve Seed Data
- **Roller:** Uygulama başlangıcında `DbSeeder` tarafından `Admin` ve `User` rolleri oluşturulur.
- **Seed Data:** İlk çalıştırmada en az 1 `Admin` hesabı, 1 `User` hesabı ve liderlik tablosu için 3–5 demo skor kaydı idempotent (tekrar çalıştırmada çakışmayan) şekilde eklenir.
- **Parola & Gizli Bilgi:** Parolalar ASP.NET Core Identity `PasswordHasher` ile saklanır; JWT imzalama anahtarı ve bağlantı dizeleri kaynak koda gömülmez (`User Secrets` / Environment Variables). Yerel kurulum şablonu `appsettings.example.json` dosyasında tutulur.

## 3. Swagger, Merkezi Hata Yönetimi ve CORS
- **Swagger / OpenAPI:** JWT `Bearer` güvenlik tanımıyla `/swagger` altında aktif edilir; tüm endpoint'ler üretilen durum kodlarıyla (`200`, `201`, `400`, `401`, `403`, `404`) belgelenir.
- **Global Exception Handling:** `IExceptionHandler` veya merkezi middleware ile `DomainException` ➔ `400 Bad Request`, yetki hataları ➔ `403`, beklenmeyen hatalar ➔ `500` olarak RFC 7807 `ProblemDetails` biçiminde döner; canlı ortamda stack trace gizlenir.
- **CORS:** Geliştirmede yerel Web URL'sine, canlıda ortam değişkeninden gelen Frontend URL'sine açıkça izin verilir (`AllowAnyOrigin` + `AllowCredentials` birlikte kullanılmaz).

## 4. Doğrulama Adımları
1. `dotnet build CyberHeist.sln --nologo` ve `dotnet test` ile derleme/test doğrulaması yap.
2. `/swagger` arayüzünden `Register` ➔ `Login` ➔ JWT `Authorize` ➔ korumalı uç nokta ve `Admin` rol kısıtı (`User` ile `403 Forbidden`) kontrolünü doğrula.
3. `docs/api-collection.json` (Postman koleksiyonu) dosyasını güncel tut.
