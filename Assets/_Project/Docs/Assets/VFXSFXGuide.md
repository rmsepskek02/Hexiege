# VFX / SFX 제작 가이드 (Unity AI Assistant)

> **목적·답하는 질문:** VFX/SFX를 어떤 스타일·파일 규약·프롬프트·연결 조건으로 제작할지 안내한다.
> **포함:** 종족별 표현 방향, 폴더·명명 규약, 복사해 전달할 게임 컨텍스트·프롬프트와 카테고리별 제작 조건, 상태효과·종족별 타워의 현행 배선 계약, Unity AI 대신 Claude가 코드로 VFX/SFX를 만드는 경로(「Claude 코드 제작」)의 절차·품질 기준을 담는다.
> **제외·담당 문서:** 제작·연결·실기 수용·보류 현황은 [VFXSFXList](VFXSFXList.md), 유닛별 구조 이행·개별 수용은 [전투 감사표](UnitCombatAssetMatrix.md), 지원 스킬 VFX의 스킬별 연출 기획·크기 적용·만드는 순서는 [스킬 VFX 기획](SkillVFXDesign.md)이 담당한다. source 해시·컴파일·빌드 클릭·경기별 통계는 이 가이드에 쌓지 않는다.
> **권위원본·주요 참조:** 효과 제작·명명·배선 조건의 원본이며 피해·힐·동기화 동작은 [유닛 규칙](../GameSystemRules/GameSystemRules_Units.md)과 [전투 동기화 규칙](../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md), 사운드 동작은 [사운드 규칙](../GameSystemRules/GameSystemRules_Sound.md)을 따른다. 제작 프롬프트는 구현·수용 증거가 아니다.
> **갱신 조건·방법:** 승인된 표현·제작·배선 계약이 바뀌면 해당 절과 관련 템플릿을 제자리 갱신한다. 실제 연결·수용 변화는 목록에 반영하고 이전 실행 근거는 Task/History에 보존한다.

