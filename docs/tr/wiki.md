# ZAMERT Nextgen: resimli anlatım

[English](../en/wiki.md) · Türkçe · [Русский](../ru/wiki.md) · [中文](../zh/wiki.md) · [한국어](../ko/wiki.md) · [Kılavuz](index.md)

ZAMERT Nextgen ile eskiden eklenti isteyen şeyleri Unity içinde bloklarla yaparsın. Bu sayfa her şeyin nerede olduğunu gösterir. Resimlerdeki kırmızı numaralar, resmin altındaki listeyle aynıdır.

> Stüdyo görüntüleri Türkçe moddadır. Unity'nin kendi menüleri her dilde İngilizce kalır.

## İçindekiler

- [1. Mantık nasıl işler](#1-mantık-nasıl-işler)
- [2. Unity ekranında ne nerede](#2-unity-ekranında-ne-nerede)
- [3. ZAMERT Nextgen menüsü](#3-zamert-nextgen-menüsü)
- [4. Stüdyo penceresi](#4-stüdyo-penceresi)
- [5. Stüdyo, proje açıkken](#5-stüdyo-proje-açıkken)
- [6. Bir bloğun içi](#6-bir-bloğun-içi)
- [7. İlk modun: şifa düğmesi](#7-i̇lk-modun-şifa-düğmesi)
- [8. Modu paketle ve gönder](#8-modu-paketle-ve-gönder)
- [9. Neler ekleyebilirsin](#9-neler-ekleyebilirsin)
- [10. NPC](#10-npc)
- [11. Paket ayarları](#11-paket-ayarları)
- [12. Şablonlar](#12-şablonlar)
- [13. Ayarlar ve dil](#13-ayarlar-ve-dil)
- [14. Sunucu tarafı](#14-sunucu-tarafı)
- [15. Takıldıysan](#15-takıldıysan)

## 1. Mantık nasıl işler

Eklenti yazmazsın. **Ne olunca ne olsun** diye blok dizersin, sunucu bunu çalıştırır.

| OLAY: ne zaman? | KOŞUL: hangi durumda? (istersen) | BLOKLAR: ne olsun? |
|---|---|---|
| Oyuncu düğmeyi kullanınca | canı eksikse | 25 can ver, yazı göster |

| Kelime | Anlamı |
|---|---|
| Schematic | ProjectMER'de yaptığın obje grubu (kapı, düğme, ev). |
| Schematic mantığı | O grubun içindeki bir objeye bağlanan bloklar. |
| Paket | Hiçbir objeye bağlı olmayan, **bütün sunucuda** çalışan bloklar (komutlar, para, roller). |
| Mod | Hepsi tek bir `.zmod` dosyasında. Sunucuya atınca kendini kurar. |
| Stüdyo | Blokları dizdiğin pencere. <kbd>F8</kbd> ile açılır. |
| Aktar ve gönder | <kbd>F7</kbd> her şeyi paketler ve sunucuna yollar. |

## 2. Unity ekranında ne nerede

ZAMERT, Unity'ye bir menü ve bir pencere ekler. Aşağıdaki sahnede bir paket ve bir mod var.

![unity](../assets/wiki/unity.jpg)

1. **ZAMERT Nextgen menüsü:** stüdyo, gönderme, şablonlar ve ayarlar.
2. **Hierarchy:** sahnedeki objeler. `Shop` bir paket, altındakiler onun parçaları, `Mod` mod ayarlarını taşır.
3. **Scene:** haritanı kurduğun yer.
4. **Inspector:** seçili objenin ayarları. Burada mod görünüyor.
5. **Project:** proje dosyaların. ZAMERT araçları `Assets/ZAMERT` içinde.

## 3. ZAMERT Nextgen menüsü

![menu](../assets/wiki/menu.jpg)

1. **Open the studio** (<kbd>F8</kbd>): blokların olduğu pencere.
2. **Export and send to the server** (<kbd>F7</kbd>): sahneyi paketler ve sunucuna gönderir.
3. **Templates:** hazır projeler.
4. **Open a project file…:** bir paketi ya da örnek modu Unity objelerine geri açar.
5. **Add a room guide…:** oyundaki bir odanın şeklini sahneye koyar, üzerine inşa edersin.
6. **Update blocks from my server:** sunucunun blok listesini yeniden okur.
7. **Settings:** dil ve sunucu klasörü.

## 4. Stüdyo penceresi

<kbd>F8</kbd> ile açılır. Henüz projen yokken böyle görünür.

![studio-empty](../assets/wiki/studio-empty.jpg)

1. **Aktar ve gönder** (<kbd>F7</kbd>).
2. **Şablonlar.**
3. **Gelişmiş:** nadiren gereken blok ve olayları da gösterir.
4. **Dil:** English, Türkçe, Русский, 简体中文, 한국어.
5. **Ayarlar.**
6. **Sol: proje.** Mantığı olan her şey burada listelenir.
7. **Orta: çalışma alanı.** Seçtiğin şeyin olayları ve blokları.
8. **Sağ: bütün bloklar,** gruplanmış ve aranabilir. Tıkladığın blok seçili bloğun altına eklenir.
9. **+ Ekle…:** yeni eşya, rol, NPC, bölge, paket ya da mod.

## 5. Stüdyo, proje açıkken

**Para ve market** şablonu eklenmiş hali. Stüdyonun bütün parçaları görünüyor.

![studio-project](../assets/wiki/studio-project.jpg)

1. **Proje ağacı:** ▣ paket (`Shop`) ve altındaki scriptler, komutlar. ⌂ schematic demektir.
2. Seçili scriptin adı ve durduğu obje.
3. **Durum:** hazır, ya da kaç hata olduğu.
4. **Değişkenler:** hatırlanacak şeyler. `money` her oyuncunun ayrı (**oyuncu başına**) ve rauntlar arasında saklanan (**kayıtlı**) parası.
5. **Olay kartı** (NE ZAMAN): **Oyuncu öldü**. Kutu olayı kapatır, ⋮ çoğaltır ve siler.
6. **Koşullar:** burada saldıran biri varsa ve ölenin kendisi değilse.
7. **Bloklar** (NE OLSUN): yukarıdan aşağıya çalışır. Tıklayınca açılır.
8. **+ blok ekle.**
9. **+ Bir şey olunca…:** aynı scripte yeni bir olay.
10. **+ Yeni fonksiyon:** birkaç yerde kullanacağın blok listesi.

## 6. Bir bloğun içi

Bloğun cümlesine tıklayınca alanları açılır.

![block](../assets/wiki/block.jpg)

1. **Cümle:** bloğun ne yaptığını düz yazıyla söyler. Mavi kelimeler senin seçtiklerin.
2. **Oyuncular:** kimlere yapılacağı.
3. **Yazı:** içine `{player.Nickname}` gibi değerler koyabilirsin.
4. **+ değer:** o süslü parantezleri senin yerine yazar.
5. **• düğmesi:** basit alan ile formül arasında geçiş yapar.
6. **✕:** isteğe bağlı değeri boşaltır.
7. **⋮:** bloğu çoğalt, kopyala, kapat ya da sil.

## 7. İlk modun: şifa düğmesi

Hiç bilmiyorsan buradan başla. Sonunda basanı iyileştiren bir düğmen olacak.

### Adım 1: düğmeyi yap

**GameObject > ⚒ MER Blocks > Empty (Schematic)** ile boş schematic aç, adını `SifaDugmesi` koy. Sonra **MER Blocks > Primitives > Cube** ile içine bir küp koy, adı `Dugme` olsun.

![step1](../assets/wiki/step1.jpg)

1. **Schematic,** yani grubun kendisi.
2. Oyuncunun basacağı **küp.** Seçili kalsın.
3. Sahnedeki küp.

### Adım 2: stüdyoyu aç ve mantık ekle

Küp seçiliyken <kbd>F8</kbd> bas.

![step2](../assets/wiki/step2.jpg)

1. **'Dugme' objesine mantık ekle** düğmesine tıkla. Seçtiğin objenin adı yazar. Gri ise önce küpü seç.
2. Hiçbir objeye bağlı olmayan, bütün sunucu için bir şey istiyorsan bunu kullanırsın.

### Adım 3: olayı seç

**+ Bir şey olunca…** düğmesine bas ve `kullan` yaz.

![step3](../assets/wiki/step3.jpg)

1. **+ Bir şey olunca…**
2. **Arama kutusu.**
3. **★ Oyuncu objeyi kullanınca** (yıldızlılar bu objeyle ilgilidir). <kbd>Enter</kbd> ya da tıkla.
4. Seçili olayın açıklaması.

### Adım 4: olay kartını tanı

![step4](../assets/wiki/step4.jpg)

1. Olay eklendi: **Bir oyuncu bu objeyi kullanınca**.
2. **Sana verdikleri:** `player` (basan oyuncu) ve `item` (elindeki eşya). Alanlarda kullanabilirsin.
3. Basılı tutma süresi, mesafe ve kart izni.
4. **Koşul** ya da **sınır** ekle.
5. **+ blok ekle** ne olacağını söyler.

### Adım 5: iyileştir

**+ blok ekle**, `iyileştir` yaz, <kbd>Enter</kbd>.

![step5](../assets/wiki/step5.jpg)

1. Aradığını yaz.
2. **Oyuncular > Oyuncuları iyileştir.** Diğer sonuç bir Can Objesini iyileştirir, o başka bir şey.

### Adım 6: yazı göster

Yine **+ blok ekle**, `ipucu` yaz, <kbd>Enter</kbd>. Yazı boşken stüdyo seni uyarır.

![step6](../assets/wiki/step6.jpg)

1. **1 hata:** bir şey eksik.
2. Alanın altında: **Burası doldurulmalı.**
3. Hata listesi. Satıra tıklayınca oraya gider.

### Adım 7: yazıyı doldur ve sınır koy

`İyi geldi, {player.Nickname}!` yaz. Sonra **+ sınırlar…** ve **Çalışmalar arası süre** 10 olsun, böylece art arda basılamaz.

![step7](../assets/wiki/step7.jpg)

1. **10 saniyede bir** çalışabilir. **her oyuncu için ayrı** işaretlenirse süre kişiye özel olur.
2. 1. blok: 25 can.
3. 2. blok: yazı. `{player.Nickname}` yerine basanın adı gelir.

## 8. Modu paketle ve gönder

Stüdyoda **+ Ekle… > Bu sahneyi mod yap** (ya da **GameObject > ZAMERT Nextgen > Mod**). `Mod` objesini seçince ayarları görünür.

![mod](../assets/wiki/mod.jpg)

1. Modun **adı**.
2. **Kimlik:** dosya adı. Paylaştıktan sonra değiştirme.
3. **Sürüm** ve **yapan**.
4. **Açıklama.**
5. **Odalarda + ekle:** yapının hangi odada, nerede belireceği.
6. Her raunt yüklenecek **ProjectMER haritaları**.
7. **Sesler:** modla gidecek `.ogg` dosyaları.

> **Önemli:** modun yapını **nereye koyacağını** bilmesi lazım. En kolayı **oda rehberi**: sunucu konsoluna `zamert guide Outside` yaz, Unity'de **Add a room guide…** ile dosyayı aç ve schematic'ini rehberin **altına** sürükle. Ya da **Odalarda** altına bir kayıt ekle (oyunda `zamert where` sayıları söyler).

Sonra <kbd>F7</kbd> bas. `ZAMERT-Mods/` klasöründe `.zmod` dosyası oluşur ve sunucuna gider. Raunt başlat, düğmeye git, <kbd>E</kbd> bas.

## 9. Neler ekleyebilirsin

**GameObject > ZAMERT Nextgen** ya da stüdyodaki **+ Ekle…**. Gri olanlar için önce bir obje ya da paket seç.

![gameobject-menu](../assets/wiki/gameobject-menu.jpg)

1. **Package (server-wide):** bütün sunucu için mantık.
2. **Mod:** paketleme ayarları.
3. **Logic:** seçili objeye bloklar.
4. **Custom Item:** kendi eşyan.
5. **Custom Role:** kendi rolün.
6. **Command:** oyuncuların yazdığı `.komut`.
7. **Settings Menu:** oyun ayarlarında düğme ve tuşlar.
8. **HUD Text:** ekranda duran yazı.
9. **Zone:** girince ya da çıkınca tepki veren alan.
10. **Point:** doğma, ışınlanma ya da devriye noktası.
11. **NPC:** haritada yaşayan karakter.

Stüdyodaki **+ Ekle…** menüsü aynı şeyleri Türkçe gösterir:

![add-menu](../assets/wiki/add-menu.jpg)

1. Yeni bir objeye mantık.
2. Eşya, rol, komut, tuşlar, HUD, SCP-914 tarifi, ganimet tablosu.
3. Bölge, nokta, NPC.
4. Sunucu sahibinin değiştirebileceği ayarlar.
5. Yeni paket ya da sahneyi mod yapma.

## 10. NPC

Yolunu kendi bulur, gezer, takip eder ve <kbd>E</kbd> ile konuşulur.

![npc](../assets/wiki/npc.jpg)

1. **Kimlik:** blokların kullandığı ad.
2. **Ad, rol, özel rol** ve adının altındaki yazı.
3. **Boyut, hasar almasın, can.**
4. Elinde ve envanterinde olacak **eşyalar**.
5. **Baştan beri orada:** raunt başlayınca doğar.
6. Kaç metreden oyunculara **bakacağı** ve E ile **kullanılabileceği**.
7. **Devriye:** noktalar arasında yürür.
8. **Kendi başına gezsin.**
9. Hangi **kapıları** açacağı ve konumun hangi odaya göre ölçüleceği.
10. **Mantık ekle:** **Biri NPC ile konuşunca** gibi olaylar.

## 11. Paket ayarları

Paket objesini seç. Sunucu sahibi bu **ayarları** Unity olmadan, sunucudaki bir dosyadan değiştirebilir.

![package](../assets/wiki/package.jpg)

1. Paketin ne olduğu.
2. **Yapan, sürüm, açıklama.**
3. **Sunucu sahibi ayarları:** burada öldürme ödülü (`killReward`) ve medkit fiyatı. Bloklar bunları değişken gibi okur.
4. Yeni ayar ekle.
5. **Stüdyoyu aç.**

## 12. Şablonlar

Stüdyoda **Şablonlar**. Sıfırdan başlama: birini ekle ve kurcala.

![templates](../assets/wiki/templates.jpg)

1. **Ara.**
2. **Bir objeye:** düğme, gizli geçit, tuzak, parti lambası, iyileştirme bölgesi.
3. Sarı yazı: önce sahnede bir obje seçmelisin.
4. **Bütün sunucu:** seçim gerekmez, **Ekle** de ve dene.

## 13. Ayarlar ve dil

Stüdyodaki dişli ya da **ZAMERT Nextgen > Settings**.

![settings](../assets/wiki/settings.jpg)

1. **Dil.** Varsayılan English, buradan Türkçe seçilir.
2. **Sunucu klasörü:** sunucunun `LabAPI\configs` klasörü. Tik görüyorsan doğru.
3. **Aktarınca bu sunucuya gönder.**
4. **Blokları sunucumdan güncelle:** oyun ya da ZAMERT güncellenince.
5. Nadir blokları da göster.

## 14. Sunucu tarafı

| Ne | Nasıl |
|---|---|
| Mod kurmak | `.zmod` dosyasını `%AppData%\SCP Secret Laboratory\LabAPI\configs\ZAMERT\Mods` içine koy. |
| Modları görmek | `zamert mods` |
| Modu kapatmak ya da açmak | `zamert mod disable <id>` / `zamert mod enable <id>` |
| Hata bulmak | `zamert errors` hangi blok ve neden olduğunu söyler. |
| Oda şekli almak | `zamert guide Outside` (ya da `all`) |
| Bulunduğun yeri öğrenmek | `zamert where` |
| Hazır modlar | Depodaki `Examples/Mods`: lobi, robot, yüzey bahçesi, silahlar. |

## 15. Takıldıysan

| Sorun | Çözüm |
|---|---|
| Mantık ekle düğmesi gri | Önce Hierarchy'de bir obje seç. |
| Menüde bir şey gri | Schematic içinden bir obje ya da bir paket seç. |
| Üstte hata yazıyor | Alttaki satıra tıkla ve kırmızı alanı doldur. |
| Düğme oyunda yok | Moda nereye koyacağını söyledin mi? Oda rehberi ya da **Odalarda**. |
| Basınca bir şey olmuyor | Sunucu konsoluna `zamert errors` yaz. |
| Stüdyo yanlış dilde | Sağ üst köşeden dili seç. |
