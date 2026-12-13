# Сервер

[Руководство](index.md) · [Установка](install.md) · [Unity](unity.md) · [Lua](lua.md) · [Компоненты](components.md) · [Двери и префабы](doors.md)

Конфиг классических компонентов. Он появляется при первом запуске. Настройки ZAMERT Nextgen и все команды описаны на странице [Команды и настройки](commands.md).

`zamert prefabs` записывает список имён сетевых префабов - из него и копируют имена. Файл переписывается при каждом запуске команды, с того сервера, который команду выполнил.

## Конфиг

| Ключ | По умолчанию | |
|---|---|---|
| `Debug` | false | Дополнительные логи. |
| `AudioFolderPath` | `LabAPI/audio` | Каталог клипов. Создаётся, если его нет. |
| `AudioMasterVolume` | 1 | Общий множитель сервера. 0 глушит звук ZAMERT. |
| `EnablePerClientAudioVolume` | true | Добавляет в Server-Specific Settings ползунок `ZAMERT - Audio Volume`. Только для разовых звуков. |
| `EnableIoToys` | false | Interactable, чья клавиша есть в `IoToysKeycodes`, появляются как игрушки. |
| `IoToysKeycodes` | 0, 101 | None и E. |
| `IoToysNoRoot` | false | Не делать игрушку на корневом interactable. |
| `IoToysDebug` | false | Видимый primitive там, где стоит toy-interactable. |
| `IoToysBothModes` | false | И игрушка, и клавиша в настройках. 200 мс, чтобы одно нажатие не сработало дважды. |
| `InteractableObjectDetectionMode` | RaycastWithAssist | `RaycastOnly`, `RaycastWithAssist`, `ProximityOnly`. |
| `InteractableObjectAssistSphereRadius` | 0.35 | Не используется. Оставлен, чтобы загружались старые файлы конфига. |
| `InteractableObjectAssistAngleDegrees` | 12 | Конус прицеливания для assist. |
| `LuaEnabled` | true | Общий выключатель Lua Module и Lua Events. |
| `LuaCacheFileScripts` | true | Кэшировать файлы `ScriptPath` и перечитывать, когда меняется время записи файла. |
| `LuaAllowServerCommands` | true | `api.command`. |
| `LuaAllowDelayedCallbacks` | true | `api.delay` и `api.repeat_every`. |
| `LuaMaxRepeatCount` | 100 | Потолок `api.repeat_every`. |
| `LuaLogApiErrors` | true | Писать в лог сбойный вызов `api.*`, а не тихо возвращать nil. |
| `AutoRun` | false | Не используется. Оставлен, чтобы загружались старые файлы конфига. |
| `GroovyNoiseFireOnEnable` | true | Включение Groovy Noise запускает его один раз. |
| `DisableSSS` | false | Не регистрировать клавиши ZAMERT и ползунок громкости. |
| `CustomSpawnPointEnable` | true | Больше не используется: свои точки появления обрабатывает ProjectMER. |
| `MaxFunctionWaitSeconds` | 600 | Потолок `Wait` у Function Executor и `api.wait`. 0 - без потолка. |
| `LogSchematicSummary` | true | Одна строка на схематик: сколько строк загружено, сколько пропущено. |
| `LuaAutoYieldInstructions` | 2500 | Сколько инструкций Lua Module выполняет до отдачи кадра. |
| `LuaMaxBusySlices` | 8 | Сколько срезов без `api.wait`, после чего скрипт останавливается. |
| `LuaMaxProgramsPerFrame` | 8 | Сколько корутин модулей продолжается за один кадр. |
| `Gates` | пример | Описания dummy gate по имени карты. |

`Gates` поставляется с именем-заглушкой. Замените его или оставьте: неизвестное имя карты ничего не делает.

## Что делает загрузчик

Когда схематик появляется, ZAMERT читает каждый известный ему соседний файл. Для каждой строки transform ищется в таком порядке: `ObjectNamePath`, полный `ObjectId`, старый более короткий обход индексов, а если оба поля пусты - корень схематика. Всё остальное пропускается и подсчитывается. `LogSchematicSummary` печатает итог.

Переменные раунда (`api.set_round_var`) сбрасываются, когда начинается генерация следующей карты, а не после появления схематика. Клавиши регистрируются заново после генерации карты. Уничтоженные объекты вычёркиваются из реестров; реестры не очищаются только потому, что карта догенерировалась. Раньше очистка в этот момент удаляла схематики, которые появлялись в том же событии.

## Звук

Файлы лежат в `AudioFolderPath`. `zamert audio` чистит кэш клипов после замены файла. Громкость для каждого игрока - это ползунок в настройках, умноженный на `AudioMasterVolume`. Ползунок не трогает зацикленные динамики, только разовые звуки.

## Когда скрипт останавливают

Lua Module, который ни разу не вызвал `api.wait`, сжигает свой запас инструкций и останавливается. Строка в логе: `Lua on {object} was stopped because it ran too long without api.wait()`. Поставьте `api.wait` внутрь цикла. Если на модуле уже работают 8 корутин, будет сообщение `already has 8 running scripts`.

Ошибка синтаксиса или выполнения - это `Lua module failed to start` или `Lua failed on {object}` плюс сообщение Lua. `LuaLogApiErrors` покрывает ошибки внутри `api.give_item` и других помощников (неизвестное имя предмета, nil вместо игрока) и не убивает весь скрипт.

## Старые карты

Суффиксы, имя сборки в `$type` (`AdvancedMERTools`) и поля с историческими опечатками остаются. Карта, собранная до 2.1.0, загружается без перекомпиляции, если вам не нужны новые компоненты. Чтобы добавить Lua Module, исправления Map Door, моторы или якоря префабов, нужно скомпилировать эти суффиксы и положить новые файлы рядом со старыми.
