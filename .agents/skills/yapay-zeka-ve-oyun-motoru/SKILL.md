---
name: yapay-zeka-ve-oyun-motoru
description: CyberHeist oyun motoru (120 ms tick), A* yol bulma, 3 durumlu FSM güvenlik botları, Bresenham görüş hattı, Öğrenen Devriye (Heatmap), Rakip YZ ve Save/Load Snapshot mekaniklerini tasarlamak ve geliştirmek için kullanılan yetenektir.
---

# CyberHeist Yapay Zekâ ve Oyun Motoru Rehberi

## 1. A* (A-Star) Yol Bulma (`AStarPathfinder`)
- `PriorityQueue<GridPosition, int>` ve Manhattan sezgiseli (`|x1 - x2| + |y1 - y2|`) kullan.
- Yalnızca geçilebilir kareler (`TileType != TileType.Wall`) üzerinden rota üret.
- `extraTileCosts` sözlüğü ile `VsAi` modundaki Rakip YZ'nin güvenlik botlarına yakın karelere yüksek ceza maliyeti ekleyerek kaçınmasını sağla.
- Canlı **"YZ Yolunu Göster"** özelliği için her botun `CurrentPath` listesini `BotRenderDto` içinde UI'a aktar.

## 2. Güvenlik Botu FSM (3 Durumlu Durum Makinesi)
Her botun durumu `BotState` enum'u ile yönetilir:
1. 🟢 **`Patrol` (Devriye):** Haritanın varsayılan devriye noktaları ile kullanıcının geçmiş `Heatmap` verisindeki yüksek ziyaretli koridorları zorluk ağırlığına (`%30 / %50 / %70`) göre birleştirip dolaşır.
2. 🟡 **`Suspicious` (Şüpheli):** Görüş hattında dijital ayak izi (`~`) gördüğünde veya kovaladığı oyuncuyu gözden kaybettiğinde (ya da oyuncu VPN açtığında) son bilinen konuma gider; hedefe varıp kimseyi bulamazsa `Patrol` durumuna döner.
3. 🔴 **`Chase` (Takip):** Bresenham Line-of-Sight menzili içinde duvar arkası olmayan ve VPN'i kapalı bir oyuncu gördüğünde A\* ile en kısa yoldan kovalar.

## 3. Oyun Mekaniği ve Fizik Kuralları
- **5 Veri Sunucusu ➔ Çıkış Kapısı:** Tüm 5 `DataServer` hücresi hacklenince `ExitLocked` hücresi `ExitOpen` olur; çıkışa ulaşan bölümü kazanır.
- **VPN Maskesi:** Zorluğa göre `5 / 4 / 3` saniye botların optik algılamasını kapatır ve ayak izi bırakmayı durdurur; ancak bot ile **aynı kareye fiziksel temas** yine yakalanma sayılır.
- **Dijital Ayak İzi (Log):** Hareket edilen koridorlarda `4 / 6 / 8` saniye TTL ile kalır, süre dolunca bellekten temizlenir.
- **Bellek İçi Döngü:** `StepTick(double deltaSeconds)` tamamen in-memory çalışır; tick içinde DB/HTTP çağrısı yapılmaz. Oturum ziyaretleri `DrainSessionHeatmapVisits()` ile bölüm bitiminde topluca kaydedilir.

## 4. Snapshot (Save/Load) Doğrulaması
`RestoreFromSnapshot` çalışırken mutlaka şunları doğrula ve ihlalde `DomainException` fırlat:
- `SchemaVersion == 1`, `Width > 0`, `Height > 0`, `FlattenedTiles.Length == Width * Height`.
- Tüm `TileType` değerleri `Enum.IsDefined` ile geçerli.
- Oyuncu sayısı modla uyumlu (`SinglePlayer >= 1`, `LocalTwoPlayer/VsAi >= 2`) ve tüm koordinatlar harita sınırları içinde.

## 5. Doğrulama Adımları
- Harita üreteci (`DataCenterMapGenerator`) tüm 5 sunucunun ve çıkışın başlangıçtan A\* ile erişilebilir olduğunu garanti etmelidir.
- Değişiklik sonrası `dotnet test tests/CyberHeist.UnitTests --verbosity normal` çalıştırılmalıdır.
