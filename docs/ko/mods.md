# 모드

[설명서](index.md) · [빠른 시작](quickstart.md) · [모드](mods.md) · [예제](cookbook.md) · [스튜디오](studio.md) · [명령어와 설정](commands.md)

**모드**는 맵과 로직을 파일 하나에 담은 것입니다. 서버 주인이 모드 폴더에 복사하면 매 라운드 구조물이 맵에 나타나고 스크립트가 실행됩니다.

모드로 만들 수 있는 것의 예:

- 플레이어가 체력을 회복하는 **지상의 정원**
- 시설을 돌아다니다가, **E** 키를 누른 사람에게 인사하고 따라다니는 **로봇**
- 치료하는 권총이나 뜻밖의 일을 벌이는 동전 같은 **새 무기**
- "플레이어를 기다리는 중" 화면을 나만의 장소로 바꾸는 **로비 방**
- 거대한 감시자가 등을 돌렸을 때 달리고 돌아보면 멈추는 **게임**.

이 다섯 가지는 모두 ZAMERT의 `Examples/Mods`에 들어 있습니다. 각각을 어떻게 만드는지는 [예제](cookbook.md) 모음에서 설명합니다.

## 모드 설치하기

1. `.zmod` 파일을 서버의 `LabAPI/configs/ZAMERT/Mods/`에 복사합니다. 안에 `mod.json`이 있는 폴더도 됩니다.
2. 켜져 있는 서버는 몇 초 안에 불러옵니다. 모드의 맵과 구조물은 라운드가 시작될 때마다 나타납니다.

파일을 지우면 모드도 제거됩니다. 그 모드의 스키매틱, 맵, 소리가 다시 사라집니다. 파일을 바꾸면 모드가 업데이트됩니다.

ZAMERT는 여러분이 직접 만들었거나 수정한 파일을 덮어쓰거나 삭제하지 않습니다. 모드에 여러분의 것과 이름이 같은 스키매틱이 있으면 여러분의 것이 남고, 모드가 그 사실을 알려 줍니다.

### 명령어

| 명령어 | 하는 일 |
|---|---|
| `zamert mods` | 모드 목록, 실행 중인지 여부, 문제점을 보여 줍니다. |
| `zamert mod info <id>` | 모드에 무엇이 들어 있고 무엇을 할 수 있는지 보여 줍니다. |
| `zamert mod disable <id>` | 모드를 끄고 그 파일들을 제거합니다. 이 선택은 기억됩니다. |
| `zamert mod enable <id>` | 다시 켭니다. |
| `zamert mod reload <id>` | 파일에서 다시 읽어 옵니다. |

### 모드가 할 수 있는 일

