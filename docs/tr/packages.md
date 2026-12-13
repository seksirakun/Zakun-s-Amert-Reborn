# Paketler ve sunucu

[Kılavuz](index.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Bütün bloklar](blocks.md) · [Geliştiriciler](developers.md)

Mantık iki yerden birinde durur.

| | Schematic mantığı | Paket |
|---|---|---|
| Nerede durur | bir schematic'in objelerinde | **Package (server-wide)** bileşenli boş bir objede |
| Ne zaman çalışır | schematic haritada olduğu sürece, her kopyası için ayrı | sunucu açıldığından itibaren her zaman |
| Dosya | `{Name}.json` dosyasının yanında `{Name}-Nextgen.json` | `LabAPI/configs/ZAMERT/Packages/{Name}.json` |
| Neye uygun | kapılar, düğmeler, tuzaklar, arenalar | ekonomi, komutlar, özel roller, oyun modları, hoş geldin mesajları |

İkisi de aynı şekilde yapılır. Paket, eskiden eklenti gerektiren işlerin karşılığıdır.

## Paket paylaşmak

Harita, ses ya da schematic gerekiyorsa bunun yerine [mod](mods.md) paylaş. Paket tek başına tek bir JSON dosyasıdır. Başka bir sunucunun `Packages` klasörüne koyulduğunda çalışır. `ZAMERT Nextgen > Open a project file…` dosyayı Unity'de yeniden objelere dönüştürür.

Bir paket çok şey yapabilir; bu yüzden sadece güvendiğin kişilerin paketlerini kur ya da yapmaması gerekenleri kapat:

```yaml
nextgen:
  # Lets scripts run server commands. Turn it off if you install packages you do not trust.
  allow_server_commands: true
  # Lets scripts kick, ban and mute players.
  allow_moderation: true
  # Lets scripts send web requests, for example to a Discord webhook.
  allow_web_requests: false
```

## Sunucudaki klasörler

Hepsi `LabAPI/configs/ZAMERT/` altındadır.

| Klasör | İçinde ne var |
|---|---|
| `Packages/` | Her paket için bir dosya. |
| `Settings/` | Ayarı olan her proje için bir dosya. Bir değeri değiştir, kaydet, bitti. |
| `Data/` | Kayıtlı değişkenler. `{Project}.json`; bütün sunucunun paylaştığı değişkenler için de `_server.json`. Bir dosyanın önceki hali yanında `.bak` olarak durur. |
| `zamert-catalog.json` | Bu sunucunun bildiği bütün bloklar, olaylar ve değerler. Unity araçları bunu okur. |

## Yeniden başlatmadan değişiklik

Sunucu; bir paket, bir ayar dosyası ya da bir schematic'in mantığı değişince fark eder ve onu yeniden yükler. Yalnızca o proje baştan başlar; kayıtlı olmayan değişkenler sıfırlanır. Unity'deki F7 tam olarak bunu kullanır: aktarır, çalışan sunucu bir saniye sonra yeni mantığa sahip olur.

Schematic **objeleri** farklıdır. ProjectMER onları schematic doğurulurken okur; bu yüzden yeni objeler schematic bir sonraki doğurulduğunda görünür.

## Kayıtlı değişkenler

Bir değişkende **kayıtlı** kutusunu işaretlersen rauntlar ve yeniden başlatmalar boyunca saklanır. **oyuncu başına** ile birlikte kullanınca her oyuncunun kendi değeri olur ve kullanıcı kimliğiyle (user id) saklanır. Sayılar, yazılar, evet/hayır, konumlar, renkler, oyun değerleri ve bunların listeleri kaydedilebilir.

| Kapsam | Kimler paylaşır |
|---|---|
| bu script | hiç kimse. Schematic'in her kopyasının kendi değeri vardır. |
| bütün schematic / bütün paket | schematic'in ya da paketin bütün scriptleri |
| bütün sunucu | aynı adda ve bu kapsamda bir değişkeni olan her proje |

## Bir şey çalışmadığında

Sunucu konsolu sorunun nerede olduğunu stüdyonun diliyle söyler: paket, script, olay, blok numarası. Aynı sorun her saniye değil, bir kez yazılır.

```
[ZAMERT] Shop › Buy › When the command buy is used › block 3 (Give an item): There is no item called 'Medkitt'. Did you mean Medkit?
```
