# Modlar

[Kılavuz](index.md) · [Hızlı başlangıç](quickstart.md) · [Modlar](mods.md) · [Tarifler](cookbook.md) · [Stüdyo](studio.md) · [Komutlar ve config](commands.md)

**Mod**, bir harita ile mantığının tek dosyaya konmuş halidir. Sunucu sahibi onu mod klasörüne kopyalayınca yapıları her rauntta haritaya eklenir ve scriptleri çalışır.

Bir mod neler olabilir, birkaç örnek:

- oyuncuların can tazelediği, **yüzeyde bir bahçe**,
- tesiste dolaşan, üstünde **E**'ye basana selam verip onu takip eden bir **robot**,
- **yeni silahlar**, örneğin iyileştiren bir tabanca ya da sürprizler yapan bir bozuk para,
- "oyuncular bekleniyor" ekranının yerine geçen, kendi mekânın olan bir **lobi odası**,
- dev bir Bekçi arkasını dönükken koşup döndüğünde donduğun bir **oyun**.
- normal raundun içinde bir **yan iş**: çalan bir telefon, bir paket ve ekrandaki çubukla yarış.

Beşi de ZAMERT ile birlikte `Examples/Mods` klasöründe gelir. Her birinin nasıl yapıldığını [Tarifler](cookbook.md) sayfası anlatır.

## Mod kurmak

1. `.zmod` dosyasını sunucudaki `LabAPI/configs/ZAMERT/Mods/` klasörüne kopyala. İçinde `mod.json` olan bir klasör de olur.
2. Açık olan sunucu birkaç saniye içinde yükler. Modun haritaları ve yapıları her raunt başında belirir.

Dosyayı silersen mod da kaldırılır: schematic'leri, haritaları ve sesleri geri alınır. Dosyayı yenisiyle değiştirirsen mod güncellenir.

ZAMERT, senin yaptığın ya da değiştirdiğin bir dosyanın üzerine asla yazmaz ve onu silmez. Bir mod, sendeki bir schematic ile aynı adda bir schematic getirirse seninki kalır ve mod bunu bildirir.

### Komutlar

| Komut | Ne yapar |
|---|---|
| `zamert mods` | Modları, çalışıp çalışmadıklarını ve sorunlarını listeler. |
| `zamert mod info <id>` | Modun içinde ne olduğunu ve neleri yapmasına izin verildiğini gösterir. |
| `zamert mod disable <id>` | Modu kapatır ve dosyalarını kaldırır. Bu tercih hatırlanır. |
| `zamert mod enable <id>` | Modu tekrar açar. |
| `zamert mod reload <id>` | Modu dosyasından yeniden okur. |

### Bir mod neler yapabilir

