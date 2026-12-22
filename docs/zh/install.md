# 安装

[手册](index.md) · [Unity](unity.md) · [Lua](lua.md) · [组件](components.md) · [门和预制体](doors.md) · [服务器](server.md)

## 先有这些

- SCP: Secret Laboratory 专用服务器
- SCP:SL 15.0（公开测试版）和 LabAPI 2.0
- [MapEditorReborn](https://github.com/Michal78900/MapEditorReborn/releases)（MER）2026.12.20.1 或更新，作为独立插件装好。它取代了 ProjectMER；SCP:SL 14.2.9 请用 ZAMERT 3.0.0

ZAMERT 的加载优先级是 `Lowest`，所以它在 MER 之后挂上。

Loop Speaker、交互音效和 `AudioModules` 需要服务器上有 AudioPlayerApi、NVorbis 和 SharpCompress。没有的话，这些组件会打错误日志，插件其余部分照常加载。

## 编译

在这个仓库目录：

```text
dotnet build ZAMERT\ZAMERT.csproj -c Release
```

输出在 `ZAMERT\bin\Release\`。ZAMERT 3 可以直接替换旧版：DLL 名字没变，为 2.1.0 做的地图不用改就能加载。

| 文件 | 放到 |
|---|---|
| `ZAMERT.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\plugins\global\` |
| 发布 zip 包 `dependencies` 文件夹里的所有 DLL：`0Harmony.dll`, `MoonSharp.Interpreter.dll`, `Newtonsoft.Json.dll`, `AudioPlayerApi.dll`, `NVorbis.dll`, `SharpCompress.dll`, `System.ValueTuple.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\dependencies\global\` |

服务器按端口拆目录时（`plugins\7777\`），放进那个目录也行。一份就够。

`ZAMERT\libs\MER.dll` 留在原地。它只是编译引用。正在跑的服务器用的是你自己装的 MER 插件。

## 第一次启动

先把服务器开一次。LabAPI 会写出 `LabAPI\configs\ZAMERT\ZAMERT.yml`（具体文件名跟 LabAPI 版本走；它就是插件 `ZAMERT` 的配置）。

音频目录不存在时会建出来：

`%AppData%\SCP Secret Laboratory\LabAPI\audio\`

音频文件放这里。Loop Speaker 的 `AudioName` 就是这个目录里的文件名。

## 语言

ZAMERT 默认用英语显示消息。把配置里 `nextgen` 部分的 `language` 设为 `tr`、`ru`、`zh` 或 `ko`，即可换成土耳其语、俄语、中文或韩语。Unity 工具有自己的语言选项，在工作室的工具栏里。

## 确认加载了

在 Remote Admin 或服务器控制台输入：

```text
zamert
```

回复里有版本、正在运行的带逻辑的扩展包和蓝图（schematic）；这一局里蓝图生成后，还会有当前活着的 ZAMERT 物体数量。全部命令见[命令与配置](commands.md)。

```text
zamert prefabs
zamert prefabs door
```

在 `ZAMERT.dll` 旁边写出 `ZAMERT-prefabs.txt`，并打印前面几个名字。这就是这一版服务端里合法的 `PrefabName` / `api.spawn_prefab` 名字。游戏更新会改名字。要从真正跑这张图的那台服务器上拿这个文件。

```text
zamert audio
```

清掉缓存的音频。下一次播放会重新读文件。

## Unity 工具

服务器 DLL 里没有编辑器脚本。把仓库里的 `Tools` 文件夹（包括 `Nextgen`）拷进地图工程：

```text
YourMapProject\Assets\ZAMERT\
```

用 Unity 2021.3.17f1。脚本编译完后，菜单栏会出现 `SchematicManager` 和 `ZAMERT Nextgen`。菜单没有，说明脚本不在 `Assets` 下，或者 Console 里有编辑器版本对不上造成的编译错误。

打开 **ZAMERT Nextgen > Settings**（设置），确认里面的服务器文件夹是你服务器的 `LabAPI/configs` 文件夹：F7 会把你做的东西发到那里。

下一步看[快速上手](quickstart.md)。如果用经典组件，编译顺序见 [Unity](unity.md)：MER 要先把蓝图导出，ZAMERT 才能写自己的 JSON。
