# 模组

[手册](index.md) · [快速上手](quickstart.md) · [模组](mods.md) · [范例](cookbook.md) · [工作室](studio.md) · [命令与配置](commands.md)

**模组**就是把一张地图和它的逻辑装进一个文件。服主把它丢进文件夹就能用：里面的建筑每回合自动出现在地图上，脚本自动运行。不用靠管理员命令摆东西，不用装插件，不用写代码。

模组能做成什么样，举几个例子：

- **地表花园**，玩家可以在里面恢复生命值；
- **机器人**，在设施里走来走去，谁对着它按 **E**，它就打招呼并跟着走；
- **新武器**，比如一把能给人治疗的手枪，或者一枚会带来惊喜的硬币；
- **大厅房间**，用你自己的场地替换“等待玩家”画面。

这四个例子都随 ZAMERT 附带，放在 `Examples/Mods` 里。[范例](cookbook.md)讲解了每一个是怎么做出来的。

## 安装模组

1. 把 `.zmod` 文件复制到服务器上的 `LabAPI/configs/ZAMERT/Mods/`。里面带 `mod.json` 的文件夹也可以。
2. 这就完成了。正在运行的服务器几秒钟内就会发现它。它的地图和建筑会在每回合开始时出现。

删掉文件就是卸载模组：它带来的蓝图（schematic）、地图和声音会一起清走。替换文件就是更新。

你自己做的或改过的文件，ZAMERT 绝不会覆盖或删除。如果模组带来的蓝图和你的某个蓝图同名，会保留你的那个，模组也会给出提示。

### 命令

| 命令 | 作用 |
|---|---|
| `zamert mods` | 列出所有模组、它们是否在运行，以及存在的问题。 |
| `zamert mod info <id>` | 查看模组里有什么、被允许做什么。 |
| `zamert mod disable <id>` | 关闭模组并移除它的文件。这个选择会被记住。 |
| `zamert mod enable <id>` | 重新开启。 |
| `zamert mod reload <id>` | 重新从它的文件读取。 |

### 模组能做什么

积木能做的事，模组都能做：给物品、移动玩家、显示文字、发送 CASSIE 播报。有三件事比较特殊，可以在[配置](commands.md#配置)里关掉：执行服务器命令、踢出或封禁玩家、发送网络请求。`zamert mod info` 会列出模组用到了其中哪几项。只安装你信任的人做的模组。

`.zmod` 文件其实就是一个 zip 压缩包。只会读取其中组成模组的那几个文件夹（`packages`、`schematics`、`maps`、`audio`），其他内容一律忽略，里面的任何东西也无法写到这些位置之外。

## 在 Unity 里制作模组

你的 ProjectMER 地图工程里需要装有 ZAMERT 的工具（见[安装](install.md#unity-工具)）。

1. 做好模组的场景：你的蓝图，需要的话再加上作用于整个服务器的扩展包。
2. 添加 **GameObject > ZAMERT Nextgen > Mod**。填好它的名称、id、版本和说明。
3. 指定建筑出现在哪里（见下文）。
4. 按 **F7**。

F7 会把所有内容打包成一个 `.zmod` 文件，保存到导出文件夹的 `ZAMERT-Mods/` 里，并复制到你的服务器，服务器立即加载。要分享的就是这个文件。

### 建筑出现在哪里

有三种办法，哪种合适就用哪种。

**1. 房间参考物（最简单）。** 直接照着游戏房间的实际形状搭建。

1. 在服务器上输入一次 `zamert guide all`。它会写出所有房间的形状。
2. 在 Unity 里选择 **ZAMERT Nextgen > Add a room guide…**（添加房间参考物），挑一个房间，例如代表地表的 `Outside`。
3. 在它上面搭你的蓝图，并在 Hierarchy 窗口里**把蓝图物体放到参考物下面**。

每一回合，蓝图都会出现在那个房间里，位置和你在 Unity 里摆的一模一样。参考物本身永远不会被导出。

**2. 用数字指定。** 在模组组件的**在房间中**下添加一条：蓝图、房间、房间内的位置。进游戏站到那个地方，输入 `zamert where`，就能看到房间名和数字。

**3. ProjectMER 地图。** 像平常一样在游戏里用 ProjectMER 做一张地图，把它的名字填到**每回合加载的 ProjectMER 地图**下面。地图文件会从你的服务器上取来，打包进模组。

每一条都可以设一个**出现概率**：让建筑只在部分回合出现。

> 只有在游戏能判断位置的地方，玩家才能站立和走动。如果要搭在设施上方很高的地方，请像大厅范例那样，在蓝图里加一个 ProjectMER 的 **Waypoint**（路径点）部件。

### 声音

把 `.ogg` 文件拖进模组组件的**声音**。它们会随模组一起装到服务器上，积木用去掉 `.ogg` 的文件名来播放。

## 模组文件里有什么

```
lobby.zmod
├─ mod.json
├─ schematics/ZamertLobby/ZamertLobby.json            (ProjectMER's compiled schematic)
├─ schematics/ZamertLobby/ZamertLobby-Nextgen.json    (its logic)
├─ packages/robot.json                                (server-wide logic)
├─ maps/mymap.yml                                     (ProjectMER maps)
└─ audio/beep.ogg
```

`mod.json`:

```json
{
  "Format": 1,
  "Id": "lobby",
  "Name": "Lobby Room",
  "Version": "1.0.0",
  "Author": "you",
  "Description": "A waiting room with a countdown.",
  "Spawns": [
    { "Schematic": "ZamertLobby", "Room": "Outside", "Position": { "X": 0, "Y": 100, "Z": 0 }, "Chance": 100 }
  ],
  "Maps": [ { "Name": "mymap", "Chance": 50 } ]
}
```

| 字段 | 含义 |
|---|---|
| `Id` | 模组在服务器上的名字。只能用字母、数字、`-` 和 `_`。分享出去之后不要再改。 |
| `Name`, `Version`, `Author`, `Description` | 服主看到的信息。 |
| `Spawns` | 每回合放进房间的蓝图：`Room`，相对于房间计算的 `Position` 和 `Rotation`，以及可选的 `Scale` 和 `Chance`。 |
| `Maps` | 每回合加载的 ProjectMER 地图，带一个 `Chance`。 |

## 出问题时

- `zamert mods` 会列出每个模组以及它出了什么问题。
- `zamert errors` 显示正在运行的脚本最近遇到的问题，并指出出在哪个积木。
- 读不了的模组会连同原因一起列出来；服务器照常运行其他模组。
