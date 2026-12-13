# 개발자용

[설명서](index.md) · [스튜디오](studio.md) · [값](values.md) · [정의](definitions.md) · [패키지](packages.md) · [모든 블록](blocks.md) · [개발자용](developers.md)

LabAPI 플러그인은 자체 블록, 함수, 이벤트를 추가할 수 있습니다. 서버를 한 번 실행하고 *내 서버에서 블록 업데이트* 버튼을 누르면, 기본 제공 블록처럼 스튜디오에 나타납니다.

`ZAMERT.dll`을 참조하고, 플러그인이 켜질 때 어셈블리를 등록하세요.

```csharp
public override void Enable()
{
    ZamertNext.ZNextgen.RegisterLibrary(typeof(MyPlugin).Assembly);
}
```

플러그인의 `LoadPriority`는 보통 또는 높음으로 두세요. ZAMERT는 마지막에 로드되므로, 첫 패키지를 읽기 전에 여러분의 블록이 이미 알려져 있습니다.

## 블록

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

C# 타입이 블록의 입력란을 결정합니다.

| 타입 | 입력란 |
|---|---|
| `List<Player>` | 플레이어 한 명 또는 여러 명. null이 아니며, 나간 플레이어가 들어 있지 않습니다. |
| `Player`, `Item`, `Pickup`, `Door`, `Room`, … | 해당 대상 또는 null |
| `string` | `{values}`가 들어갈 수 있는 텍스트 |
| `float`, `int`, `double`, `bool` | 숫자, 체크박스 |
| `Vector3` | 위치. 플레이어, 오브젝트, 방도 받습니다. |
| `Color`, 모든 enum | 색, 목록 |
| `ZObject` | 맵의 오브젝트 |
| `object` | 무엇이든 |

누가 요청하는지 알아야 하면 `ZContext`를 첫 번째 매개변수로 두세요: `context.Project`, `context.This`, `context.Player`. `context.Report("…")`는 맵 제작자에게 무엇이 잘못됐는지 알려 줍니다.

블록이 만든 것은 그 프로젝트와 함께 사라져야 합니다: `context.Project.Own(gameObject)` 또는 `context.Project.OnStop(() => …)`.

## 결과와 대기

값을 반환하면 맵 제작자가 변수에 담아 둘 수 있습니다. 시간이 걸리는 블록은 반복자(iterator)로 작성하세요. 서버는 멈추지 않고 이 스크립트만 기다립니다.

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

## 함수와 값

```csharp
[ZFunction("Coins of a player.", "Oyuncunun parası.")]
public static int Coins(Player player) => MyBank.Read(player);

[ZMember("Yes when the player is a supporter.", "Oyuncu destekçiyse evet.")]
public static bool IsSupporter(Player player) => MyRanks.Has(player);
```

`coins(player)`, `player.IsSupporter`처럼 사용합니다. 빠르게 끝나야 하며, 아무것도 바꾸면 안 됩니다.

## 이벤트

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

## 언어

모든 텍스트는 영어와 튀르키예어로 작성합니다: `new ZText("Hello", "Merhaba")`. 러시아어, 중국어, 한국어는 `ZAMERT/Nextgen/Lang/*.json`에서 영어 텍스트를 기준으로 찾습니다. 값이 들어가는 메시지는 번역에서 순서를 바꿀 수 있도록 템플릿으로 작성합니다.

```csharp
context.Report(ZText.Pick(ZText.F("There is no shop called '{0}'.", name), ZText.FTr("'{0}' adında bir dükkan yok.", name)));
```

## 코드에서 프로젝트 실행하기

`ZNextgen.StartProject(bundle)`은 코드로 조립한 프로젝트를 실행하고, `ZNextgen.StopProject(project)`는 종료합니다. `ZNextgen.Projects`는 실행 중인 프로젝트를 보여 줍니다.

## 테스트

`Tests/Offline`은 게임 없이 언어, 컴파일러, 에디터 로직을 검사합니다. `Tests/Server`는 실제 서버 안에서 더미 플레이어로 모든 블록과 이벤트를 실행하는 플러그인입니다. [Tests/README.md](../../Tests/README.md)를 참고하세요.
