# 서버

[설명서](index.md) · [설치](install.md) · [Unity](unity.md) · [Lua](lua.md) · [컴포넌트](components.md) · [문과 프리팹](doors.md)

기존 컴포넌트의 설정입니다. 첫 실행 때 만들어집니다. ZAMERT Nextgen의 설정과 모든 명령어는 [명령어와 설정](commands.md)에 있습니다.

`zamert prefabs`는 이름을 베껴 쓸 수 있도록 네트워크 프리팹 이름 목록을 저장합니다. 명령을 실행할 때마다, 그 명령을 실행한 서버를 기준으로 다시 만들어집니다.

## 설정

| 키 | 기본값 | |
|---|---|---|
| `Debug` | false | 추가 로그. |
| `AudioFolderPath` | `LabAPI/audio` | 클립 폴더. 없으면 만듭니다. |
| `AudioMasterVolume` | 1 | 서버 전체 음량 배율. 0은 ZAMERT 소리를 끕니다. |
| `EnablePerClientAudioVolume` | true | Server-Specific Settings에 `ZAMERT - Audio Volume` 슬라이더를 추가합니다. 단발음에만 적용됩니다. |
| `EnableIoToys` | false | 키가 `IoToysKeycodes`에 있는 interactable은 toy로 생성됩니다. |
| `IoToysKeycodes` | 0, 101 | None과 E. |
| `IoToysNoRoot` | false | 루트 interactable에는 toy를 만들지 않습니다. |
| `IoToysDebug` | false | toy interactable 자리에 눈에 보이는 primitive를 둡니다. |
| `IoToysBothModes` | false | toy와 설정 키를 함께 씁니다. 한 번 누름이 두 번 실행되지 않도록 200ms를 둡니다. |
| `InteractableObjectDetectionMode` | RaycastWithAssist | `RaycastOnly`, `RaycastWithAssist`, `ProximityOnly`. |
| `InteractableObjectAssistSphereRadius` | 0.35 | 사용하지 않습니다. 예전 설정 파일이 로드되도록 남겨 둡니다. |
| `InteractableObjectAssistAngleDegrees` | 12 | 보조 조준의 원뿔 각도. |
| `LuaEnabled` | true | Lua Module과 Lua Events의 전체 스위치. |
| `LuaCacheFileScripts` | true | `ScriptPath` 파일을 캐시하고, 파일의 수정 시각이 바뀌면 다시 읽습니다. |
| `LuaAllowServerCommands` | true | `api.command`. |
| `LuaAllowDelayedCallbacks` | true | `api.delay`와 `api.repeat_every`. |
| `LuaMaxRepeatCount` | 100 | `api.repeat_every`의 상한. |
| `LuaLogApiErrors` | true | 실패한 `api.*` 호출을 조용히 nil로 반환하지 않고 로그에 남깁니다. |
| `AutoRun` | false | 사용하지 않습니다. 예전 설정 파일이 로드되도록 남겨 둡니다. |
| `GroovyNoiseFireOnEnable` | true | Groovy Noise를 켜면 한 번 실행합니다. |
| `DisableSSS` | false | ZAMERT 키와 음량 슬라이더를 등록하지 않습니다. |
| `CustomSpawnPointEnable` | true | 더는 사용하지 않습니다. 커스텀 스폰 지점은 ProjectMER가 처리합니다. |
| `MaxFunctionWaitSeconds` | 600 | Function Executor `Wait`와 `api.wait`의 상한. 0은 상한이 없습니다. |
| `LogSchematicSummary` | true | 스키매틱마다 한 줄씩, 몇 행을 읽었고 몇 행을 건너뛰었는지 기록합니다. |
| `LuaAutoYieldInstructions` | 2500 | Lua Module이 한 프레임을 양보하기 전에 처리하는 명령 수. |
| `LuaMaxBusySlices` | 8 | `api.wait` 없이 이만큼의 조각이 지나면 스크립트를 멈춥니다. |
| `LuaMaxProgramsPerFrame` | 8 | 한 프레임에 재개하는 모듈 코루틴 수. |
| `Gates` | 예시 항목 | 맵 이름별 더미 게이트 정의. |

`Gates`에는 자리표시용 맵 이름이 들어 있습니다. 바꿔도 되고 그대로 두어도 됩니다. 없는 맵 이름은 아무 일도 하지 않습니다.

## 로더가 하는 일

스키매틱이 생성되면 ZAMERT는 자신이 아는 옆 파일을 모두 읽습니다. 각 행의 transform은 `ObjectNamePath`, 전체 `ObjectId`, 예전 방식의 더 짧은 인덱스 탐색 순서로 찾으며, 두 필드가 모두 비어 있으면 스키매틱 루트를 씁니다. 그 밖의 것은 건너뛰고 개수를 셉니다. `LogSchematicSummary`가 합계를 출력합니다.

라운드 변수(`api.set_round_var`)는 스키매틱이 생성된 뒤가 아니라, 다음 맵이 생성되기 시작할 때 지워집니다. 키는 맵 생성이 끝난 뒤 다시 등록됩니다. 파괴된 오브젝트는 목록에서 빠집니다. 맵 생성이 끝났다고 목록을 비우지는 않습니다. 예전에 그 시점에 비웠더니, 같은 이벤트 중에 생성된 스키매틱까지 지워졌습니다.

## 오디오

파일은 `AudioFolderPath`에 있습니다. 파일을 바꾼 뒤에는 `zamert audio`로 클립 캐시를 비웁니다. 플레이어별 음량은 설정의 슬라이더 값이며, `AudioMasterVolume`과 곱해집니다. 슬라이더는 반복 재생 스피커에는 영향이 없고 단발음에만 적용됩니다.

## 스크립트가 중단되는 경우

`api.wait`를 한 번도 부르지 않는 Lua Module은 명령 한도를 다 쓰고 멈춥니다. 로그에는 `Lua on {object} was stopped because it ran too long without api.wait()`라고 남습니다. 루프 안에 `api.wait`를 넣으세요. 그 모듈에서 이미 코루틴 8개가 실행 중이면 `already has 8 running scripts`가 나옵니다.

문법 오류나 실행 오류는 `Lua module failed to start` 또는 `Lua failed on {object}`와 함께 Lua 메시지가 표시됩니다. `LuaLogApiErrors`는 `api.give_item`과 다른 도우미 함수에서 난 실수(모르는 아이템 이름, nil 플레이어)를 스크립트 전체를 멈추지 않고 처리합니다.

## 예전 맵

접미사, `$type` 어셈블리 이름 `AdvancedMERTools`, 철자가 틀린 필드는 그대로 유지됩니다. 2.1.0 이전에 만든 맵은 새 컴포넌트를 쓰려는 게 아니라면 다시 컴파일하지 않아도 로드됩니다. Lua Module, Map Door 수정 사항, 모터, 프리팹 앵커를 추가하려면 해당 접미사를 컴파일해서 새 파일을 기존 파일 옆에 함께 넣으면 됩니다.
