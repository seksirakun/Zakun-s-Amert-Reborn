# Paneller, telefonlar ve SCP:SL 15.0'ın diğer yenilikleri

[Kılavuz](index.md) · [Stüdyo](studio.md) · [Tanımlar](definitions.md) · [Tarifler](cookbook.md) · [Bütün bloklar](blocks.md)

ZAMERT 4.1'de, SCP:SL 15.0 ve MapEditorReborn 2026.12.20.1 ile gelen özellikler için bloklar var. Her bloğun bütün alanları [Bütün bloklar](blocks.md) sayfasında.

## Ekran panelleri

Panel, oyuncunun ekranında oyunun kendisinin çizdiği gerçek bir kutudur. Arka planı ve rengi vardır, titremez, ipuçları onu yerinden itmez. Oyuncular bu panelleri oyun ayarlarından kapatabilir. Bu yüzden önemli şeyleri ayrıca ipucu ya da duyuruyla da söyle.

| Blok | Ekranda ne çıkar |
|---|---|
| **Panel göster** | Başlığı ve yazısı olan bir kutu |
| **Tablo göster** | Satırlar ve sütunlar. Her satır ayrı satıra yazılır, sütunların arasına dikey çizgi konur |
| **Sıralama göster** | Oyuncu başına tutulan bir değişkene göre sıralanmış oyuncular. Kendini yeniler |
| **Çubuk göster** | Yüzde 0 ile 100 arası bir çubuk |
| **Çubuğu zamanla doldur** | Kendi kendine ilerleyen ve bitince sinyal gönderen bir çubuk |
| **Bildirim göster** | Kendi kendine kaybolan küçük bir kutu. En çok beş tanesi alt alta durur |
| **Büyük başlık göster** | Ekranın üst ortasında büyük harfler, altında daha küçük bir satır |
| **Ekranı karart** | Bütün ekran tek renge döner ve geri açılır |
| **Sinema şeritleri** | Üstte ve altta siyah şeritler |

**Yer** dokuz seçenekten biridir: köşeler, kenarlar ve orta. Aynı yerdeki paneller alt alta dizilir, birbirini örtmez. **Genişlik** 1920'ye 1080 ekrana göre ölçülür ve oyuncunun ekranıyla birlikte büyür.

Sonradan değiştireceğin panele bir **Ad** ver. **Paneli değiştir**, **Çubuğu ayarla** ve **Paneli kaldır** onu bu adla bulur. Aynı adla gösterilen yeni panel eskisinin yerine geçer. 0 saniye, sen kaldırana kadar durur demektir. Proje durunca panelleri de gider.

### On saniyede bir yeri ele geçirme

1. **Oyuncu bölgeye girince** > **Çubuğu zamanla doldur**: Oyuncular `player`, Başlık "Ele geçiriliyor [time]", Saniye 10, Sinyal `captured`, Ad `capture`.
2. **Oyuncu bölgeden çıkınca** > **Paneli kaldır**: Ad `capture`, Oyuncular `player`. Böylece sinyal hiç gönderilmez.
3. **Sinyal gelince** (`captured`) > oyuncunun kazandığı şey. `player`, çubuğu dolan oyuncudur.

Başlıktaki `[time]` yerine kalan süre yazılır. **Ele geçirme noktası** şablonu bu tarifin hazır hâlidir.

### Hep ekranda duran paneller

Bir **HUD yazısı** ekle ve **Görünüm** alanını *Başlıklı kutu*, *Çubuk* ya da *Tablo* yap. Değerlerini kendi izler: **Doluluk** alanı `player.Health / player.MaxHealth * 100` olan bir çubuk, can çubuğudur. [Tanımlar](definitions.md) sayfasına bak.

## Oyuncunun kendi tuşunu yazan ipucu

**Oyuncunun kendi tuşuyla ipucu göster** bloğu, oyuncunun seçtiği tuşu yazının içine koyar. Tuşun duracağı yere `[key]` yaz: "Marketi açmak için [key] tuşuna bas". [Ayar menündeki](definitions.md) tuş girişini seç.

## Telefonlar ve ses kayıtları

Tesiste sabit telefonlar ve ses kayıtları var. Telefon da kapı ya da oda gibi bir değerdir.

- `allPhones`, `nearestPhone(player.Position)` ve `findPhone("ad")` telefon bulur. `phone.Name`, `phone.State`, `phone.Position` ve `phone.Room` telefon hakkında bilgi verir. **Değer ata** bloğuyla telefona yeni ad verilebilir.
- **Telefonu çaldır**, **Telefonu aç** ve **Telefonu kapat** tek bir telefonda çalışır. Bütün tesis tek bir görüşmeyi paylaşır: bağlı bir telefonun yanındaki herkes diğerlerini duyar.
- **Oyuncu telefonu kullanmak üzereyken** olayı **Olayı iptal et** ile durdurulabilir, örneğin kartı olmayan oyuncular için. **Telefon çalınca, bağlanınca ya da kapanınca** olayı yeni durumu verir; bir oyuncu tuşa bastıysa o oyuncuyu da verir.
- **Ses kaydı çal** bir yere en yakın kaydı başlatır.

## SCP-953

- **SCP-953'ü kılığa sok** ona bir rolün görünüşünü verir. **Özle öde** açıksa oyunun kurallarına uyar, kapalıysa bedavadır.
- `player.Essence` okunabilir ve değiştirilebilir. `player.LooksLike` diğer oyuncuların gördüğü roldür.
- Olaylar: kılık değiştirmek üzereyken ve oyuncuları büyülemek üzereyken (ikisi de durdurulabilir), kılık değişince, atılış, oyuncu yakalanınca, yakalanan oyuncu hakkında karar verince, tilki avı.

## Dış çizgiler

**Oyuncuların çevresini çiz** ve **Yerdeki eşyanın çevresini çiz** renkli bir çizgi çeker; istersen duvarların arkasından da görünür. **Kim görsün** alanı bunu bazı oyunculara sınırlar: bir takım için takip işareti ya da oyuncunun aradığı eşyada bir işaret. Kimse kendi çevresindeki çizgiyi görmez.

## Harita editörünün ışınlayıcıları

Bu bloklar, MapEditorReborn ile haritaya ya da şematiğe konan ışınlayıcılarda çalışır. Işınlayıcıya verdiğin kimliği kullan.

- **Harita ışınlayıcısı bir oyuncuyu taşımak üzereyken** olayı durdurulabilir. Böylece ışınlanmak para ya da anahtar isteyebilir. **Harita ışınlayıcısı bir oyuncuyu taşıyınca** ondan sonra çalışır.
- **Harita ışınlayıcısını aç ya da kapat** ve **Harita ışınlayıcısının hedefini değiştir** raunt sürerken çalışır. Proje durunca ikisi de haritadaki eski hâline döner.
- **Oyuncuları harita ışınlayıcısına yolla** oyuncuları çıkacakları yere koyar.

## Oyun güncellenince

Bu olayların birkaçı için LabAPI'de olay yok, bu yüzden oyunun içine bağlanıyorlar. Bir oyun güncellemesi o kısmı değiştirirse ZAMERT bunu açılışta sunucu konsoluna yazar ve sadece o olay çalışmaz. Geri kalan her şey çalışmaya devam eder.
