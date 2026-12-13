# Разработчикам

[Руководство](index.md) · [Студия](studio.md) · [Значения](values.md) · [Определения](definitions.md) · [Пакеты](packages.md) · [Все блоки](blocks.md) · [Разработчикам](developers.md)

Плагин LabAPI может добавлять собственные блоки, функции и события. Они появляются в студии наравне со встроенными, как только сервер один раз запустили и нажали *Обновить блоки с моего сервера*.

Добавьте ссылку на `ZAMERT.dll` и зарегистрируйте свою сборку при включении плагина:

```csharp
public override void Enable()
{
    ZamertNext.ZNextgen.RegisterLibrary(typeof(MyPlugin).Assembly);
}
```

Задайте своему плагину обычный или высокий `LoadPriority`. ZAMERT загружается последним, поэтому ваши блоки будут известны до того, как прочитан первый пакет.

## Блок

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

Поля блока определяются типами C#:

| Тип | Поле |
|---|---|
| `List<Player>` | один игрок или несколько. Никогда не null и не содержит вышедших игроков. |
| `Player`, `Item`, `Pickup`, `Door`, `Room`, … | сама вещь или null |
| `string` | текст с `{values}` внутри |
| `float`, `int`, `double`, `bool` | число, флажок |
| `Vector3` | позиция. Принимает также игроков, объекты и комнаты. |
| `Color`, любой enum | цвет, список |
| `ZObject` | объект на карте |
| `object` | что угодно |

Поставьте первым параметром `ZContext`, если нужно знать, кто спрашивает: `context.Project`, `context.This`, `context.Player`. `context.Report("…")` сообщает создателю карты, что не так.

Всё, что создаёт блок, должно исчезать вместе с его проектом: `context.Project.Own(gameObject)` или `context.Project.OnStop(() => …)`.

## Результаты и ожидание

Верните значение, и создатель карты сможет сохранить его в переменную. Если блок выполняется не мгновенно, напишите итератор. Сервер при этом не останавливается, ждёт только этот скрипт.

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

## Функции и значения

```csharp
[ZFunction("Coins of a player.", "Oyuncunun parası.")]
public static int Coins(Player player) => MyBank.Read(player);

[ZMember("Yes when the player is a supporter.", "Oyuncu destekçiyse evet.")]
public static bool IsSupporter(Player player) => MyRanks.Has(player);
```

Используются так: `coins(player)` и `player.IsSupporter`. Они должны выполняться быстро и ничего не менять.

## События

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

## Языки

Каждый текст пишется на английском и турецком: `new ZText("Hello", "Merhaba")`. Русский, китайский и корейский переводы ищутся по английскому тексту в `ZAMERT/Nextgen/Lang/*.json`. Сообщение со значениями внутри пишется как шаблон, чтобы в переводе их можно было поменять местами:

```csharp
context.Report(ZText.Pick(ZText.F("There is no shop called '{0}'.", name), ZText.FTr("'{0}' adında bir dükkan yok.", name)));
```

## Проекты из кода

`ZNextgen.StartProject(bundle)` запускает проект, собранный в коде, `ZNextgen.StopProject(project)` завершает его. `ZNextgen.Projects` перечисляет запущенные проекты.

## Тесты

`Tests/Offline` проверяет язык формул, компилятор и логику редактора без игры. `Tests/Server` - это плагин, который выполняет каждый блок и каждое событие на настоящем сервере с игроками-манекенами. См. [Tests/README.md](../../Tests/README.md).
