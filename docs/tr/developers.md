# Geliştiriciler için

[Kılavuz](index.md) · [Stüdyo](studio.md) · [Değerler](values.md) · [Tanımlar](definitions.md) · [Paketler](packages.md) · [Bütün bloklar](blocks.md) · [Geliştiriciler](developers.md)

Bir LabAPI eklentisi kendi bloklarını, fonksiyonlarını ve olaylarını ekleyebilir. Sunucu bir kez çalıştırılıp *Blokları sunucumdan güncelle* düğmesine basıldıktan sonra bunlar stüdyoda yerleşik olanlar gibi görünür.

Projene `ZAMERT.dll` referansını ekle ve eklentin etkinleştiğinde assembly'ni kaydet:

```csharp
public override void Enable()
{
    ZamertNext.ZNextgen.RegisterLibrary(typeof(MyPlugin).Assembly);
}
```

Eklentine normal ya da yüksek bir `LoadPriority` ver. ZAMERT en son yüklenir; böylece ilk paket okunmadan önce blokların tanınmış olur.

## Bir blok

```csharp
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using ZamertNext;

[ZLibrary("player")]
public static class MyBlocks
{
    [ZAction("myplugin.launch", "Launch players", "Oyuncuları fırlat",
        Sentence = "Launch {players} with {force}", SentenceTr = "{players} oyuncularını {force} gücüyle fırlat",
        Help = "Throws them straight up.", HelpTr = "Dümdüz yukarı atar.", Keywords = "jump throw zıplat")]
    public static void Launch(
        [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
        [ZParam("Force", "Güç", Min = 0, Max = 100)] float force = 10f)
    {
        foreach (Player player in players)
            MyPlugin.Launch(player, force);
    }
}
```

Bloğun alanlarını C# türleri belirler:

| Tür | Alan |
|---|---|
| `List<Player>` | bir ya da birçok oyuncu. Asla null olmaz, ayrılmış bir oyuncuyu asla içermez. |
| `Player`, `Item`, `Pickup`, `Door`, `Room`, … | o şeyin kendisi ya da null |
| `string` | içinde `{values}` olan yazı |
| `float`, `int`, `double`, `bool` | sayı, onay kutusu |
| `Vector3` | konum. Oyuncu, obje ve oda da kabul eder. |
| `Color`, herhangi bir enum | renk, liste |
| `ZObject` | haritadaki bir obje |
| `object` | herhangi bir şey |

Kimin çağırdığını bilmen gerekiyorsa ilk parametre olarak `ZContext` al: `context.Project`, `context.This`, `context.Player`. `context.Report("…")` harita yapımcısına neyin yanlış olduğunu söyler.

Bir bloğun yarattığı şey, projesiyle birlikte yok olmalıdır: `context.Project.Own(gameObject)` ya da `context.Project.OnStop(() => …)`.

## Sonuçlar ve bekleme

Bir değer döndürürsen harita yapımcısı onu bir değişkende tutabilir. Blok zaman alıyorsa bir iterator yaz. Sunucu bekletilmez, yalnızca bu script bekler.

```csharp
[ZAction("myplugin.countdown", "Count down", "Geri say", Sentence = "Count down from {seconds}", SentenceTr = "{seconds} saniyeden geri say")]
public static IEnumerator<ZWait> Countdown([ZParam("Seconds", "Saniye")] int seconds = 5)
{
    for (int left = seconds; left > 0; left--)
    {
        Server.SendBroadcast(left.ToString(), 1);
        yield return ZWait.Seconds(1f);
    }
}
```

## Fonksiyonlar ve değerler

```csharp
[ZFunction("Coins of a player.", "Oyuncunun parası.")]
public static int Coins(Player player) => MyBank.Read(player);

[ZMember("Yes when the player is a supporter.", "Oyuncu destekçiyse evet.")]
public static bool IsSupporter(Player player) => MyRanks.Has(player);
```

`coins(player)` ve `player.IsSupporter` olarak kullanılır. Hızlı olmalı ve hiçbir şeyi değiştirmemelidirler.

## Olaylar

```csharp
public sealed class JackpotEvent : ZSimpleEvent
{
    public static JackpotEvent Instance { get; private set; }

    public JackpotEvent() : base(new ZEventDef
    {
        Id = "MyPlugin.Jackpot", Category = "server",
        Title = new ZText("When someone hits the jackpot", "Biri büyük ikramiyeyi kazanınca"),
        Values = { new ZValueDef { Name = "player", Type = "Player" }, new ZValueDef { Name = "amount", Type = "number" } },
    })
    {
        Instance = this;
    }
}

// later, when it happens
JackpotEvent.Instance.Fire(null, "player", winner, "amount", 5000);
```

## Diller

Her metin İngilizce ve Türkçe yazılır: `new ZText("Hello", "Merhaba")`. Rusça, Çince ve Korece karşılıklar İngilizce metne göre `ZAMERT/Nextgen/Lang/*.json` dosyalarında aranır. İçinde değer olan bir mesaj şablon olarak yazılır; böylece çeviriler değerlerin yerini değiştirebilir:

```csharp
context.Report(ZText.Pick(ZText.F("There is no shop called '{0}'.", name), ZText.FTr("'{0}' adında bir dükkan yok.", name)));
```

## Koddan proje çalıştırmak

`ZNextgen.StartProject(bundle)` kodda oluşturulmuş bir projeyi çalıştırır, `ZNextgen.StopProject(project)` onu durdurur. `ZNextgen.Projects` çalışanları listeler.

## Testler

`Tests/Offline` dili, derleyiciyi ve editör mantığını oyun olmadan denetler. `Tests/Server` ise gerçek bir sunucuda, dummy oyuncularla her bloğu ve olayı çalıştıran bir eklentidir. Bkz. [Tests/README.md](../../Tests/README.md).
