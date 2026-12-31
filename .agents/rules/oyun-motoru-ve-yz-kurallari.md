---
description: CyberHeist oyun motoru, 120 ms bellek içi tick döngüsü, A* yol bulma, FSM bot yapay zekâsı, Öğrenen Devriye (Heatmap) ve Snapshot doğrulama kuralları.
globs: ["**/Engine/**/*.cs", "**/Domain/**/*.cs", "**/*Engine*.cs", "**/*Bot*.cs", "**/*Pathfinder*.cs"]
---

# Oyun Motoru ve Yapay Zekâ Kuralları

## Bellek İçi Çalışma ve Performans
- `CyberHeistGameEngine.StepTick` tamamen bellek içi (in-memory) çalışır; 120 ms'lik oyun döngüsü içinde kesinlikle veritabanı veya HTTP/API çağrısı yapılmaz.
- Oyuncunun geçtiği koridor ziyaretleri oturum boyunca bellekte toplanır ve yalnızca bölüm bittiğinde `DrainSessionHeatmapVisits()` ile tek istekte kalıcı hale getirilir.

## A*, FSM ve Öğrenen Devriye Tutarlılığı
- Harita üreteci (`DataCenterMapGenerator`), oluşturulan her haritada tüm 5 Veri Sunucusunun ve Çıkış Kapısının başlangıç noktasından A\* ile erişilebilir olduğunu doğrulamalıdır.
- Güvenlik botları kesin olarak 3 durumlu FSM (`Patrol` ➔ `Suspicious` ➔ `Chase`) kurallarına göre çalışır; görüş hattı (Bresenham LoS) duvar arkasını göremez.
- VPN Maskesi aktifken botlar oyuncuyu optik olarak algılayamaz ve oyuncu ayak izi (`~`) bırakmaz; ancak bot ile aynı kareye fiziksel temas yine yakalanma sayılır.
- Tüm 5 sunucu hacklendiği anda kilitli çıkış (`ExitLocked`) otomatik olarak açık çıkışa (`ExitOpen`) dönüşür.

## Snapshot (Save/Load) Güvenliği
- `RestoreFromSnapshot` içinde şema sürümü (`SchemaVersion`), ızgara boyutları, `FlattenedTiles` uzunluğu, `Enum.IsDefined` ile tüm `TileType` değerleri, modla uyumlu oyuncu sayısı ve tüm oyuncu/bot/ayak izi/çıkış koordinat sınırları doğrulanmalıdır.
- Bozuk veya sınır dışı herhangi bir snapshot verisinde `IndexOutOfRangeException` yerine anlamlı bir `DomainException` fırlatılmalıdır.
