# 快速上手：你的第一个模组

[手册](index.md) · [快速上手](quickstart.md) · [模组](mods.md) · [范例](cookbook.md) · [工作室](studio.md)

大约十五分钟，你就能做出一个按钮：谁按下它就给谁回血。它摆在地表上，最后打包成一个模组。

你需要：一台装好 ProjectMER 和 ZAMERT 的 SCP:SL 专用服务器，以及装好 ZAMERT 工具的 ProjectMER 地图 Unity 工程（见[安装](install.md)）。

## 1. 拿到房间的形状

启动服务器，在服务器控制台里输入：

```text
zamert guide Outside
```

在 Unity 里选择 **ZAMERT Nextgen > Add a room guide…**（添加房间参考物），然后选中 `Outside.obj`。地表就会出现在你的场景里。

## 2. 搭点东西

1. 按 ProjectMER 的常规做法新建一个蓝图，命名为 `HealingButton`。在里面放一个红色小方块，当作按钮。下面再放一个大一点的方块当底座。
2. 在 Hierarchy 窗口里，把 `HealingButton` 拖**到房间参考物上**，让它成为参考物的子物体，然后把它移到地表上你想放的位置。

## 3. 告诉它要发生什么

1. 选中按钮方块。
2. 按 **F8** 打开工作室，然后点 **给“…”添加逻辑**。
3. 点 **+ 当发生某事时…** > **当玩家使用物体时**。
4. 在右侧的**积木**列表里添加**治疗玩家**。`player` 保持不变，数量设为 `25`。
5. 添加**显示提示**：`You feel better, {player.Nickname}!`（意思是“你感觉好多了”，你也可以直接写中文。）
6. 在事件下方打开 **+ 限制…**，把两次运行之间的间隔设为 10 秒，这样按钮就不会被人狂按。

如果一切正常，工作室底部会显示 **就绪**。

## 4. 做成模组

**GameObject > ZAMERT Nextgen > Mod**（模组）。把它命名为 `Healing Button`，它的 id 会变成 `healing-button`。

## 5. 按 F7

模组文件会被写出、发送到你的服务器，并立即加载。开一局，走到按钮前按 **E**。

文件就在导出文件夹里的 `ZAMERT-Mods/healing-button.zmod`。把它交给任何一位服主：他们把它丢进 `LabAPI/configs/ZAMERT/Mods/`，就也有了你的按钮。

## 接下来

- 换事件、换积木、改数值：这些都在[工作室](studio.md)里完成。
- 读一读[模组](mods.md)是怎么运作的，再拆解[范例](cookbook.md)里的例子。
