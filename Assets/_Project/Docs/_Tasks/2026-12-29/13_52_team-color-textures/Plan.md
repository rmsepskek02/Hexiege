# Plan — 유닛 6종 · 건물 2종에 팀 색 넓히기

여덟 대상의 색 그림을 다시 칠해서, 섞여 싸울 때도 어느 팀인지 보이게 하는 작업입니다. 초상화와 아이콘도 새 모습에 맞춥니다. 모양과 움직임, 코드, 전투 계산은 바꾸지 않습니다. 조사 결과는 [Research.md](Research.md)에 있습니다.

**제거하는 기존 로직:** 없다.

**현재 상태 (2026-12-30 KST):** main에 합쳤다. 합치기 전에 고로 PC의 Unity에서 5절의 1~9번을 확인했고 모두 정상으로 보고됐다. **폰 2대로 보는 10 · 11번은 아직 확인하지 않았다.**

**사용자 승인 (2026-12-29):** 대상마다 시안 3가지를 보고 추천안(근접 보병 2번, 꽃요정 1번, 정령 연구소 3번)을 골랐다. 「추천대로 하면될거같아」. 이어서 초상화와 아이콘도 맞추기로 했다. 「둘 다 맞춰줘」. 나머지 다섯도 시안 3가지씩을 보고 추천안(독수리 궁수 2번, 곰 근위병 2번, 불정령3 3번, 흙정령1 1번, 땅1 1번)과 초상화 · 아이콘 맞추기를 골랐다. 「추천안 다섯 올려줘」. Unity 확인 결과를 듣고 main 병합을 승인했다(2026-12-30). 「팀 색 main에 병합해줘」.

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
| F | 독수리 궁수 | `Texture/Units/Transcendence/EagleArcher/tex_eaglearcher_blue_base.png`, `tex_eaglearcher_red_base.png`, `Sprites/Units/Transcendence/EagleArcher/eaglearcher_portrait_blue.png` | 날개 전부를 팀 색으로. 빨강 초상화는 이미 빨강 날개라 그대로다 |
| G | 곰 근위병 | `Texture/Units/Transcendence/BearGuard/tex_bearguard_base_blue.png`, `tex_bearguard_base_red.png`, `Sprites/Units/Transcendence/BearGuard/bearguard_portrait_blue.png`, `bearguard_portrait_red.png` | 투구 가운데 띠와 어깨 뼈의 문양 띠를 팀 색으로 |
| H | 불정령3 | `Texture/Units/Spirit/InfernoSpirit/tex_infernospirit_base_blue.png`, `tex_infernospirit_base_red.png`, `Sprites/Units/Spirit/infernoSpirit/infernospirit_portrait_blue.png`, `infernospirit_portrait_red.png` | 투구 · 어깨 · 가슴 · 허리 갑옷을 팀 색으로. 불꽃과 날개, 팔다리 갑옷은 그대로다 |
| I | 흙정령1 | `Texture/Units/Spirit/DustSpirit/tex_dustspirit_blue_base.png`, `tex_dustspirit_red_base.png` | 어깨를 또렷한 팀 색으로. 빨강 팀의 푸른 어깨도 빨강이 된다. 초상화는 이미 팀 색이라 그대로다 |
| J | 땅1 | `Texture/Buildings/Spirit/StoneMound/tex_stonemound_blue_base.png`, `tex_stonemound_red_base.png`, `Sprites/Buildings/Spirit/bld_stonemound_blue.png`, `bld_stonemound_red.png` | 가운데 고리 돌을 팀 색으로 |

- 파일 이름, 그림 크기(파랑 2048, 빨강 1024, 빨강 땅1만 1254), `.meta`(가져오기 설정과 GUID)는 그대로다.
- 빨강 그림도 파랑의 선명한 원본에서 다시 칠했다. 그래서 빨강 연구소 고리의 색 얼룩도 없어진다.
- 빨강 땅1을 뺀 빨강 그림 7장은 투명 칸이 없는 RGBA였고 이제 RGB다. 보이는 차이는 없다.
- 초상화와 아이콘(D~H, J)은 지금 그림에 색만 입혔다. 구도, 외곽선, 투명한 배경, 크기는 그대로다. 아이콘을 3D 모델에서 새로 뽑지 않은 이유는, 다른 정령 건물 아이콘이 모두 손그림 느낌이라 혼자 달라 보이기 때문이다.

## 2. 바꾸지 않는 것

- 모델, 프리팹, 애니메이션, 코드, 스탯
- 초상화 오른쪽 아래의 별 무늬. 그 자리는 한 칸도 바꾸지 않았다
- 꽃요정 · 흙정령1 초상화와 빨강 독수리 궁수 초상화. 이미 팀 색이다
- 독수리 궁수의 활 · 화살, 곰 근위병의 방패
- 규칙 문서. 새 규칙은 없다

## 3. 위험 요소

- 비교 그림은 Unity 밖에서 그렸다. 게임 조명에서는 색이 더 밝거나 어두울 수 있다.
- 자기 팀 색 타일 위에서는 유닛 색이 타일과 비슷해진다. 꽃요정의 흰 꽃잎 끝과 근접 보병의 갈색 옷을 남긴 이유다. 파랑 독수리 궁수의 날개는 파랑 타일에 조금 묻힌다(알고 고른 것이다).
- 수정구가 너무 밝으면 `_EmissionColor` 값만 낮추면 된다.

