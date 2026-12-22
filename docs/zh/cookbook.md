# 范例

[手册](index.md) · [快速上手](quickstart.md) · [模组](mods.md) · [范例](cookbook.md) · [全部积木](blocks.md)

ZAMERT 的 `Examples/Mods` 里的模组都是完整可用的：把其中一个文件夹复制到 `LabAPI/configs/ZAMERT/Mods/`，它就能运行。它们的文件可以在 Unity 里用 **ZAMERT Nextgen > Open a project file…**（打开项目文件）打开。本页讲解它们是怎么运作的，另外再附几个做法。

## 大厅房间

`Examples/Mods/Lobby`：玩家在地表上空很高处一个专属的房间里等待回合开始。

- 模组把蓝图 `ZamertLobby` 放进房间 `SzExterior`，位置在上方 100 米处。蓝图里有一个 **Waypoint**，这样里面的玩家才能正确显示。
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

## Freeze!

`Examples/Mods/Freeze`：在地表高空的跑道上逃命。终点站着一个巨大的看守。它背对你时就跑；它一转身，谁动谁就爆炸。回合开始后，在 Remote Admin 或服务器控制台输入 `freeze start`；`freeze stop` 结束游戏。一个人也能玩。

| 部分 | 看哪里 |
|---|---|
| 游戏本身 | `packages/freeze.json`：函数 `Start`、`Run`、`Results` 和 `Stop` |
| 谁动了 | 脚本 `Watch`：红灯时每秒十次，把每个跑者的位置与看守看过来那一刻的位置做比较 |
| 场地 | 一个 schematic。它的脚本创建看守（**创建 NPC**、**改变大小**），用 **让 NPC 看向某处** 让它转身，并给灯光上色 |
| 终点线 | schematic 的一个 **区域**，向包发送信号 |
| 纪录 | **保存** 变量 `best` |

`GreenMin`、`GreenMax`、`Reaction` 和 `TimeLimit` 是 `LabAPI/configs/ZAMERT/Settings/` 里的设置。

## Courier

`Examples/Mods/Courier`：普通回合中的一个支线任务。设施某处的电话响起。接听的人必须在自己屏幕上的进度条走空之前，把一个包裹送到同一区域的另一部电话，而所有人都能隔墙看到他。它不需要地图，也不需要指令。

| 部分 | 看哪里 |
|---|---|
| 来电 | 脚本 `Calls`：**让电话响铃**，给人类发一条通知，然后**等到…为止**，直到有人接听 |
| 任务 | 脚本 `Delivery`：**当电话响铃、接通或挂断时**开始任务，**当玩家即将使用电话时**在目的地结束任务 |
| 时间 | **让进度条随时间填充**，从 100 到 0。它的信号 `courier.late` 表示超时 |
| 追踪 | 隔墙可见的**给玩家加轮廓线** |
| 结束 | 对变量 `deliveries`（每个玩家分别保存）**显示排行榜** |

`firstCall`、`pause`、`answerTime` 和 `deliveryTime` 是 `LabAPI/configs/ZAMERT/Settings/` 里的设置。

## 更多做法

### 带密码的门

两个按钮和一扇门。第一个按钮把自己的数字接到文字变量 `entered` 后面，第二个按钮也一样。第三个按钮检查 `entered == "12"`：是就**开门**并清空变量；否则提示“密码错误”。

### 时不时停一次电

一个扩展包：**每隔几秒**（300）> **让 CASSIE 播报** "warning . light system failure" > 等待 4 秒 > 对 `allRooms` **关灯** 15 秒。

### 击杀赚钱

一个扩展包，里面有一个变量 `money`，设为 **每个玩家** 和 **保存**。**玩家已死亡** > `money[attacker]` 加 10 > 提示。一段所有人都能看到的 **HUD文字**“金钱：{money}”。一个指令 `.shop`，带一个列出可购买物品的菜单。

这里用到的每个积木都能在[全部积木](blocks.md)里查到，工作室的**模板**按钮里还有更多现成项目。
