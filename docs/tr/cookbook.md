# Tarifler

[Kılavuz](index.md) · [Hızlı başlangıç](quickstart.md) · [Modlar](mods.md) · [Tarifler](cookbook.md) · [Bütün bloklar](blocks.md)

ZAMERT'in `Examples/Mods` klasöründeki modlar eksiksizdir: bir klasörü `LabAPI/configs/ZAMERT/Mods/` içine kopyala, çalışır. Dosyalarını Unity'de **ZAMERT Nextgen > Open a project file…** ile açabilirsin. Bu sayfa onların nasıl çalıştığını anlatır ve birkaç tarif daha ekler.

## Lobi odası

`Examples/Mods/Lobby`: oyuncular rauntu yüzeyin çok yukarısında, kendilerine ait bir odada bekler.

- Mod, `ZamertLobby` schematic'ini `SzExterior` odasına, 100 metre yukarıya yerleştirir. Oradaki oyuncular doğru görünsün diye schematic'te bir **Waypoint** vardır.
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

## Freeze!

`Examples/Mods/Freeze`: yüzeyin üstündeki bir pistte can pazarı. Sonunda dev bir Bekçi durur. Arkasını dönükken koşarsın. Döndüğünde kıpırdayan patlar. Raundu başlat, sonra Remote Admin'e ya da sunucu konsoluna `freeze start` yaz; `freeze stop` bitirir. Tek kişiyle de oynanır.

| Parça | Nereye bakmalı |
|---|---|
| Oyun | `packages/freeze.json`: `Start`, `Run`, `Results` ve `Stop` fonksiyonları |
| Kim kıpırdadı | `Watch` scripti: kırmızıyken saniyede on kez her koşucuyu Bekçi'nin baktığı andaki yeriyle karşılaştırır |
| Pist | Tek bir schematic. Scripti Bekçi'yi yapar (**NPC oluştur**, **Boyut değiştir**), **NPC'yi bir yere baktır** ile döndürür ve ışıkları boyar |
| Bitiş çizgisi | Schematic'in bir **bölgesi**; pakete sinyal gönderir |
| Rekor | **Kaydedilen** `best` değişkeni |

`GreenMin`, `GreenMax`, `Reaction` ve `TimeLimit`, `LabAPI/configs/ZAMERT/Settings/` içindeki ayarlardır.

## Kurye

`Examples/Mods/Courier`: normal bir raundun içinde bir yan iş. Tesiste bir telefon çalar. Açan kişi, ekranındaki çubuk boşalmadan paketi aynı bölgedeki başka bir telefona götürmelidir; bu sırada herkes onu duvarların arkasından görür. Harita da komut da gerekmez.

| Parça | Nereye bakmalı |
|---|---|
| Çağrı | `Calls` scripti: **Telefonu çaldır**, insanlara bir bildirim, sonra biri açana kadar bekleme |
| İş | `Delivery` scripti: **Telefon çalınca, bağlanınca ya da kapanınca** başlatır, **Oyuncu telefonu kullanmak üzereyken** hedefte bitirir |
| Süre | 100'den 0'a inen **Çubuğu zamanla doldur**. `courier.late` sinyali geç kalındı demektir |
| Takip | Duvarların arkasından görünen **Oyuncuların çevresini çiz** |
| Raunt sonu | Oyuncu başına tutulan `deliveries` değişkeniyle **Sıralama göster** |

`firstCall`, `pause`, `answerTime` ve `deliveryTime`, `LabAPI/configs/ZAMERT/Settings/` içindeki ayarlardır.

## Başka tarifler

### Şifreli kapı

İki düğme ve bir kapı. İlk düğme kendi rakamını `entered` adlı bir yazı değişkenine ekler, ikincisi de öyle. Üçüncü düğme `entered == "12"` mi diye bakar: öyleyse **Kapıları aç** ve değişkeni boşalt; değilse "Yanlış şifre" ipucunu göster.

### Ara sıra elektrik kesintisi

Bir paket: **Her birkaç saniyede bir** (300) > **CASSIE ile bir şey söyle** "warning . light system failure" > 4 saniye bekle > `allRooms` için 15 saniye **Işıkları söndür**. (CASSIE yalnızca İngilizce kelimeler söyleyebilir.)

### Öldürene para

`money` adlı, **oyuncu başına** ve **kayıtlı** bir değişkeni olan bir paket. **Oyuncu öldü** > `money[attacker]` değerine 10 ekle > ipucu göster. Herkesin gördüğü bir "Para: {money}" **HUD yazısı**. Satın alınacak eşyaların menüsünü açan bir `.shop` komutu.

Burada kullanılan her blok [Bütün bloklar](blocks.md) sayfasında; stüdyodaki **Şablonlar** düğmesinin altında da daha fazla hazır proje var.
