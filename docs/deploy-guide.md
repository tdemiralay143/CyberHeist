# CyberHeist — Canlı Yayın (Bulut Dağıtım) Rehberi

Bu rehber, **CyberHeist** projesini ücretsiz bulut servisleri üzerinde (**Neon** veya **Supabase** PostgreSQL + **Render** veya **Railway**) tek adımda canlıya almak için gereken tüm adımları açıklar. Yerel geliştirmede varsayılan **SQLite** deneyimi korunmaya devam eder.

---

## 1. Mimari Özet

Canlı ortamda üç bileşen birlikte çalışır:
1. **PostgreSQL Veritabanı (Neon veya Supabase):** Kalıcı kullanıcı, rol, oyun kaydı, liderlik skoru ve ısı haritası (Heatmap) verilerini tutar.
2. **`CyberHeist.Api` (`Dockerfile.api`):** RESTful API, ASP.NET Core Identity + JWT Bearer, Admin/User RBAC ve Swagger/OpenAPI (`/swagger`, sağlık kontrolü: `/health`).
3. **`CyberHeist.Web` (`Dockerfile.web`):** Blazor Web App + Bootstrap 5 karanlık/neon arayüz; veritabanına değil yalnızca `CyberHeist.Api` uç noktalarına HTTP ile bağlanır (sağlık kontrolü: `/health`).

> **Otomatik Sağlayıcı ve URI Dönüştürme:** `Database__Provider=PostgreSQL` verildiğinde (veya bağlantı dizesi `postgresql://` / `postgres://` / `Host=` içerdiğinde) `CyberHeist.Infrastructure` otomatik olarak **Npgsql (PostgreSQL)** sürücüsüne geçer ve Neon/Supabase/Render URI formatını güvenli şekilde dönüştürür. İlk açılışta tablolar `EnsureCreatedAsync()` ile oluşturulur ve `DbSeeder` idempotent olarak `Admin` + `User` rollerini ve demo skorları yükler.

---

## 2. Adım 1 — Ücretsiz PostgreSQL Veritabanı Oluşturma