모드는 블록으로 할 수 있는 일이라면 무엇이든 할 수 있습니다. 아이템 주기, 플레이어 이동, 글 표시, CASSIE 방송 등입니다. 단, 세 가지는 특별해서 [설정](commands.md#설정)에서 끌 수 있습니다. 서버 명령어 실행, 플레이어 추방·차단, 웹 요청 보내기입니다. `zamert mod info`를 입력하면 그 모드가 이 중 무엇을 쓰는지 알 수 있습니다. 믿을 수 있는 사람의 모드만 설치하세요.

`.zmod` 파일은 zip 파일입니다. 모드를 이루는 폴더(`packages`, `schematics`, `maps`, `audio`)만 읽고 나머지는 무시합니다. 또한 안에 든 어떤 것도 그 폴더들 밖에는 쓸 수 없습니다.

## Unity에서 모드 만들기

ProjectMER 맵 프로젝트에 ZAMERT 도구가 있어야 합니다([설치](install.md#unity-도구) 참고).

1. 모드의 씬을 만듭니다. 스키매틱을 넣고, 원하면 서버 전체용 패키지도 넣습니다.
2. **GameObject > ZAMERT Nextgen > Mod** 메뉴로 모드 오브젝트를 추가합니다. 이름, id, 버전, 설명을 입력합니다.
3. 구조물이 어디에 나타날지 정합니다(아래 참고).
4. **F7** 키를 누릅니다.

F7을 누르면 모든 것이 `.zmod` 파일 하나로 묶여 내보내기 폴더 안의 `ZAMERT-Mods/`에 저장되고, 서버에도 복사되어 바로 로드됩니다. 공유할 때는 이 파일을 주면 됩니다.

### 구조물이 나타나는 위치

방법은 세 가지이며, 맞는 것을 골라 쓰면 됩니다.

**1. 방 가이드(가장 쉬움).** 게임의 방 모양 위에 바로 만듭니다.

1. 서버에서 `zamert guide all`을 한 번 입력합니다. 모든 방의 모양이 저장됩니다.
2. Unity에서 **ZAMERT Nextgen > Add a room guide…** 메뉴를 고르고 방을 선택합니다. 예를 들어 지상은 `Outside`입니다.
3. 그 위에 스키매틱을 만들고, Hierarchy에서 **스키매틱 오브젝트를 가이드 아래에 놓습니다**.

라운드마다 스키매틱은 Unity에서 놓인 위치 그대로 그 방에 나타납니다. 가이드 자체는 내보내지 않습니다.

**2. 숫자로 지정.** 모드 컴포넌트에서 **방 안에** 항목에 새 줄을 추가합니다. 스키매틱, 방, 방 안의 위치를 적습니다. 게임에서 원하는 자리에 서서 `zamert where`를 입력하면 방 이름과 숫자를 알 수 있습니다.

**3. ProjectMER 맵.** 평소처럼 ProjectMER로 게임 안에서 맵을 만들고, **매 라운드 불러오는 ProjectMER 맵** 항목에 그 이름을 입력합니다. 맵 파일은 서버에서 가져와 모드에 함께 담깁니다.

각 항목에는 **확률**을 정할 수 있습니다. 일부 라운드에서만 나타나는 구조물을 만들 수 있습니다.

> 플레이어는 게임이 위치를 알 수 있는 곳에서만 서 있거나 움직일 수 있습니다. 시설에서 아주 높은 곳에 만든다면, 로비 예제처럼 스키매틱에 ProjectMER **Waypoint** 블록을 추가하세요.

### 사운드

`.ogg` 파일을 모드 컴포넌트의 **사운드** 항목으로 끌어다 놓습니다. 사운드는 모드와 함께 서버에 설치되며, 블록에서는 `.ogg`를 뺀 파일 이름으로 재생합니다.

## 모드 파일의 내부

```
lobby.zmod
├─ mod.json
├─ schematics/ZamertLobby/ZamertLobby.json            (ProjectMER's compiled schematic)
├─ schematics/ZamertLobby/ZamertLobby-Nextgen.json    (its logic)
├─ packages/robot.json                                (server-wide logic)
├─ maps/mymap.yml                                     (ProjectMER maps)
└─ audio/beep.ogg
```

`mod.json`:

```json
{
  "Format": 1,
  "Id": "lobby",
  "Name": "Lobby Room",
  "Version": "1.0.0",
  "Author": "you",
  "Description": "A waiting room with a countdown.",
  "Spawns": [
    { "Schematic": "ZamertLobby", "Room": "Outside", "Position": { "X": 0, "Y": 100, "Z": 0 }, "Chance": 100 }
  ],
  "Maps": [ { "Name": "mymap", "Chance": 50 } ]
}
```

| 필드 | 의미 |
|---|---|
| `Id` | 서버에서 모드를 구분하는 이름입니다. 글자, 숫자, `-`, `_`를 씁니다. 공유한 뒤에는 절대 바꾸지 마세요. |
| `Name`, `Version`, `Author`, `Description` | 서버 주인이 보는 정보입니다. |
| `Spawns` | 매 라운드 방에 배치되는 스키매틱입니다. 방을 기준으로 한 `Room`, `Position`, `Rotation`과 선택 항목인 `Scale`, `Chance`가 있습니다. |
| `Maps` | 매 라운드 불러오는 ProjectMER 맵이며, `Chance`를 가집니다. |

## 문제가 생겼을 때

- `zamert mods`는 모든 모드의 이름과 각 모드에서 무엇이 잘못됐는지를 보여 줍니다.
- `zamert errors`는 실행 중인 스크립트의 최근 문제를, 문제가 일어난 블록과 함께 보여 줍니다.
- 읽지 못한 모드는 이유와 함께 목록에 표시됩니다. 서버는 다른 모드를 계속 실행합니다.