Bir mod, bloklarının yapabildiği her şeyi yapabilir: eşya vermek, oyuncuları taşımak, yazı göstermek, CASSIE duyurusu yapmak. Üç şey özeldir ve [config](commands.md#config) dosyasından kapatılabilir: sunucu komutu çalıştırmak, oyuncu atmak ya da banlamak ve web isteği göndermek. `zamert mod info`, bir modun bunlardan hangilerini kullandığını listeler. Sadece güvendiğin kişilerin modlarını kur.

`.zmod` dosyası aslında bir zip dosyasıdır. İçinden yalnızca bir modu oluşturan klasörler okunur (`packages`, `schematics`, `maps`, `audio`); geri kalan her şey yok sayılır ve içindeki hiçbir şey bu yerlerin dışına bir şey yazamaz.

## Unity'de mod yapmak

MER harita projende ZAMERT'in araçları olmalı (bkz. [Kurulum](install.md#unity-araçları)).

1. Modunun sahnesini hazırla: schematic'lerin ve istiyorsan bütün sunucuda çalışan paketlerin.
2. **GameObject > ZAMERT Nextgen > Mod** ekle. Adını, kimliğini, sürümünü ve açıklamasını yaz.
3. Yapıların nerede belireceğini belirt (aşağıda anlatılıyor).
4. **F7**'ye bas.

F7 her şeyi tek bir `.zmod` dosyasına paketler, dışa aktarma klasöründe `ZAMERT-Mods/` altına kaydeder ve sunucuna kopyalar; sunucu da hemen yükler. Paylaşacağın dosya budur.

### Yapılar nerede belirir

Üç yol var; hangisi işine geliyorsa onu kullan.

**1. Oda rehberi (en kolayı).** Doğrudan oyundaki odanın şeklinin üzerine inşa edersin.

1. Sunucunda bir kez `zamert guide all` yaz. Her odanın şeklini dosyaya yazar.
2. Unity'de **ZAMERT Nextgen > Add a room guide…** menüsünden bir oda seç, örneğin yüzey için `SzExterior`.
3. Schematic'ini onun üzerine kur ve Hierarchy'de **schematic objesini rehberin altına koy**.

Schematic her rauntta o odada, tam Unity'de durduğu yerde belirir. Rehberin kendisi asla dışa aktarılmaz.

**2. Sayılarla.** Mod bileşeninde **Odalarda** başlığının altına bir kayıt ekle: schematic, oda ve odadaki konum. Oyunda istediğin noktada durup `zamert where` yazarsan oda adını ve sayıları okursun.

**3. MER haritası.** Oyun içinde her zamanki gibi MER ile bir harita yap ve adını **Her raunt yüklenen MER haritaları** başlığının altına yaz. Harita dosyası sunucundan alınıp modun içine paketlenir.

Her kayda bir **olasılık** verilebilir: böylece yapı yalnızca bazı rauntlarda belirir.

> Oyuncular yalnızca oyunun konumlarını belirleyebildiği yerlerde durup hareket edebilir. Tesisin çok yükseğine bir şey koyuyorsan, lobi örneğindeki gibi schematic'ine bir MER **Waypoint** bloğu ekle.

### Sesler

`.ogg` dosyalarını mod bileşeninin **Sesler** bölümüne sürükle. Bunlar modla birlikte sunucuya kurulur ve bloklar onları `.ogg` olmadan dosya adıyla çalar.

## Mod dosyasının içi

```
lobby.zmod
├─ mod.json
├─ schematics/ZamertLobby/ZamertLobby.json            (MER's compiled schematic)
├─ schematics/ZamertLobby/ZamertLobby-Nextgen.json    (its logic)
├─ packages/robot.json                                (server-wide logic)
├─ maps/mymap.yml                                     (MER maps)
└─ audio/beep.ogg
```

`mod.json`:

```json
{
  "Format": 1,
  "Id": "lobby",
  "Name": "Lobby Room",
  "Version": "1.0.0",
  "Author": "you",
  "Description": "A waiting room with a countdown.",
  "Spawns": [
    { "Schematic": "ZamertLobby", "Room": "SzExterior", "Position": { "X": 0, "Y": 100, "Z": 0 }, "Chance": 100 }
  ],
  "Maps": [ { "Name": "mymap", "Chance": 50 } ]
}
```

| Alan | Anlamı |
|---|---|
| `Id` | Modun sunucudaki adı. Harf, rakam, `-` ve `_`. Paylaştıktan sonra asla değiştirme. |
| `Name`, `Version`, `Author`, `Description` | Sunucu sahiplerinin okuduğu bilgiler. |
| `Spawns` | Her rauntta odalara yerleştirilen schematic'ler: `Room`, odaya göre ölçülen `Position` ve `Rotation`, isteğe bağlı `Scale` ve `Chance`. |
| `Maps` | Her rauntta yüklenen MER haritaları, `Chance` ile birlikte. |

## Bir şey çalışmadığında

- `zamert mods` her modu ve onda neyin ters gittiğini yazar.
- `zamert errors` çalışan scriptlerin son sorunlarını, hangi blokta olduğuyla birlikte gösterir.
- Okunamayan bir mod, sebebiyle birlikte listelenir; sunucu diğerlerini çalıştırmaya devam eder.
