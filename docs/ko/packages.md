# 패키지와 서버

[설명서](index.md) · [스튜디오](studio.md) · [값](values.md) · [정의](definitions.md) · [패키지](packages.md) · [모든 블록](blocks.md) · [개발자용](developers.md)

로직은 두 곳 중 한 곳에 있습니다.

| | 스키매틱 로직 | 패키지 |
|---|---|---|
| 붙는 곳 | 스키매틱의 오브젝트 | **Package (server-wide)** 컴포넌트가 붙은 빈 오브젝트 |
| 실행되는 때 | 스키매틱이 맵에 있는 동안. 복사본마다 한 번씩 | 서버 시작부터 항상 |
| 파일 | `{Name}.json` 옆의 `{Name}-Nextgen.json` | `LabAPI/configs/ZAMERT/Packages/{Name}.json` |
| 알맞은 용도 | 문, 버튼, 함정, 경기장 | 경제 시스템, 명령어, 커스텀 역할, 게임 모드, 환영 메시지 |

두 가지 모두 같은 방법으로 만듭니다. 패키지는 예전에는 플러그인이 필요했던 일을 해냅니다.

## 패키지 공유하기

맵, 소리, 스키매틱이 필요하다면 대신 [모드](mods.md)를 공유하세요. 패키지 하나만이라면 JSON 파일 하나입니다. 다른 서버의 `Packages` 폴더에 넣으면 실행됩니다. `ZAMERT Nextgen > Open a project file…`을 쓰면 파일이 다시 Unity의 오브젝트로 바뀝니다.

패키지는 많은 일을 할 수 있으므로, 믿을 수 있는 사람의 패키지만 설치하거나 해서는 안 되는 일을 꺼 두세요.

```yaml
nextgen:
  # Lets scripts run server commands. Turn it off if you install packages you do not trust.
  allow_server_commands: true
  # Lets scripts kick, ban and mute players.
  allow_moderation: true
  # Lets scripts send web requests, for example to a Discord webhook.
  allow_web_requests: false
```

## 서버의 폴더

모든 것은 `LabAPI/configs/ZAMERT/` 아래에 있습니다.

| 폴더 | 내용 |
|---|---|
| `Packages/` | 패키지마다 파일 하나. |
| `Settings/` | 설정이 있는 프로젝트마다 파일 하나. 값을 바꾸고 저장하면 끝입니다. |
| `Data/` | 저장된 변수. `{Project}.json`과, 서버 전체가 함께 쓰는 변수용 `_server.json`이 있습니다. 파일의 이전 버전은 `.bak`으로 옆에 남습니다. |
| `zamert-catalog.json` | 이 서버가 아는 모든 블록, 이벤트, 값. Unity 도구가 읽습니다. |

## 재시작 없이 바꾸기

서버는 패키지, 설정 파일, 스키매틱의 로직이 바뀌면 알아차리고 다시 불러옵니다. 그 프로젝트만 처음부터 다시 시작하며, 저장하지 않는 변수는 새로 시작합니다. Unity의 F7은 바로 이 방식입니다. 내보내면 실행 중인 서버에 1초 뒤 새 로직이 적용됩니다.

스키매틱의 **오브젝트**는 다릅니다. ProjectMER가 스키매틱을 생성할 때 읽으므로, 새 오브젝트는 다음번에 생성될 때 나타납니다.

## 저장되는 변수

변수에 **저장** 옵션을 켜면 라운드와 재시작 후에도 남습니다. **플레이어별** 옵션을 함께 켜면 플레이어마다 자기 값을 가지며, 사용자 ID별로 보관됩니다. 숫자, 텍스트, 예/아니요, 위치, 색, 게임 값, 그리고 이것들의 목록을 저장할 수 있습니다.

| 범위 | 함께 쓰는 대상 |
|---|---|
| 이 스크립트 | 없습니다. 스키매틱의 복사본마다 자기 값을 가집니다. |
| 스키매틱 전체 / 패키지 전체 | 그 스키매틱 또는 패키지의 모든 스크립트 |
| 서버 전체 | 이름이 같고 범위가 이것인 변수를 가진 모든 프로젝트 |

## 문제가 생겼을 때

서버 콘솔은 문제가 있는 곳을 스튜디오에서 쓰는 말로 알려 줍니다. 패키지, 스크립트, 이벤트, 블록 번호 순입니다. 같은 문제는 1초마다 반복해서 출력하지 않고 한 번만 출력합니다.

```
[ZAMERT] Shop › Buy › When the command buy is used › block 3 (Give an item): There is no item called 'Medkitt'. Did you mean Medkit?
```
