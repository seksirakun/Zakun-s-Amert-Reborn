# ZAMERT 사용 설명서

버전 3.0.0. 맵 제작자와 서버 주인을 위한 설명서입니다.

**처음이라면:** [설치](install.md) · [빠른 시작: 첫 번째 모드](quickstart.md) · [그림으로 보는 안내서](wiki.md)

**ZAMERT Nextgen**(블록, 코드 없음): [모드](mods.md) · [예제](cookbook.md) · [스튜디오](studio.md) · [값](values.md) · [정의](definitions.md) · [패키지](packages.md) · [모든 블록](blocks.md) · [명령어와 설정](commands.md) · [개발자용](developers.md)

**기존 컴포넌트:** [Unity](unity.md) · [Lua](lua.md) · [컴포넌트](components.md) · [문과 프리팹](doors.md) · [서버 설정](server.md)

[Türkçe](../tr/index.md) · [English](../en/index.md) · [Русский](../ru/index.md) · [中文](../zh/index.md) · [한국어](index.md)

ZAMERT를 쓰면 플러그인을 만들지 않고도 게임을 바꿀 수 있습니다. Unity에서 *이런 일이 생기면 이렇게 하라*고 알려 주는 블록을 놓으면 됩니다. 블록은 ProjectMER 스키매틱의 오브젝트에 놓을 수도 있고, 서버 전체를 대상으로 놓을 수도 있습니다. 커스텀 아이템과 역할, 명령어, 메뉴, HUD 글, 구역, 스스로 길을 찾아다니는 캐릭터, 로비, 게임 모드를 모두 이렇게 만듭니다.

완성한 작품은 [모드](mods.md)로 공유합니다. 서버 주인이 폴더에 넣기만 하면 되는 파일 하나입니다. 맵이 알아서 나타나고 로직이 실행됩니다.

![컴파일 경로](../assets/pipeline.svg)

## 블록과 기존 방식 중 무엇을 쓸까요?

**[스튜디오](studio.md)로** 시작하세요. *플레이어가 이것을 사용하면 > 문을 열고 힌트를 보여 준다* 같은 식으로 만듭니다. 기존 컴포넌트와 Lua로 하던 일은 물론이고 훨씬 더 많은 일을 할 수 있습니다. 기존 컴포넌트와 Lua는 전과 똑같이 동작하므로 예전 맵은 고칠 필요가 없습니다.

기존 방식으로 로직을 만드는 방법은 다음과 같습니다.

- **Lua Module**: 빈 오브젝트나 메시에 둡니다. 진짜 Lua입니다. `if`, `for`, `while`, `api.wait`를 쓸 수 있습니다.
- **Function Executor**: 스키매틱 루트에 둡니다. `{Name}-Functions.json`으로 저장되는 노드 목록(`If`, `While`, `Wait`, `SendMessage`, …)입니다. 예전 맵이 이 방식을 쓰며, 지금도 실행됩니다.

Interactable Object, Health Object와 그 밖의 원래 컴포넌트는 늘 그랬던 것과 같은 파일로 컴파일됩니다.
