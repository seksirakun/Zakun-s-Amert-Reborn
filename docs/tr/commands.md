# Komutlar ve config

[Kılavuz](index.md) · [Modlar](mods.md) · [Komutlar ve config](commands.md) · [Paketler](packages.md) · [Klasik config](server.md)

## `zamert` komutu

`zamert` (kısaca `zm`) Remote Admin'de ve sunucu konsolunda çalışır. Bir şeyi değiştiren her alt komut `zamert.<sub-command>` ya da `zamert.*` yetkisi ister; konsol her şeyi yapabilir.

| Komut | Ne yapar |
|---|---|
| `zamert` ya da `zamert status` | Sürüm, paketler, mantığı olan schematic'ler ve çalışan scriptler. |
| `zamert help` | Bütün alt komutları listeler. |
| `zamert mods` | [Modları](mods.md) listeler. |
| `zamert mod info\|enable\|disable\|reload <id>` | Tek bir mod için işlem yapar. |
| `zamert packages` | Paketleri ve çalışıp çalışmadıklarını listeler. |
| `zamert reload [name]` | Bir paketin ya da schematic'in mantığını, ya da hepsini yeniden yükler. |
| `zamert errors [clear]` | Son sorunları, hangi blokta olduklarıyla birlikte gösterir. |
| `zamert trace on\|off` | Çalışan her bloğu konsola yazar. İşin bitince tekrar kapat. |
| `zamert vars [project]` | Değişkenlerin değerleri. |
| `zamert signal <name> [player]` | **Sinyal gönder** bloğu gibi bir sinyal gönderir. |
| `zamert give <player> <item>` | Eşya ya da özel eşya verir. |
| `zamert role <player> <role>` | Oyuncuların rolünü ya da özel rolünü değiştirir. |
| `zamert items`, `zamert roles` | Özel eşyaları ve rolleri listeler. |
| `zamert where` | Bulunduğun oda ve odadaki konumun; modlarda bir şey yerleştirmek için. |
| `zamert guide [room\|all]` | Unity'deki [oda rehberleri](mods.md#yapılar-nerede-belirir) için odaların şeklini yazar. |
| `zamert data delete <project> [user]` | Kayıtlı değişkenleri siler. |
| `zamert catalog` | Unity'nin kullandığı blok listesinin nerede olduğunu gösterir. |
| `zamert prefabs [filter]` | Oyunun network prefab adları. |
| `zamert audio` | Yüklenmiş sesleri unutur; böylece değişen dosyalar yeniden okunur. |

## Config

ZAMERT config dosyasının `nextgen` bölümü:

| Anahtar | Varsayılan | Anlamı |
|---|---|---|
| `enabled` | `true` | ZAMERT Nextgen açık ya da kapalı. Klasik bileşenler her iki durumda da çalışır. |
| `language` | `en` | Mesajların dili: `en`, `tr`, `ru`, `zh`, `ko`; bilgisayarın diline uysun istersen `auto`. |
| `hot_reload` | `true` | Dosyaları değişince paketleri, schematic mantığını ve modları yeniden yükler. |
| `mods_enabled` | `true` | `configs/ZAMERT/Mods` klasöründeki modları yükler. |
| `disabled_mods` | | Kapalı kalacak modların kimlikleri (id). |
| `disabled_packages` | | Kapalı kalacak paketler. |
| `allow_server_commands` | `true` | Scriptlerin sunucu komutu çalıştırmasına izin verir. |
| `allow_moderation` | `true` | Scriptlerin oyuncu atmasına, banlamasına ve susturmasına izin verir. |
| `allow_web_requests` | `false` | Scriptlerin web isteği göndermesine izin verir, örneğin Discord'a. |
| `max_blocks_per_frame` | `2000` | Bundan fazla blok çalıştıran bir script sırayı bırakır, sonraki karede devam eder; böylece sunucu asla donmaz. |
| `hud_refresh_seconds` | `0.5` | HUD yazılarının ne sıklıkta yeniden çizildiği. |
| `show_details` | `false` | Hata mesajlarına teknik ayrıntı ekler; hata bildirirken işe yarar. |

## Klasörler

Hepsi `LabAPI/configs/ZAMERT/` altındadır.

| Klasör | İçinde ne var |
|---|---|
| `Mods/` | Kurulu modlar: `.zmod` dosyaları ya da klasörler. |
| `Packages/` | Bütün sunucuda çalışan mantık, her biri tek dosya. |
| `Settings/` | Projelerin ayarları; sunucu sahipleri değiştirebilsin diye. |
| `Data/` | Kayıtlı değişkenler. |
| `ModData/` | Modların kurduğu şeyler; ZAMERT yönetir. |
| `Guides/` | `zamert guide` komutunun yazdığı oda şekilleri. |
| `zamert-catalog.json` | Bu sunucunun bildiği bütün bloklar. Unity araçları bunu okur. |
