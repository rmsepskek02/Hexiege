# Research — 로비에서 쓰지 않던 아이콘

로비의 탭과 버튼은 지금 글자만 있습니다. 넣으려고 그려 둔 아이콘 9장은 아무 데서도 쓰지 않고 있습니다. 이 문서는 로비 씬이 어떻게 짜여 있고, 아이콘을 넣을 때 무엇을 고쳐야 하는지 조사한 결과입니다. 바꾼 내용은 [Plan.md](Plan.md)에 있습니다.

**현재 상태 (2026-12-31 KST):** `claude/lobby-icons` 브랜치에 넣었다. main에는 없다. **Unity에서는 아직 열어 보지 않았다.**

**기준:** 커밋 `b166c9dd`. **조사 방법:** 씬 · 코드 · 그림 파일을 읽었다. 경로는 `Assets/_Project/` 기준이다.

---

## 1. 쓸 수 있는 그림

| 쓰는 곳 | 그림 (`Sprites/UI/Icons/`) | 지금 쓰는 곳 |
|---|---|---|
| 전투 · 상점 · 프로필 · 랭킹 탭 | `ui_icon_tab_battle`, `ui_icon_tab_shop`, `ui_icon_tab_profile`, `ui_icon_tab_ranking` | 없음 |
| 설정 탭 | `ui_icon_settings` | `Scenes/Game.unity` |
| 싱글플레이 · 커스텀 게임 · 랜덤 매칭 | `ui_icon_singleplay`, `ui_icon_customgame`, `ui_icon_randommatch` | 없음 |
| 방 만들기 · 코드로 참가 | `ui_icon_createroom`, `ui_icon_joinbycode` | 없음 |

- 설정 탭 전용 그림은 없지만, 인게임 설정의 금색 톱니가 다른 탭 그림과 어울려 그대로 쓴다.
- 그림마다 둘레의 빈 곳이 다르다. 같은 크기로 넣으면 싱글플레이 그림이 가장 작아 보인다.

## 2. 로비 씬의 구조

- **탭:** `TabBar` 아래 버튼 5개가 가로를 똑같이 나눠 갖는다. 높이는 화면의 7.3%라 폰마다 다르다. 글자는 버튼 가운데 48 크기다.
- **버튼:** `BattleMainPanel` 3개와 `CustomGamePanel` 2개는 가로 980, 높이 100으로 늘 같다(기준 화면 폭 1080).

## 3. 색과 잠금이 아이콘에 적용되는지

- 고르지 않은 탭은 `TabBarView`가 `Button`의 색을 바꿔 어둡게 한다. 이 색은 버튼 배경에만 먹으므로 **아이콘은 따로 어둡게 해야 한다.**
- 로그인하지 못했을 때의 잠금은 `LobbyLoginGate.SetLockedVisual`이 버튼에 `CanvasGroup`을 붙여 흐리게 한다. `CanvasGroup`은 자식까지 적용되므로 **아이콘도 함께 흐려진다.** 코드를 더할 필요가 없다.