### Seçenek A: Neon (Önerilen — Kredi Kartı Gerektirmez)
1. [neon.tech](https://neon.tech) üzerinden ücretsiz hesap açın ve yeni bir proje oluşturun (ör. `cyberheist-prod`).
2. Dashboard'da **Connection Details** bölümünden **Connection string** değerini kopyalayın:
   ```text
   postgresql://<kullanici>:<parola>@<host>.neon.tech/neondb?sslmode=require
   ```
3. Bu bağlantı dizesini Render/Railway üzerinde `ConnectionStrings__DefaultConnection` ortam değişkenine yapıştıracaksınız.

### Seçenek B: Supabase
1. [supabase.com](https://supabase.com) üzerinden yeni proje oluşturun.
2. **Project Settings ➔ Database ➔ Connection string ➔ URI** sekmesinden `postgresql://...` adresini alın ve sonuna `?sslmode=require` ekleyin.

---

## 3. Adım 2 — Render Üzerinde Tek Tıkla Yayın (`render.yaml` Blueprint)

Kök dizindeki [`render.yaml`](../render.yaml) dosyası hem `cyberheist-api` hem de `cyberheist-web` Docker servislerini otomatik tanımlar.

1. Projenizi GitHub deposuna push edin.
2. [dashboard.render.com](https://dashboard.render.com) ➔ **New + ➔ Blueprint** seçeneğine tıklayın ve GitHub deponuzu seçin.
3. Render, `render.yaml` dosyasını algılayıp iki servis (`cyberheist-api` ve `cyberheist-web`) için gizli ortam değişkenlerini (`sync: false`) soracaktır:

   **`cyberheist-api` için girilecek değerler:**
   | Değişken | Örnek / Açıklama |
   | --- | --- |
   | `ConnectionStrings__DefaultConnection` | Neon/Supabase `postgresql://...?sslmode=require` adresi |
   | `Cors__AllowedOrigins__0` | Web servisinizin canlı URL'si (ör. `https://cyberheist-web.onrender.com`) |
   | `Seed__AdminPassword` | Güçlü bir Admin parolası (en az 6 karakter, rakam + küçük harf) |
   | `Seed__UserPassword` | Güçlü bir demo User parolası |

   > `Jwt__Key` değeri `render.yaml` içinde `generateValue: true` olarak ayarlıdır; Render 32+ karakterlik rastgele bir anahtarı otomatik üretir.

   **`cyberheist-web` için girilecek değer:**
   | Değişken | Örnek / Açıklama |
   | --- | --- |
   | `ApiSettings__BaseUrl` | API servisinizin canlı URL'si (ör. `https://cyberheist-api.onrender.com`) |

4. **Apply** butonuna basın. İlk kurulum tamamlandıktan sonra:
   - API sağlık kontrolü: `https://<api-url>/health` ➔ `{"status":"healthy","service":"CyberHeist.Api"}`
   - Swagger UI: `https://<api-url>/swagger`
   - Web sağlık kontrolü: `https://<web-url>/health` ➔ `{"status":"healthy","service":"CyberHeist.Web"}`
   - Oyun arayüzü: `https://<web-url>`

5. **CORS & BaseUrl Son Kontrolü:** Render servis URL'leri ilk kez oluşturulduğunda farklı bir son ek alırsa:
   - `cyberheist-api` ➔ `Environment` ➔ `Cors__AllowedOrigins__0` değerini gerçek Web URL'si (sonda `/` olmadan, ör. `https://cyberheist-web-xxxx.onrender.com`) ile güncelleyin.
   - `cyberheist-web` ➔ `Environment` ➔ `ApiSettings__BaseUrl` değerini gerçek API URL'si ile güncelleyin.

---

## 4. Alternatif — Railway Üzerinde Yayın

1. [railway.app](https://railway.app) üzerinden **New Project ➔ Deploy from GitHub Repo** seçin.
2. Aynı repodan iki servis ekleyin:
   - **Servis 1 (`cyberheist-api`):** Settings ➔ Build ➔ **Dockerfile Path:** `Dockerfile.api`. Healthcheck path: `/health`.
   - **Servis 2 (`cyberheist-web`):** Settings ➔ Build ➔ **Dockerfile Path:** `Dockerfile.web`. Healthcheck path: `/health`.
3. (İsteğe bağlı) Railway içinden **+ New ➔ Database ➔ PostgreSQL** ekleyip `${{Postgres.DATABASE_URL}}` değişkenini `ConnectionStrings__DefaultConnection` olarak bağlayın.
4. Yukarıdaki tabloda yer alan `Database__Provider=PostgreSQL`, `Jwt__Key` (en az 32 karakter), `Swagger__Enabled=true`, `Cors__AllowedOrigins__0`, `Seed__*` ve `ApiSettings__BaseUrl` ortam değişkenlerini tanımlayın.
5. Her iki servis için **Settings ➔ Networking ➔ Generate Domain** ile HTTPS alan adlarını oluşturun.

---

## 5. Yerel Tam Yığın Testi (Docker Compose)

Canlıya göndermeden önce PostgreSQL + API + Web yığınını kendi bilgisayarınızda tek komutla test edebilirsiniz:

```powershell
docker compose up --build
```

- **CyberHeist Web:** `http://localhost:8081`
- **CyberHeist API & Swagger:** `http://localhost:8080/swagger`
- **Sağlık Kontrolleri:** `http://localhost:8080/health` ve `http://localhost:8081/health`

Durdurmak ve hacimleri temizlemek için:

```powershell
docker compose down -v
```

---

## 6. Canlı Yayın Sonrası `README.md` Güncelleme Adımları

Canlı adresleriniz doğrulandıktan sonra kök dizindeki `README.md` dosyasının üst kısmına aşağıdaki **Canlı Demo Bağlantıları** bölümünü ekleyin:

```markdown
## Canlı Demo

- **Web Uygulaması (Blazor):** https://cyberheist-web.onrender.com
- **RESTful API & Swagger:** https://cyberheist-api.onrender.com/swagger
- **API Sağlık Kontrolü:** https://cyberheist-api.onrender.com/health
```

> **Güvenlik Hatırlatması:** Gerçek veritabanı bağlantı dizelerini, `Jwt__Key` değerini ve canlı `Seed__AdminPassword` parolasını hiçbir zaman `README.md`, `appsettings.json` veya Git geçmişine yazmayın; yalnızca bulut sağlayıcının **Environment Variables / Secrets** panelinde saklayın.
