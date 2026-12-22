# 설치

[설명서](index.md) · [Unity](unity.md) · [Lua](lua.md) · [컴포넌트](components.md) · [문과 프리팹](doors.md) · [서버](server.md)

## 먼저 있어야 하는 것

- SCP: Secret Laboratory 데디케이티드 서버
- SCP:SL 15.0(퍼블릭 베타)과 LabAPI 2.0
- [MapEditorReborn](https://github.com/Michal78900/MapEditorReborn/releases)(MER) 2026.12.20.1 이상. 별도 플러그인으로 설치되어 있어야 합니다. ProjectMER를 대체했습니다. SCP:SL 14.2.9에는 ZAMERT 3.0.0을 쓰세요.

ZAMERT의 로드 우선순위는 `Lowest`입니다. 그래서 MER가 올라온 뒤에 붙습니다.

Loop Speaker, 상호작용 소리, `AudioModules`를 쓰려면 서버에 AudioPlayerApi, NVorbis, SharpCompress가 있어야 합니다. 없으면 그 컴포넌트는 오류를 남기고, 플러그인의 나머지는 그대로 로드됩니다.

## 빌드

이 저장소에서:

```text
dotnet build ZAMERT\ZAMERT.csproj -c Release
```

결과는 `ZAMERT\bin\Release\`에 생깁니다. ZAMERT 3은 기존 파일을 그대로 교체해 넣으면 됩니다. DLL 이름이 같고, 2.1.0용으로 만든 맵은 바꾸지 않고 로드됩니다.

| 파일 | 넣을 위치 |
|---|---|
| `ZAMERT.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\plugins\global\` |
| 릴리스 zip의 `dependencies` 폴더에 있는 모든 DLL: `0Harmony.dll`, `MoonSharp.Interpreter.dll`, `Newtonsoft.Json.dll`, `AudioPlayerApi.dll`, `NVorbis.dll`, `SharpCompress.dll`, `System.ValueTuple.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\dependencies\global\` |

서버를 포트별 폴더로 나눠 쓴다면 해당 폴더(`plugins\7777\`)에 넣어도 됩니다. 한 벌이면 충분합니다.

`ZAMERT\libs\MER.dll`은 그 자리에 두세요. 이 파일은 컴파일할 때 참조만 합니다. 실행 중인 서버는 여러분이 직접 설치한 MER 플러그인을 사용합니다.

## 첫 실행

서버를 한 번 켭니다. LabAPI가 `LabAPI\configs\ZAMERT\ZAMERT.yml`을 만듭니다(정확한 파일 이름은 LabAPI 버전에 따라 다를 수 있으며, `ZAMERT` 플러그인의 설정 파일입니다).

오디오 폴더가 없으면 만들어집니다.

`%AppData%\SCP Secret Laboratory\LabAPI\audio\`

클립은 여기에 넣습니다. Loop Speaker의 `AudioName`은 이 폴더 안의 파일 이름입니다.

## 언어

ZAMERT의 메시지는 기본적으로 영어입니다. 설정의 `nextgen` 항목에서 `language`를 `tr`, `ru`, `zh`, `ko` 중 하나로 정하면 튀르키예어, 러시아어, 중국어, 한국어로 나옵니다. Unity 도구의 언어는 스튜디오 툴바에서 따로 고릅니다.

## 로드됐는지 확인

Remote Admin이나 서버 콘솔에서 입력합니다.

```text
zamert
```

응답에는 버전, 실행 중인 패키지와 로직이 있는 스키매틱이 나오고, 라운드에서 스키매틱이 생성된 뒤에는 살아 있는 ZAMERT 오브젝트의 수도 나옵니다. 모든 명령어는 [명령어와 설정](commands.md)에 정리되어 있습니다.

```text
zamert prefabs
zamert prefabs door
```

`ZAMERT.dll` 옆에 `ZAMERT-prefabs.txt`를 만들고 앞쪽의 이름들을 출력합니다. 이 목록이 해당 서버 빌드에서 `PrefabName` / `api.spawn_prefab`으로 쓸 수 있는 이름입니다. 게임이 업데이트되면 이름이 바뀔 수 있습니다. 실제로 돌리는 서버에서 만든 파일을 확인하세요.

```text
zamert audio
```

캐시된 클립을 비웁니다. 다음 재생 때 파일을 다시 읽습니다.

## Unity 도구

서버 DLL에는 에디터 스크립트가 들어 있지 않습니다. 저장소의 `Tools` 폴더(`Nextgen` 포함)를 맵 프로젝트에 복사합니다.

```text
YourMapProject\Assets\ZAMERT\
```

Unity 2021.3.17f1을 사용하세요. 스크립트 컴파일이 끝나면 메뉴 막대에 `SchematicManager`와 `ZAMERT Nextgen`이 생깁니다. 메뉴가 없으면 스크립트가 `Assets` 밖에 있거나, 에디터 버전이 달라 Console에 컴파일 오류가 난 것입니다.

**ZAMERT Nextgen > Settings** 메뉴를 열고 서버 폴더가 서버의 `LabAPI/configs` 폴더인지 확인하세요. F7을 누르면 작업한 내용이 이곳으로 보내집니다.

다음은 [빠른 시작](quickstart.md)입니다. 기존 컴포넌트를 쓴다면 [Unity](unity.md) 문서에서 컴파일 순서를 확인하세요. MER가 스키매틱을 먼저 내보내야 ZAMERT가 JSON을 쓸 수 있습니다.
