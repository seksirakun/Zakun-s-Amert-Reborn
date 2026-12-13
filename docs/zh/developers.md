# 开发者指南

[手册](index.md) · [工作室](studio.md) · [值](values.md) · [定义](definitions.md) · [扩展包](packages.md) · [全部积木](blocks.md) · [开发者](developers.md)

LabAPI 插件可以添加自己的积木、函数和事件。只要服务器带着它运行过一次，并按过 *从我的服务器更新积木*，它们就会像内置内容一样出现在工作室里。

引用 `ZAMERT.dll`，并在你的插件启用时注册你的程序集：

```csharp
public override void Enable()
{
    ZamertNext.ZNextgen.RegisterLibrary(typeof(MyPlugin).Assembly);
}
```

把你插件的 `LoadPriority` 设为普通或高。ZAMERT 最后加载，这样在读取第一个扩展包之前，它就已经认识你的积木了。

## 一个积木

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

积木有哪些字段，由 C# 类型决定：

| 类型 | 字段 |
|---|---|
| `List<Player>` | 一个或多个玩家。永远不为 null，也不会包含已经离开的玩家。 |
| `Player`, `Item`, `Pickup`, `Door`, `Room`, … | 对应的那个东西，或者 null |
| `string` | 可以带 `{values}` 的文字 |
| `float`, `int`, `double`, `bool` | 数字、复选框 |
| `Vector3` | 位置。也接受玩家、物体和房间。 |
| `Color`，任意枚举 | 颜色、列表 |
| `ZObject` | 地图里的物体 |
| `object` | 任何东西 |

如果需要知道是谁在调用，就把 `ZContext` 放在第一个参数：`context.Project`、`context.This`、`context.Player`。`context.Report("…")` 用来告诉地图制作者哪里出了问题。

积木创建的东西必须随它的项目一起消失：`context.Project.Own(gameObject)` 或 `context.Project.OnStop(() => …)`。

## 返回结果与等待

返回一个值，地图制作者就能把它存进变量。积木需要花时间时，写成迭代器。服务器不会被卡住，只有这个脚本在等。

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

## 函数与值

```csharp
[ZFunction("Coins of a player.", "Oyuncunun parası.")]
public static int Coins(Player player) => MyBank.Read(player);

[ZMember("Yes when the player is a supporter.", "Oyuncu destekçiyse evet.")]
public static bool IsSupporter(Player player) => MyRanks.Has(player);
```

在公式里写作 `coins(player)` 和 `player.IsSupporter`。它们必须很快返回，并且不能改变任何东西。

## 事件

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

## 语言

每一段文字都要写英语和土耳其语两份：`new ZText("Hello", "Merhaba")`。俄语、中文和韩语则以英文原文为键，在 `ZAMERT/Nextgen/Lang/*.json` 里查找。带值的消息要写成模板，这样译文可以调整语序：

```csharp
context.Report(ZText.Pick(ZText.F("There is no shop called '{0}'.", name), ZText.FTr("'{0}' adında bir dükkan yok.", name)));
```

## 用代码创建项目

`ZNextgen.StartProject(bundle)` 运行一个在代码里拼装出来的项目，`ZNextgen.StopProject(project)` 结束它。`ZNextgen.Projects` 列出正在运行的项目。

## 测试

`Tests/Offline` 不需要启动游戏，就能检查公式语言、编译器和编辑器逻辑。`Tests/Server` 是一个插件，在真实的服务器里用假人玩家把每个积木和事件都跑一遍。见 [Tests/README.md](../../Tests/README.md)。
