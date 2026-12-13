# ZAMERT wiki

Manual of ZAMERT 3. The pages are the same in five languages. Code samples are identical, so a script copied from one language runs as written.

| | |
|---|---|
| Türkçe | [Resimli anlatım](tr/wiki.md) · [Kılavuz](tr/index.md) · [Hızlı başlangıç](tr/quickstart.md) · [Modlar](tr/mods.md) · [Tarifler](tr/cookbook.md) · [Stüdyo](tr/studio.md) · [Komutlar](tr/commands.md) · [Klasik bileşenler](tr/components.md) |
| English | [Visual guide with pictures](en/wiki.md) · [Manual](en/index.md) · [Quickstart](en/quickstart.md) · [Mods](en/mods.md) · [Cookbook](en/cookbook.md) · [Studio](en/studio.md) · [Commands](en/commands.md) · [Classic components](en/components.md) |
| Русский | [Наглядное руководство с картинками](ru/wiki.md) · [Руководство](ru/index.md) · [Быстрый старт](ru/quickstart.md) · [Моды](ru/mods.md) · [Рецепты](ru/cookbook.md) · [Студия](ru/studio.md) · [Команды](ru/commands.md) · [Классические компоненты](ru/components.md) |
| 中文 | [图解指南](zh/wiki.md) · [手册](zh/index.md) · [快速上手](zh/quickstart.md) · [模组](zh/mods.md) · [范例](zh/cookbook.md) · [工作室](zh/studio.md) · [命令](zh/commands.md) · [经典组件](zh/components.md) |
| 한국어 | [그림으로 보는 안내서](ko/wiki.md) · [설명서](ko/index.md) · [빠른 시작](ko/quickstart.md) · [모드](ko/mods.md) · [예제](ko/cookbook.md) · [스튜디오](ko/studio.md) · [명령어](ko/commands.md) · [기존 컴포넌트](ko/components.md) |

![Compile path](assets/pipeline.svg)

MER writes `{Name}.json`. ZAMERT writes the siblings in that same folder: `{Name}-LuaModules.json`, `{Name}-MapDoors.json`, `{Name}-Objects.json`, and the rest. The server loads them when the schematic spawns.

![Folder layout](assets/folder.svg)

`object.name` is the hierarchy name of the Lua Module that was hit. `player` is who pressed the key. The key is the Server-Specific Settings row `ZAMERT - Interactable Object`, not the raw keyboard key.

![Which object on_interact runs on](assets/lua.svg)

Map Door stores the Unity enum (Entrance is 5). The server turns that into an EZ door. Old `MapDoors.json` files keep their numbers.

![Door values](assets/doors.svg)
