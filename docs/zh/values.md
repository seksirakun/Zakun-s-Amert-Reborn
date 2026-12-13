# 值与公式

[手册](index.md) · [工作室](studio.md) · [值](values.md) · [定义](definitions.md) · [扩展包](packages.md) · [全部积木](blocks.md) · [开发者](developers.md)

大多数字段根本不用打字：数字框、列表、颜色、场景里的物体。当某个值要在服务器运行时才能算出来，就按字段末尾的小按钮，选择 **公式**。**▾** 按钮会列出能填在这个位置的所有东西，所以你不用记名字。

大小写没有区别。文字要放在引号里：`"hello"`。

## 值从哪里来

| 写法 | 含义 |
|---|---|
| `player` | 这个事件涉及的玩家，或者*对每个玩家*积木正在处理的那个玩家。 |
| `attacker`, `damage`, `item`, `door`, … | 事件给你的东西。事件卡片在 *提供给你* 后面列出了它们。 |
| `this` | 脚本所在的物体。扩展包里没有，因为扩展包没有物体。 |
| `score` | 本脚本、本项目或服务器的一个变量。 |
| `money[player]` | 按玩家分别保存的变量。只写 `money` 就是 `player` 的值。 |
| `everyone`, `alive`, `scps`, `roundTime` | 现成的值。 |
| `ClassD`, `Medkit`, `Lcz914` | 游戏里某个列表中的值。当那个位置看不出指的是哪个列表时，写成 `RoleTypeId.ClassD`。 |
| `Round.IsStarted`, `Server.PlayerCount` | LabAPI 里全局只有一份的东西。 |

用点号可以取出某个东西身上的内容：`player.Nickname`、`player.Room.Name`、`player.CurrentItem.Type`。LabAPI 里所有公开的内容都能这样读取，*设置数值*可以修改一切允许修改的内容，例如 `player.Health` 或 `door.IsLocked`。

有些值只有特定种类的东西才有。`player.CurrentItem.Levels` 对钥匙卡有效，对其他东西什么也得不到。

缺了东西也不会出错。没人攻击时 `attacker.Nickname` 是空的；需要玩家的积木在没有玩家时什么都不做。

## 比较

| 写法 | 含义 |
|---|---|
| `player.Role == ClassD` | 是 |
| `player.Role != ClassD` | 不是 |
| `score > 3`, `>=`, `<`, `<=` | 大于、至少、小于、最多 |
| `player.Role in [ClassD, Scientist]` | 是其中之一 |
| `player.Role not in [ClassD, Scientist]` | 哪个都不是 |
| `names contains "Steve"` | 列表里有它，或者文字里包含它 |
| `a and b`, `a or b`, `not a` | 两个都成立、至少一个成立、取反。`ve`、`veya`、`değil` 也可以用。 |

## 计算

支持 `+ - * / % ^` 和括号。`"Score: " + score` 用来拼接文字。`player.Position + vec(0, 2, 0)` 是玩家上方两米处。

`score > 10 ? "many" : "few"` 二选一。`attacker.Nickname ?? "nobody"` 在第一个为空时用第二个。

## 带值的文字

文字字段里可以用花括号插入值：

```
{player.Nickname} has {money} coins. Round time: {roundTime:mm:ss}
```

冒号后面是格式：`{hp:0}` 不带小数，`{speed:0.0}` 保留一位小数，`{seconds:m:ss}` 显示成时钟样式。想显示真正的花括号就写 `{{`。`<color=red>`、`<size=30>` 之类的游戏标签照常可用。

## 函数

**▾** 按钮会显示所有函数并附带说明。最常用的几个：

| 函数 | 结果 |
|---|---|
| `random(1, 6)` | 1 到 6 之间的一个整数。填小数就得到小数。 |
| `chance(25)` | 四次里有一次为“是”。 |
| `distance(player, this)` | 两个东西相距多少米。 |
| `count(scps)` | 列表里有几个。 |
| `pick(alive)` | 从中随机挑一个。 |
| `where(alive, x => x.Health < 50)` | 只留下符合条件的。`x` 代表其中的某一个。 |
| `best(everyone, x => money[x])` | 数值最大的那个。`least` 给出最小的那个。 |
| `without(everyone, [player])` | 去掉一部分之后的列表。 |
| `map(alive, x => x.Nickname)` | 从每一个里面各取一样东西。 |
| `join(names, ", ")` | 把一个列表拼成一段文字。 |
| `clamp(value, 0, 100)` | 把数字限制在两个界限之间。 |
| `clock(75)` | `1:15` |
| `bar(hp, 100, 10)` | `███░░░░░░░`，用在 HUD 上。 |
| `hue(roundTime * 40)` | 按彩虹色循环变化的颜色。 |

## 错误

工作室会在你输入的同时检查。红色的一行说明哪里错了，能猜出正确写法时还会给一个按钮帮你改。有错误的事件在服务器上保持关闭。其他事件照常运行。
