# ZAMERT 使用手册

版本 3.0.0。写给地图制作者和服主。

**从这里开始：** [安装](install.md) · [快速上手：你的第一个模组](quickstart.md) · [图解指南](wiki.md)

**ZAMERT Nextgen**（搭积木，不写代码）：[模组](mods.md) · [范例](cookbook.md) · [工作室](studio.md) · [值](values.md) · [定义](definitions.md) · [扩展包](packages.md) · [全部积木](blocks.md) · [命令与配置](commands.md) · [开发者](developers.md)

**经典组件：** [Unity](unity.md) · [Lua](lua.md) · [组件](components.md) · [门和预制体](doors.md) · [服务器配置](server.md)

[Türkçe](../tr/index.md) · [English](../en/index.md) · [Русский](../ru/index.md) · [中文](index.md) · [한국어](../ko/index.md)

有了 ZAMERT，不写插件也能改变游戏。你在 Unity 里摆放积木，告诉游戏*发生这件事时，就做那件事*：既可以放在 ProjectMER 蓝图（schematic）的物体上，也可以作用于整个服务器。自定义物品和角色、指令、菜单、HUD 文字、区域、会自己寻路的角色、大厅和游戏模式，全都是这样做出来的。

做好的创意可以做成[模组](mods.md)分享出去：只有一个文件，服主把它丢进一个文件夹就行。模组的地图会自动出现，逻辑会自动运行。

![编译路径](../assets/pipeline.svg)

## 用积木还是用经典方式？

先从 **[工作室](studio.md)** 开始：*当玩家使用它时 > 开门、显示提示*。经典组件和 Lua 能做的事它都能做，而且能做的多得多。经典组件和 Lua 照常运行，和以前完全一样，旧地图不需要任何改动。

用经典方式写逻辑有两种办法：

- **Lua Module**，放在空物体或网格上。就是真正的 Lua：`if`、`for`、`while`、`api.wait`。
- **Function Executor**，放在蓝图的根物体上。它是一串节点（`If`、`While`、`Wait`、`SendMessage` 等），保存为 `{Name}-Functions.json`。旧地图用的就是它，现在仍然能运行。

Interactable Object、Health Object 和其他原有组件，编译出的文件和以前一样。