날짜별 인계·fixture·native·빌드 시도 원문은 [구현·검증 상세 이력](../History/ImplementationVerificationHistory.md#vfx-guide-handoff)에 보존한다. native PASS와 빌드 클릭은 실기 시각 수용이나 빌드 완료가 아니다.

## 게임 컨텍스트

> Unity AI에게 프롬프트를 작성할 때 아래 컨텍스트를 함께 전달한다.

**Hexiege** — 헥스 타일 기반 1v1 PvP 실시간 전략 게임 (모바일, 세로 모드 9:16)

- 플레이어는 건물 건설 + 유닛 생산으로 상대 본기지(Castle)를 파괴하는 것이 목표
- 유닛은 AI 자동 제어 — 플레이어는 전략적 배치와 생산 관리에 집중
- 타일 점령으로 영토 확장 → 인구수 확보 → 더 많은 유닛 운용
- **비주얼 스타일**: 3D 이소메트릭 카툰 (Clash of Clans / Clash Royale 레퍼런스), 밝고 선명한 색상

---

## 종족별 스타일 가이드

이펙트의 시각/청각 방향을 종족에 맞게 통일한다.

| 종족 | 시각 스타일 | 사운드 스타일 | 키워드 |
|------|-----------|------------|-------|
| **Human** | 화약, 금속, 연기, 불꽃, 기계 | 폭발음, 금속 충돌음, 기계 작동음 | gunpowder, steel, smoke, explosion |
| **Spirit** | 마법 파티클, 빛 에너지, 크리스탈, 오러 | 신비로운 마법음, 크리스탈 울림, 에너지 방출음 | magic, glowing, crystal, ethereal |
| **Transcendence** | 자연, 식물, 흙, 유기물, 동물 | 자연음, 동물 소리, 나뭇잎/흙 소리 | nature, organic, vines, earth, wild |

> **공격음 예외 (2026-11-02 추가):** 유닛 공격음의 **묶음 소리**(총기 · 날붙이 · 타격)는 여러 종족이 한 파일을 나눠 쓰므로 위 「사운드 스타일」 열을 쓰지 않고 **종족 색 없이 중립**으로 만든다. ⚠️ 전용 소리(특수 공격)에 종족 스타일을 넣을지는 **미정** — 해당 프롬프트를 쓰기 전에 사용자에게 확인한다. 상세: 「SFX 카테고리별 가이드」의 「1. 유닛 공격 사운드」.

---

## 폴더 구조

```
Assets/_Project/
├── Prefabs/
│   └── VFX/                    ← 파티클 시스템 프리팹
│       ├── Units/              ← 유닛 이펙트
│       ├── Buildings/          ← 건물 이펙트
│       ├── Tiles/              ← 타일 점령 이펙트
│       ├── GoldMine/           ← 골드 채집 이펙트
│       ├── UI/                 ← UI 이펙트
│       └── Game/               ← 게임 시작/승리/패배 이펙트
│
├── Art/
│   └── VFX/<묶음>/             ← VFX용 텍스처 (실제 위치 — 예: Pistoleer/ · Human/ · QuakeSpirit/ · Death/ · Meteor/)
│
├── Materials/
│   └── VFX/                    ← VFX 재료 (Mat_VFX_*.mat)
│
└── Audio/
    ├── BGM/                    ← 배경음악
    ├── SFX/
    │   ├── Units/              ← 유닛 공격/사망
    │   ├── Buildings/          ← 건물 파괴/업그레이드 · 방어 타워 공격음(2026-11-02 추가)
    │   ├── UI/                 ← UI 효과음
    │   ├── Tiles/              ← 타일 점령
    │   └── Game/               ← 게임 시작/승리/패배
    └── Ambient/                ← 환경 효과음
```

> *(2026-11-30 정정 — 종전 표는 VFX 텍스처를 `Sprites/Effects/<분류>/`에 둔다고 적었으나 실제 VFX 텍스처는 `Art/VFX/<묶음>/`에 있다(`ls` — BloomFairy · Death · Human · Meshes · Meteor · MushroomBomber · Pistoleer · QuakeSpirit · RuneSpire · StreamSpirit). `Sprites/Effects/`에는 `tex_rally_point_wave.png` 하나뿐이고, `Prefabs/VFX/_Shared/`에도 공용 텍스처 · 재료 일부(`tex_vfx_flame_flipbook.png` 등)가 있다. 새 텍스처는 `Art/VFX/<묶음>/`, 재료는 `Materials/VFX/`에 둔다 — 코드 생성 에셋 시험 Plan U-7 결정 「Art/VFX/Meteor/ + Materials/VFX/ (Recommended)」. 원래 표의 `Sprites/Effects/` 6개 하위 폴더 줄(Units · Buildings · Tiles · GoldMine · UI · Game)은 이 정정으로 뺐다.)*

---

## 파일 명명 규칙

> 모두 **소문자**, 단어 구분은 **언더바(_)**

### VFX 파티클 프리팹

```
vfx_[에셋명]_[이벤트].prefab
```

| 예시 | 설명 |
|------|------|
| `vfx_pistoleer_attack.prefab` | Pistoleer 공격 이펙트 |
| `vfx_emberspirit_death.prefab` | EmberSpirit 사망 이펙트 |
| `vfx_castle_destroy.prefab` | Castle(Human 본기지) 파괴 이펙트 |
| `vfx_miningpost_upgrade.prefab` | MiningPost 업그레이드 이펙트 |
| `vfx_goldmine_harvest.prefab` | 골드 채집 이펙트 |
| `vfx_tile_capture.prefab` | 타일 점령 이펙트 |
| `vfx_ui_button_click.prefab` | 버튼 클릭 이펙트 |
| `vfx_game_victory.prefab` | 승리 연출 이펙트 |

### VFX 스프라이트 시트

```
vfx_[에셋명]_[이벤트]_sheet.png
```

### SFX 파일

```
sfx_[에셋명]_[이벤트].wav
```

| 예시 | 설명 |
|------|------|
| `sfx_pistoleer_attack.wav` | Pistoleer 공격 사운드 |
| `sfx_bearguard_death.wav` | BearGuard 사망 사운드 |
| `sfx_castle_destroy.wav` | Castle 파괴 사운드 |
| `sfx_trainingcamp_upgrade.wav` | TrainingCamp 업그레이드 사운드 |
| `sfx_ui_button_click.wav` | 버튼 클릭 사운드 |
| `sfx_tile_capture.wav` | 타일 점령 사운드 |
| `sfx_game_victory.wav` | 승리 사운드 |

**공격음 묶음 파일 (2026-11-02 추가)** — 유닛 공격음은 여러 유닛이 한 파일을 나눠 쓴다(「1. 유닛 공격 사운드」). 이름은 아래를 따른다. 누가 어느 파일을 쓰는지는 [VFXSFXList](VFXSFXList.md) 「유닛 공격 사운드」.

| 종류 | 이름 | 예 |
|---|---|---|
| 일반 묶음 | `sfx_<묶음>_<등급>_attack.wav` — 묶음 `gun` · `blade` · `strike`, 등급 `light` · `medium` · `heavy` | `sfx_gun_light_attack.wav` · `sfx_blade_medium_attack.wav` · `sfx_strike_heavy_attack.wav` |
| 전용(유닛) | 종전 규칙 그대로 `sfx_<유닛>_attack.wav` | `sfx_infernospirit_attack.wav` |
| 포격 공용 | `sfx_cannon_attack.wav` | Tank · CannonCart · Human 방어 타워가 공유 |
| BloomFairy 힐 시전 | `sfx_bloomfairy_cast.wav` | 치료받는 아군에 붙는 힐 지속음 `sfx_bloomfairy_heal.wav`와 겹치지 않게 |
| 방어 타워 전용 | `sfx_<타워>_attack.wav` | `sfx_runespire_attack.wav` |

- 저장 위치: 유닛 공격음은 `Audio/SFX/Units/`, 방어 타워 공격음은 `Audio/SFX/Buildings/`.
- 이미 있는 샘플(`sfx_littleknight_attack.wav` 등)은 **이름을 그대로 둔다** — 묶음 파일로 쓰게 돼도 바꾸지 않는다. 바꿔야 할 때는 Unity 안에서 바꿔야 `.meta` GUID가 유지돼 SoundConfig 연결이 끊기지 않는다.

### BGM 파일

```
bgm_[상황].wav
```

| 예시 | 설명 |
|------|------|
| `bgm_battle.wav` | 전투 중 배경음악 |
| `bgm_lobby.wav` | 로비 배경음악 |
| `bgm_victory.wav` | 승리 배경음악 |
| `bgm_defeat.wav` | 패배 배경음악 |

### Ambient 파일

```
amb_[환경].wav
```

| 예시 | 설명 |
|------|------|
| `amb_battlefield.wav` | 전장 환경음 |
| `amb_wind.wav` | 바람 환경음 |

---

## 프롬프트 작성 원칙

### 공통 원칙

**원칙 0 — 프롬프트는 영어로 작성, 내용 요약은 한글로 제공**
Unity AI에게 전달하는 프롬프트는 반드시 영어로 작성한다.
프롬프트 작성 후 해당 내용을 사용자가 이해할 수 있도록 한글로 요약하여 함께 제공한다.

```
[English Prompt]
Create a VFX particle system prefab for ...

[한글 요약]
- 어떤 이펙트인지
- 색상/느낌
- 재생 시간 등
```

**원칙 1 — 저장 경로와 파일명 항상 명시**
Unity AI가 올바른 위치에 파일을 생성하도록 경로와 이름을 명확히 지정한다.

```
저장 경로: Assets/_Project/Audio/SFX/Units/
파일명: sfx_pistoleer_attack.wav
```

**원칙 2 — 게임 컨텍스트 제공**
Unity AI가 게임 스타일에 맞는 에셋을 생성하도록 간략한 컨텍스트를 함께 전달한다.

```
이 게임은 카툰 스타일 이소메트릭 모바일 RTS 게임입니다. (Clash of Clans 레퍼런스)
```

> **공격음 프롬프트에는 게임 이름을 쓰지 않는다 (2026-11-02 추가)** — 원하는 느낌은 특징으로 풀어 쓴다(사용자 결정). 위 예시와 「게임 컨텍스트」의 레퍼런스 게임 이름은 유닛 · 방어 타워 공격음 프롬프트에 옮기지 않는다. ⚠️ 다른 프롬프트(VFX 등)의 게임 이름 처리는 **미정**이다.

**원칙 3 — 종족 스타일 명시**
유닛/건물이 어느 종족 소속인지, 해당 종족의 시각/청각 스타일을 함께 명시한다.

```
Human 종족 유닛입니다. 화약과 금속 느낌의 사운드로 만들어 주세요.
```

> **예외 (2026-11-02 추가):** 유닛 공격음의 묶음 소리에는 종족 스타일을 넣지 않는다(위 「종족별 스타일 가이드」 아래 공격음 예외).

**원칙 4 — 에셋 타입 명확히 지정**
- VFX: "파티클 시스템 프리팹으로 생성해주세요" 또는 "스프라이트 시트로 생성해주세요"
- SFX: "wav 파일로 생성해주세요"

---

### VFX 프롬프트 추가 원칙

**파티클 시스템 vs 스프라이트 시트 선택 기준**

| 상황 | 권장 에셋 타입 |
|------|-------------|
| 지속적인 루프 이펙트 (골드 채집, 상시 빛남) | 파티클 시스템 프리팹 |
| 일회성 짧은 폭발 이펙트 (사망, 파괴) | 스프라이트 시트 또는 파티클 |
| 성능이 중요한 다수 동시 재생 | 스프라이트 시트 |

**모바일 최적화 명시 (항상 포함)**
```
모바일(안드로이드) 게임이므로 파티클 수를 최소화하고 성능을 최적화해 주세요.
```

**재생 방식 명시**
- 일회성 이펙트: "한 번 재생 후 자동 소멸되도록 해주세요."
- 루프 이펙트: "루프 재생되도록 해주세요."

**이펙트 지속 시간 가이드**

| 카테고리 | 권장 지속 시간 |
|---------|-------------|
| 유닛 공격 이펙트 | 0.3초 ~ 0.8초 |
| 유닛 사망 이펙트 | 0.8초 ~ 1.5초 |
| 건물 파괴 이펙트 | 1.0초 ~ 2.0초 |
| 건물 업그레이드 이펙트 | 1.0초 ~ 2.0초 |
| UI 이펙트 | 0.2초 ~ 0.5초 |
| 골드 채집 이펙트 | 루프 |
| 게임 시작/승리/패배 | 2.0초 ~ 4.0초 |

### Unity AI 프롬프트 작성 규칙 — 코드 계약 (2026-10-15 추가)

게임 코드는 프리팹의 파티클 설정을 **재생 전에 검사**하고, 어기면 그 이펙트를 아예 재생하지 않는다(예: 꽃요정 힐은 「파티클 묶음 정확히 5개」 검사 때문에 4개짜리 새 프리팹이 한 번도 재생되지 않았다). 그래서 Unity AI 프롬프트에는 아래 계약을 **매번 글로 적어** 넣는다. 출처: `_Tasks/2026-10-13/13_53_vfx-code-followups/`(Research 2·4-2·8-2·9-3·10절), `_Tasks/2026-10-09/08_12_mushroombomber-vfx-split/`, `_Tasks/2026-10-08/17_09_bloomfairy-heal-vfx-naming/`. 연결·수용 상태는 [VFX 목록](VFXSFXList.md)이 관리한다.

**1. 파티클 계약을 명시한다**

| 종류 | 프롬프트에 적을 계약 | 코드 근거 |
|---|---|---|
| 상태 이펙트(화상·독·힐처럼 유닛에 붙어 반복 재생) | **모든** Particle System(루트 포함) Looping ON · Stop Action None · Simulation Space Local · Burst 없음(Rate over Time만) · Unscaled Time 아님 · Scaling Mode Hierarchy · 커스텀 스크립트 없음. 파티클 묶음 **개수는 정하지 않는다**(1개 이상이면 된다) | 힐: `VfxPoolItem.PlayBloomLoop`가 0개만 거부하고 묶음마다 Looping·Stop Action·Local·Burst·Unscaled를 검사. 화상·독: `VfxPoolItem.PlayTimedDamage`가 1개 이상 + Looping·Stop Action을 검사. Hierarchy는 게임이 유닛 크기에 맞춰 프리팹 전체를 한 배율로 키우고 줄이기 위해 필요하다. 「커스텀 스크립트 없음」은 사용자·메인 세션이 정한 제작 규칙이다(재생·정지·반환은 풀 코드가 맡는다) |
| 1회성 착탄(공격이 맞는 순간 한 번) | Looping OFF · Stop Action None · 길이 약 1초 이하 · 풀에서 재사용됨을 전제(스스로 파괴하지 않는다) | 공격 VFX 재생 경로(`EffectManager.PlayAttackEffect`)가 재생 직전 모든 하위 시스템의 Stop Action을 None으로 덮어쓰고, 풀은 파티클이 모두 사라지면 반환한다. 버섯 착탄 승인본은 비루프·Stop Action None·꼬리 약 0.8초다 |

**2. 유닛에 붙는 상태 이펙트의 모양**

- 루트 pivot = **유닛 발밑**. 모든 파티클이 **반경 0.25 원기둥 안, 높이 약 1.0까지**에 머물게 한다(제작 기준).
- 🔴 **Circle·Sphere 형태에서 바깥으로 나가는 Start Speed를 주지 않는다** — 위로 움직임이 필요하면 **Velocity over Lifetime의 Y만** 쓴다. 첫 독 프리팹은 Start Speed 0.55~0.75 · 수명 약 1.2초로 약 0.9 월드 단위까지 나가 옆 칸(약 0.87)을 넘었고, 「주변 6칸으로 퍼지는 독」으로 보였다. 의도는 「이 유닛이 중독됐다」는 표시였다.
- **오래 솟구치는 상승을 피한다** — 첫 힐은 1.2~1.5초 동안 위로 올라가 너무 높았다(그 높이도 유닛 크기 배율로 함께 커진다).
- 크기·위치는 가져온 뒤 **EffectPreset**(`Local Position Offset` · `Scale Multiplier`)과 유닛별 **`UnitEffectConfig` 「상태 이펙트 크기 맞춤」 표**(에디터 메뉴 `Hexiege/Effects/Measure Unit Recipient Fit`으로 채움 — 아래 [상태 이펙트 크기 측정 도구](#상태-이펙트-크기-측정-도구-2026-10-19-추가))로 맞춘다. 크기가 조금 안 맞는 것은 프리팹을 다시 만들 이유가 아니다.
- **몸이 넓은 유닛·몸에 가려짐을 위한 프리셋 옵션 두 가지 (2026-10-26 추가, 둘 다 기본 꺼짐)** — 출처: `_Tasks/2026-10-26/18_34_status-effect-width-fit/`. 화상·독·힐 재생 경로가 모두 읽지만 **지금 켠 프리셋은 없다**(화상 v2 연결 때 둘 다 껐다).
  - **폭 맞춤**(`EffectPreset` 「Recipient Width Fit」 — 켜기 · 개수 상한 기본 3): 재생할 때 크기 표의 몸통 `radius`로 **방출이 켜진 모든 파티클 시스템**의 Shape를 몸통 폭 원판으로 바꾸고, 초당 방출 수·최대 입자 수를 필요한 장수만큼 곱한다. 바꾼 값은 풀 반환 때 원래 값으로 되돌린다(`VfxPoolItem.TimedDamage.cs` 「폭 맞춤」 절). 계산상 1장이면 아무것도 바꾸지 않는다.
  - 🔴 **몸 둘레에서 방출하도록 만든 프리팹에는 폭 맞춤을 켜지 않는다** — 설계한 Shape 반경을 폭 맞춤 원판 반경으로 덮어써 「둘레에서 타오르는」 모양이 깨지고, 넓은 유닛은 입자가 최대 상한 배수만큼 늘어난다. 폭 맞춤은 「작은 그림 한 장이 몸 가운데에서 나오는」 옛 구조용이다.
  - **카메라 쪽 당김**(「Recipient View Pull」 — 비율, 0 = 꺼짐, 권장 1.75 = 1 ÷ cos 55°): 재생 시작 때 이펙트를 카메라 쪽으로 (몸통 반경 × 비율)만큼 옮겨 몸에 가려지던 부분을 몸 앞에 그린다. 이 게임 카메라는 **직교(Orthographic)** 라서 카메라 쪽으로 옮겨도 화면 위치·크기·모양은 그대로이고 앞뒤(깊이)만 바뀐다 — 카메라를 원근으로 바꾸면 이 전제가 깨진다. 몸 둘레를 도는 프리팹에서는 뒤쪽 불꽃이 몸에 가려지는 차이가 「감싸는」 입체감을 만들므로 당김을 켜지 않았다.
- **큰 평면 그림 한 장보다 작은 조각 여러 개를 몸 둘레에서 (2026-10-27 추가)** — 옛 화상(카메라를 향한 큰 불꽃 그림 1장, Start Speed 0)은 크기·개수·위치를 코드로 맞춰도 「타오르는 불」보다 「물건이 붙어 있는」 느낌이었다. 사용자가 다시 만든 화상 v2(`vfx_infernospirit_burn_v2.prefab` — 작은 불꽃 혀가 몸 둘레 원 가장자리에서 일렁이며 올라가고 불씨·발밑 빛·옅은 연기, 파티클 시스템 5개)는 「특별히 문제 없음 · 지금 상태로도 사용 가능」으로 받아들여졌다. 다만 사용자는 화상·독·힐 모두 「전체적으로 눈에 띄는 느낌은 아니다」라고 했고, 가시성 강화는 [ROADMAP](../ROADMAP.md) 후속이다.
- **코드 계약 — 표현 pose를 저장해 매 프레임 읽는 소비자 (2026-10-27 추가):** 화상·독은 붙을 유닛의 보이는 몸(Visual Root) Transform을 한 번 얻어 두고 매 프레임 따라간다. 화면이 뒤집힌 Client에서는 그 Transform이 실제 위치 루트의 자식이라, 루트가 도는 프레임에는 `VisualRootProjector`가 바로잡기 전 틀린 자리에 있을 수 있다. 그래서 `TimedDamageEffectPresenter`는 재생 시작·따라가기 **직전에** 그 유닛의 `VisualRootProjector.ProjectNow()`를 부른다(같은 입력이면 같은 결과, Host·싱글은 결과 불변 — [동기화 규칙](../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md) 「2. Simulation Root와 Visual Root」 NET-ROOT-004). 힐(`BloomHealEffectPresenter`)은 같은 구조지만 튐 보고가 없어 이 바로잡기를 넣지 않았다. 새 상태 이펙트 소비자를 만들면 같은 방식을 따른다. 이 계약은 프리팹 제작 조건이 아니라 코드 쪽 계약이다.

**3. 착탄 배치**

- 착탄 이펙트는 **대상 표면 지점**(서버 경로가 「중심 거리 − 대상 반경」으로 정한 착탄 지점 — 아래 「8. 투사체(트레이서)·착탄 프리팹과 연결 칸」의 착탄 항목 · 유닛 규칙 20)에서 재생되는 것을 전제로 만든다. 그 지점의 높이가 발밑인지는 아직 확정하지 않았다 — 끝점 높이 후속 R-A2는 사용자 결정으로 진행 안 함 · 현재 상태 유지로 종결됐다([서버 권위 투사체 Plan 10-11](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Plan.md#10-11-arrow-reach-followup) · [12-8](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Plan.md#12-8-closing-decisions)). *(2026-10-28 갱신 — 직전 「(… Plan 10-11 후보 R-A2)」)* *(2026-10-27 갱신 — 사용자 승인 P5-I. 종전 「착탄 이펙트는 **대상 위치의 지면**에 놓이는 것을 전제로 만든다.」)* 단일 대상 착탄은 **반경 약 0.3** 안에 들게 한다(사용자·메인 세션이 정한 제작 기준 — 코드 검사 항목은 아니다).

**4. 길이가 바뀌는 빔(번개 등)**

- 빔 본체(예: RuneSpire의 `Bolt`)는 **로컬 Z 0→1 길이**로 만든다. 코드는 그 오브젝트의 **Z 스케일만** 실제 거리로 바꾸고 X·Y는 그대로 둔다(`VfxPoolItem.TowerBolt.cs`). 끝점 불꽃(`Impact_Sparks`)은 빔 오브젝트의 **자식으로 로컬 Z = 1**에 두면 자동으로 끝점을 따라간다 — 따로 위치를 움직이게 만들지 않는다.

**5. 범위 착탄 — 보이는 범위·바닥 텍스처·먼지 (2026-10-19 추가)**

출처: QuakeSpirit 공격 VFX 재제작(사용자 승인 2026-10-19, `_Tasks/2026-10-13/13_53_vfx-code-followups/` Research 13절). 위 3번의 「단일 대상 반경 약 0.3」은 단일 대상 기준이며, 범위 공격은 아래를 따른다.

- **「한 타일 범위」가 무엇인지 먼저 정한다.** 헥스 수치: 타일 폭 약 0.866 · 이웃 칸 중심까지 약 0.78~0.87 · 이웃 칸 바깥 가장자리 약 1.3. 「맞은 칸 + 이웃 6칸 전체」·「이웃 칸 중심까지」·「실제 피해 반경」(예: QuakeSpirit 1.0 — [StatsReference](../StatsReference.md)) 중 무엇인지에 따라 크기가 크게 달라진다. 보이는 범위가 피해 반경보다 넓어도 되는지는 사용자에게 확인하고 결정을 기록한다(QuakeSpirit은 약 1.6 — 사용자 선택).
- **바닥에 까는 텍스처는 투명 배경과 구도를 글로 명시한다.** 「투명 배경에 6갈래 균열 한 장」만 요청하면 처음에는 **갈라진 사각형 석판**이 나왔다. 「배경 완전 투명(알파 0) · 중심에서 바깥으로 뻗는 N갈래 · 바깥 테두리는 비어 있음」처럼 적고, 결과 PNG가 실제로 투명한지 확인한다.
- **크기를 정하기 전에 텍스처를 잰다.** 균열 끝이 텍스처 반폭의 몇 %에 있는지(알파 기준)를 재서 Start Size를 계산한다 — QuakeSpirit은 끝이 약 95% 지점이라 Start Size 3.4 → 끝 약 1.6이었다.
- **먼지는 「부드러운 연기 텍스처의 중간 크기 퍼프가 천천히 부풀며 퍼지는」 방식으로 만든다.** 큰 파티클 몇 개에 먼지 덩어리 그림을 한 장씩 실으면 「도장 찍힌 그림이 미끄러지는」 것처럼 보였고, 아주 작은 알갱이는 점으로만 보였다. 승인된 예: QuakeSpirit `Dust_Puffs`(공용 `Mat_VFX_Smoke` + Start Color로 갈색 착색, 크기 0.6~0.8에서 약 1.3배로 부풀음, Limit Velocity로 감속) · `vfx_cannon_impact.prefab`의 `Smoke_Puff`(같은 머티리얼).
- **공용 머티리얼은 고치지 말고 Start Color로 색을 입힌다** — 다른 이펙트가 같은 머티리얼을 쓴다(`Mat_VFX_Smoke`는 여러 프리팹이 참조).
- **Scaling Mode가 Local인 레이어는 루트·preset의 `Scale Multiplier`를 따르지 않는다** — 그런 레이어는 레이어마다 따로 조정해야 한다. 전체를 한 번에 키우고 줄이려면 모든 레이어를 Hierarchy로 둔다(QuakeSpirit 최종본은 전부 Hierarchy).
- 공격자 방향을 따라 회전하는 공격 슬롯(`EffectPreset_*_Attack`)에서 재생되므로, 균열 갈래 방향은 월드 헥스 격자가 아니라 **공격 방향**을 따른다. 격자에 맞춘 모양이 필요하면 제작 전에 코드 쪽 재생 방식을 따로 확인한다.

**6. 공용 재질의 텍스처 색은 파티클 색과 곱해진다 (2026-10-19 추가)**

출처: InfernoSpirit 화염구·착탄 불티 초록빛 수정(사용자 확인 2026-10-19, `_Tasks/2026-10-19/11_09_charge-unit-launch-timing/` Research 9-3).

- 파티클에 보이는 색 = 레이어 색(Start Color · Color over Lifetime) × **재질 텍스처의 색**이다. 텍스처가 흰색·회색이 아니면 레이어 색을 아무리 주황으로 줘도 그 텍스처 색이 섞인다.
- `Mat_VFX_SharpSpark`의 텍스처는 RuneSpire 번개용 **청록색** `vfx_sharp_spark.png`이다. 따뜻한 색(불·불티·황금) 이펙트에 쓰면 **초록빛**으로 보인다(Inferno `Ember_Trail`·`Embers`가 그랬다). 따뜻한 색 불티에는 흰색 텍스처 재질 **`Mat_VFX_GlowAdditive`**(`vfx_soft_glow.png`)를 쓰고 색은 레이어 색으로 입힌다.
- 프롬프트·수작업 모두 공용 재질을 고를 때 **그 재질의 텍스처가 무슨 색인지 먼저 확인**한다. 재질 이름(「Spark」)만 보고 고르지 않는다. 공용 재질 자체는 고치지 않는다(위 5번 — 다른 이펙트가 같이 쓴다).

**7. 차지(기 모으기) 프리팹의 길이 = 차지 구간 (2026-10-19 추가)**

출처: InfernoSpirit·FoxMagician 차지→발사 시점 작업(사용자 확인 2026-10-19, 같은 Task Plan 9-2). 규칙: [유닛 규칙 17](../GameSystemRules/GameSystemRules_Units.md) 「차지 유닛 typed marker 계약」.

- 차지 이펙트는 공격 클립의 `OnAttackCharge`(차지 시작)에서 켜지고, `OnAttackHit`(발사)에서는 **다시 켜지지 않는다.** 코드가 따로 끄지도 않으므로 프리팹이 **발사 순간에 스스로 끝나야** 한다. 길이 = 클립의 (`OnAttackHit` − `OnAttackCharge`) — 현재 InfernoSpirit 1.3333초, FoxMagician 1.8333초.
- 🔴 **자식 파티클 시스템까지 끝 시각을 계산한다.** 한 시스템이 실제로 끝나는 시각 = 시작 지연 + 마지막 방출 시각 + 최대 수명(재생 속도로 나눔)이다. 초당 방출(rate over time)이 있으면 마지막 방출은 Duration 끝, 시작 순간 burst만 있으면 burst 시각이다. 그래서 「Duration = 차지 구간」만 맞추면 꼬리가 넘친다 — Fox `Wisps`는 Duration 2 + 수명 최대 1.0이라 약 3초까지 남았고, Duration 0.8333 + 수명 1.0 = 1.8333으로 맞췄다. 자동 검증이 이 끝 시각을 차지 구간과 비교한다(구간 이하 · 구간 끝 1프레임 안까지 이어짐).
- 「점점 모이는」 느낌은 Size over Lifetime·rate 곡선처럼 **정규화 곡선**으로 만든다. Duration을 줄이면 같은 곡선이 짧은 시간에 압축되며, 초당 방출량을 그대로 두면 **입자 총수는 Duration에 비례해 줄어든다**(Fox `Wisps`는 약 2.4배 감소 — 사용자 이의 없음).
- 차지 이펙트 preset은 「Stop When Caster Dies」를 켠다 — 시전자 사망·제거, 그리고 발사 전 공격 취소 때 코드가 즉시 끈다.

**8. 투사체(트레이서)·착탄 프리팹과 연결 칸 (2026-10-21 추가)**

출처: StreamSpirit·Tank·CannonCart tracer/impact 연결(`_Tasks/2026-10-13/13_53_vfx-code-followups/` Research 14-4·15-2·15-3), 서버 권위 투사체 단계 A~C(`_Tasks/2026-10-19/13_30_server-authoritative-projectile/`). 규칙: [유닛 규칙 20](../GameSystemRules/GameSystemRules_Units.md) 「원거리 유닛 트레이서」.

- **트레이서 프리팹 계약:** Looping ON · Stop Action None · 몸체 Local / 꼬리(trail) World · **+Z가 앞 방향** · 커스텀 스크립트 없음(Research 14-4).
- **착탄 프리팹은 `impactPreset` 칸에 연결한다. `hitPreset`에 넣지 않는다** — `hitPreset`은 **맞은 유닛의 종류**로 고르는 칸이라, StreamSpirit 물 튀김을 거기 넣었더니 StreamSpirit이 때릴 때는 안 나오고 **맞을 때** 나왔다(Research 15-3). preset 이름(`EffectPreset_StreamSpirit_Hit`)과 칸 이름은 따로 확인한다 — 지금 그 preset은 impactPreset 칸에 있다.
- **비행 속도는 프리팹이 아니라 서버 설정이 정한다.** 서버 권위 투사체로 옮긴 유닛·타워는 `Assets/_Project/Resources/Config/ProjectileConfig.asset`의 속도로 서버가 착탄 시각을 정하고, 화면 트레이서는 그 시각에 맞춰 대상을 따라간다. 이 경로에서는 tracer 프리팹의 `_speed`를 쓰지 않는다(`TracerProjectile.cs` 서버 경로 주석). 「너무 빠르다/느리다」는 프리팹이 아니라 `ProjectileConfig`에서 고친다. 값은 [StatsReference](../StatsReference.md) 「투사체 속도」 열.
- **착탄은 대상 표면 지점에서 재생된다** — 서버 경로에서는 비행 거리를 「중심 거리 − 대상 반경」으로 계산해 착탄 이펙트도 그 표면 지점에서 낸다(규칙 20 「서버 착탄 시각·표면 지점」, 반경은 `ProjectileConfig`의 유닛·건물 반경 표). 첫 StreamSpirit 착탄은 「작고 짧다」는 지적이 있었고 키우는 값은 제안만 했다(Research 15-3 2번 — 적용 여부 사용자).
- 투사체 유닛 7종(StreamSpirit · Tank · CannonCart · InfernoSpirit · FoxMagician · EagleArcher · MushroomBomber)은 모두 서버 경로다 — InfernoSpirit·FoxMagician은 단계 D `a0a23423`부터, EagleArcher·MushroomBomber는 단계 E `5b8fb82e`부터(분류 `ProjectileDeliveryContracts.cs` `ProjectileUnitTypes`). 이행 기간에 쓰던 로컬 트레이서 경로의 R5 임시 연결(트레이서 도착 지점에서 착탄)은 P5-1 `9cefe80d`에서 삭제됐다. *(2026-10-27 P5 갱신 — 종전 「서버 경로로 옮기기 전 유닛은 로컬 트레이서 경로의 R5 임시 연결(`UnitView.cs` `playImpactOnArrive: true`)대로 트레이서 도착 지점에서 착탄이 나온다(`impactPreset`이 없는 종류는 변화 없음). 지금 서버 경로가 아닌 투사체 유닛은 없다 — … (스위치 `ProjectileDeliveryContracts.cs` `EnabledUnitTypes`).」)* EagleArcher는 팀별 화살 tracer(Red 팀은 `UnitEffectConfig` `redTeamTracerPreset`)를 쓰고 착탄 이펙트가 없다. *(2026-10-27 갱신 — 종전 「지금 서버 경로가 아닌 투사체 유닛은 EagleArcher · MushroomBomber이며, MushroomBomber는 로컬 트레이서 호출이 꺼져 있어 서버 writer 공격 표현 스냅샷이 트레이서·착탄을 맡는다([유닛 규칙 27](../GameSystemRules/GameSystemRules_Units.md) 아래 블록). InfernoSpirit·FoxMagician은 단계 D `a0a23423`부터 서버 경로다.」)* 연결 상태는 [VFX 목록](VFXSFXList.md)이 관리한다. *(2026-10-26 교정 — 사용자 승인 「지금 동작에 맞춰서 수정」. 종전: 「서버 경로로 옮기기 전 유닛(InfernoSpirit·FoxMagician — 단계 D 진행 중)은 R5 임시 연결대로 트레이서 도착 지점에서 착탄이 나온다.」)*

**9. VFX 프리팹에 소리 부품(AudioSource)을 넣지 않는다 (2026-11-02 추가)**

출처: [효과음 task Plan](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md) RM-1 · 9-3(사용자 승인 2026-11-02). 규칙: [사운드 규칙](../GameSystemRules/GameSystemRules_Sound.md) 규칙 1 「역할 분리 원칙」.

- VFX 프롬프트에 「AudioSource 컴포넌트를 넣지 말 것」을 적는다. VFX와 함께 나는 소리는 AudioManager로만 재생한다(같은 문서 규칙 15).
- VFX 프리팹 4개(`vfx_pistoleer_attack` · `vfx_streamspirit_attack` · `vfx_tank_attack` · `vfx_unit_death`)에 AudioSource가 붙어 볼륨 설정을 거치지 않고 옛 소리를 직접 내던 상태가 발견됐다. 어떻게 붙었는지(Unity AI가 넣었는지)는 **확인되지 않았다.** 네 컴포넌트는 2026-11-03 모두 꺼졌고, 삭제는 효과음 task의 큰 전투 테스트 통과 뒤다 *(2026-11-03 갱신 — 종전 「먼저 끄고 테스트 뒤 삭제한다 — 진행 중」)*.

**10. 스킬 발동 VFX — 기준 반경과 루트 한 배율 (2026-11-03 추가)**

출처: [포격 Task Plan](../_Tasks/2026-11-03/05_24_support-skill-foundation-bombardment/Plan.md) 3-4 · 10절(구현 `c4cbf8ab`, 사용자 테스트 PASS 2026-11-03). 규칙: [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 「발동 VFX」 · 규칙 25. 이 항목은 **지금 코드가 하는 일**을 적은 것이며 새로 정한 제작 기준이 아니다.

- 스킬 발동 VFX는 EffectPreset이 아니라 **스킬 자산**(`SkillDefinition`)의 「발동 VFX 프리팹」 칸에 연결한다. 같은 자산의 「VFX 기준 반경」 = 그 프리팹이 만들어진 판정 반경이다(포격 = 2).
- 게임은 조준 지점에 **회전 없이** 재생하고, 루트에 **「판정 반경 ÷ 기준 반경」 한 배율**을 X · Y · Z 똑같이 곱한다(`EffectManager.PlaySkillActivationVfx` · `ComputeSkillVfxScale` — 기준 반경이 0 이하면 1). 스킬 자산에는 오프셋 · 회전 칸이 없다. 그래서 프리팹은 **기준 반경에서 맞는 크기로** 만들고, 반경을 바꿨을 때 전체가 함께 커지도록 모든 파티클 시스템을 **Scaling Mode Hierarchy**로 둔다(포격 프리팹은 전부 Hierarchy — 위 5번과 같은 이유).
- 피해 시각은 프리팹이 아니라 스킬 자산의 「착탄 지연」이 정한다. 포격은 프리팹의 착탄(포탄 수명 0.4초)과 데이터 착탄 지연 0.4초를 **따로** 맞춰 두었다 — 한쪽만 바꾸면 폭발과 피해가 어긋난다(코드 검사 없음).
- 조준이 없는 즉시 발동 스킬은 **시전 건물이 선 타일 중심**에 같은 방식(회전 없음 · 아래 지면 높이 0.06)으로 재생한다(규칙 25). 즉시 발동 강화 4종은 판정 반경이 0이라 배율은 **1(프리팹 원본 크기)** 이다(`ComputeSkillVfxScale` — 반경이 0 이하면 1). 그래서 즉시 발동 발동 VFX는 **원하는 화면 크기 그대로** 만든다. *(2026-11-11 개정 — [지원 스킬 1차 강화 Task Plan 11절](../_Tasks/2026-11-10/04_20_support-buff-skills-status-vfx/Plan.md#11-implementation-and-user-test) D3. 종전 「조준이 없는 즉시 발동 스킬은 지금 발동 VFX를 재생하지 않는다(재생 위치 미정 — 규칙 25).」 칸이 채워진 즉시 스킬이 아직 없어 실기 재생은 관측되지 않았다)*
- 상대 화면에서도 같은 자리에 재생되며(뒤집힌 화면은 좌표만 바뀐다), 아군 · 적 색 구분이 없다.
- **지면 높이 0.06 (2026-11-09 추가):** 조준 좌표는 Y = 0이지만 타일 윗면은 **Y = 0.05**이고 불투명 · 깊이 기록이라, 그보다 낮은 입자는 타일에 가려진다(바닥에 눕는 고리 · 빛은 통째로, 카메라를 보는 섬광은 아래 절반). 그래서 게임은 모든 스킬 발동 VFX 루트에 `GameConfig.SkillVfxGroundYOffset`(기본 **0.06** = 윗면 + 여유 0.01)을 더해 재생한다(`SkillActivationVfxPresenter` 한 곳). 프롬프트 · 프리팹 기준:
  - 바닥에 눕는 레이어(고리 · 지면 빛)는 루트 기준 로컬 Y **0 이상**이면 타일 위에 보인다(`vfx_emp_pulse`의 `Pulse_Ring` 0.03 · `Pulse_Ring_2` 0.04 · `Ground_Glow` 0.02는 루트 0이던 때 가려졌다).
  - 카메라를 보는 빌보드(섬광 등)는 아래 가장자리가 타일 아래로 내려가지 않게 **중심 높이 ≥ 0.05 + (크기 ÷ 2) × cos 55°**(카메라 X축 55° 기울기)로 잡는다. `vfx_emp_pulse` `Core_Flash`(크기 1.2)는 로컬 Y 0.05 → **0.35**로 올렸다 — 루트 0.06과 합쳐 0.41로, 이 식의 약 0.39보다 높다(문서 담당 계산 — 게임 화면 실측 아님). `Static_Sparks` 방출 모양 위치도 0.05 → 0.1.
  - **서브 이미터는 Transform 위치가 아니라 부모 입자가 죽은 자리에서 생긴다.** 포격은 포탄(Shell)이 루트 높이(0.06)에서 사라지고 착탄층이 모두 그 소멸(Death) 서브 이미터라 섬광 · 불덩이 · 연기 아래가 가려졌다. 그래서 서브 이미터의 **방출 모양(Shape) 위치**로 올렸다 — `Impact_Flash` 방출 모양 켜기 · Sphere 반경 0 · Y 0.35, `Fireball` · `Smoke` Y 0.45(`0cd23ea7`, 크기 0.5~1.5 그대로). 이 위치가 실제로 적용되는지는 화면 미확인 — 사용자 육안 테스트 대기([EMP Task Plan 11절](../_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md#11-implementation-and-user-test) 11-6). 바닥층(`Shock_Ring` · `Scorch` · `Target_Marker`)은 0.06 이상이라 그대로, `Sparks` · `Debris`는 중력으로 땅에 떨어져 사라지는 것이 현재 모양이다.
  - 출처: [EMP Task Plan 11절](../_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md#11-implementation-and-user-test) 11-3(`0d5d43a3`). 판정 · 피해 · 동기화와 무관한 화면 전용 값이다.

**11. 방어탑 상태 VFX — EMP 무력화(V6) 재생 계약 (2026-11-09 추가)**

출처: [EMP Task Plan 11절](../_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md#11-implementation-and-user-test)(`6c97c6f1`, 사용자 테스트 PASS 2026-11-09). 규칙: [건물 규칙](../GameSystemRules/GameSystemRules_Buildings.md) 「방어 타워 시스템」 규칙 13 · [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 27. 이 항목은 **지금 코드가 하는 일**을 적은 것이다.

- 연결 칸은 스킬 자산이 아니라 `BuildingEffectConfig`의 **「방어탑 무력화 상태 VFX」 목록**(`_towerDisabledPresets` — 종족 한 줄마다 EffectPreset)이다. 지금 세 종족 모두 같은 프리팹 `vfx_emp_disabled`를 담은 프리셋 3개(`EffectPreset_EmpDisabled_Human` · `_Spirit` · `_Transcendence`)다. 탑 공격 프로필(`_towerAttackProfiles`)과는 별개 칸이다.
- 재생 위치 = **탑 GameObject 위치**(이미 그 화면 좌표, 건물 높이 오프셋 포함) + 프리셋 위치 보정의 **Y만**, 회전 없음, 배율 = 프리셋 `Scale Multiplier`. X · Z 보정은 쓰지 않는다 — 상대 Human CannonTower는 180° 돌아가 있어 어긋나기 때문이다(건물 규칙 「방어 타워 시스템」 규칙 11). 지금 값은 세 프리셋 모두 보정 0 · 배율 1(탑 높이 측정 전 — 측정 뒤 값만 바꾼다).
- 프리팹은 **모든 파티클 Looping ON**이어야 한다 — 코드가 무력화 시간 동안 켜 두고 끝에 멈춘다. 정지는 둘: 시간 끝 · 경기 종료 = **새 입자만 멈춤**(이미 나온 입자는 제 수명대로 사라진다 — `vfx_emp_disabled` 최대 수명 0.8초라 꼬리 ≤ 0.8초), 무력화 중 탑 파괴 · 철거 = **입자까지 즉시 지움**. 그래서 입자 수명을 늘리면 꼬리도 길어진다.
- 같은 탑에 다시 걸리면 이펙트를 다시 시작하지 않고 끝 시각만 늘린다(끊김 없음). 탑이 다시 가동될 때의 연출은 없다.
- 풀 항목은 탑의 자식으로 붙지 않는다(탑 파괴 때 함께 사라지지 않게). 양쪽 화면 같은 탑에 재생되며, 순수 Client 화면은 전송 지연만큼 늦게 시작 · 끝난다.

**12. 유닛 강화 상태 VFX — 강화 스킬(타입 C) 재생 계약 (2026-11-11 추가)**

출처: [지원 스킬 1차 강화 Task Plan 11절](../_Tasks/2026-11-10/04_20_support-buff-skills-status-vfx/Plan.md#11-implementation-and-user-test)(`06bf59f` · `e5d7020`, 사용자 테스트 PASS 2026-11-11). 규칙: [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 「강화 상태 VFX」 · 13 · 25. 이 항목은 **지금 코드가 하는 일**을 적은 것이다. 해당 VFX는 지원 스킬 기획 Plan 2-1의 V17 · V18 · V20 · V21(지금 모두 미제작).

- 연결 칸은 EffectPreset이 아니라 **스킬 자산**(`SkillDefinition`)의 「강화 상태 VFX」 세 칸 — 프리팹 · **크기 배율**(0 이하는 1) · **위치 보정**(몸 회전 기준 로컬)이다. 스킬마다 따로라 종족별로 다른 그림을 넣는다. 비어 있으면 효과만 걸리고 진단 로그 `BuffVfxSkipped Reason=NoPrefab` 1줄이 남는다.
- 프리팹은 위 1번의 **상태 이펙트 계약**을 지킨다. 게임은 재생 전에 **모든 파티클 Looping ON · Stop Action None**(1개 이상)을 검사하고 어기면 재생하지 않는다(`EffectManager.CheckUnitBuffLoopContract`, `Reason=LoopContract`). Scaling Mode Hierarchy는 회귀 스위트(B-6)가 검사한다. 모양은 위 2번(발밑 pivot · 반경 0.25 · 높이 약 1.0)을 따른다.
- 크기 = 프리팹 원본 × 스킬 크기 배율 × 유닛 크기 표(`UnitEffectConfig` 「상태 이펙트 크기 맞춤」 — 화상 · 독 · 힐과 같은 표) 균등 배율. 위치 = 몸 발밑 + 몸 회전 × (스킬 위치 보정 + 크기 표 발밑 보정), 회전 = 몸 회전. 크기 표는 시작 때 1번만 읽는다.
- 매 프레임 그 유닛의 보이는 몸을 따라가며, 읽기 직전 `ProjectNow()`를 부른다(위 2번 「코드 계약 — 표현 pose를 저장해 매 프레임 읽는 소비자」). 풀 항목은 유닛의 자식으로 붙지 않는다.
- 정지: 지속시간 끝 · 경기 종료 = **새 입자만 멈춤**(꼬리는 마지막 자리에서 사그라진다 — 입자 수명이 곧 꼬리 길이), 유닛 사망 · 재경기 = **입자까지 즉시 지움**. 같은 스킬을 다시 쓰면 다시 시작하지 않고 끝 시각만 늘린다. 한 유닛에 서로 다른 강화 스킬 이펙트가 함께 붙을 수 있다(기록 열쇠 = 유닛 + 시전 팀 + 슬롯).
- 양쪽 화면에 재생된다. 각 화면이 발동 알림을 받은 순간 그 화면에서 살아 있는 대상 팀 유닛에 붙이므로, 순수 Client 화면은 전송 지연만큼 늦게 시작 · 끝난다.
- 확인 범위(2026-11-11): 기존 힐 프리팹(`vfx_bloomfairy_heal`, 크기 2)을 전술 지령 칸에 임시로 넣어 붙이기 · 따라가기(반전 Client 포함) · 만료 꼬리 정지 · 사망 즉시 정지를 실기 로그와 육안으로 확인한 뒤 비웠다. 경기 종료 · 재경기 정지는 미관측.
- *(2026-11-11 — 칸 이름이 「유닛 상태 VFX」로 바뀌었다(Inspector 헤더 · 스킬 규칙 7). 같은 칸을 지속 상태 구역도 쓴다 — 아래 13번.)*
- *(2026-11-16 — 대지의 갑주(V19, 받는 피해 감소 — 새 상태 종류)도 이 계약 그대로 쓴다. 코드 변경 없이 같은 장치가 붙이고 뗀다. 임시 `vfx_bloomfairy_heal`로 붙이기 7/7 · 사망 즉시 정지 · 만료 꼬리 정지를 확인한 뒤 비웠다 — [지원 스킬 새 상태 Task Plan 12절](../_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#12-stage-a-result). 전술 지령의 생산 속도에는 유닛 이펙트가 없다.)*
- *(2026-11-17 — 재생의 뿌리(V22 유닛 몫, 새 상태 종류 `Regen`)도 이 계약 그대로 쓴다. 지속 회복(`HealOverTime`) 종류는 이 장치가 건너뛰므로 재생은 새 종류로 둔 것이다. 임시 `vfx_bloomfairy_heal`로 붙이기 · 사망 즉시 정지 · 만료 꼬리 정지 · Client 대상 수 일치를 확인했다 — [지원 스킬 새 상태 Task Plan 14절](../_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#14-stage-b-result).)*

**13. 지속 상태 구역 VFX — 구역 VFX(V3 · V9) · 유닛 구역 VFX(V4) 재생 계약 (2026-11-11 추가)**

출처: [지속 상태 구역 Task Plan 11-7](../_Tasks/2026-11-10/16_02_support-skill-persistent-zones/Plan.md#11-7-final-result)(`43c7c16`, 사용자 테스트 PASS 2026-11-11). 규칙: [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 「구역 VFX」 · 「유닛 상태 VFX」 · 28 · 25. 이 항목은 **지금 코드가 하는 일**을 적은 것이다. 해당 VFX는 지원 스킬 기획 Plan 2-1의 V3(바닥 얼음) · V9(호박색 수액 바닥) · V4(유닛 얼음 상태) — 지금 모두 미제작.

- **구역 VFX(바닥):** 스킬 자산의 「구역 VFX」 칸 하나(프리팹). 구역이 남아 있는 동안 조준 지점 바닥에 반복 재생한다 — 위치 = 조준 좌표(뒤집힌 화면은 X · Z만 반전) + 지면 높이 0.06(위 10번), 회전 없음, 크기 = 프리팹 원본 × 「판정 반경 ÷ 기준 반경」(기준 반경은 발동 VFX 칸과 **같은 값을 같이 쓴다** — 따로 두는 칸은 없다). 지금 두 스킬은 반경 2 · 기준 반경 2라 배율 1이다. 그래서 **구역 VFX는 반경 2(지름 4)의 원에 맞춰** 만든다. 유닛을 따라가지 않는다(바닥 고정).
- **유닛 구역 VFX(몸):** 위 12번의 「유닛 상태 VFX」 칸(프리팹 · 크기 배율 · 위치 보정)을 그대로 쓰고, 크기 · 위치 · 따라가기 · `ProjectNow()` 규칙도 12번과 같다(유닛 크기 표 균등 배율). 다른 점은 **언제 붙고 떨어지는가**뿐이다: 구역에 들어오면 붙이고, 나가면 · 구역이 끝나면 떼며, 같은 스킬 구역이 겹쳐도 한 유닛에 하나만 붙는다(마지막 구역에서 나갈 때 뗀다). 수액 늪은 이 칸을 비워 둔다(기획에 수액 상태 VFX가 없다 — 같은 Task Z-14).
- 두 프리팹 모두 위 1번의 **상태 이펙트 계약**(모든 파티클 Looping ON · Stop Action None, 1개 이상)을 지킨다. 게임은 재생 전에 같은 검사 함수로 확인하고 어기면 재생하지 않는다(`EffectManager.CheckUnitBuffLoopContract`, 진단 `Reason=LoopContract`). 회귀 스위트 Z-T9는 칸이 채워져 있을 때만 이 계약을 본다.
- 정지: 구역 시간 끝 · 경기 종료 · **유닛이 구역을 나감** = **새 입자만 멈춤**(꼬리는 입자 수명만큼), 유닛 사망 · 재경기 = **입자까지 즉시 지움**. 시전 건물이 파괴 · 철거돼도 구역 VFX는 시간까지 남는다(규칙 28).
- 양쪽 화면에 재생된다. 구역 VFX는 발동 알림을 받은 순간부터 그 화면의 타이머로 끝나고, 유닛 구역 VFX는 서버의 구성원 변경 알림(들어온 · 나간 유닛)으로 붙고 뗀다 — 순수 Client 화면은 전송 지연만큼 늦다.
- 칸이 비어 있으면 효과만 동작하고 진단 `[SKILL-ZONE]` `ZoneVfxSkipped` / `UnitZoneVfxSkipped` `Reason=NoPrefab`(Warn) 1줄씩 남는다(정상).
- 확인 범위(2026-11-11): 서리 감옥 칸에 임시로 `vfx_emp_disabled`(구역) · `vfx_bloomfairy_heal`(유닛)을 넣어 구역 VFX의 자리 · 높이 · 배율 1 · 양쪽 화면(뒤집힌 Client 포함) · 만료 꼬리 정지, 유닛 구역 VFX의 진입 부착 · 만료 꼬리 정지 · 사망 즉시 정지를 실기 로그로 확인한 뒤 비웠다(`92a1fc8`). **유닛이 구역을 나갈 때의 정지와 재경기 정리는 미관측** — 서리에서 언 유닛은 스스로 나가지 못하고, 수액 늪은 유닛 칸이 비어 있다. `vfx_emp_disabled`는 탑 지붕 스파크용이라 바닥 구역 모양과 다르다 — 경로 확인용이었을 뿐이다.

**14. 건물 상태 VFX — 신목의 각성 쉴드(V14 건물 몫) · 전술 지령 생산 건물(V17 건물 몫) 재생 계약 (2026-11-17 추가)**

출처: [지원 스킬 새 상태 Task Plan 13절](../_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#13-stage-c-result)(`1bd5669` · `74e8624`, 사용자 테스트 PASS 2026-11-17). 규칙: [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 「건물 상태 VFX」 · 13 · 25. 이 항목은 **지금 코드가 하는 일**을 적은 것이다. 단계 B(재생의 뿌리 건물 재생 — V22 건물 몫)도 같은 칸 · 장치를 쓴다 — 대상은 「건물 각각」 규칙(발동 순간 아군 건물), 코드 변경 없이 붙었다([지원 스킬 새 상태 Task Plan 14절](../_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#14-stage-b-result)). *(2026-11-17 갱신 — 직전 「… 쓸 예정이다.」)*

- 연결 칸은 **스킬 자산**(`SkillDefinition`)의 「건물 상태 VFX」 세 칸 — 프리팹 · **크기 배율**(스킬 하나에 하나 — 건물 종류별 표 없음) · **높이 보정(Y만)**. EMP 탑 무력화(위 11번 — `BuildingEffectConfig` 종족 프리셋)와는 별개 칸 · 별개 장치(`BuildingStatusVfxPresenter`)다.
- **어느 건물에 붙나:** 「건물 각각」 효과가 있는 스킬(신목의 각성)은 발동 알림을 받은 순간 그 화면의 살아 있는 대상 팀 건물 전부(그 뒤 새 건물 없음). 팀 생산 속도 스킬(전술 지령)은 대상 팀의 **생산 건물 전부**(`BuildingTypeHelper.IsProductionBuilding` — 1 · 2 · 3단계 형태)이며, 효과 중 새로 짓거나 업그레이드한 생산 건물에도 남은 시간만큼 붙는다(진단 `BuildingVfxAttachedLate Reason=Built/Upgraded`). 성 · 스킬 건물처럼 생산 건물이 아닌 건물에는 붙지 않는다.
- 위치 = **건물 GameObject 위치**(이미 그 화면 좌표 + 건물 높이 오프셋 — 뒤집힌 화면도 그대로 맞다) + 높이 보정. 회전 없음. 건물은 움직이지 않으므로 따라가기는 없다. 크기 = 프리팹 원본 × 스킬 크기 배율 — **건물마다 크기가 달라도 같은 크기로 붙으므로** 가장 흔한 건물 크기에 맞춰 만들고, 어색하면 프리팹이 나온 뒤 종류별 표를 검토한다(같은 Task 결정 S-12).
- 프리팹은 위 1번의 **상태 이펙트 계약**(모든 파티클 Looping ON · Stop Action None, 1개 이상)을 지킨다. 어기면 재생하지 않고 `BuildingVfxSkipped Reason=LoopContract`(Warn).
- 정지: 지속시간 끝 · 경기 종료 = **새 입자만 멈춤**(꼬리 = 입자 수명), 쉴드 깨짐 · 건물 파괴 · 철거 · 업그레이드(옛 건물) · 재경기 = **입자까지 즉시 지움**. 같은 스킬을 다시 쓰면 다시 시작하지 않고 끝 시각만 바꾼다. 한 건물에 서로 다른 스킬 이펙트가 함께 붙을 수 있다(기록 열쇠 = 건물 + 시전 팀 + 슬롯). 풀 항목은 건물의 자식으로 붙지 않는다.
- 양쪽 화면에 재생된다(발동 알림 재사용 — 새 전송 없음). 쉴드 깨짐만 서버 알림으로 즉시 정지한다. 순수 Client 화면은 전송 지연만큼 늦게 시작 · 끝난다.
- 칸이 비어 있으면 효과만 걸리고 `[SKILL-BVFX]` `BuildingVfxSkipped Reason=NoPrefab`(Warn) 1줄이 남는다(정상).
- **유닛 쉴드(V14 유닛 몫)** 는 위 12번 「유닛 상태 VFX」 칸 · 장치를 그대로 쓰고, 쉴드가 깨지면 그 유닛 이펙트를 **즉시** 지운다(서버 깨짐 알림 — `BuffVfxStopped Path=ShieldBroken Immediate=True`).
- 확인 범위(2026-11-17): 임시 프리팹(유닛 칸 `vfx_bloomfairy_heal` 배율 2 · 건물 칸 `vfx_emp_disabled` 배율 1)으로 신목의 각성 멀티 1경기(깨짐 즉시 정지 · 만료 꼬리 · Host · Client 같은 정지)와 전술 지령 싱글 2회(생산 건물만 · 효과 중 새로 지은 · 업그레이드한 생산 건물에 붙음 · 만료 꼬리)를 로그로 확인했다. 임시 프리팹은 단계 C 정리 커밋에서 비운다. 경기 종료 · 재경기 정리, 대상 건물 파괴 · 업그레이드 때 쉴드 이펙트 정지, Client 화면의 전술 지령 건물 이펙트는 미관측.

**15. 공습 VFX — 직선 경고 · 폭격 1회분(V8) 재생 계약 (2026-11-18 추가)**

출처: [공습 Task Plan 16절](../_Tasks/2026-11-17/09_12_support-skill-air-strike/Plan.md#16-final-result)(`c7280c4` L-5, 사용자 테스트 PASS 2026-11-18). 규칙: [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 「발동 VFX」 · 「폭격 VFX」 · 29 · 25. 이 항목은 **지금 코드가 하는 일**을 적은 것이다. 해당 VFX는 지원 스킬 기획 Plan 2-1의 V8 — **미제작, 두 칸 모두 비어 있다.**

- 연결 칸은 **스킬 자산** `Skill_Human_AirStrike`(`SkillDefinition`)의 두 칸 — 「발동 VFX」 = **직선 경고**, 「폭격 VFX」 = **폭격 1회분**. 같은 자산의 「기준 길이」(지금 6) = 경고 프리팹이 만들어진 직선 길이다. 위 10번의 「기준 반경」은 공습에서 쓰지 않는다.
- **직선 경고:** 발동 알림을 받은 순간 1번 재생한다. 위치 = 직선 가운데(시작점 + 방향 × 맵 안 유효 길이 ÷ 2), 회전 = 프리팹의 앞(로컬 **+Z**)이 직선 방향을 보게, 배율 = **길이 방향(Z)만** 「맵 안 유효 길이 ÷ 기준 길이」(X · Y는 1 — 기준 길이가 0 이하면 1). 그래서 프리팹은 **가운데 원점 · 앞(+Z) 방향으로 길이 6 · 폭 2**(자산의 길이 · 폭과 같은 값)에 맞춰 만든다. **폭은 늘어나지 않는다** — 폭 2로 고정해 만든다. 맵 끝에서 잘린 직선은 Z만 줄어든다(예: 유효 길이 3 → Z 0.5배).
- **폭격 1회분:** k번째 폭격 시각(받은 시각 + 착탄 지연 + k × 폭격 간격 — 지금 0.4 · 0.6 · 0.8 · 1.0 · 1.2초)마다 1번, k번째 구간 중 맵 안 부분의 가운데에 직선 방향으로 돌려 **원본 크기**로 재생한다. 그래서 폭격 프리팹은 **원하는 화면 크기 그대로** 만든다(지금 구간 길이 = 6 ÷ 5 = 1.2, 폭 2). 맵 밖 구간 폭격은 재생하지 않는다(서버도 건너뛴다).
- **두 칸 모두 1회 재생** — 모든 파티클 **Looping OFF**(재생 뒤 풀로 돌아간다) · Scaling Mode **Hierarchy**. 칸이 채워지면 회귀 스위트 LS-T9 ⑥이 이 계약을 검사한다(빈 칸은 통과). 위 1번 · 12~14번의 상태 이펙트(Looping ON)와 반대다.
- 피해 시각은 프리팹이 아니라 코드(착탄 지연 · 폭격 간격)가 정한다 — 폭격 프리팹의 폭발 순간을 재생 시작 직후에 둬야 피해 시각과 맞는다(위 10번 「피해 시각」과 같은 사정, 코드 검사 없음).
- 지면 높이 0.06(위 10번)을 두 재생 모두에 더한다. 양쪽 화면 같은 자리 · 같은 방향(뒤집힌 화면은 위치 · 방향 모두 뷰로 바꾼다), 순수 Client 화면은 전송 지연만큼 늦게 시작한다. 경기가 끝나면 아직 재생하지 않은 폭격 연출은 버린다.
- 칸이 비어 있으면 피해만 들어가고 진단 `[SKILL-VFX]` `ActivationVfxSkipped Reason=NoPrefab`(경고) · `[SKILL-LINE]` `LineVfxStrikeSkipped Index=0 Reason=NoPrefab`(폭격) 1줄씩 남는다(정상).
- 확인 범위(2026-11-18): 임시 프리팹(경고 칸 `vfx_emp_pulse` · 폭격 칸 `vfx_flightfacility_bombardment`)으로 Host · Client 경고 · 폭격 재생 수, 뒤집힌 Client 방향, 맵 밖 폭격 건너뜀, 경기 종료 때 남은 연출 버림을 실기 로그로 확인한 뒤 비웠다. 두 임시 프리팹은 직선 모양이 아니라(EMP 원형 펄스 · 포격 7발) **직선 모양 · 폭 · 화면 크기는 검증되지 않았다** — 경로 확인용이었을 뿐이다.

**16. 메테오 VFX — 바닥 예고 · 떨어지는 몸체 · 착탄 폭발(V2) 재생 계약 (2026-11-18 추가)**

출처: [메테오 Task Plan 14절](../_Tasks/2026-11-18/03_34_support-skill-meteor/Plan.md#14-final-result)(`0f9b091`, 사용자 테스트 PASS 2026-11-18). 규칙: [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 「발동 VFX」 · 「착탄 예약 연출」 · 11 · 25. 이 항목은 **지금 코드가 하는 일**을 적은 것이다. 해당 VFX는 지원 스킬 기획 Plan 2-1의 V2 — **몸체 `vfx_meteor_body` 제작됨(커밋 `dd9f577` · `43dbf22`) · 몸체 칸 연결됨(`36f5d60`) · 실기 확인 기록 없음 · 기획과의 규격 차이: 바위 구체(Rock_Core) 없음 · 카메라 쪽 당김 값 없음. 착탄 `vfx_meteor_impact` 제작됨 · 미연결(`ce1cd2f`). 예고는 `vfx_meteor_fall` 파생판을 별도 작업으로 만든다(미제작) — 예고 · 착탄 칸은 비어 있다.** *(2026-11-30 — 직전 「미제작, 세 칸 모두 비어 있다」. 근거: [코드 생성 에셋 시험 Research 4-2](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Research.md) · [Plan 13절](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result))* 기획 · 크기 규격 · 만드는 순서는 [스킬 VFX 기획](SkillVFXDesign.md) V2 절.

- 연결 칸은 **스킬 자산** `Skill_Spirit_Meteor`(`SkillDefinition`)의 칸들 — 「발동 VFX」 = **바닥 예고**(기준 반경 2), 「착탄 예약 연출」의 **예고 기준 시간**(지금 1.5) · **떨어지는 몸체 VFX** · **몸체 시작 보정**(지금 X −3 · Y 6 · Z 2) · **몸체 회전 보정**(지금 0) · **착탄 VFX**. 세 프리팹 칸 중 하나라도 채워져야(타입 A · 착탄 지연 > 0) 이 경로를 탄다 — 포격은 세 칸이 비어 위 10번 원형 재생 그대로다.
- **바닥 예고:** 발동 알림을 받은 순간 1번. 위치 = 조준점 + 지면 높이 0.06(위 10번), 회전 없음, 크기 = 루트 한 배율 「판정 반경 ÷ 기준 반경」(위 10번과 같은 계산). **재생 속도 = 예고 기준 시간 ÷ 착탄 지연**(0.1~10배로 제한, 값이 잘못되면 1 — 지금 1.5 ÷ 1.5 = 1). 바꾼 속도는 그 풀 항목이 풀로 돌아갈 때 원래대로 돌아간다. 그래서 예고 프리팹은 **「예고 기준 시간」(지금 1.5초) 동안 줄어들어 착탄 순간 끝나도록** 만들고, 그 시간을 자산 칸에 적는다 — 착탄 지연을 바꾸면 코드가 속도를 맞춘다.
- **떨어지는 몸체(반복 프리팹 — 새 유형):** 발동 알림을 받은 순간 시작한다. 출발 = 조준점 바닥 + 몸체 시작 보정, 도착 = 조준점 바닥, 착탄 지연 동안 **곧게(선형)** 옮긴다. 시작 보정은 **화면 기준**(X 오른쪽 · Y 위 · Z 화면 위쪽)이라 뒤집힌 화면에서도 같은 쪽 하늘에서 떨어져 보인다. 회전 = 프리팹의 앞(로컬 **+Z**)이 이동 방향을 본 뒤 회전 보정만큼 더 돈다. 크기 = **프리팹 원본(루트 배율 1 고정)** — 반경이 바뀌어도 몸체는 커지지 않는다. 착탄 시각에 **꼬리 정지**(새 입자만 멈추고 남은 입자는 제 수명대로 사라진다 — 입자 수명이 곧 꼬리 길이).
  - 프리팹은 위 1번 **상태 이펙트 계약**(모든 파티클 Looping ON · Stop Action None, 1개 이상)을 지킨다 — 재생 전에 검사하고 어기면 재생하지 않는다(`MeteorVfxSkipped Slot=Body Reason=LoopContract`). 반복 프리팹은 스스로 풀에 돌아오지 않으므로 코드가 **확인 번호**로만 멈춘다.
  - **안전 마감:** 코드가 멈추지 못한 경우를 대비해 풀 항목이 **착탄 지연 + 0.5초** 뒤 스스로 꼬리 정지한다(진단 `Reason=Timeout, Source=PoolItem` — 정상 경로 0건). 재사용된 항목에는 옛 마감이 남지 않는다.
  - 몸 안의 바위 구체만 착탄 때 즉시 지우는 처리(자식 이름 계약)는 없다 — 프리팹이 생긴 뒤 정한다(같은 Task O-11). *(2026-11-30: 지금 몸체 프리팹에는 바위 구체가 없어 해당 없음)* 이동 곡선(가속) · 끝 높이도 프리팹이 생긴 뒤(O-5).
- **착탄 폭발:** 「받은 시각 + 착탄 지연」에 1번(위 15번 폭격 1회분과 같은 시각 예약). 위치 = 조준점 바닥, 회전 없음, 크기 = 「판정 반경 ÷ 기준 반경」.
- **예고 · 착탄 폭발은 1회 재생** — 모든 파티클 Looping OFF. 칸이 채워지면 회귀 스위트 M-T1이 예고 · 착탄은 반복 없음, 몸체는 반복 계약을 검사한다(빈 칸은 통과). 판정 반경에 맞춰 키우므로 모든 레이어를 Scaling Mode **Hierarchy**로 둔다(위 10번과 같은 이유 — 코드 검사 없음).
- 정지 · 정리: 경기 종료 = 몸체 꼬리 정지 · 재생 전 착탄 폭발 버림, 맵 다시 불러오기(재초기화) = 몸체 즉시 정지 · 착탄 폭발 버림(`MeteorVfxDropped`). 양쪽 화면 같은 자리, 순수 Client 화면은 전송 지연만큼 늦게 시작한다. 서버 착탄 피해는 서버 틱만큼 늦을 수 있다.
- 칸이 비어 있으면 피해 · 화상만 들어가고 진단 `[SKILL-METEOR]` `MeteorVfxSkipped Reason=NoPrefab` 1줄씩 남는다(정상).
- 확인 범위(2026-11-18): 임시 프리팹(예고 칸 `vfx_meteor_fall` · 몸체 칸 `vfx_infernospirit_tracer` · 착탄 칸 `vfx_infernospirit_impact`)으로 멀티 4회 — Client 화면 예고 → 몸체 → 착탄 4회 재생, 몸체 정지 사유 매번 착탄(`Reason=Impact`), 안전 마감(`Timeout`) 0건을 실기 로그로 확인한 뒤 비웠다. 임시 프리팹은 메테오 모양이 아니다 — **모양 · 크기 · 비스듬한 궤적의 보기 좋음은 검증되지 않았다**(경로 확인용). 안전 마감 실제 발화 · 경기 종료 · 재초기화 정리 · 재생 속도 1이 아닌 경우는 미관측(재생 속도는 자가 검증 M-T9).

**17. 범위 스킬 VFX의 크기 규격 — 피해 영역 = VFX 크기 (2026-11-18 추가)**

출처: 메테오 예고 크기 조사와 사용자 결정 — 사용자 질문 「워닝사인이 조준UI와 크기가 조금 다른거같은데」, 결정 원문 「vfx 제작할떄 크기에 맞춰서 진행해보자 피해영역에 맞게 크기를 조절하는게 중요하다고생각해」([메테오 Task Plan 14-4](../_Tasks/2026-11-18/03_34_support-skill-meteor/Plan.md#14-4-warning-size)). **새로 정한 제작 기준**이다(위 10번은 코드 동작, 이 항목은 프리팹을 어떻게 만들지). 원형 범위로 피해 · 상태를 주는 **모든 스킬 VFX**(바닥 예고 · 착탄 · 구역 · 범위 경고)에 적용한다. 스킬별 적용은 [스킬 VFX 기획](SkillVFXDesign.md).

- **기준 반경 R0 = 그 프리팹이 만들어진 판정 반경**(스킬 자산 「기준 반경」 — 지금 원형 스킬은 모두 2). 서버는 대상 **타일 중심**과 조준점의 거리가 R0 이하인지로 판정하고, 조준 원도 반경 R0에서 끝난다(아래 조사 수치).
- **고정 링의 가장 진한 선의 바깥 가장자리 = R0.** 링 선의 가운데가 아니라 **바깥 가장자리**를 R0에 맞춘다 — 가운데를 R0에 두면 선 두께의 절반만큼 판정보다 커 보인다.
- **흐린 꼬리(번짐 · 글로우 · 연기 가장자리)는 R0 × 1.05 이하.** 눈에 보이는 가장 바깥이 판정보다 5%를 넘게 나가지 않게 한다.
- **입자 크기 = 2 × R0 ÷ q.** q = 텍스처 반폭에서 링 띠의 **바깥 가장자리**가 있는 비율(알파 기준, 0~1). 위 5번 「크기를 정하기 전에 텍스처를 잰다」와 같은 방식이다 — 예: 띠 바깥 가장자리가 반폭의 0.8에 있으면 입자 크기 = 2 × 2 ÷ 0.8 = 5.0.
- **안쪽 채움 빛은 R0 × 0.9 이상까지** 덮는다 — 가장자리 링만 있고 안이 비면 범위 안쪽이 「안 맞는 곳」처럼 보인다.
- **수축(줄어드는) 링의 시작 크기 = 고정 링과 같은 크기.** 시작부터 고정 링보다 크면 처음 몇 프레임이 판정보다 커 보인다.
- **Scaling Mode Hierarchy · 회전 없음**으로 만든다 — 게임이 루트 한 배율(판정 반경 ÷ 기준 반경)로 키우고 회전 없이 재생한다(위 10번). 바닥에 눕는 레이어의 높이는 위 10번 「지면 높이 0.06」을 따른다.
- **바닥에 눕힌 층(Horizontal Billboard)은 보이는 폭 = Start Size ÷ √2 — Start Size를 × 1.414로 둔다.** 수평 빌보드에서는 Start Size가 입자 사각형의 **대각선**이 되어 한 변(보이는 폭)이 약 0.707배가 된다. 그래서 위 「입자 크기 = 2 × R0 ÷ q」로 구한 값을 바닥 층에 쓸 때는 **× 1.414**한다(예: R0 2 · q 0.94 → 4.2553 → Start Size 6.0179). 카메라를 보는 빌보드는 보정하지 않는다. *(2026-11-30 추가)*
  - 근거: 코드 생성 에셋 시험의 크기 탐침 — 같은 Start Size 4.0이 카메라 빌보드 폭 4.00, 수평 빌보드 폭 2.82. 보정 뒤 예고 링 바깥 가장자리 2.03 vs 같은 캡처의 기준선 2.02(메인 세션 전달값 — scratchpad 캡처 판독, [Plan 13-7](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result)).
  - 한계: Xvfb + Mesa **소프트웨어 렌더** 캡처에서 잰 값이다. **실기기 GPU에서 같은지는 미확인**, Unity 문서로 확인하지 않았다.
- **Max Particle Size(렌더러의 화면 크기 상한) 확인** — 입자가 화면에서 이 상한(화면 대비 비율)보다 커지면 잘려 작게 그려진다. 큰 링 한 장을 쓰는 프리팹은 확대(줌 인)한 화면에서 링이 줄어 보이지 않는지 상한 값을 확인한다. 이번 조사에서는 이 영향을 화면으로 확인하지 않았다.
- **조사 수치(2026-11-18, 문서 담당이 메인 세션 전달값으로 정리 — 화면 실측 아님):** 서버 판정 = 타일 중심 거리 ≤ 2.00(`UnitCombatUseCase.cs` 2589~2607 · 2786~2815). 조준 원 = 진한 테두리 1.86~1.97 · 끝 2.00(`SkillAimReticle.cs` 142~157, `Game.unity` 배수 1). 임시 예고 `vfx_meteor_fall` 링 = 정점 2.00 · 절반 밝기 띠 1.70~2.31 · 흐린 꼬리 2.75(입자 5.56 × 텍스처 정점 0.72). → **기준 반경 · 배율은 맞고, 링이 2를 가운데로 둔 띠라 조준 원보다 커 보인 것**이다(결함 아님 — 프리팹 모양 문제). 위 규격을 지키면 링 바깥 가장자리가 조준 원 끝(2.00)과 맞는다. **[🔴 2026-11-30 재검증 필요 — 원문 보존]** 위 `vfx_meteor_fall` 수치는 Start Size(5.56)를 보이는 폭으로 놓고 계산했다. 그런데 fall 링 3층(`Warn_Outer_Ring` · `Warn_Countdown_Ring` · `Warn_Fill`)은 렌더 모드 2(바닥에 눕힌 층 — 문서 담당 YAML 확인)라 위 「÷ √2」 발견을 따르면 실제 보이는 크기는 더 작을 수 있다. 그러면 「조준 원보다 커 보였다」는 이 분석의 결론도 다시 봐야 한다. 실기기에서 ÷ √2가 성립하는지가 미확인이므로 **어느 쪽인지 지금은 단정하지 않는다** — fall 파생 예고 프리팹 작업에서 크기를 잰다.
- **적용 범위 (2026-11-23 사용자 결정):** **착탄 폭발 · 파편처럼 순간적인 연출은 결정 25(판정 반경을 10% 이내로 넘는 것 허용)**, **예고 링 · 구역 경계처럼 범위 경계를 보여 주는 표시는 이 규격(가장 진한 선 바깥 가장자리 = R0, 흐린 꼬리 ≤ R0 × 1.05)**을 적용한다. 수치는 잠정 — VFX를 만든 뒤 게임에서 보며 조정한다. 사용자 「착탄 폭발 크기 기준은 우선 추천대로 진행하고 vfx만들어서 조정해보자」 · 「추천대로 하라는건 너가 제안하는대로 하겠다는거니까 적절히 맞춰서 진행해줘」(메인 세션 제안 채택). 상세는 [스킬 VFX 기획](SkillVFXDesign.md) 2-2.
- 공습(위 15번)은 원형이 아니라 **직선 길이 6 · 폭 2**가 판정이다 — 같은 원칙(보이는 가장 진한 경계 = 판정 경계, 번짐 5% 이내)을 길이 · 폭에 적용한다.

#### 상태 이펙트 크기 측정 도구 (2026-10-19 추가)

화상·독·힐처럼 유닛에 붙는 이펙트의 크기를 유닛 몸집에 맞추려면 먼저 유닛별 몸 크기 표가 있어야 한다. 이 표를 채우는 에디터 도구다.

- **파일·메뉴:** `Assets/Editor/Tools/UnitRecipientFitMeasureTool.cs` · 메뉴 `Hexiege/Effects/Measure Unit Recipient Fit`.
- **무엇을 쓰나:** 생산 유닛 프리팹의 몸을 재서 `Assets/_Project/Resources/Config/UnitEffectConfig.asset`의 「상태 이펙트 크기 맞춤」 표(`_recipientFits`)에 유닛별 `radius`(반경)·`height`(키)·`footOffset`(발밑 가운데 보정)을 쓴다. Inspector에서 넣은 `manualScale`(수동 배율)은 지우지 않고, 표에 없던 유닛은 `manualScale` 0(자동)으로 새 줄을 만든다. 실행 전에 확인 창을 띄우며 프리팹·씬은 수정하지 않는다. 게임은 이 표만 읽는다.
- **언제 다시 실행하나:** 유닛 모델·프리팹(중간 메시 포함)의 스케일이 바뀌었을 때, 새 유닛 종류가 추가됐을 때. 이펙트 크기를 조금 바꾸고 싶을 때는 다시 재지 않고 EffectPreset의 `Scale Multiplier` · `Local Position Offset`이나 `manualScale`로 맞춘다.
- **정상 값 확인:** Pistoleer 키 약 0.34m(현재 표 0.342). 키가 1.2m를 넘거나, 반경이 0.43m(헥스 타일 폭의 절반)를 넘거나, 키가 0.1m보다 작으면 도구가 측정 오류 의심 경고를 남긴다. 사람형 유닛이 3~5배로 나오면 2026-10-13 스케일 버그(중간 메시 스케일 누락, `84b6ff2a`에서 수정)와 같은 모양이므로 표를 쓰기 전에 의심한다.
- **유지 근거:** 이 도구는 WORKFLOW [5-2] 「에디터 스크립트 최소 유지 기준」의 유지 대상인 `Tools/Combat/RunUnitActionSelfValidation.cs`(`Hexiege/Combat/Run Full Regression Suite`)의 **실제 내부 의존**이다 — 그 메뉴가 부르는 `RunUnitActionSelfValidation.VfxConnections.cs`가 이 도구의 측정 함수와 의심 기준값을 직접 써서 Pistoleer 키 0.2~0.6m·Tank가 Pistoleer보다 큼을 검사한다. 그래서 WORKFLOW 진입점 표에 따로 올리지 않는다(2026-10-19 사용자 결정).

---

### SFX 프롬프트 추가 원칙

**오디오 사양 명시 (항상 포함)**
```
wav 파일, 모노(Mono), 44100Hz, 16bit
```
> 배경음악(BGM)만 스테레오(Stereo)로 지정.

**Unity AI는 오디오 사양 · 길이 · 음량 지시를 지키지 않는다 — 생성 뒤 반드시 보정한다 (2026-11-02 추가)**

유닛 공격음 샘플을 만들 때 프롬프트에 「모노 · 짧은 길이 · 음량」을 적었지만 생성물은 **스테레오 · 1.045초 고정 · 뒤쪽 무음**이었고, 음역 지시(「200~800Hz」)도 반영되지 않았다(출처: [효과음 task Research](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Research.md) 1-3 · 2절). 위 사양 문구는 계속 넣되, **결과는 보정 도구로 맞춘다.**

- **메뉴:** `Hexiege/Audio/Normalize Selected SFX` — Project 창에서 wav 파일을 선택하고 실행한다. 파일: `Assets/Editor/Tools/SfxNormalizeTool.cs`(메뉴) · `SfxNormalizeCore.cs`(처리 · 기준값 상수).
- **처리:** 모노로 합치기 → 앞 · 뒤 무음 자르기(끝 짧은 페이드아웃) → 체감 크기 -26dB → 피크 -1dBFS 이하 → 44100Hz 16bit 모노로 덮어쓰기.
- **원본 백업:** 덮어쓰기 직전에 `Assets/_Project/Audio/.backups/`에 「원래이름_시각.wav」로 복사한다. 이 폴더는 **PC 전용**이다 — git에서 제외(`.gitignore`)했고, 이름이 점으로 시작해 Unity도 가져오지 않는다.
- **음량:** 강 · 중 · 약 모두 같은 -26dB로 시작한다. 등급별 음량 차이가 필요해지면 그때 도구를 고친다.
- **길이 확인:** 보정 뒤 길이가 「1. 유닛 공격 사운드」 상한표를 넘으면 도구가 경고한다 — 파일 이름(아래 「SFX 파일」의 묶음 이름)으로 묶음 · 등급을 읽는다. 경고만 하고 파일은 자르지 않는다. 표에 없는 이름이라도 `_attack`이 들어가면 공격음 최대 상한 1.0초로 검사한다. **경고 기능은 구현됨(커밋 `ee7049cd`) · 실기 확인은 기존 샘플 재청취 때로 연기** *(2026-11-03 갱신 — 종전 「경고 기능은 사용자 승인(2026-11-02) · 구현 진행 중이며, 구현 전에는 보정 결과의 길이를 사람이 상한표와 비교한다」)*.
- **도구 유지:** WORKFLOW [5-2] 「에디터 스크립트 최소 유지 기준」 진입점 표에 등록돼 있다.

**오디오 길이 가이드**

| 카테고리 | 권장 길이 |
|---------|---------|
| UI 효과음 | 0.5초 이내 |
| 유닛 · 방어 타워 공격음 | 하한 없음 · 묶음 · 등급별 상한(「1. 유닛 공격 사운드」 상한표) — 0.20초 ~ 1.0초 *(2026-11-02 개정 — 종전 「유닛 공격음: 0.3초 ~ 1.0초」. 하한 0.3초는 연사 · 연타 소리의 상한 0.20초와 충돌해 삭제)* |
| 유닛 사망음 | 0.5초 ~ 1.5초 |
| 건물 파괴음 | 1.0초 ~ 2.0초 |
| 건물 업그레이드음 | 0.8초 ~ 1.5초 |
| 타일 점령음 | 0.5초 ~ 1.0초 |
| 게임 이벤트음 | 1.0초 ~ 3.0초 |
| 배경음악 | 1분 ~ 3분 (루프 가능하게) |
| 환경 효과음 | 10초 ~ 30초 (루프) |

---

<a id="claude-code-production"></a>
## Claude 코드 제작 — Unity AI 없이 코드로 VFX/SFX를 만드는 경로 (2026-11-30 추가)

Unity AI 크레딧이 떨어져 제작이 멈춘 동안, Claude가 클라우드 환경에서 **계산식으로 소리 파형 · 텍스처를 만들고 Unity 에디터 스크립트로 파티클 프리팹을 구성**하는 방법을 시험했다([코드 생성 에셋 시험 Plan 13절](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result)). 어떤 에셋에 이 경로를 쓰는지 · 공통 절차는 [CommonAssetGuide](CommonAssetGuide.md) 「제작 경로」가 원본이고, 이 절은 VFX/SFX에 걸리는 기준만 둔다. 위 「코드 계약」 · 「SFX 파일」 · 「오디오 길이 가이드」는 이 경로에도 그대로 적용된다.

**적용 범위 (사용자 판정 2026-11-29):** UI · 버튼급 **효과음 = 제작 가능**(「사운드도 버튼 사운드정도로는 괜찮고」 · 「사운드나 ui 이미지 정도는 제작해도될거같아」). **VFX = 시범**(「다음에 다른 vfx는 좀 더 테스트해보고」 — 메테오 착탄 1개만 1차 판정 괜찮음). **BGM = 단순한 것 시도 예정**(「특별한 bgm 아니고 단순해도 괜찮으니 제작시도해볼거야」 — 아직 만든 적 없음). 유닛 공격음은 이번에 2종을 만들었고 게임 안 채택은 연결 때 다시 듣고 정한다(미정).

**SFX 품질 기준:**
- 형식 44100Hz · PCM 16bit · 모노(BGM은 스테레오 — 위 「SFX 프롬프트 추가 원칙」).
- 가장 시끄러운 50ms 구간 RMS **−26dB**, 피크 **≤ −1dBFS**, 소리 구간(피크 대비 −40dB) ≤ 「오디오 길이 가이드」 · 「1. 유닛 공격 사운드」 상한. 보정 도구는 피크 상한에 걸리면 게인을 낮춰 −26 아래로 남기므로, **생성 단계에서 두 값을 함께 맞춘다**(필요하면 소프트클립).
- **교차 측정:** `Assets/Editor/Tools/SfxNormalizeCore.cs`는 `System`만 쓰므로 scratchpad에 복사해 `dotnet` 콘솔로 빌드하면 도구와 같은 계산으로 건식 측정할 수 있다. 결과가 `NoChange`(도구를 돌려도 바뀌지 않음)면 보정 도구를 거친 것과 같은 상태다 — 이번 3종 모두 `NoChange`.
- **Claude는 소리를 들을 수 없다.** 수치 · 파형 그림까지만 확인하고 **듣기 판정은 사용자**가 한다.

**VFX(시범) 기준:**
- 프리팹 구성은 Unity batchmode + 에디터 스크립트(`PrefabUtility.SaveAsPrefabAsset`)로 **scratchpad의 프로젝트 사본에서** 한다. 저장소에서 Unity를 실행하지 않고, 사본에서도 **씬을 열거나 저장하지 않는다**(빈 메모리 씬에서 만들고 프리팹만 저장).
- 바닥에 눕힌 층은 「코드 계약」 17의 **× 1.414 보정**을 한다.
- Limit Velocity over Lifetime의 **Drag**는 「Multiply by Velocity」 설정에 따라 성질이 다르다 — **OFF = 일정 감속**(매 순간 같은 양), **ON = 빠를 때 크게 · 느릴 때 작게**(속도² 비례에 가깝다는 해석). 도달 거리를 계산으로 정할 때 어느 쪽인지 먼저 정한다. 근거: 같은 시험의 탐침 로그(OFF k=1 · v0=6 → 1.2초 뒤 속도 4.80, ON → 0.70) — [Plan 13-7](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result).
- 크기 · 길이는 YAML 값과 에디터 시뮬레이션 측정(층별 최대 도달 · 마지막 입자 시각)으로 확인한다. Xvfb + 소프트웨어 렌더 캡처는 크기 확인용이며 **품질 판정 근거가 아니다** — 보기 판정은 사용자가 Unity에서 한다.
- 공용 재료는 고치지 않고 Start Color로 착색한다(「코드 계약」 5). 새 텍스처는 `Art/VFX/<묶음>/`, 새 재료는 `Materials/VFX/Mat_VFX_*`(위 「폴더 구조」).

**도구:** 생성 스크립트는 저장소 `Tools/AssetGen/`(`sfx_synth.py` · `sfx_measure.py` · `make_meteor_textures.py` 등 — Python + Pillow + numpy, Windows에서는 `python`으로 실행). 프리팹을 만드는 C# 에디터 스크립트는 저장소에 두지 않는다(WORKFLOW [5-2] 「에디터 스크립트 최소 유지 기준」 — 필요할 때 다시 작성).

---

## VFX 카테고리별 가이드

### 1. 유닛 공격 이펙트

> 각 유닛의 공격 방식(근접/원거리/마법)과 종족 스타일에 맞게 제작.

**프롬프트 예시 — Human / Pistoleer (권총 공격)**
```
카툰 스타일 이소메트릭 RTS 게임용 VFX를 만들어주세요.

Pistoleer(권총병) 유닛의 공격 이펙트 파티클 시스템 프리팹을 생성해주세요.
- Human 종족: 화약 연기와 불꽃 느낌
- 총구에서 작은 불꽃(muzzle flash)과 연기가 터지는 이펙트
- 재생 시간: 약 0.3초, 한 번 재생 후 자동 소멸
- 모바일 최적화 (파티클 수 최소화)
- 저장 경로: Assets/_Project/Prefabs/VFX/Units/
- 파일명: vfx_pistoleer_attack.prefab
```

**프롬프트 예시 — Spirit / EmberSpirit (마법 공격)**
```
카툰 스타일 이소메트릭 RTS 게임용 VFX를 만들어주세요.

EmberSpirit(불정령) 유닛의 공격 이펙트 파티클 시스템 프리팹을 생성해주세요.
- Spirit 종족: 마법 파티클과 빛나는 불꽃 에너지 느낌
- 작은 불꽃 에너지 구가 발사되는 이펙트
- 색상: 주황~붉은 계열, 빛나는 느낌
- 재생 시간: 약 0.5초, 한 번 재생 후 자동 소멸
- 모바일 최적화 (파티클 수 최소화)
- 저장 경로: Assets/_Project/Prefabs/VFX/Units/
- 파일명: vfx_emberspirit_attack.prefab
```

**유닛별 공격 이펙트 참고 키워드**

| 유닛 | 종족 | 공격 방식 | VFX 키워드 |
|------|------|---------|----------|
| Pistoleer | Human | 권총 | muzzle flash, gunpowder smoke |
| Assault | Human | 돌격소총 | rapid muzzle flash, bullet shell |
| Sniper | Human | 저격 | bright muzzle flash, dust |
| LittleKnight | Human | 근접 검 | metal slash, spark |
| SpearMan | Human | 창 찌르기 | pierce impact, dust |
| BattleAxe | Human | 도끼 내려치기 | heavy slash, ground crack |
| Tank | Human | 포탄 | cannon blast, explosion, smoke |
| CannonCart | Human | 범위 포격 | area explosion, fire, smoke |
| EmberSpirit | Spirit | 불 마법 | fire orb, flame particle |
| FlameSpirit | Spirit | 불 마법 | fire burst, ember |
| InfernoSpirit | Spirit | 불 마법 | inferno blast, lava |
| DustSpirit | Spirit | 흙 마법 | earth particle, dust cloud |
| BoulderSpirit | Spirit | 흙 마법 | rock throw, boulder |
| QuakeSpirit | Spirit | 광역 지진 | earthquake crack, stone shatter |
| TideSpirit | Spirit | 물 마법 | water splash, droplet |
| StreamSpirit | Spirit | 물 마법 | water stream, bubble |
| TorrentSpirit | Spirit | 물 마법 | water torrent, wave |
| FoxMagician | Transcendence | 마법 | sparkle, illusion, fox wisp |
| BearGuard | Transcendence | 근접 | heavy slam, ground shake, paw |
| LionKnight | Transcendence | 근접 검 | claw slash, wind cut |
| RhinoBreaker | Transcendence | 돌진 | charge dust, impact shockwave |
| EagleArcher | Transcendence | 화살 | arrow trail, feather |
| RabbitTrickster | Transcendence | 단검 | quick slash, motion blur |
| MushroomBomber | Transcendence | 포자 투척·짧은 착탄 확산 | short spore diffusion burst; recipient poison loop (no lingering ground damage zone) |
| BloomFairy | Transcendence | 힐 | petal heal, bloom glow |

---

### 1-a. 상태효과 및 종족별 타워 연결 계약

> Mushroom impact는 nonloop·StopAction None이며 초기 particle tail budget 약0.8초는 실제 렌더 종료·natural drain 수용값이 아니다. 서버 DoT3초를 표현 길이로 바꾸지 않는다. 당시 준비·검증 단계는 [asset freeze 보고](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-guide-01)에 보존하며 현재 연결·수용은 [VFX 목록](VFXSFXList.md)을 따른다.

> **현행 제작/연결 계약:** Mushroom impact는 짧은 포자 확산 burst다. burst 길이·입자 수는 임의 확정하지 않으며 서버 DoT3초와 recipient poison/burn 기간·갱신·취소·사망·StopEmitting 후 drain 계약을 유지한다. Human AutoTower는 별도 preset의 actual Assault VFX를 참조하고 Tank/CannonCart는 actual Tank를 유지한다. Spirit은 RuneSpire, Transcendence는 미지정이며 타 종족 fallback 금지다. 선택 키는 단일 AutoTower 타입 + Race다. 구현·native·실기 수용은 [VFX 목록](VFXSFXList.md)에서 별도 관리하고, 이전 Tank 재사용 계약은 [당시 원문](../History/ImplementationVerificationHistory.md#vfx-guide-tower-contract-history)에 보존한다.

### 2. 유닛 사망 이펙트

> 유닛이 사망했을 때 재생되는 이펙트. 종족 스타일에 맞는 "사라지는 방식"으로 표현.

**종족별 사망 표현 방향**

| 종족 | 사망 표현 방향 |
|------|-------------|
| Human | 쓰러지며 연기/불꽃 발생 |
| Spirit | 빛 파티클이 흩어지며 사라짐 |
| Transcendence | 자연으로 돌아가는 느낌 (낙엽, 흙, 빛) |

**프롬프트 예시 — Spirit / EmberSpirit 사망**
```
카툰 스타일 이소메트릭 RTS 게임용 VFX를 만들어주세요.

EmberSpirit(불정령) 유닛의 사망 이펙트 파티클 시스템 프리팹을 생성해주세요.
- Spirit 종족: 빛나는 불꽃 파티클이 사방으로 흩어지며 사라지는 이펙트
- 마치 불꽃이 소멸되는 듯한 표현
- 색상: 주황~붉은 계열
- 재생 시간: 약 1.0초, 한 번 재생 후 자동 소멸
- 모바일 최적화
- 저장 경로: Assets/_Project/Prefabs/VFX/Units/
- 파일명: vfx_emberspirit_death.prefab
```

---

### 3. 건물 파괴 이펙트

> 건물 HP가 0이 되어 파괴될 때 재생. 큰 폭발감 있게 표현.

**종족별 파괴 표현 방향**

| 종족 | 파괴 표현 방향 |
|------|-------------|
| Human | 폭발, 연기, 파편, 불꽃 |
| Spirit | 크리스탈 파편이 흩어지며 에너지 폭발 |
| Transcendence | 나무/식물 파편, 흙먼지, 낙엽 |

**프롬프트 예시 — Human / Castle 파괴**
```
카툰 스타일 이소메트릭 RTS 게임용 VFX를 만들어주세요.

Human 종족 Castle(본기지 건물) 파괴 이펙트 파티클 시스템 프리팹을 생성해주세요.
- Human 종족: 큰 폭발과 연기, 돌 파편이 튀는 이펙트
- 건물이 무너지며 폭발하는 느낌 (카툰 과장 표현)
- 색상: 주황 불꽃, 회색 연기, 갈색 파편
- 재생 시간: 약 2.0초, 한 번 재생 후 자동 소멸
- 모바일 최적화
- 저장 경로: Assets/_Project/Prefabs/VFX/Buildings/
- 파일명: vfx_castle_destroy.prefab
```

---

### 4. 건물 업그레이드 이펙트

> 건물이 업그레이드될 때 재생. 긍정적이고 밝은 느낌.

**종족별 업그레이드 표현 방향**

| 종족 | 업그레이드 표현 방향 |
|------|-----------------|
| Human | 기계 작동음과 함께 불꽃/광선 |
| Spirit | 빛나는 에너지가 건물을 감싸는 표현 |
| Transcendence | 식물이 자라나거나 빛이 퍼지는 표현 |

---

### 5. 골드 채집 이펙트

> Gold Mine에서 골드가 채집될 때 지속적으로 재생되는 루프 이펙트.

**프롬프트 예시**
```
카툰 스타일 이소메트릭 RTS 게임용 VFX를 만들어주세요.

Gold Mine에서 금이 채집되는 루프 이펙트 파티클 시스템 프리팹을 생성해주세요.
- 반짝이는 금색 파티클이 위로 떠오르는 이펙트
- 밝고 긍정적인 느낌, 카툰 스타일
- 색상: 골드/노란색 계열
- 루프 재생 (소멸 없이 지속)
- 모바일 최적화
- 저장 경로: Assets/_Project/Prefabs/VFX/GoldMine/
- 파일명: vfx_goldmine_harvest.prefab
```

---

### 6. UI 이펙트

> 버튼 클릭, 생산 완료 알림, 골드 획득 등 UI 상호작용 이펙트.

**UI 이펙트 목록**

| 이펙트명 | 파일명 | 설명 |
|---------|-------|------|
| 버튼 클릭 | `vfx_ui_button_click.prefab` | 버튼 클릭 시 반짝이는 효과 |
| 버튼 확인 | `vfx_ui_button_confirm.prefab` | 확인/구매 버튼 클릭 시 |
| 골드 획득 | `vfx_ui_gold_gain.prefab` | 골드 증가 시 반짝임 |
| 타이머 완료 | `vfx_ui_timer_complete.prefab` | 카운트다운 완료 시 |

**프롬프트 예시 — 버튼 클릭**
```
카툰 스타일 모바일 RTS 게임용 UI VFX를 만들어주세요.

버튼 클릭 시 재생되는 UI 이펙트 파티클 시스템 프리팹을 생성해주세요.
- 클릭 위치에서 작은 반짝임(spark)이 터지는 이펙트
- 밝고 경쾌한 카툰 느낌
- 색상: 밝은 노란/흰색 계열
- 재생 시간: 약 0.3초, 한 번 재생 후 자동 소멸
- 모바일 최적화 (매우 간단하게)
- 저장 경로: Assets/_Project/Prefabs/VFX/UI/
- 파일명: vfx_ui_button_click.prefab
```

---

### 7. 타일 점령 이펙트

> 플레이어가 헥스 타일을 점령할 때 재생. 팀 색상(Blue/Red)에 맞게 제작.

**프롬프트 예시 — Blue 팀 점령**
```
카툰 스타일 이소메트릭 RTS 게임용 VFX를 만들어주세요.

헥스 타일 점령 이펙트 파티클 시스템 프리팹을 생성해주세요. (Blue 팀)
- 타일 위에서 파란색 에너지/빛이 퍼지는 이펙트
- 점령 완료의 느낌, 밝고 경쾌하게
- 색상: 파란색 계열
- 재생 시간: 약 0.8초, 한 번 재생 후 자동 소멸
- 모바일 최적화
- 저장 경로: Assets/_Project/Prefabs/VFX/Tiles/
- 파일명: vfx_tile_capture_blue.prefab
```

> Red 팀: 색상만 빨간색으로 변경, 파일명 `vfx_tile_capture_red.prefab`

---

### 8. 게임 이벤트 이펙트 (시작 / 승리 / 패배)

> 게임 시작, 승리, 패배 화면에 사용되는 연출 이펙트.

| 이펙트 | 파일명 | 표현 방향 |
|--------|-------|---------|
| 게임 시작 | `vfx_game_start.prefab` | 에너지가 폭발하며 시작되는 느낌 |
| 승리 | `vfx_game_victory.prefab` | 화려한 축하 폭죽, 별, 빛 |
| 패배 | `vfx_game_defeat.prefab` | 어둡고 연기가 피어오르는 느낌 |

---

## SFX 카테고리별 가이드

### 1. 유닛 공격 사운드

> 유닛 · 방어 타워 공격음은 **무기 종류별 묶음 소리를 여러 유닛이 나눠 쓰고, 묶음 안을 강 · 중 · 약으로 나눈다. 특수 공격만 전용 소리를 준다.** (사용자 결정 2026-11-02 — [효과음 task Plan](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md) 2~4절, 사용자 승인 「추천대로 승인」) *(2026-11-02 개정 — 종전 머리말 「각 유닛의 공격 방식에 맞는 사운드. 같은 근접 공격이라도 종족별로 다르게.」와 유닛별 키워드 표는 이 절 끝 「종전 기록」에 보존)*
>
> **누가 어느 묶음 · 등급인가와 그 근거(공격 동작 · 무기 · 재질 · 몸집)는 [UnitAttackProfile](UnitAttackProfile.md)이 원본이다.** 프롬프트에 넣을 유닛 동작은 반드시 그 문서(또는 그 문서가 가리키는 사용자 답변 원문)에서 가져온다. 아래 「종전 기록」의 옛 키워드 표로 공격 방식을 정하지 않는다(`.claude/mistakes.md` 2026-10-27 항목 — 옛 키워드로 원거리 발사음을 잘못 만든 실수).

**묶음 규칙**

| 항목 | 규칙 |
|---|---|
| 일반 묶음 | **총기**(옛날 화약총) · **날붙이**(검 · 단검 · 창) · **타격**(팔 · 주먹 · 방패) 세 가지. 총기 · 타격은 강 · 중 · 약, 날붙이는 약 · 중 두 등급 |
| 등급 기준 | **공격력이 아니라** 그 유닛의 동작 · 무기 · 몸집 · 역할로 정한다. 판단이 갈리면 제작 전에 사용자에게 묻는다 |
| 전용 소리(특수 공격) | Tank · CannonCart · Human 방어 타워(셋이 포격 공용 1개) · InfernoSpirit · QuakeSpirit · TorrentSpirit · FoxMagician · MushroomBomber · StreamSpirit · BattleAxe · BloomFairy(힐 시전 순간 1회) · RuneSpire(번개). VineTower는 덩굴 이펙트 확정 뒤 정한다. 목록의 원본은 [UnitAttackProfile](UnitAttackProfile.md) 3-2 |
| 같은 파일 공유 | 같은 묶음 · 등급의 유닛들은 **같은 파일**을 쓴다. 볼륨은 유닛 항목마다 따로 준다([사운드 규칙](../GameSystemRules/GameSystemRules_Sound.md) 규칙 16). 같은 파일을 쓰는 유닛들은 「같은 클립 동시 3개」 한도를 함께 쓴다(같은 문서 규칙 13) |
| 재질이 섞인 묶음 | 같은 묶음 · 등급 안에 재질이 다른 유닛(예: 불 몸과 바위 몸)이 있어도 **먼저 하나로 만들고, 청취 뒤 어색하면 나눈다** |
| 음량 | 강 · 중 · 약 모두 같은 기준(-26dB, 아래 보정 도구)으로 시작하고 테스트로 조정한다 |

**재생 사실 — 언제 소리가 나는가** (현재 코드 기준. 재생 순간은 이번 작업에서 바꾸지 않는다)

- 근접 · 히트스캔 유닛은 공격 애니메이션의 **타격 신호마다** 한 번 낸다. 여러 번 때리는 유닛(LittleKnight · LionKnight · FlameSpirit)은 **타격마다** 같은 소리를 낸다 — 연타 속 한 번으로 들리도록 짧게 만든다.
- 원거리 유닛은 **발사음만** 낸다(서버 발사 기록이 화면에 나오는 순간). 착탄음은 만들지 않는다.
- **차징**(InfernoSpirit · FoxMagician의 기 모으기)에는 소리가 없다 — [유닛 규칙](../GameSystemRules/GameSystemRules_Units.md) 규칙 17 「차지 유닛 typed marker 계약」. 발사음 프롬프트에 차징 소리를 넣지 않는다.
- TorrentSpirit은 파도가 생기는 순간, BloomFairy는 힐 발동 순간(코드상 공격음 경로에 닿는 것으로 읽힘 — 실행 미확인)에 낸다.

**등급별 음색 방향** — 공통 톤은 **「카툰 + 묵직함」**(카툰 비주얼에 맞추되 장난감 같은 가벼움은 빼고 묵직 · 단단하게). 여러 소리가 겹쳐도 각 소리가 들리는 명료함이 기본 전제다. BloomFairy 힐만 예외(맑고 부드러운 쪽).

| 묶음 | 약 | 중 | 강 |
|---|---|---|---|
| 총기(옛날 화약총) | 짧고 건조한 「탁」 — 연사 중 한 발, 꼬리 거의 없음 | 화약이 터지는 한 발 + 짧은 꼬리 | 무거운 한 발 + 화약 울림 꼬리, 저음 비중 큼 |
| 날붙이 | 가볍고 빠른 찌르기 · 휘두름의 바람 소리 + 작은 금속감 | 긴 날의 휘두름 · 베기, 금속 울림이 조금 더 | (등급 없음) |
| 타격 | 짧은 잽 — 연타 중 하나로 들려야 함 | 한 번 내려치는 둔탁한 타격 | 큰 몸 · 방패 · 훅의 묵직한 충돌, 저음 |

- **묶음 소리에는 종족 색을 넣지 않는다(중립).** 한 묶음에 여러 종족이 섞이기 때문이다(예: 타격 중 = Spirit 유닛 셋). 위 「종족별 스타일 가이드」의 사운드 열은 묶음 소리에 쓰지 않는다. ⚠️ **전용 소리에 종족 스타일을 넣을지는 미정 — 해당 전용 소리의 프롬프트를 쓰기 전에 사용자에게 확인한다.**
- 전용 소리의 방향(포격 · 화염구 발사 · 땅 내려치기 · 파도 · 구체 발사 · 독포자 투척 · 물폭탄 · 반원 휘두르기 · 힐 · 번개)은 [UnitAttackProfile](UnitAttackProfile.md) 3-2를 따른다.

**길이 상한** — 큰 전투에서 공격음이 한꺼번에 쏟아지므로 소리마다 상한을 둔다. 하한은 없다. 값은 승인된 초안이며 **테스트로 조정**한다(효과음 task Plan 4절). 상한은 「소리가 들리는 길이」 기준이다.

| 대상 | 상한(초) |
|---|---|
| 총기 약 · 중 · 강 | 0.20 · 0.40 · 0.70 |
| 날붙이 약 · 중 | 0.45 · 0.45 |
| 타격 약 · 중 · 강 | 0.20 · 0.45 · 0.70 |
| 포격 공용(Tank · CannonCart · Human 타워) | 1.0 |
| InfernoSpirit | 0.9 |
| QuakeSpirit · TorrentSpirit | 1.0 · 1.0 |
| FoxMagician · BloomFairy | 0.8 · 0.8 |
| BattleAxe | 0.6 |
| MushroomBomber · StreamSpirit | 0.5 · 0.5 |
| RuneSpire | 0.8 |

- 각 상한은 그 유닛의 공격 간격 안에 들어가도록 잡았다(간격의 원본은 [StatsReference](../StatsReference.md) — 이 가이드에 복사하지 않는다). 타격 약 0.20초는 FlameSpirit 연타의 가장 짧은 간격과 같아, 한 유닛 안에서 자기 소리끼리 겹치지 않는 최대값이다.
- *(2026-11-03 삭제 — 활 묶음: 묶음 목록 · 파일 이름 규칙의 `bow`(`sfx_bow_attack.wav`) · 음색 표의 활 행 · 길이 상한 0.35초 행 · 「기존 EagleArcher 샘플이 활 상한을 넘는다」 줄. 이유: 사용자 결정 「EagleArcher 약으로」로 유일한 사용자였던 EagleArcher가 타격 약 공용 소리를 쓰게 되어 쓰는 유닛이 없다(사용자 「사용하지 않는 것은 삭제하자」, 2026-11-03 — [효과음 task Research 11-17](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Research.md#11-17-eaglearcher-decision)))*
- 보정 뒤 길이가 상한을 넘는지는 보정 도구가 경고한다(아래 「SFX 프롬프트 추가 원칙」 — 경고 기능 구현됨, 실기 확인 전 *(2026-11-03 갱신 — 종전 「승인됐고 구현 진행 중」)*).

**프롬프트 공통 블록** — 영어 프롬프트 + 한글 요약(원칙 0). `<…>`는 채워 넣는다.

```
Create a short game sound effect as a wav file for a cartoon-style isometric mobile RTS.
- Sound: <weapon group and tier, or the special attack>, <the unit's attack motion taken from UnitAttackProfile.md>
- Tone: cartoon visuals but weighty and solid, not toy-like. Clear and punchy so it stays
  audible when many sounds overlap. Short tail.
- Length: under <length cap> seconds of audible sound. No leading silence.
- Do not include charge-up / wind-up sound. Launch (firing) sound only for ranged units.
- Neutral: no race-specific color (for weapon-group sounds).
- wav, mono, 44100 Hz, 16-bit.
- Save path: Assets/_Project/Audio/SFX/Units/
- File name: <file name — see "SFX 파일" naming rule>
```

- **게임 이름을 쓰지 않는다.** 원하는 느낌은 특징(무게감 · 짧은 꼬리 · 명료함 등)으로 풀어 쓴다(사용자 결정 2026-11-02). 위 「게임 컨텍스트」와 원칙 2 예시에 있는 레퍼런스 게임 이름은 공격음 프롬프트에 옮기지 않는다.
- 출처는 실제 출처만 적는다(예: 「사용자 확인 2026-11-02」). 사용자가 말하지 않은 동작을 「사용자 설명」으로 적지 않는다(`.claude/mistakes.md` 2026-10-27 항목의 2회째 블록).
- 모노 · 길이 지시는 Unity AI가 지키지 않는 경우가 많다 — 생성 뒤 반드시 보정 도구를 거친다(아래 「SFX 프롬프트 추가 원칙」).

<details>
<summary>종전 기록 — 유닛별 키워드 표 · Pistoleer 예시 (2026-11-02 대체, 공격 방식의 근거로 쓰지 않는다)</summary>

> 아래는 2026-11-02 개정 전 원문이다. 여러 행이 실제 공격 방식과 다르다 — 예: EmberSpirit 「fire whoosh」(실제는 근접 팔 내려치기), BoulderSpirit 「heavy rock throw」(실제는 근접 팔 내려치기), BearGuard 「bear growl」(실제는 나무 방패 휘두르기), LionKnight 「claw slash」(실제는 장검), RhinoBreaker 「charge stomp」(실제는 제자리 훅). 현재 기준은 위 묶음 규칙과 [UnitAttackProfile](UnitAttackProfile.md)이다. 아래 첫 줄이 종전 머리말이다.

> 각 유닛의 공격 방식에 맞는 사운드. 같은 근접 공격이라도 종족별로 다르게.

**유닛별 공격 사운드 참고 키워드**

| 유닛 | 종족 | SFX 키워드 |
|------|------|----------|
| Pistoleer | Human | gun shot, pistol fire |
| Assault | Human | rapid gunfire, automatic rifle |
| Sniper | Human | single powerful shot, sniper |
| LittleKnight | Human | metal sword swing, slash |
| SpearMan | Human | spear thrust, pierce |
| BattleAxe | Human | heavy axe swing, impact |
| Tank | Human | cannon fire, heavy explosion |
| CannonCart | Human | cannon blast, rolling |
| EmberSpirit | Spirit | fire whoosh, magical flame |
| FlameSpirit | Spirit | fire burst, roaring flame |
| InfernoSpirit | Spirit | massive fire explosion, inferno |
| DustSpirit | Spirit | earth rumble, sand rush |
| BoulderSpirit | Spirit | heavy rock throw, thud |
| QuakeSpirit | Spirit | earthquake boom, shatter |
| TideSpirit | Spirit | water splash, wave |
| StreamSpirit | Spirit | water rush, bubble pop |
| TorrentSpirit | Spirit | powerful water surge |
| FoxMagician | Transcendence | magical sparkle, mystical |
| BearGuard | Transcendence | heavy slam, bear growl |
| LionKnight | Transcendence | claw slash, lion roar |
| RhinoBreaker | Transcendence | charge stomp, heavy impact |
| EagleArcher | Transcendence | arrow release, bowstring |
| RabbitTrickster | Transcendence | quick blade swipe |
| MushroomBomber | Transcendence | spore throw, toxic pop |
| BloomFairy | Transcendence | gentle heal chime, flower bloom |

**프롬프트 예시 — Human / Pistoleer 공격**
```
카툰 스타일 이소메트릭 모바일 RTS 게임용 SFX를 만들어주세요.

Pistoleer(권총병) 유닛의 공격 사운드를 생성해주세요.
- 권총 한 발 발사음, 카툰 스타일 (과장되고 경쾌하게)
- Human 종족: 금속/화약 느낌
- 재생 시간: 약 0.5초
- wav 파일, 모노(Mono), 44100Hz, 16bit
- 저장 경로: Assets/_Project/Audio/SFX/Units/
- 파일명: sfx_pistoleer_attack.wav
```

</details>

---

### 2. 유닛 사망 사운드

> 유닛이 사망할 때 재생. 종족별 "사라지는 느낌"에 맞게.

| 종족 | 사망 사운드 방향 |
|------|--------------|
| Human | 쓰러지는 소리, 마지막 고함 |
| Spirit | 에너지가 소산되는 마법음 |
| Transcendence | 동물 울음소리가 잦아드는 느낌 |

---

### 3. 건물 파괴 사운드

> 건물이 파괴될 때 재생. 건물 크기와 종족에 맞게 무게감 조절.

| 종족 | 파괴 사운드 방향 |
|------|--------------|
| Human | 폭발음, 돌/철 무너지는 소리 |
| Spirit | 크리스탈 깨지는 소리 + 에너지 방출음 |
| Transcendence | 나무 부서지는 소리, 흙 무너지는 소리 |

---

### 4. 건물 업그레이드 사운드

> 건물 업그레이드 완료 시 재생. 긍정적이고 성취감 있는 사운드.

| 종족 | 업그레이드 사운드 방향 |
|------|------------------|
| Human | 기계 작동음 + 완성 벨/차임 |
| Spirit | 마법 에너지 충전 + 크리스탈 울림 |
| Transcendence | 자연 성장 소리 + 밝은 자연음 |

---

### 5. UI 사운드

> 버튼 클릭, 메뉴 열기/닫기 등 UI 상호작용 사운드. 매우 짧고 경쾌하게.

| 사운드 | 파일명 | 방향 |
|--------|-------|------|
| 일반 버튼 클릭 | `sfx_ui_button_click.wav` | 경쾌한 클릭음 |
| 확인/구매 버튼 | `sfx_ui_button_confirm.wav` | 밝은 확인음 |
| 취소/닫기 버튼 | `sfx_ui_button_cancel.wav` | 짧은 닫힘음 |
| 패널 열기 | `sfx_ui_panel_open.wav` | 슬라이드 열림음 |
| 패널 닫기 | `sfx_ui_panel_close.wav` | 슬라이드 닫힘음 |
| 오류/불가 | `sfx_ui_error.wav` | 거절/오류음 |

---

### 6. 타일 점령 사운드

> 플레이어가 헥스 타일을 점령할 때 재생.

**프롬프트 예시**
```
카툰 스타일 모바일 RTS 게임용 SFX를 만들어주세요.

헥스 타일 점령 완료 사운드를 생성해주세요.
- 영토를 확보하는 느낌의 짧고 경쾌한 사운드
- 카툰 스타일 (밝고 긍정적)
- 재생 시간: 약 0.8초
- wav 파일, 모노(Mono), 44100Hz, 16bit
- 저장 경로: Assets/_Project/Audio/SFX/Tiles/
- 파일명: sfx_tile_capture.wav
```

---

### 7. 배경음악 (BGM)

> 게임 씬과 로비에 사용되는 루프 배경음악.

| BGM | 파일명 | 분위기 |
|-----|-------|-------|
| 전투 | `bgm_battle.wav` | 긴장감, 박진감, 카툰 RTS 전투 |
| 로비 | `bgm_lobby.wav` | 가볍고 밝음, 대기 분위기 |
| 승리 | `bgm_victory.wav` | 밝고 화려한 팡파레, 루프 가능 |
| 패배 | `bgm_defeat.wav` | 조금 어둡고 무거운 느낌 |

**프롬프트 예시 — 전투 BGM**
```
카툰 스타일 이소메트릭 모바일 RTS 게임용 배경음악을 만들어주세요.

전투 씬에서 루프 재생될 배경음악을 생성해주세요.
- Clash of Clans / Clash Royale 느낌의 카툰 RTS 전투 음악
- 긴장감 있고 박진감 넘치되 너무 어둡지 않게
- 루프 포인트가 자연스럽게 이어지도록 (seamless loop)
- 재생 시간: 약 1~2분
- wav 파일, 스테레오(Stereo), 44100Hz, 16bit
- 저장 경로: Assets/_Project/Audio/BGM/
- 파일명: bgm_battle.wav
```

---

### 8. 환경 효과음 (Ambient)

> 게임 씬 전반에 깔리는 환경 사운드. 전장의 생동감을 더해줌.

| Ambient | 파일명 | 방향 |
|---------|-------|------|
| 전장 환경음 | `amb_battlefield.wav` | 멀리서 들리는 전투음, 바람 |
| 바람 | `amb_wind.wav` | 바람 소리, 루프 |

---

### 9. 게임 이벤트 사운드 (시작 / 승리 / 패배)

| 사운드 | 파일명 | 방향 |
|--------|-------|------|
| 게임 시작 | `sfx_game_start.wav` | 긴장감 있는 시작 신호음 |
| 승리 | `sfx_game_victory.wav` | 화려하고 밝은 승리 팡파레 |
| 패배 | `sfx_game_defeat.wav` | 묵직하고 아쉬운 패배음 |

---

## 보류 카테고리

> 현재는 제작하지 않으며, 추후 필요 시 이 문서에 추가한다.

| 카테고리 | 보류 이유 |
|---------|---------|
| 유닛 피격 이펙트 + 사운드 | 추후 추가 예정 |
| 유닛 생산 완료 이펙트 + 사운드 | 추후 추가 예정 |
| 건물 건설 이펙트 + 사운드 | 추후 추가 예정 |
