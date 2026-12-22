# Установка

[Руководство](index.md) · [Unity](unity.md) · [Lua](lua.md) · [Компоненты](components.md) · [Двери и префабы](doors.md) · [Сервер](server.md)

## Что уже должно стоять

- Выделенный сервер SCP: Secret Laboratory
- SCP:SL 15.0 (публичная бета) с LabAPI 2.0
- [MapEditorReborn](https://github.com/Michal78900/MapEditorReborn/releases) (MER) 2026.12.20.1 или новее, отдельным плагином. Он заменил ProjectMER; для SCP:SL 14.2.9 берите ZAMERT 3.0.0

Приоритет загрузки ZAMERT - `Lowest`, поэтому он цепляется после MER.

Loop Speaker, звуки взаимодействия и `AudioModules` требуют на сервере AudioPlayerApi, NVorbis и SharpCompress. Без них эти компоненты пишут ошибку в лог, а остальной плагин всё равно загружается.

## Сборка

Из этого репозитория:

```text
dotnet build ZAMERT\ZAMERT.csproj -c Release
```

Результат: `ZAMERT\bin\Release\`. ZAMERT 3 ставится прямо на замену старой версии: DLL называется так же, а карты, сделанные для 2.1.0, загружаются без изменений.

| Файл | Куда |
|---|---|
| `ZAMERT.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\plugins\global\` |
| Все DLL из папки `dependencies` в zip-архиве релиза: `0Harmony.dll`, `MoonSharp.Interpreter.dll`, `Newtonsoft.Json.dll`, `AudioPlayerApi.dll`, `NVorbis.dll`, `SharpCompress.dll`, `System.ValueTuple.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\dependencies\global\` |

Папка порта (`plugins\7777\`) тоже подходит, если сервер разложен так. Одной копии достаточно.

`ZAMERT\libs\MER.dll` оставьте на месте. Это только ссылка для компиляции. На сервере работает тот плагин MER, который вы поставили сами.

## Первый запуск

Запустите сервер один раз. LabAPI запишет `LabAPI\configs\ZAMERT\ZAMERT.yml` (точное имя файла зависит от вашей версии LabAPI; это конфиг плагина `ZAMERT`).

Папка звуков создаётся, если её нет:

`%AppData%\SCP Secret Laboratory\LabAPI\audio\`

Клипы кладите туда. `AudioName` у Loop Speaker - имя файла в этой папке.

## Язык

ZAMERT пишет сообщения на английском. Чтобы получить турецкий, русский, китайский или корейский, задайте `language` в разделе `nextgen` конфига: `tr`, `ru`, `zh` или `ko`. У инструментов Unity свой выбор языка - на панели инструментов студии.

## Проверка загрузки

Remote Admin или консоль сервера:

```text
zamert
```

В ответе - версия, работающие пакеты и схематики с логикой, а после того как в раунде появились схематики, ещё и число живых объектов ZAMERT. Все команды перечислены на странице [Команды и настройки](commands.md).

```text
zamert prefabs
zamert prefabs door
```

Пишет `ZAMERT-prefabs.txt` рядом с `ZAMERT.dll` и печатает первые имена. Это допустимые `PrefabName` и аргументы `api.spawn_prefab` для этой сборки сервера. Обновления игры меняют имена. Берите файл с того сервера, на котором вы на самом деле играете.

```text
zamert audio
```

Сбрасывает кэш клипов. Следующее воспроизведение читает файлы заново.

## Инструменты Unity

В DLL сервера редакторских скриптов нет. Скопируйте папку `Tools` из репозитория (вместе с `Nextgen`) в проект карты:

```text
YourMapProject\Assets\ZAMERT\
```

Нужен Unity 2021.3.17f1. Когда скрипты скомпилируются, в строке меню появятся `SchematicManager` и `ZAMERT Nextgen`. Если меню нет, то скрипты лежат не в `Assets` либо в Console есть ошибки компиляции из-за другой версии редактора.

Откройте **ZAMERT Nextgen > Settings** и проверьте, что папка сервера - это папка `LabAPI/configs` вашего сервера: F7 отправляет вашу работу туда.

Дальше - [Быстрый старт](quickstart.md). Для классических компонентов порядок компиляции описан на странице [Unity](unity.md): сначала MER должен выгрузить схематик, и только потом ZAMERT сможет записать свой JSON.
