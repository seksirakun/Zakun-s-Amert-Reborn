# 扩展包与服务器

[手册](index.md) · [工作室](studio.md) · [值](values.md) · [定义](definitions.md) · [扩展包](packages.md) · [全部积木](blocks.md) · [开发者](developers.md)

逻辑放在两种地方中的一种。

| | 蓝图逻辑 | 扩展包 |
|---|---|---|
| 放在哪 | 蓝图的物体上 | 带 **Package (server-wide)** 组件的空物体上 |
| 何时运行 | 蓝图在地图里的时候，地图里有几份就各运行一份 | 一直运行，从服务器启动起 |
| 文件 | `{Name}-Nextgen.json`，在 `{Name}.json` 旁边 | `LabAPI/configs/ZAMERT/Packages/{Name}.json` |
| 适合 | 门、按钮、陷阱、竞技场 | 经济系统、指令、自定义角色、游戏模式、欢迎消息 |

两者的做法完全一样。扩展包能做的，就是以前要写插件才能做的事。

## 分享扩展包

如果它需要地图、声音或蓝图，就改为分享[模组](mods.md)。单独一个扩展包只是一个 JSON 文件。把它放进另一台服务器的 `Packages` 文件夹就能运行。`ZAMERT Nextgen > Open a project file…` 可以把这个文件还原成 Unity 里的物体。

扩展包能做的事很多，所以只安装你信任的人做的扩展包，或者关掉它绝对不能做的事：

```yaml
nextgen:
  # Lets scripts run server commands. Turn it off if you install packages you do not trust.
  allow_server_commands: true
  # Lets scripts kick, ban and mute players.
  allow_moderation: true
  # Lets scripts send web requests, for example to a Discord webhook.
  allow_web_requests: false
```

## 服务器上的文件夹

全部位于 `LabAPI/configs/ZAMERT/` 下面。

| 文件夹 | 里面是什么 |
|---|---|
| `Packages/` | 每个扩展包一个文件。 |
| `Settings/` | 每个带设置的项目一个文件。改个值、保存，就好了。 |
| `Data/` | 保存的变量。`{Project}.json`，全服共享的变量则在 `_server.json`。文件的上一个版本以 `.bak` 的形式留在旁边。 |
| `zamert-catalog.json` | 这台服务器认识的全部积木、事件和值。Unity 工具会读取它。 |

## 不重启就生效

扩展包、设置文件或蓝图逻辑有变化时，服务器会发现并重新加载。只有那一个项目会从头开始；没有保存的变量会重置。Unity 里的 F7 靠的正是这一点：一导出，正在运行的服务器一秒后就用上了新逻辑。

蓝图里的**物体**则不一样。ProjectMER 是在生成蓝图时读取它们的，所以新物体要到下次生成蓝图时才出现。

## 保存的变量

给变量勾上 **保存**，它就能跨回合、跨重启保留下来。再配合 **每个玩家**，每个玩家都有自己的值，按用户 id 保存。数字、文字、是/否、位置、颜色、游戏里的值，以及它们组成的列表都能保存。

| 范围 | 谁共享 |
|---|---|
| 本脚本 | 谁都不共享。蓝图的每一份各有各的。 |
| 整个蓝图 / 整个扩展包 | 这个蓝图或扩展包里的所有脚本 |
| 整个服务器 | 所有用这一范围、并且有同名变量的项目 |

## 出问题时

服务器控制台会用工作室里的说法告诉你问题出在哪：扩展包、脚本、事件、积木编号。同一个问题只写一次，不会每秒刷屏。

```
[ZAMERT] Shop › Buy › When the command buy is used › block 3 (Give an item): There is no item called 'Medkitt'. Did you mean Medkit?
```
