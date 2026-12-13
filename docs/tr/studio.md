# ZAMERT Stüdyo

[Kılavuz](index.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Bütün bloklar](blocks.md) · [Geliştiriciler](developers.md)

Stüdyo, kod yazmadan neyin ne zaman olacağını söylediğin yerdir. **F8** ile açılır (menü: **ZAMERT Nextgen > Open the studio**). **F7** her şeyi sunucuna gönderir.

## İlk adımlar

1. ZAMERT'in `Tools` klasörünü (klasik araçlar ve `Nextgen` birlikte) harita projene `Assets/ZAMERT` olarak kopyala. Unity derlemeyi bitirene kadar bekle.
2. Eklentiyi sunucuya kur ve sunucuyu bir kez başlat. ZAMERT blok listesini oraya yazar.
3. **ZAMERT Nextgen > Settings** penceresini aç ve sunucu klasörünün doğru olduğunu kontrol et: sunucunun `LabAPI/configs` klasörü olmalı.
4. Schematic'te bir şeyler olmasını istediğin objeyi (örneğin bir düğmeyi) seç ve stüdyoda **mantık ekle** düğmesine bas.
5. **Bir şey olunca… > Oyuncu objeyi kullanınca** seçimini yap, sonra altına blok ekle: **Kapıları aç**, **İpucu göster**.
6. **F7**'ye bas. Sunucu yeni mantığı kendisi yükler. Schematic'i doğur ve dene.

İstersen araç çubuğundaki **Şablonlar** ile hazır bir projeden de başlayabilirsin.

## Pencere

| Bölüm | İçinde ne var |
|---|---|
| Sol | Açık sahnelerde ZAMERT mantığı olan her şey: schematic'ler (⌂) ve paketler (▣); scriptleri, eşyaları, komutları, bölgeleri ve diğerleriyle birlikte. Yenisini **+ Ekle…** ile yaparsın. |
| Orta | Seçili scriptin değişkenleri, olayları, blokları ve fonksiyonları. |
| Sağ | Bütün bloklar ve bir arama kutusu. Birine tıklarsan seçili bloğun altına eklenir. |
| Alt | Henüz çalışmayan her şey. Bir satıra tıklayınca oraya gider. |

Araç çubuğunda **Aktar ve gönder**, **Şablonlar**, projenin durumu (hazır ya da kaç hata olduğu), **Gelişmiş** (nadiren gereken blok ve olayları gösterir), dil (English, Türkçe, Русский, 简体中文, 한국어) ve ayarlar bulunur. Pencere darsa blok listesi **+ Bloklar** düğmesinin arkasına saklanır.

## Olaylar

Olay, bir şeyin olduğu andır: oyuncu objeyi kullanır, raunt başlar, biri hasar alır, on saniyede bir, bir komut yazılır. Kartta olayın sana neler verdiği yazar (*Sana verdikleri: player, attacker, damage …*). Bu adları altındaki her alanda kullanabilirsin.

- **+ sadece şu durumda…** koşul ekler. Hepsinin sağlanması gerekir. ▾ ile neye bakılacağını seç, sonra nasıl karşılaştırılacağını.
- **+ sınırlar…** iki çalışma arasındaki süreyi, raunt başına kaç kez çalışacağını ve önceki çalışma hâlâ beklerken olay tekrar olursa ne olacağını ayarlar: ikisi de çalışsın, yenisini yok say ya da baştan başla.
- Küçük onay kutusu olayı silmeden kapatır. ⋮ menüsü olayı yeniden adlandırır, çoğaltır, taşır ve siler.

## Bloklar

Alanlarını açmak için bloğa tıkla. Taşımak için ilk satırından sürükle; bir **Eğer** bloğunun ya da bir döngünün içine de bırakabilirsin. ⋮ menüsü (ya da sağ tık) bloğu çoğaltır, kopyalar, yapıştırır, devre dışı bırakır ve siler.

| Tuş | Ne yapar |
|---|---|
| Ctrl+D | seçili bloğu çoğaltır |
| Ctrl+C, Ctrl+X, Ctrl+V | kopyalar, keser, yapıştırır; scriptler arasında da |
| Del | siler |

Bekleyen bloklar (**Bekle**, **Olana kadar bekle**, *Bitene kadar bekle* açık olan bir hareket) yalnızca o scripti duraklatır; sunucu çalışmaya devam eder.

## Alanlar

Alanların çoğu basittir: bir sayı, bir onay kutusu, bir liste, bir renk, içine sürüklediğin bir obje. Alanın sonundaki küçük düğme şunlar arasında geçiş yapar:

- **•** basit alan,
- **▣** sahnedeki bir obje,
- **ƒ** formül: değerin sunucu çalışırken hesaplanması gerektiğinde. Bkz. [Değerler](values.md).

Yazı alanlarına süslü parantez içinde değer yazabilirsin. **+ değer** bunu senin yerine ekler.

## Değişkenler

Değişken bir şeyi aklında tutar: bir puan, kimin önde olduğu, bir kapının açılıp açılmadığı. Her oyuncunun kendi değeri olsun istiyorsan (para gibi) **oyuncu başına** kutusunu, rauntlar ve yeniden başlatmalar arasında saklansın istiyorsan **kayıtlı** kutusunu işaretle. Sondaki liste değişkeni kimlerin paylaştığını söyler: bu script, bütün schematic ya da paket, ya da bütün sunucu (aynı adda değişkeni olan her proje).

Tabloda bir değişkenin adını değiştirirsen, onu okuyan bütün formüllerde de değişir. Oyuncuların okuduğu kelimelere hiç dokunulmaz.

## Fonksiyonlar

Fonksiyon, birkaç yerde kullanmak için adı ve girdileri olan bir blok listesidir. Olayların altından ekle ve **Fonksiyon çalıştır** bloğuyla çağır.

## Dışa aktarma

**F7**, schematic'leri ProjectMER ile derler, klasik ZAMERT dosyalarını ve mantığı yazar ve her şeyi sunucuya kopyalar. Sunucu yeni dosyaları fark eder ve bir saniye içinde yükler.

- Önce hatalar listelenir. **Düzelteyim** ilk hatayı gösterir. **Yine de aktar** her şeyi gönderir; hatalı olaylar kapalı kalır, geri kalan her şey çalışır.
- Aynı adda iki şey ya da verisi okunamayan bir bileşen aktarmayı durdurur: sunucuda hiçbir şey değişmez.
- Adını değiştirdiğin ya da sildiğin bir paket sunucudan da kaldırılır.

Sahnede bir [Mod](mods.md) objesi varsa F7 her şeyi tek bir `.zmod` dosyasına paketler ve onu gönderir.

Sunucu başka bir bilgisayardaysa ayarlardan **Aktarınca bu sunucuya gönder** seçeneğini kapat ve dosyaları dışa aktarma klasöründen kendin kopyala.
