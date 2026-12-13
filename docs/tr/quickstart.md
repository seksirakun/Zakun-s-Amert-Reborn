# Hızlı başlangıç: ilk modun

[Kılavuz](index.md) · [Hızlı başlangıç](quickstart.md) · [Modlar](mods.md) · [Tarifler](cookbook.md) · [Stüdyo](studio.md)

Yaklaşık on beş dakikada, yüzeyde duran ve basanı iyileştiren bir düğme yapıp mod olarak paketleyeceksin.

Gerekenler: ProjectMER ve ZAMERT kurulu bir SCP:SL dedicated server ve Unity'de ZAMERT araçları eklenmiş ProjectMER harita projen ([Kurulum](install.md)).

## 1. Odayı al

Sunucuyu başlat ve konsoluna şunu yaz:

```text
zamert guide Outside
```

Unity'de **ZAMERT Nextgen > Add a room guide…** menüsünü aç ve `Outside.obj` dosyasını seç. Yüzey sahnende belirir.

## 2. Bir şey inşa et

1. ProjectMER'de her zaman yaptığın gibi yeni bir schematic oluştur ve adını `HealingButton` koy. İçine küçük, kırmızı bir küp koy: düğme bu. Altına koyacağın daha büyük ikinci bir küp de ayağı olur.
2. Hierarchy'de `HealingButton` objesini **rehberin üzerine** sürükle; böylece rehberin alt objesi (child) olur. Sonra yüzeyde istediğin yere taşı.

## 3. Ne olacağını söyle

1. Düğme küpünü seç.
2. **F8** ile stüdyoyu aç, sonra **'…' objesine mantık ekle** düğmesine bas (düğmede seçtiğin objenin adı yazar).
3. **Bir şey olunca… > Oyuncu objeyi kullanınca.**
4. Sağdaki **Bloklar** listesinden **Oyuncuları iyileştir** bloğunu ekle. `player` olduğu gibi kalsın, **Can** alanına `25` yaz.
5. **İpucu göster** bloğunu ekle: `Kendini daha iyi hissediyorsun, {player.Nickname}!`
6. Olayın altındaki **+ sınırlar…** bölümünü aç ve **Çalışmalar arası süre** değerini 10 saniye yap; böylece düğmeye art arda basılıp durulamaz.

Her şey yolundaysa stüdyoda **hazır** yazar.

## 4. Mod haline getir

**GameObject > ZAMERT Nextgen > Mod.** Adını `Healing Button` koy; kimliği (id) `healing-button` olur.

## 5. F7'ye bas

Mod dosyası yazılır, sunucuna gönderilir ve hemen yüklenir. Bir raunt başlat, düğmenin yanına git ve **E**'ye bas.

Dosya, dışa aktarma klasöründe `ZAMERT-Mods/healing-button.zmod` olarak durur. İstediğin sunucu sahibine ver: `LabAPI/configs/ZAMERT/Mods/` klasörüne attığında düğmen onun sunucusunda da olur.

## Sırada ne var

- Olayı, blokları ve değerleri değiştir: hepsi [stüdyoda](studio.md).
- [Modların](mods.md) nasıl çalıştığını oku ve [tariflerdeki](cookbook.md) örnekleri kurcala.
