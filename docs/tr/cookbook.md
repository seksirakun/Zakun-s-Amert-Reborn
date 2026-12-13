# Tarifler

[Kılavuz](index.md) · [Hızlı başlangıç](quickstart.md) · [Modlar](mods.md) · [Tarifler](cookbook.md) · [Bütün bloklar](blocks.md)

ZAMERT'in `Examples/Mods` klasöründeki modlar eksiksizdir: bir klasörü `LabAPI/configs/ZAMERT/Mods/` içine kopyala, çalışır. Dosyalarını Unity'de **ZAMERT Nextgen > Open a project file…** ile açabilirsin. Bu sayfa onların nasıl çalıştığını anlatır ve birkaç tarif daha ekler.

## Lobi odası

`Examples/Mods/Lobby`: oyuncular rauntu yüzeyin çok yukarısında, kendilerine ait bir odada bekler.

- Mod, `ZamertLobby` schematic'ini `Outside` odasına, 100 metre yukarıya yerleştirir. Oradaki oyuncular doğru görünsün diye schematic'te bir **Waypoint** vardır.
- Belirdiğinde: **Bekleme ekranını göster ya da gizle** oyunun kendi ekranını gizler, **Oyuncuları kendi lobime al** da herkesi Tutorial olarak `spawn` noktasına getirir. Orada zarar göremezler.
- **Oyuncu sunucuya katıldı** > 0.5 saniye bekle > `player` da içeri alınır.
- **Her birkaç saniyede bir** (1 saniye, raunt başlamadan önce de) > `inLobby` ise: `lobbyTime < 0` olduğunda `lobbyGuests` oyuncularına "Waiting for players… {playerCount} connected" (oyuncular bekleniyor, kaç kişi bağlı), değilse "The round starts in {lobbyTime} seconds" (rauntun başlamasına kaç saniye kaldığı) gösterilir.

Raunt başlarken bir şey yapman gerekmez: oyuncular kendiliğinden oyuna geri verilir ve herkes gibi rol alır.

## Dost canlısı robot

`Examples/Mods/Robot`: Light Containment'ta dolaşan bir robot. Üstünde **E**'ye bas: sana selam verir ve seni takip eder. Tekrar **E**'ye basınca yine dolaşmaya devam eder.

- Tek NPC'li bir paket: rolü Tutorial, boyutu 0.9, **Kendi başına gezsin** açık, 3 metreden kullanılabiliyor, ilk olarak `LczClassDSpawn` odasına göre ölçülen bir noktada duruyor.
- Kimi takip ettiğini hatırlayan bir `friend` değişkeni (oyuncu türünde).
- **Biri NPC ile konuşunca** > `friend == player` ise: `friend` değişkenini `nothing` yap, **NPC'yi durdur**, **NPC kendi başına gezsin** ve vedalaş. Değilse: `friend` değişkenini `player` yap, **NPC oyuncuyu takip etsin** ve selam ver.

Robot duvarların etrafından dolaşarak, merdivenlerden çıkarak ve kart istemeyen kapılardan geçerek yolunu bulur.

## Yüzey bahçesi

`Examples/Mods/SurfaceGarden`: NTF doğuş noktasının yakınında fıskiyeli bir bahçe. İçinde dinlenen iyileşir.

- Zemini kaplayan bir bölge.
- **Oyuncu bölgeye girince** > ipucu göster.
- **Oyuncu bölgenin içindeyken**, her saniye > `player.Health < player.MaxHealth` ise > 2 can iyileştir.

## Cephanelik

`Examples/Mods/Arsenal`: iki özel eşya.

- **Healing Pistol** (iyileştiren tabanca): COM-18'den yapılır ve **Sadece bloklar karar versin** açıktır: ateş edince mermi çıkmaz, bu yüzden takım arkadaşlarında da işe yarar. **Silah ateş edince** > `target != nothing` ise > hedefi 25 iyileştir ve iki oyuncuya da haber ver.
- 3 kullanım hakkı olan **Lucky Coin** (şanslı bozuk para). **Eşya kullanılınca** > **Rastgele birini seç**: bir medkit, bir süreliğine hız, Light Containment'ta rastgele bir oda ya da bir flaş.
- **Raunt başladı** > her D sınıfına bir bozuk para, bir bilim insanına da (`scientists.Random`) tabancayı ver.

