# Kurulum

[Kılavuz](index.md) · [Unity](unity.md) · [Lua](lua.md) · [Bileşenler](components.md) · [Kapılar ve prefab](doors.md) · [Sunucu](server.md)

## Önceden kurulu olması gerekenler

- SCP: Secret Laboratory dedicated server
- LabAPI 2.0 ile SCP:SL 15.0 (public beta)
- [MapEditorReborn](https://github.com/Michal78900/MapEditorReborn/releases) (MER) 2026.12.14.1 veya daha yeni, kendi eklentisi olarak yüklü. ProjectMER'in yerini aldı; SCP:SL 14.2.9 için ZAMERT 3.0.0 kullan

ZAMERT'in yükleme önceliği `Lowest`. MER kalktıktan sonra bağlanır.

Loop Speaker, etkileşim sesi ve `AudioModules` için sunucuda AudioPlayerApi, NVorbis ve SharpCompress gerekir. Onlar yoksa bu bileşenler hata yazar, eklentinin geri kalanı yine yüklenir.

## Derleme

Bu klasörden:

```text
dotnet build ZAMERT\ZAMERT.csproj -c Release
```

Çıktı: `ZAMERT\bin\Release\`. ZAMERT 3 eskisinin yerine doğrudan konur: DLL'in adı aynıdır ve 2.1.0 için yapılmış haritalar değişiklik istemeden yüklenir.

| Dosya | Nereye |
|---|---|
| `ZAMERT.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\plugins\global\` |
| Sürüm zip'indeki `dependencies` klasöründeki bütün DLL'ler: `0Harmony.dll`, `MoonSharp.Interpreter.dll`, `Newtonsoft.Json.dll`, `AudioPlayerApi.dll`, `NVorbis.dll`, `SharpCompress.dll`, `System.ValueTuple.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\dependencies\global\` |

Sunucu port klasörlerine bölünmüşse porta özel klasöre (`plugins\7777\`) de konabilir. Bir kopya yeter.

`ZAMERT\libs\MER.dll` yerinde kalsın. O dosya sadece derleme referansı. Çalışan sunucu, senin kurduğun MER eklentisini kullanır.

## İlk açılış

Sunucuyu bir kez başlat. LabAPI `LabAPI\configs\ZAMERT\ZAMERT.yml` dosyasını yazar (dosya adı LabAPI sürümüne göre değişebilir; `ZAMERT` eklentisinin config'idir).

Ses klasörü yoksa açılır:

`%AppData%\SCP Secret Laboratory\LabAPI\audio\`

Klipleri oraya koy. Loop Speaker'daki `AudioName`, bu klasörün içindeki dosya adıdır.

## Dil

ZAMERT mesajlarını İngilizce yazar. Türkçe için config'in `nextgen` bölümündeki `language` değerini `tr` yap; Rusça, Çince ve Korece için `ru`, `zh`, `ko`. Unity araçlarının dili ayrıdır; stüdyonun araç çubuğundan seçilir.

## Yüklendiğini görmek

Remote Admin ya da sunucu konsolu:

```text
zamert
```

Cevapta sürüm, çalışan paketler ve mantığı olan schematic'ler, ayrıca raunt schematic doğurduysa ayakta kaç ZAMERT objesi olduğu yazar. Bütün komutlar [Komutlar ve config](commands.md) sayfasında.

```text
zamert prefabs
zamert prefabs door
```

`ZAMERT.dll` dosyasının yanına `ZAMERT-prefabs.txt` yazar ve ilk isimleri basar. Bu liste, bu sunucu sürümünde geçerli `PrefabName` / `api.spawn_prefab` adlarıdır. Oyun güncellemesi isimleri değiştirir. Dosyayı, haritayı çalıştırdığın sunucudan al.

```text
zamert audio
```

Önbellekteki klipleri siler. Sonraki çalma dosyayı yeniden okur.

## Unity araçları

Sunucu DLL'i editör scriptlerini içermez. Repodaki `Tools` klasörünü (`Nextgen` dahil) harita projesine kopyala:

```text
YourMapProject\Assets\ZAMERT\
```

Unity 2021.3.17f1 kullan. Scriptler derlenince menü çubuğunda `SchematicManager` ve `ZAMERT Nextgen` görünür. Menü yoksa scriptler `Assets` altında değildir ya da Console'da editör sürümü uyuşmazlığından gelen derleme hataları vardır.

**ZAMERT Nextgen > Settings** penceresini aç ve sunucu klasörünün, sunucunun `LabAPI/configs` klasörü olduğunu kontrol et: F7 yaptıklarını oraya gönderir.

Sırada [Hızlı başlangıç](quickstart.md) var. Klasik bileşenlerin derleme sırası [Unity](unity.md) sayfasında: ZAMERT JSON yazabilsin diye MER'in schematic'i önce dışa aktarması gerekir.
