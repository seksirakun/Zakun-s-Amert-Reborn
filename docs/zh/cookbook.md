# 范例

[手册](index.md) · [快速上手](quickstart.md) · [模组](mods.md) · [范例](cookbook.md) · [全部积木](blocks.md)

ZAMERT 的 `Examples/Mods` 里的模组都是完整可用的：把其中一个文件夹复制到 `LabAPI/configs/ZAMERT/Mods/`，它就能运行。它们的文件可以在 Unity 里用 **ZAMERT Nextgen > Open a project file…**（打开项目文件）打开。本页讲解它们是怎么运作的，另外再附几个做法。

## 大厅房间

`Examples/Mods/Lobby`：玩家在地表上空很高处一个专属的房间里等待回合开始。

- 模组把蓝图 `ZamertLobby` 放进房间 `Outside`，位置在上方 100 米处。蓝图里有一个 **Waypoint**，这样里面的玩家才能正确显示。
- 它出现时：**显示或隐藏等待画面**把游戏自带的画面隐藏掉，**把玩家带进我的大厅**把所有人以教学角色（Tutorial）带到点位 `spawn`。他们不会受到伤害。
- **玩家加入了服务器** > 等待 0.5 秒 > 把 `player` 也带进来。
- **每隔几秒**（1 秒，回合开始前也执行）> 如果 `inLobby`：当 `lobbyTime < 0` 时，向 `lobbyGuests` 显示“Waiting for players… {playerCount} connected”（等待玩家中，已连接 N 人），否则显示“The round starts in {lobbyTime} seconds”（回合将在 N 秒后开始）。

回合开始时什么都不用做：玩家会自动交还给游戏，和其他人一样分到角色。

## 友好的机器人

`Examples/Mods/Robot`：一个机器人在轻收容区里走来走去。对着它按 **E**：它会跟你打招呼并跟着你走。再按一次 **E**，它就回去继续闲逛。

- 一个扩展包，里面有一个 NPC：角色为教学角色（Tutorial），大小 0.9，启用了**自己四处游荡**，3 米内可以使用，最初站在以房间 `LczClassDSpawn` 为基准的一个点上。
- 一个变量 `friend`（类型是玩家），记住它正在跟着谁。
- **有人与 NPC 对话时** > 如果 `friend == player`：把 `friend` 设为 `nothing`，执行**让 NPC 停下**和**让 NPC 四处闲逛**，然后说再见。否则：把 `friend` 设为 `player`，执行**让 NPC 跟随玩家**，然后打招呼。

机器人会自己绕过墙壁、上楼梯，并穿过不需要钥匙卡的门。

## 地表花园

`Examples/Mods/SurfaceGarden`：九尾狐出生点附近一座带喷泉的花园。待在里面就能回血。

- 一个覆盖整个平台的区域。
- **当玩家进入区域时** > 显示提示。
- **当玩家在区域内时**，每秒一次 > 如果 `player.Health < player.MaxHealth` > 治疗 2 点。

## 军火库

`Examples/Mods/Arsenal`：两件自定义物品。

- **Healing Pistol**（治疗手枪），用 COM-18 改造，启用了**仅由积木决定**：开枪时什么都不会射出去，所以对队友也有效。**武器射击后** > 如果 `target != nothing` > 给目标治疗 25 点，并告知双方。
- **Lucky Coin**（幸运硬币），可用 3 次。**使用了物品** > **随机挑一个**：一个急救包、一段时间的加速、轻收容区里的一个随机房间，或者一次闪光。
- **回合已开始** > 给每个 D 级人员一枚硬币，再给一名科学家（`scientists.Random`）那把手枪。

## Scrap Shift

`Examples/Mods/ScrapShift`：一个小型合作游戏。队员在地表上空的飞船上等待，下到轻收容区收集废品，并在飞船离开前卖掉。下面还有别的东西在游荡。回合开始后，在 Remote Admin 或服务器控制台输入 `shift start`；`shift stop` 结束游戏。玩家输入 `.scrap` 查看配额和时间。

一天的流程：

1. 在红色拉杆上按住 **E**。队员被送到设施里的信标处，计时开始。
2. 捡起废品，在信标上按住 **E** 返回飞船。
3. 手里拿着一件废品，使用出售口。
4. 卖够配额后，再拉一次拉杆，或等时间结束。下一天要求更多。时间结束时配额不够，全员被解雇。飞船离开时还在下面的人会被留下。

实现方式：

| 部分 | 看哪里 |
|---|---|
| 规则 | `packages/scrapshift.json`：函数 `StartShift`、`StartDay`、`EndDay` 和 `GameOver` |
| 游戏状态 | 服务器变量 `shiftState`（`off`、`starting`、`ship`、`departing`、`day`、`ending`）、`shiftDay`、`shiftQuota`、`shiftSold`、`shiftTime` |
| 飞船和信标 | 由 `mod.json` 放置的两个 schematic。它们的脚本只用 **发送信号** 报告玩家做了什么，由包来决定结果 |
| 废品 | 四种价格不同的自定义物品，以及函数 `TakeScrap` |
| 废品放在哪里 | 包里的 **点**（`scrap1` 起），每个点以某个房间为基准。可在 Studio 里移动或新增。新增点之后请把变量 `spotCount` 调大 |
| The Hollow | **创建 NPC**，以及脚本 `The Hollow`，每秒两次在追逐和游荡之间选择 |
| 玩家看到的内容 | 飞船屏幕上的 **修改物体的文字**、两个 **HUD 文字**，以及记录服务器最好成绩的 **保存** 变量 `bestDay` |

这些数值是包的设置：`DayLength`、`QuotaPerPlayer`、`QuotaGrowth`、`ScrapRichness`、`HollowDamage` 和 `ChaseRange`。在服务器写到 `LabAPI/configs/ZAMERT/Settings/` 的文件里修改。

一个班次进行时，增援波次、回合结束和消毒都会暂停，处于 Overwatch 的玩家不会被拉入。任何有 Remote Admin 权限的人都能开始；如需限制，请在 Studio 里给 `shift` 命令设置权限。

## 更多做法

### 带密码的门

两个按钮和一扇门。第一个按钮把自己的数字接到文字变量 `entered` 后面，第二个按钮也一样。第三个按钮检查 `entered == "12"`：是就**开门**并清空变量；否则提示“密码错误”。

### 时不时停一次电

一个扩展包：**每隔几秒**（300）> **让 CASSIE 播报** "warning . light system failure" > 等待 4 秒 > 对 `allRooms` **关灯** 15 秒。

### 击杀赚钱

一个扩展包，里面有一个变量 `money`，设为 **每个玩家** 和 **保存**。**玩家已死亡** > `money[attacker]` 加 10 > 提示。一段所有人都能看到的 **HUD文字**“金钱：{money}”。一个指令 `.shop`，带一个列出可购买物品的菜单。

这里用到的每个积木都能在[全部积木](blocks.md)里查到，工作室的**模板**按钮里还有更多现成项目。
