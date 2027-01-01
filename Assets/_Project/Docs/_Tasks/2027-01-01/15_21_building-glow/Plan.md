# Plan — 건물 네 곳에 빛 넣기

룬 탑, 마법 제단, 바다의 심장, 버드나무 사당의 빛나야 할 곳을 빛나게 하는 작업입니다. 모양, 코드, 스탯은 바꾸지 않습니다. 조사 결과는 [Research.md](Research.md)에 있습니다.

**제거하는 기존 로직:** 없다.

**현재 상태 (2027-01-01 KST):** 브랜치 `claude/building-glow`에 있다(main `b166c9dd`에서 시작). **Unity와 폰에서는 아직 확인하지 않았다.**

**사용자 승인 (2027-01-01):** 다섯 건물의 전후 그림을 보고 15:21 KST에 「1. 연구소만 빼고 넷」을 골랐다. main 병합은 따로 말씀이 있을 때만 한다.

---

## 1. 바꾸는 파일

경로는 `Assets/_Project/` 기준이다.

| 건물 | 새 그림 (`Texture/Buildings/…`) | 재질 (`Materials/Buildings/`) |
|---|---|---|
| 룬 탑 | `Spirit/RuneSpire/tex_runespire_{blue,red}_glow.png`, `tex_runespire_{blue,red}_base_glow.png` | `mat_runespire_{blue,red}`: 발광 그림과 색 그림을 새것으로, `_EmissionColor` 2.65 |
| 마법 제단 | `Spirit/MagicSpirit/tex_magicspirit_{blue,red}_glow.png`, `tex_magicspirit_{blue,red}_base_glow.png` | `mat_magicspirit_{blue,red}`: 발광 그림과 색 그림을 새것으로, `_EmissionColor` 2.0 |
| 바다의 심장 | `Spirit/OceanicHeart/tex_oceanicheart_glow.png` (두 팀이 함께 씀) | `mat_oceanicheart_{blue,red}`: 발광 그림 연결, `_EmissionColor` 3.25. 금속 자리를 `tex_oceanicheart_metallic.png`로 바로잡음(커밋이 따로다) |
| 버드나무 사당 | `Transcendence/WillowShrine/tex_willowshrine_{blue,red}_glow.png` | `mat_willowshrine_{blue,red}`: 발광 그림 연결, `_EmissionColor` 2.4 |

- 발광 그림에 팀 색이 이미 들어 있어서 `_EmissionColor`는 세기만 정하는 흰색(R, G, B가 같은 값)이다.
- 새 색 그림(`*_base_glow`)은 전 그림에서 구슬, 룬 글자, 고리 자리(7~8%)만 팀 색으로 바꾼 것이다. 나머지 자리는 전 그림과 같다.
- **전 그림은 모두 그대로 남겼다.** 쓰지 않는 그림은 빌드에 들어가지 않는다.
- 새 그림의 가져오기 설정은 전 그림과 같다(Android 512).

## 2. 바꾸지 않는 것

- 인간 연구소. 빛이 얼룩처럼 보여 뺐다
- 정령 연구소. 이미 빛난다
- 룬 탑을 뺀 건물 아이콘(`Sprites/Buildings/`), 모델, 프리팹, 코드, 씬

## 3. 위험 요소

- 비교 그림은 Unity 밖에서 그렸다. 게임의 Bloom과 톤매핑을 흉내 냈지만 실제 밝기는 다를 수 있다. 너무 밝거나 어두우면 `_EmissionColor` 값만 바꾸면 된다.
- 바다의 심장은 빨강 팀도 물빛으로 빛난다(전에도 물 구슬은 물빛이었다). 팀은 지붕 색으로 구별한다.

## 4. 되돌리는 방법

빛, 금속 자리, 문서가 커밋으로 나뉘어 있다. 해당 커밋을 되돌린다(`git revert`). 한 건물만 끄려면 그 재질의 `_EmissionColor`를 0으로 한다. 룬 탑과 마법 제단은 `_BaseMap`과 `_MainTex`도 `*_base.png`로 되돌린다.

## 5. Unity 확인 목록 (모두 미확인)

프리팹은 `Prefabs/Buildings/Spirit/Building_RuneSpire_*`, `Building_MagicSpirit_*`, `Building_OceanicHeart_*`, `Prefabs/Buildings/Transcendence/Building_WillowShrine_*`이고 끝이 `Blue`와 `Red`다. `Scenes/Game.unity`에 놓고 보되 **씬은 저장하지 않는다.**

| # | 보는 곳 | 할 일 | 정상이면 |
|---|---|---|---|
| 1 | 에디터 | 브랜치를 열고 새 그림 11장을 가져온다 | Console에 새 오류가 없고 재질 8개에 빈 칸(Missing)이 없다 |
| 2 | 에디터, `Game` 씬 | 룬 탑 두 팀을 본다 | 구슬이 팀 색으로 빛나고 왼쪽 위가 밝아 둥글게 보인다. 룬 글자가 팀 색으로 빛나고 글자 모양이 보인다. 하얗게 날아가지 않는다 |
| 3 | 에디터, `Game` 씬 | 마법 제단 두 팀을 본다 | 수정 모서리와 둘레의 고리가 전보다 밝다. 수정 면의 각진 모양이 남아 있다 |
| 4 | 에디터, `Game` 씬 | 바다의 심장 두 팀을 본다 | 가운데 물 구슬이 밝은 물빛이다. 돌과 금 장식이 까맣거나 거울처럼 보이지 않는다 |
| 5 | 에디터, `Game` 씬 | 버드나무 사당 두 팀을 본다 | 가운데 보석과 뿌리 사이가 팀 색으로 빛난다. 흰 잎은 전과 같다 |
| 6 | 에디터, AI 대전 | 정령과 초월로 한 판씩 지어 본다 | 게임 크기에서 은은하게 보이고, 옆 유닛이나 체력 숫자를 가리지 않는다 |
| 7 | 폰 | 같은 네 건물을 본다 | 에디터와 비슷한 밝기다. 구슬과 글자에 네모난 얼룩이 없다 |
| 8 | 폰 | 네 건물을 여러 채 세우고 경기한다 | 전보다 느려지지 않는다 |
| 9 | 폰 2대, 멀티 | 상대 건물을 본다 | 두 팀 건물이 한눈에 구별된다 |
| 10 | 에디터, 정령 건설 창과 룬 탑 창 | 룬 탑 아이콘을 본다 | 구슬이 모델처럼 파란 팀은 파랑, 빨간 팀은 빨강이다. 나머지 그림은 전과 같다 |

**룬 탑 아이콘(2027-01-01 사용자 승인):** `bld_runespire_blue.png`, `bld_runespire_red.png`의 구슬만 팀 색으로 바꿨다. 크기와 가져오기 설정은 그대로다. 다른 세 건물의 아이콘은 모델과 이미 맞아서 두었다.

**진단 로그:** 넣지 않았다. 눈으로 보는 항목뿐이다.
