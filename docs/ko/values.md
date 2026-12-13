# 값과 수식

[설명서](index.md) · [스튜디오](studio.md) · [값](values.md) · [정의](definitions.md) · [패키지](packages.md) · [모든 블록](blocks.md) · [개발자용](developers.md)

대부분의 입력란은 타자를 칠 필요가 없습니다. 숫자 칸, 목록, 색, 씬의 오브젝트로 채우면 됩니다. 서버가 실행 중일 때 값을 계산해야 하면, 입력란 끝의 작은 버튼을 눌러 **수식**을 고르세요. **▾** 버튼은 그 자리에 넣을 수 있는 것을 모두 보여 주므로, 이름을 외우지 않아도 됩니다.

대문자와 소문자는 구분하지 않습니다. 텍스트는 따옴표로 감쌉니다: `"hello"`.

## 값은 어디에서 오나

| 적는 법 | 의미 |
|---|---|
| `player` | 이벤트의 대상 플레이어, 또는 *각 플레이어마다* 블록이 지금 처리 중인 플레이어. |
| `attacker`, `damage`, `item`, `door`, … | 이벤트가 주는 값. 이벤트 카드의 *제공하는 값* 뒤에 나열됩니다. |
| `this` | 스크립트가 붙어 있는 오브젝트. 패키지에는 오브젝트가 없으므로 쓸 수 없습니다. |
| `score` | 이 스크립트, 프로젝트 또는 서버의 변수. |
| `money[player]` | 플레이어별로 저장되는 변수. `money`만 쓰면 `player`의 값입니다. |
| `everyone`, `alive`, `scps`, `roundTime` | 기본 제공 값. |
| `ClassD`, `Medkit`, `Lcz914` | 게임 목록의 값. 어느 목록인지 그 자리에서 알 수 없으면 `RoleTypeId.ClassD`처럼 씁니다. |
| `Round.IsStarted`, `Server.PlayerCount` | LabAPI에 하나만 있는 것들. |

점을 찍으면 그 대상이 가진 것으로 들어갑니다: `player.Nickname`, `player.Room.Name`, `player.CurrentItem.Type`. LabAPI에서 공개된 것은 모두 이렇게 읽을 수 있고, *값 설정* 블록은 바꿀 수 있는 것은 모두 바꿉니다. 예를 들면 `player.Health`나 `door.IsLocked`입니다.

어떤 값은 특정 종류의 대상에만 있습니다. `player.CurrentItem.Levels`는 키카드에서는 동작하지만, 다른 것에서는 아무것도 주지 않습니다.

무언가가 없어도 고장 나지 않습니다. 공격한 사람이 없으면 `attacker.Nickname`은 빈 값이고, 플레이어가 필요한 블록은 플레이어가 없으면 아무것도 하지 않습니다.

## 비교

| 적는 법 | 의미 |
|---|---|
| `player.Role == ClassD` | 같다 |
| `player.Role != ClassD` | 다르다 |
| `score > 3`, `>=`, `<`, `<=` | 크다, 이상, 작다, 이하 |
| `player.Role in [ClassD, Scientist]` | 그중 하나다 |
| `player.Role not in [ClassD, Scientist]` | 그중 어느 것도 아니다 |
| `names contains "Steve"` | 목록에 들어 있다, 또는 텍스트에 포함되어 있다 |
| `a and b`, `a or b`, `not a` | 둘 다, 하나 이상, 반대. `ve`, `veya`, `değil`도 동작합니다. |

## 계산

`+ - * / % ^`와 괄호를 씁니다. `"Score: " + score`는 텍스트를 이어 붙입니다. `player.Position + vec(0, 2, 0)`은 플레이어의 2미터 위입니다.

`score > 10 ? "many" : "few"`는 둘 중 하나를 고릅니다. `attacker.Nickname ?? "nobody"`는 첫 번째가 비어 있으면 두 번째를 씁니다.

## 값이 들어간 텍스트

텍스트 입력란에는 중괄호로 값을 넣습니다.

```
{player.Nickname} has {money} coins. Round time: {roundTime:mm:ss}
```

콜론 뒤에는 표시 형식을 씁니다. `{hp:0}`은 소수점 없이, `{speed:0.0}`은 소수점 한 자리로, `{seconds:m:ss}`는 시계 형식으로 보여 줍니다. 진짜 중괄호를 쓰려면 `{{`라고 적습니다. `<color=red>`, `<size=30>` 같은 게임 태그는 평소처럼 동작합니다.

## 함수

**▾** 버튼에서 모든 함수를 설명과 함께 볼 수 있습니다. 가장 많이 쓰는 것은 다음과 같습니다.

| 함수 | 주는 값 |
|---|---|
| `random(1, 6)` | 1부터 6까지의 정수. 소수를 넣으면 소수가 나옵니다. |
| `chance(25)` | 네 번 중 한 번 '예'. |
| `distance(player, this)` | 두 대상 사이의 거리(미터). |
| `count(scps)` | 목록에 몇 개 있는지. |
| `pick(alive)` | 그중 무작위 하나. |
| `where(alive, x => x.Health < 50)` | 조건에 맞는 것만. `x`는 그중 하나를 가리킵니다. |
| `best(everyone, x => money[x])` | 가장 많이 가진 것. `least`는 가장 적게 가진 것을 줍니다. |
| `without(everyone, [player])` | 일부를 뺀 목록. |
| `map(alive, x => x.Nickname)` | 각 항목에서 하나씩 가져옵니다. |
| `join(names, ", ")` | 목록을 텍스트 하나로 만듭니다. |
| `clamp(value, 0, 100)` | 숫자를 두 한계 사이로 유지합니다. |
| `clock(75)` | `1:15` |
| `bar(hp, 100, 10)` | HUD용 `███░░░░░░░`. |
| `hue(roundTime * 40)` | 무지개색을 따라 바뀌는 색. |

## 실수했을 때

스튜디오는 입력하는 동안 검사합니다. 빨간 줄이 무엇이 잘못됐는지 알려 주고, 가능하면 올바른 철자를 버튼으로 제안합니다. 실수가 있는 이벤트는 서버에서 꺼진 채로 남습니다. 나머지 이벤트는 모두 계속 실행됩니다.
