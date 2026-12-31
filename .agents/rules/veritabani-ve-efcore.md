---
description: CyberHeist Entity Framework Core, Code-First Migrations, Seed Data, LINQ sorgu performansı ve veri bütünlüğü kuralları.
globs: ["**/*.cs", "**/*.sql"]
---

# Veritabanı ve EF Core Kuralları

## Sorgu Performansı
- **Salt Okunur Sorgular:** Değişiklik yapılmayacak `SELECT` sorgularında (liderlik tablosu, kayıt listesi, ısı haritası okuma) mutlaka `.AsNoTracking()` kullanın.
- **N+1 Önleme:** Döngü içinde veritabanı sorgusu çalıştırmayın; ilişkili verileri `.Include()` veya `.Select()` projeksiyonu ile tek seferde çekin; Heatmap ziyaretlerini oturum sonunda toplu upsert yapın.
- **DTO Projeksiyonu ve Sayfalama:** Tüm tablo sütunlarını çekmek yerine `.Select()` ile DTO'ya projeksiyon yapın; listeleme sorgularında sınırsız `.ToListAsync()` yerine sayfalama (`Skip`/`Take`) veya üst sınır (`.Take(...)`) uygulayın.

## Veri Bütünlüğü, Migrations ve Seed Data
- Veritabanı şema değişikliklerini manuel SQL ile değil **EF Core Code-First Migrations** üzerinden yönetin; migration dosyaları projede yer almalıdır.
- İlk çalıştırmada en az 1 `Admin`, 1 `User` ve demo skor verilerini idempotent olarak yükleyen `DbSeeder` mekanizmasını koruyun.
- Mantıksal silme (`IsDeleted = true`) kullanılan entity'lerde `DbContext` üzerinde Global Query Filter (`HasQueryFilter(e => !e.IsDeleted)`) tanımlayın.
- Birden fazla `SaveChangesAsync()` çağrısı veya atomik olması gereken çoklu yazma işlemlerinde `BeginTransactionAsync` kullanın; `catch` bloğunda `await transaction.RollbackAsync(CancellationToken.None)` çağırın.
- Ham SQL zorunluysa yalnızca parametreli `FromSql` / `FromSqlInterpolated` kullanın; `+` veya `FromSqlRaw($"...")` ile SQL birleştirmesi yapmayın.