## 4. 되돌리는 방법

A~J는 커밋이 따로다. F~J는 색 그림과 초상화(아이콘)가 한 커밋이라 함께 되돌아간다. 하나만 되돌리려면 그 커밋만 되돌린다(`git revert`).

## 5. Unity 확인 목록 — 1~9번 정상, 10 · 11번 미확인

준비와 보는 방법은 6절에 있다. 1~9번은 2026-12-30에 고로 PC의 확인 세션이 커밋 `c556d559`를 에디터와 AI 대전으로 보고 알려 준 결과다. 화면 사진 52장은 고로 PC의 `D:\Projects\Hexiege\team-color-check`에 있다.

| # | 보는 곳 | 할 일 | 정상이면 | 결과 |
|---|---|---|---|---|
| 1 | 에디터 | 브랜치를 열고 바뀐 그림을 가져온다 | Console에 새 오류가 없다 | 정상. Console 오류 1건은 Unity AI Assistant 패키지에서 나온 것이고 이 그림과 관계없다 |
| 2 | 에디터, `Game` 씬 | 여덟 대상의 파랑 · 빨강 프리팹을 나란히 놓고 앞뒤로 돌려 본다 | 1절 표의 자리만 팀 색이다. 다른 곳에 번지거나 끊긴 색이 없다 | 정상 |
| 3 | 에디터, `Game` 씬 | 정령 연구소의 수정구를 본다 | 팀 색으로 은은하게 빛나고 하얗게 날아가지 않는다 | 정상. 파랑 수정구에 작고 어두운 점이 있다 |
| 4 | 에디터, `Game` 씬 | 불정령3을 본다 | 갑옷은 팀 색이고 불꽃과 날개는 주황이다. 파랑 팀도 불로 보인다 | 정상 |
| 5 | 에디터, `Game` 씬 | 빨강 흙정령1의 어깨를 본다 | 푸른색이 남아 있지 않다 | 정상 |
| 6 | 에디터, `Game` 씬 | 땅1을 땅2 · 땅3 옆에 놓는다 | 한 세트로 보인다 | 정상. 땅1의 돌이 땅2보다 누런 편이다 |
| 7 | 에디터 | 초상화 · 아이콘 11장(D~H, J)을 Inspector에서 본다 | 새 팀 색이고 깨지거나 번진 곳이 없다 | 정상. 정령 연구소 아이콘의 받침이 조금 거칠어 보인다 |
| 8 | AI 대전 | 인간 · 정령 · 초월로 한 판씩 열어 생산 화면과 건설 화면을 본다 | 파랑 초상화와 아이콘이 새 모습이다 | 정상 |
| 9 | AI 대전 | 여덟 대상을 파랑 타일 위에 세운다 | 타일에 묻히지 않고 모양이 보인다. 독수리 궁수 날개를 특히 본다 | 정상. 접은 파랑 독수리 궁수 날개는 타일과 구분되지만, 옆 그림자와 색이 비슷하다 |
| 10 | 폰 2대, 멀티 | 두 팀을 섞어 싸우게 한다 | 확대하지 않아도 팀이 구별된다 | 미확인 |
| 11 | 폰 2대, 멀티 | 빨강 팀 폰에서 생산 화면과 건설 화면을 본다 | 빨강 초상화와 아이콘이 새 모습이다 | 미확인 |

**진단 로그:** 넣지 않았다. 1번은 Console로, 나머지는 눈으로 보는 항목이다.

## 6. 확인 준비

- **브랜치:** main. 작업 브랜치 `claude/team-colors`(`c556d559`)도 남아 있다.
- **프리팹:** `Prefabs/Units/Human/Unit_LittleKnight_*`, `Prefabs/Units/Transcendence/Unit_BloomFairy_*` · `Unit_EagleArcher_*` · `Unit_BearGuard_*`, `Prefabs/Units/Spirit/Unit_InfernoSpirit_*` · `Unit_DustSpirit_*`, `Prefabs/Buildings/Spirit/Building_AstronomicalSpirit_*` · `Building_StoneMound_*`. 끝이 `Blue`와 `Red`다.
- **2~6번:** 게임 조명으로 보려고 `Scenes/Game.unity`를 열고 프리팹을 끌어다 놓는다. **씬은 저장하지 않는다.**
- **8~9번:** `Login` 씬에서 시작해 로비의 AI 대전으로 들어간다. 내 팀은 언제나 파랑이다. 불정령3은 불 3단계, 흙정령1은 땅 1단계, 곰 근위병은 동물A 3단계, 독수리 궁수는 동물B 2단계, 꽃요정은 식물 2단계 건물에서 나온다.
- **10~11번:** 개발 빌드가 필요하다. 빌드하기 전에 사용자에게 먼저 알린다. 빨강 초상화와 아이콘은 빨강 팀 화면에만 나온다.
- **이상하면:** 화면을 찍고 1절 표의 글자(A~J)와 함께 적는다. 밝기만 다르면 색 그림이 아니라 조명 차이일 수 있다. 수정구 밝기는 `_EmissionColor`로 낮춘다.
