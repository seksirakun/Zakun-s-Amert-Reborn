# 命令与配置

[手册](index.md) · [模组](mods.md) · [命令与配置](commands.md) · [扩展包](packages.md) · [经典配置](server.md)

## `zamert` 命令

`zamert`（简写 `zm`）可以在 Remote Admin 和服务器控制台里使用。凡是会改动东西的操作，都需要权限 `zamert.<sub-command>` 或 `zamert.*`；控制台则什么都能做。

| 命令 | 作用 |
|---|---|
| `zamert` 或 `zamert status` | 版本、扩展包、带逻辑的蓝图和正在运行的脚本。 |
| `zamert help` | 列出所有子命令。 |
| `zamert mods` | 列出[模组](mods.md)。 |
| `zamert mod info\|enable\|disable\|reload <id>` | 针对单个模组的操作。 |
| `zamert packages` | 列出扩展包以及它们是否在运行。 |
| `zamert reload [name]` | 重新加载某个扩展包或蓝图逻辑，或者全部重新加载。 |
| `zamert errors [clear]` | 最近出现的问题，以及出在哪个积木。 |
| `zamert trace on\|off` | 把执行过的每个积木写到控制台。用完记得关掉。 |
| `zamert vars [project]` | 变量的当前值。 |
| `zamert signal <name> [player]` | 发送一个信号，和积木**发送信号**一样。 |
| `zamert give <player> <item>` | 给予物品或自定义物品。 |
| `zamert role <player> <role>` | 把玩家变成某个角色或自定义角色。 |
| `zamert items`, `zamert roles` | 列出自定义物品和角色。 |
| `zamert where` | 你所在的房间和你在房间里的位置，用来在模组里摆放东西。 |
| `zamert guide [room\|all]` | 写出房间形状，供 Unity 里的[房间参考物](mods.md#建筑出现在哪里)使用。 |
| `zamert data delete <project> [user]` | 删除保存的变量。 |
| `zamert catalog` | 告诉你给 Unity 用的积木列表在哪里。 |
| `zamert prefabs [filter]` | 游戏网络预制体的名称。 |
| `zamert audio` | 清掉已加载的声音，让改过的文件重新读取。 |

## 配置

ZAMERT 配置文件里的 `nextgen` 部分：

| 键 | 默认 | 含义 |
|---|---|---|
| `enabled` | `true` | 开启或关闭 ZAMERT Nextgen。无论开关，经典组件都照常工作。 |
| `language` | `en` | 消息使用的语言：`en`、`tr`、`ru`、`zh`、`ko`，或 `auto`（跟随电脑）。 |
| `hot_reload` | `true` | 扩展包、蓝图逻辑和模组的文件有变化时重新加载。 |
| `mods_enabled` | `true` | 从 `configs/ZAMERT/Mods` 加载模组。 |
| `disabled_mods` | | 保持关闭的模组 id。 |
| `disabled_packages` | | 保持关闭的扩展包。 |
| `allow_server_commands` | `true` | 允许脚本执行服务器命令。 |
| `allow_moderation` | `true` | 允许脚本踢出、封禁和禁言玩家。 |
| `allow_web_requests` | `false` | 允许脚本发送网络请求，例如发到 Discord。 |
| `max_blocks_per_frame` | `2000` | 脚本执行的积木超过这个数时，会先让出这一帧，这样服务器永远不会卡死。 |
| `hud_refresh_seconds` | `0.5` | HUD 文字多久重绘一次。 |
| `show_details` | `false` | 在错误信息里附上技术细节，用于反馈 bug。 |

## 文件夹

全部位于 `LabAPI/configs/ZAMERT/` 下面。

| 文件夹 | 里面是什么 |
|---|---|
| `Mods/` | 已安装的模组：`.zmod` 文件或文件夹。 |
| `Packages/` | 作用于整个服务器的逻辑，每个一个文件。 |
| `Settings/` | 各项目的设置，供服主修改。 |
| `Data/` | 保存的变量。 |
| `ModData/` | 模组安装的内容；由 ZAMERT 管理。 |
| `Guides/` | `zamert guide` 写出的房间形状。 |
| `zamert-catalog.json` | 这台服务器认识的全部积木。Unity 工具会读取它。 |
