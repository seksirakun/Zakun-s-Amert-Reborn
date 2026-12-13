# For developers

[Manual](index.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [All blocks](blocks.md) · [For developers](developers.md)

A LabAPI plugin can add its own blocks, functions and events. They appear in the studio like the built-in ones as soon as the server has run once and *Update blocks from my server* was pressed.

Reference `ZAMERT.dll` and register your assembly when your plugin is enabled:

```csharp
public override void Enable()
{
    ZamertNext.ZNextgen.RegisterLibrary(typeof(MyPlugin).Assembly);
}
```

Give your plugin a normal or high `LoadPriority`. ZAMERT loads last, so your blocks are known before the first package is read.

## A block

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

The C# types decide the fields of the block:

| Type | Field |
|---|---|
| `List<Player>` | one player or many. Never null, never holds a player who left. |
| `Player`, `Item`, `Pickup`, `Door`, `Room`, … | the thing, or null |
| `string` | text with `{values}` in it |
| `float`, `int`, `double`, `bool` | number, checkbox |
| `Vector3` | a position. Also takes players, objects and rooms. |
| `Color`, any enum | colour, list |
| `ZObject` | an object of the map |
| `object` | anything |

Put a `ZContext` first when you need to know who is asking: `context.Project`, `context.This`, `context.Player`. `context.Report("…")` tells the mapper what is wrong.

What a block makes must go away with its project: `context.Project.Own(gameObject)` or `context.Project.OnStop(() => …)`.

## Results and waiting

Return a value and the mapper can keep it in a variable. Write an iterator when the block takes time. The server is not held up, only this script waits.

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

## Functions and values

```csharp
[ZFunction("Coins of a player.", "Oyuncunun parası.")]
public static int Coins(Player player) => MyBank.Read(player);

[ZMember("Yes when the player is a supporter.", "Oyuncu destekçiyse evet.")]
public static bool IsSupporter(Player player) => MyRanks.Has(player);
```

Used as `coins(player)` and `player.IsSupporter`. They must be quick and must not change anything.

## Events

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

## Languages

Every text is written in English and Turkish: `new ZText("Hello", "Merhaba")`. Russian, Chinese and Korean are looked up by the English text in `ZAMERT/Nextgen/Lang/*.json`. A message with values in it is written as a template, so translations can reorder them:

```csharp
context.Report(ZText.Pick(ZText.F("There is no shop called '{0}'.", name), ZText.FTr("'{0}' adında bir dükkan yok.", name)));
```

## Projects from code

`ZNextgen.StartProject(bundle)` runs a project that was put together in code, `ZNextgen.StopProject(project)` ends it. `ZNextgen.Projects` lists what is running.

## Tests

`Tests/Offline` checks the language, the compiler and the editor logic without the game. `Tests/Server` is a plugin that runs every block and event inside a real server with dummy players. See [Tests/README.md](../../Tests/README.md).
