# 명령어와 설정

[설명서](index.md) · [모드](mods.md) · [명령어와 설정](commands.md) · [패키지](packages.md) · [기존 설정](server.md)

## `zamert` 명령어

`zamert`(짧게 `zm`)는 Remote Admin과 서버 콘솔에서 쓸 수 있습니다. 무언가를 바꾸는 하위 명령어에는 `zamert.<sub-command>` 또는 `zamert.*` 권한이 필요합니다. 콘솔에서는 모든 것을 할 수 있습니다.

| 명령어 | 하는 일 |
|---|---|
| `zamert` 또는 `zamert status` | 버전, 패키지, 로직이 있는 스키매틱, 실행 중인 스크립트를 보여 줍니다. |
| `zamert help` | 모든 하위 명령어를 보여 줍니다. |
| `zamert mods` | [모드](mods.md) 목록을 보여 줍니다. |
| `zamert mod info\|enable\|disable\|reload <id>` | 모드 하나를 다룹니다. |
| `zamert packages` | 패키지 목록과 실행 중인지 여부를 보여 줍니다. |
| `zamert reload [name]` | 패키지나 스키매틱 로직을 다시 불러옵니다. 이름이 없으면 전부 다시 불러옵니다. |
| `zamert errors [clear]` | 최근 문제를, 문제가 일어난 블록과 함께 보여 줍니다. |
| `zamert trace on\|off` | 실행되는 모든 블록을 콘솔에 기록합니다. 확인이 끝나면 다시 끄세요. |
| `zamert vars [project]` | 변수의 값을 보여 줍니다. |
| `zamert signal <name> [player]` | **신호 보내기** 블록처럼 신호를 보냅니다. |
| `zamert give <player> <item>` | 아이템이나 커스텀 아이템을 줍니다. |
| `zamert role <player> <role>` | 플레이어를 역할이나 커스텀 역할로 바꿉니다. |
| `zamert items`, `zamert roles` | 커스텀 아이템과 역할 목록을 보여 줍니다. |
| `zamert where` | 모드에서 배치 위치를 정할 수 있도록, 현재 방과 방 안의 위치를 알려 줍니다. |
| `zamert guide [room\|all]` | Unity의 [방 가이드](mods.md#구조물이-나타나는-위치)에 쓸 방 모양을 저장합니다. |
| `zamert data delete <project> [user]` | 저장된 변수를 삭제합니다. |
| `zamert catalog` | Unity용 블록 목록이 어디에 있는지 알려 줍니다. |
| `zamert prefabs [filter]` | 게임의 네트워크 프리팹 이름을 보여 줍니다. |
| `zamert audio` | 불러온 소리를 잊어서, 바뀐 파일을 다시 읽게 합니다. |

## 설정

ZAMERT 설정 파일의 `nextgen` 항목입니다.

| 키 | 기본값 | 의미 |
|---|---|---|
| `enabled` | `true` | ZAMERT Nextgen 켜기/끄기. 기존 컴포넌트는 어느 쪽이든 동작합니다. |
| `language` | `en` | 메시지 언어: `en`, `tr`, `ru`, `zh`, `ko`, 또는 컴퓨터 설정을 따르는 `auto`. |
| `hot_reload` | `true` | 패키지, 스키매틱 로직, 모드의 파일이 바뀌면 다시 불러옵니다. |
| `mods_enabled` | `true` | `configs/ZAMERT/Mods`에서 모드를 불러옵니다. |
| `disabled_mods` | | 꺼 둘 모드의 id 목록. |
| `disabled_packages` | | 꺼 둘 패키지 목록. |
| `allow_server_commands` | `true` | 스크립트가 서버 명령어를 실행할 수 있게 합니다. |
| `allow_moderation` | `true` | 스크립트가 플레이어를 추방, 차단, 음소거할 수 있게 합니다. |
| `allow_web_requests` | `false` | 스크립트가 웹 요청(예: Discord)을 보낼 수 있게 합니다. |
| `max_blocks_per_frame` | `2000` | 이보다 많은 블록을 실행하는 스크립트는 프레임을 잠시 양보하므로, 서버가 멈추지 않습니다. |
| `hud_refresh_seconds` | `0.5` | HUD 글을 다시 그리는 간격(초). |
| `show_details` | `false` | 버그 신고용으로 오류 메시지에 기술적인 세부 정보를 덧붙입니다. |

## 폴더

모든 것은 `LabAPI/configs/ZAMERT/` 아래에 있습니다.

| 폴더 | 내용 |
|---|---|
| `Mods/` | 설치된 모드: `.zmod` 파일 또는 폴더. |
| `Packages/` | 서버 전체용 로직. 하나당 파일 하나. |
| `Settings/` | 서버 주인이 바꿀 수 있는 프로젝트 설정. |
| `Data/` | 저장된 변수. |
| `ModData/` | 모드가 설치한 것. ZAMERT가 관리합니다. |
| `Guides/` | `zamert guide`가 저장한 방 모양. |
| `zamert-catalog.json` | 이 서버가 아는 모든 블록. Unity 도구가 읽습니다. |