## Scrap Shift

`Examples/Mods/ScrapShift`: küçük bir ortak oyun. Ekip yüzeyin çok üstündeki bir gemide bekler, Light Containment'a iner, hurda toplar ve gemi kalkmadan satar. Aşağıda başka bir şey de dolaşır. Raundu başlat, sonra Remote Admin'e ya da sunucu konsoluna `shift start` yaz; `shift stop` bitirir. Oyuncular kotayı ve süreyi `.scrap` ile görür.

Bir gün şöyle geçer:

1. Kırmızı kolda **E** tuşunu basılı tut. Ekip tesisteki işaret direğine gönderilir ve süre başlar.
2. Hurda topla, gemiye dönmek için işaret direğinde **E** tuşunu basılı tut.
3. Bir hurdayı eline al ve satış kapağını kullan.
4. Kota dolunca kolu tekrar çek ya da sürenin bitmesini bekle. Ertesi gün daha fazlası istenir. Süre kota dolmadan biterse ekip kovulur. Gemi kalkarken aşağıda kalan geride bırakılır.

Nasıl yapıldı:

| Parça | Nereye bakmalı |
|---|---|
| Kurallar | `packages/scrapshift.json`: `StartShift`, `StartDay`, `EndDay` ve `GameOver` fonksiyonları |
| Oyunun durumu | Sunucu değişkenleri `shiftState` (`off`, `starting`, `ship`, `departing`, `day`, `ending`), `shiftDay`, `shiftQuota`, `shiftSold`, `shiftTime` |
| Gemi ve işaret direği | `mod.json` ile yerleştirilen iki schematic. Scriptleri yalnızca **Sinyal gönder** ile oyuncunun ne yaptığını bildirir; ne olacağına paket karar verir |
| Hurda | Fiyatları farklı dört özel eşya ve `TakeScrap` fonksiyonu |
| Hurdanın yeri | Paketin **Noktaları** (`scrap1` ve sonrası), her biri bir odaya göre ölçülür. Studio'da taşıyabilir ya da yenisini ekleyebilirsin. Yeni nokta eklersen `spotCount` değişkenini artır |
| The Hollow | **NPC oluştur** ve saniyede iki kez kovalamakla gezmek arasında seçim yapan `The Hollow` scripti |
| Oyuncunun gördükleri | Gemi ekranında **Objenin yazısını değiştir**, iki **HUD yazısı** ve sunucu rekoru için **kaydedilen** `bestDay` değişkeni |

Sayılar paketin ayarlarıdır: `DayLength`, `QuotaPerPlayer`, `QuotaGrowth`, `ScrapRichness`, `HollowDamage` ve `ChaseRange`. Sunucunun `LabAPI/configs/ZAMERT/Settings/` içine yazdığı dosyadan değiştir.

Vardiya sürerken takviye dalgaları, raunt sonu ve dekontaminasyon bekletilir; Overwatch oyuncuları dahil edilmez. Remote Admin yetkisi olan herkes başlatabilir; sınırlamak için Studio'da `shift` komutuna bir izin ver.

## Başka tarifler

### Şifreli kapı

İki düğme ve bir kapı. İlk düğme kendi rakamını `entered` adlı bir yazı değişkenine ekler, ikincisi de öyle. Üçüncü düğme `entered == "12"` mi diye bakar: öyleyse **Kapıları aç** ve değişkeni boşalt; değilse "Yanlış şifre" ipucunu göster.

### Ara sıra elektrik kesintisi

Bir paket: **Her birkaç saniyede bir** (300) > **CASSIE ile bir şey söyle** "warning . light system failure" > 4 saniye bekle > `allRooms` için 15 saniye **Işıkları söndür**. (CASSIE yalnızca İngilizce kelimeler söyleyebilir.)

### Öldürene para

`money` adlı, **oyuncu başına** ve **kayıtlı** bir değişkeni olan bir paket. **Oyuncu öldü** > `money[attacker]` değerine 10 ekle > ipucu göster. Herkesin gördüğü bir "Para: {money}" **HUD yazısı**. Satın alınacak eşyaların menüsünü açan bir `.shop` komutu.

Burada kullanılan her blok [Bütün bloklar](blocks.md) sayfasında; stüdyodaki **Şablonlar** düğmesinin altında da daha fazla hazır proje var.
