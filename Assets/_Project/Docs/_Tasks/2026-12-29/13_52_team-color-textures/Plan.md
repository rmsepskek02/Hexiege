# Plan — 근접 보병 · 꽃요정 · 정령 연구소에 팀 색 넓히기

세 대상의 색 그림을 다시 칠해서, 섞여 싸울 때도 어느 팀인지 보이게 하는 작업입니다. 근접 보병 초상화와 정령 연구소 아이콘도 새 모습에 맞춥니다. 모양과 움직임, 코드, 전투 계산은 바꾸지 않습니다. 조사 결과는 [Research.md](Research.md)에 있습니다.

**제거하는 기존 로직:** 없다.

**현재 상태 (2026-12-29 KST):** 파일 수정까지 했고 `claude/team-colors` 브랜치에 있다. main에는 없다. **Unity에서는 아직 열어 보지 않았다.**

**사용자 승인 (2026-12-29):** 대상마다 시안 3가지를 보고 추천안(근접 보병 2번, 꽃요정 1번, 정령 연구소 3번)을 골랐다. 「추천대로 하면될거같아」. 이어서 초상화와 아이콘도 맞추기로 했다. 「둘 다 맞춰줘」.

---

## 1. 바꾸는 파일

경로는 `Assets/_Project/` 기준이다. 색 위치의 근거는 모두 [3D 에셋 제작 가이드](../../../Assets/3DAssetCreationGuide.md)의 팀 색상 규칙이다.

| # | 대상 | 파일 | 바꾸는 것 |
|---|---|---|---|
| A | 근접 보병 | `Texture/Units/Human/LittleKnight/tex_littleknight_blue_base.png`, `tex_littleknight_red_base.png` | 투구 가운데 띠와 어깨를 팀 색으로 |
| B | 꽃요정 | `Texture/Units/Transcendence/BloomFairy/tex_bloomfairy_blue_base.png`, `tex_bloomfairy_red_base.png` | 꽃잎이 속부터 팀 색으로 물들고 끝은 흰색 |
| C | 정령 연구소 | `Texture/Buildings/Spirit/AstronomicalSpirit/tex_astronomicalSpirit_blue_base.png`, `tex_astronomicalSpirit_red_base.png` | 수정구 · 떠 있는 수정 · 고리를 팀 색으로 |
| C | 정령 연구소 | `Materials/Buildings/mat_astronomicalSpirit_blue.mat`, `mat_astronomicalSpirit_red.mat` | `_EmissionMap`에 이미 있던 발광 그림 연결, `_EmissionColor`를 검정에서 팀 색으로(파랑 0.075, 0.315, 0.96 / 빨강 0.96, 0.066, 0.055) |
| D | 근접 보병 초상화 | `Sprites/Units/Human/LittleKnight/littleknight_portrait_blue.png`, `littleknight_portrait_red.png` | 투구 가운데 띠와 양쪽 어깨만 팀 색으로 |
| E | 정령 연구소 아이콘 | `Sprites/Buildings/Spirit/bld_astronomicalspirit_blue.png`, `bld_astronomicalspirit_red.png` | 수정구 · 떠 있는 수정 · 바깥 고리 셋의 무늬 면 · 바닥 띠를 팀 색으로 |

- 파일 이름, 그림 크기(파랑 2048, 빨강 1024), `.meta`(가져오기 설정과 GUID)는 그대로다.
- 빨강 그림도 파랑의 선명한 원본에서 다시 칠했다. 그래서 빨강 연구소 고리의 색 얼룩도 없어진다.
- 빨강 그림 3장은 투명 칸이 없는 RGBA였고 이제 RGB다. 보이는 차이는 없다.
- D와 E는 지금 그림에 색만 입혔다. 구도, 외곽선, 투명한 배경, 크기는 그대로다. 아이콘을 3D 모델에서 새로 뽑지 않은 이유는, 다른 정령 건물 아이콘이 모두 손그림 느낌이라 혼자 달라 보이기 때문이다.

## 2. 바꾸지 않는 것

- 모델, 프리팹, 애니메이션, 코드, 스탯
- 초상화 오른쪽 아래의 별 무늬. 그 자리는 한 칸도 바꾸지 않았다
- 꽃요정 초상화. 이미 꽃잎이 팀 색이다
- 규칙 문서. 새 규칙은 없다

## 3. 위험 요소

- 비교 그림은 Unity 밖에서 그렸다. 게임 조명에서는 색이 더 밝거나 어두울 수 있다.
- 자기 팀 색 타일 위에서는 유닛 색이 타일과 비슷해진다. 꽃요정의 흰 꽃잎 끝과 근접 보병의 갈색 옷을 남긴 이유다.
- 수정구가 너무 밝으면 `_EmissionColor` 값만 낮추면 된다.

## 4. 되돌리는 방법

A, B, C, D, E는 커밋이 따로다. 하나만 되돌리려면 그 커밋만 되돌린다(`git revert`).

## 5. Unity 확인 목록 — 모두 미확인

| # | 할 일 | 정상이면 | 결과 |
|---|---|---|---|
| 1 | Unity를 열고 바뀐 그림을 가져온다 | Console에 새 오류가 없다 | 미확인 |
| 2 | 근접 보병을 파랑 · 빨강으로 뽑는다 | 투구 띠와 어깨가 팀 색이고 얼굴 · 옷에 번진 색이 없다 | 미확인 |
| 3 | 꽃요정을 파랑 · 빨강으로 뽑는다 | 꽃잎 속이 팀 색이고 끝은 흰색이다 | 미확인 |
| 4 | 정령 연구소를 파랑 · 빨강으로 짓는다 | 수정구와 고리가 팀 색이고, 수정구가 하얗게 날아가지 않는다 | 미확인 |
| 5 | 폰에서 세 대상을 자기 팀 색 타일 위에 세운다 | 타일에 묻히지 않고 모양이 보인다 | 미확인 |
| 6 | 폰에서 두 팀을 섞어 싸우게 한다 | 확대하지 않아도 팀이 구별된다 | 미확인 |
| 7 | 생산 화면에서 근접 보병 초상화, 건설 화면에서 정령 연구소 아이콘을 파랑 · 빨강으로 본다 | 새 팀 색이고 깨지거나 번진 곳이 없다 | 미확인 |

**진단 로그:** 넣지 않았다. 1번은 Console로, 2~7번은 눈으로 보는 항목이다.
