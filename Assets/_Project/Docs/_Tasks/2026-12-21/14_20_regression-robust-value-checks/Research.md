# Research — 회귀 스위트: 밸런스 수치를 고정값으로 비교하는 검사 정리

## 이 문서는 무엇인가 (먼저 읽기)

Unity 에디터 메뉴 「Hexiege/Combat/Run Full Regression Suite」(회귀 스위트)는 이동·전투·스킬의 약속이 코드에서 지켜지는지 한 번에 확인하는 자동 점검이다. 사용자는 이 점검이 "실제로 의미가 있다"는 설명을 듣고 유지하기로 했다. 다만 **밸런싱으로 숫자 하나만 바꿔도 점검이 실패하는 일이 반복됐다.** 오늘 앞선 작업([09_16 Task](../09_16_regression-suite-stale-checks/Research.md))도 전술 지령 배율 1.5 → 1.25, 공습 피해 150 → 120 같은 수치 변경을 점검이 따라가지 못해 생긴 실패였다.

원인은 점검이 **"이 스킬의 쿨다운은 정확히 15초여야 한다"처럼 지금의 밸런스 숫자를 그대로 박아 두고 비교**하는 자리가 많기 때문이다. 이런 점검은 게임이 고장 나지 않았는데도 밸런싱할 때마다 실패한다. 사용자 결정은 다음과 같다(2026-12-21).

- 「회귀테스트는 실제로 유의미하다고하니 고정된 수치에 의해서 실패가 되지 않도록 수정하자」
- 「구식 메뉴스크립트는 정리하도록하자」 → 스킬 설정을 표 값으로 덮어쓰는 에디터 메뉴 `SupportSkillLoadoutSetup.cs`를 지운다. 그런데 회귀 스위트 10곳이 이 파일을 직접 읽고 있어, 지우면 점검이 깨진다. 그래서 이 조사에 함께 담았다.

이 문서는 **어느 점검이 어떤 숫자를 고정해 두었는지, 그리고 셋업 파일을 지우면 어디가 깨지는지**를 코드와 자산을 직접 대조해 적은 조사 문서다. 고치는 방법은 [Plan.md](Plan.md)에 있다.

> 표기: **[확인]** = 이 문서 작성 중 원본 파일을 직접 열어 대조함 · **[전달]** = game-programmer 조사 보고(메인 세션 경유, 원문 scratchpad `regress2/research_findings.md`)이며 이 문서에서 일부만 재확인함 · **(미확인)** = 근거를 찾지 못함.
> 작성 시점 저장소: worktree `/home/user/wt-regress`, 브랜치 `claude/regression-robust-checks`, HEAD `98b3bdae` [확인 — `git log --oneline -1`]. 아래 행 번호는 모두 **HEAD `98b3bdae` 기준**이다(`git show HEAD:<경로>`로 읽음). 같은 시각 game-programmer가 검사 파일을 고치고 있어 작업 트리의 행 번호는 달라질 수 있다.
> 앞선 수정 커밋 `95b478ac`가 이미 들어간 상태다 — S-T6·S-T7·S-T8 일부는 이미 자산 값을 읽고, LS-T9의 피해는 이미 `> 0` 검사로 바뀌어 있다 [전달].
> Unity는 실행하지 않았다. 아래 내용은 모두 코드·자산을 읽어 대조한 결과다.

---

## 1. 점검의 두 종류 — 무엇을 바꾸고 무엇을 두는가

회귀 스위트의 숫자 비교는 성격이 다른 두 종류로 나뉜다 [전달].

| 종류 | 무엇인가 | 밸런싱에 걸리나 | 이번 작업 |
|---|---|---|---|
| **fixture 입력값** | 점검이 직접 만들어 넣는 시험용 값. 예: 메테오 피해 fixture, 공습 1회 피해 150, 물결의 가호 증폭 fixture, MistShrine 상한 fixture, Torrent·투사체 fixture 속도 | 걸리지 않는다 — 실제 자산을 읽지 않는다 | **그대로 둔다.** 로직 버그를 잡는 힘도 그대로다 |
| **자산 계약 검사** | 실제 `.asset` 파일의 값을 읽어 고정 숫자와 비교 | **걸린다** — 자산 값을 바꾸면 실패 | **이번에 바꾼다** |

자산 계약 검사는 다시 두 갈래로 바꿀 수 있다.

- **실행기 경로 검사** — "실행 코드가 설정 파일의 값을 바꾸지 않고 그대로 적용하는가"를 보는 점검이다. 기대값을 고정 숫자 대신 **같은 자산에서 읽은 값**으로 바꾸면 밸런싱과 무관해지고, 버그를 잡는 힘도 줄지 않는다.
- **자산 내용 검사** — "자산 값 자체가 이래야 한다"를 보는 점검이다. 구조(사용 가능 · 조준 방식 · 메커니즘 · 상태 종류 · 대상 · 추가 효과 줄 수 · 슬롯 위치)는 밸런스가 아니므로 그대로 둔다. 숫자는 **상태 종류의 뜻에서 나오는 범위**만 본다.
  - 공격력 · 이동 · 받는 회복 증가 배율 → 1보다 크다
  - 받는 피해 감소 배율, 구역 둔화 배율 → 0보다 크고 1보다 작다
  - 회피 확률 → 0보다 크고 1 이하
  - 재생 · 쉴드 · 피해 · 화상 → 0보다 크다
  - 지속 · 쿨다운 · 반경 → 0보다 크다
  - 이렇게 바꾸면 **"값이 실수로 바뀐 것"은 더 이상 잡지 못한다.** 아래 표에서 **검출력↓**로 따로 표시했다.

---

## 2. 밸런스 수치를 고정값으로 비교하는 자리 (변경 대상)

### 2-1. 스킬 자산 검사 — 13개 검사 ID, 14행

검사 파일은 모두 `Assets/Editor/Tools/Combat/` 아래 `RunUnitActionSelfValidation.<이름>.cs`다(아래 「파일」 열은 `<이름>`만 적음).

| 검사 ID | 파일:행 | 지금 고정 비교하는 값 | 바꾸는 방법 | 검출력 |
|---|---|---|---|---|
| LS-T9 ② | AirStrike:654 [확인] | 공습 자산: 직선 길이 6 · 폭 2 · 5회 · 간격 0.2 · 첫 지연 0.4 · 쿨다운 10 | 길이 · 폭 · 간격 · 쿨다운 > 0, 1 ≤ 횟수 ≤ `SkillData.MaxLineStrikeCount`(20 — `SkillData.cs:180` [확인]), 지연 ≥ 0 | 검출력↓ |
| M-T1 | Meteor:503 [확인] | 지연 1.5 · 피해 150 · 반경 2 · 쿨다운 10 · 화상 50×3 — **fixture 상수를 자산 비교에 재사용** | 자산 값 > 0. fixture 상수는 fixture 전용으로 분리 | 검출력↓ |
| M-T1 | Meteor:507 [확인] | `WarningVfxReferenceTime == 1.5` | 기준 시간 > 0 (예고 재생 속도 계산은 M-T9 fixture가 따로 본다) | 거의 없음 |
| Z-T9 | SkillZones:306-307, 320-323 | 서리 감옥 지속 4, 수액 늪 배율 0.4 · 지속 6, 둘 다 반경 2 · 쿨다운 15 | 지속 · 반경 · 쿨다운 > 0, 수액 늪 0 < 배율 < 1. **서리 감옥의 배율 0은 "빙결"의 뜻이라 그대로 둔다** | 검출력↓ |
| E-T12 자산 | SmokeBomb:513-517 | 회피 0.5 · 6초 · 반경 2 · 쿨다운 15 | 0 < 회피 ≤ 1, 나머지 > 0 | 검출력↓ |
| S-T6 | SupportNewStatuses:483 | 거울 효과 8초를 7틱 반복으로 가정 | 자산 `Duration`으로 반복 횟수 계산 | 유지 |
| S-T7 | SupportNewStatuses:518, 529 | 대지의 갑주 0.7 · 8, 전술 지령 지속 8 | 실행기 기대값 = 자산 값 | 유지 |
| S-T8 | SupportNewStatuses:547, 569 | 대지의 갑주 0.7 · 8 · 15, 전술 지령 공격력 1.5 | 0 < 배율 < 1 · > 0, 공격력 > 1 | 검출력↓ |
| B-5 | SupportBuffSkills:52-65(표), 176, 195 | 강화 4종 배율 1.5 · 1.5 · 1.5 · 1.3, 지속 8, 쿨다운 15 | 176행(자산 내용): 배율 > 1, 지속 · 쿨다운 > 0 / 195행(실행기): 자산 값과 같음 | 176 검출력↓ · 195 유지 |
| R-T6 | SupportRegen:438-442 | 실행기 20 · 40 · 1.5 · 1.5 · 8 | 기대값 = 자산 주 효과 · 추가 효과 값 | 유지 |
| R-T8 | SupportRegen:481-488 | 재생 20 · 8초 · 쿨다운 15 · 추가 효과 40 · 1.5 · 1.5 | 구조(3줄 · 대상 · 종류) 유지, 재생 > 0, 배율 > 1 | 검출력↓ |
| TB-T1 | SupportRegen:648-655 | 물결의 가호 재생 20 · 증폭 1.25 · 지속 8 · 쿨다운 15 (`Tide*` 상수) | 구조 유지 + 범위 검사. `Tide*` 상수는 TB-T3 fixture 전용으로 남김 | 검출력↓ |
| TB-T4 | SupportRegen:695-699 | 실행기와 `Tide*` 상수 비교 | 기대값 = 자산 | 유지 |
| Sh-T8 | SupportShield:308, 312, 340-342 | 쉴드 150 · 500, 8초, 쿨다운 15 | 자산 내용은 > 0, 실행기는 자산 값과 같음 | 내용 검출력↓ · 실행기 유지 |

### 2-2. 유닛 · 투사체 설정 검사 — 17곳

| 대상 | 파일:행 | 지금 고정 비교하는 값 | 바꾸는 방법 | 검출력 |
|---|---|---|---|---|
| 생산 타임라인 공격 쿨다운 13곳 | `RunUnitActionSelfValidation.cs`: Flame 1142(3) [확인], Boulder 1258(4), Tide 1363(3), Pistoleer 2071(2), Sniper 2160(3), Assault 2272(0.2), BearGuard 2394(1.2), LionKnight 2512(3), SpearMan 2627(2), Ember 2735(2.2), Dust 2838(3), Rabbit 2952(2), Torrent 7577(4) | `UnitStatsConfig.attackCooldown` | 유한한 값이고 > 0 | 거의 없음 — 힐러가 아니면 실행 중 쿨다운은 클립 길이로 덮어쓴다(`UnitFactory.cs:538` `ApplyAttackClipCooldown` [확인], 호출 297 · 409행) |
| BloomFairy | `RunUnitActionSelfValidation.cs:1965` [확인] | 힐러 쿨다운 3 | > 0 (`isHealer`, 마커 검사는 유지) | 검출력↓ — 힐러는 설정값이 실제 쿨다운이다(유닛 규칙 36) |
| InfernoSpirit 지속 피해 | `RunUnitActionSelfValidation.cs:8676-8677` [확인 — 8676] (`ValidateInfernoSpiritProductionTimeline`) | `SpecialAttackConfig` 초당 50 · 3초 | 둘 다 > 0. "명시적으로 직렬화돼 있다"는 원래 목적은 > 0으로 대체 | 검출력↓ |
| 투사체 속도 | `ServerProjectiles.cs:1238-1246` [확인 — 1238] | 유닛 7종 4 · 4 · 4 · 5 · 5 · 6 · 5, 인간 탑 4 (주석에 "조정하면 이 검사를 고칠 것"이라고 적혀 있음 [전달]) | 각 값이 유한하고 > 0 | 검출력↓ |
| MushroomBomber | `VfxConnections.cs:86-92` [확인 — 86] | 설정 `hitFrameTimes[0] == 1`, `attackCooldown == 3` | 관계 검사로: 설정 타격 시각 == 클립 마커 시각, 설정 쿨다운 == 클립 길이. 마커 1초 · 길이 3초 고정은 애니메이션 계약이라 유지 | 유지 ("마커와 일치"라는 목적 보존) |

---

## 3. 고정값이지만 그대로 두는 자리 (밸런스 수치가 아님)

| 대상 | 위치 | 그대로 두는 이유 |
|---|---|---|
| 스키마 `PresentationContractSchemaRevision == 13` | AirStrike:584, Meteor:452, SkillZones:350, SupportNewStatuses:618, SupportRegen:548, SupportShield:351, SupportBuffSkills:257 | 화면 표현 RPC 형식의 버전 번호다. 멀티플레이 호환 규칙이고 밸런싱으로 바뀌지 않는다. 같은 값이 7곳에 중복된 점은 범위 밖(Plan 「범위 밖 — 제안만」) |
| `SkillMechanicType` 값 4 · 5, 레지스트리 매핑 | SkillZones:290, AirStrike:586 | 저장된 열거형 번호다 |
| 로드아웃 슬롯 위치(인간 1 · 3, 정령 0 · 3 · 4, 초월 0 · 1 · 2 등), 표시 이름 「물결의 가호」 | 각 자산 계약 | 스킬 규칙 9(슬롯 배치)와 스킬 이름이다. 밸런스가 아니다 |
| Sh-T10 건물 타입 분류 목록 | SupportShield:430-445 | 새 건물 타입이 생기면 사람이 판단하도록 **일부러 멈추게 한 장치**다 |
| `SkillDefinition` 코드 기본값(직선 6 · 2 · 5 · 0.2, VFX 기준 길이 6) | AirStrike:609, 681 | 자산에 칸이 없을 때 쓰는 코드 기본값이다. 밸런싱은 자산을 고치므로 영향이 없다 |
| 생산 타임라인의 **애니메이션 마커 시각과 클립 길이**(예: Flame 6타 오프셋, Quake 1.667, BattleAxe 1.02, Stream 0.5, Inferno 1.5, Fox 85/30, Sniper 52/30, Assault 5/30, BearGuard 13/30, 클립 3초 · 4초) | `RunUnitActionSelfValidation.cs` 1123-1131, 1260, 1365, 1967, 2073, 2161, 2273, 2396, 7323-7342, 7409-7428, 7524-7581, 7663-7680, 8079-8098, 8519-8536 등 [전달] | 애니메이션 타격 시점 계약이고, 사용자가 승인한 타이밍 보정 이력이다(공용 메모리 「Sniper 1:22 approved correction」 · 「Inferno 1:15 user-confirmed correction」 등). **사용자 결정 2026-12-21: 유지** |
| fixture 상수 전부(1절의 fixture 입력값) | 각 파일 | 점검이 직접 넣는 값이다 |

---

## 4. 소스 코드 글자를 비교하는 점검

- **밸런스 숫자가 들어 있는 소스 글자 비교:** 모두 `SupportSkillLoadoutSetup.cs`를 읽는 4곳이다(5절 ②). 셋업 파일 삭제와 함께 없어진다.
- **밸런스와 무관한 배선 · 순서 검사(약 100개)** [전달]: AirStrike, AirStrikeAim, Meteor, SkillZones, SmokeBomb, SupportBuffSkills, SupportNewStatuses, SupportRegen, SupportShield, ServerProjectiles, ProjectileDeathHold, LocalTeamReset, 본 파일의 `UnitFactory` · hook 검사. 밸런싱으로는 실패하지 않으므로 이번에는 그대로 둔다. 리팩터링에 약한 자리는 다음과 같다(둘 다 게임 밸런스 값은 아니다).
  - 줄바꿈 · 들여쓰기까지 비교: SkillZones:371-372, SupportNewStatuses:594, SupportBuffSkills:262
  - 조정 숫자가 들어 있음: AirStrikeAim:262 `zoomSpeed * 0.01f`(카메라 감도), SmokeBomb:470-471 하네스 seed 식
- **실행 결과 문자열 비교:** ServerProjectiles · SmokeBomb · ProjectileDeathHold의 `end.Contains(...)`는 소스가 아니라 fixture 실행 결과를 보는 점검이라 해당 없다.
- **범위 밖 참고:** `Assets/Editor/Tools/TorrentWaveProductionValidation.cs:39-42`는 Torrent VFX 프리팹과 Attack 클립의 내용 해시를 고정한다. 에셋을 다시 만들면 실패하지만 밸런싱과 무관하다 [전달].

---

## 5. `SupportSkillLoadoutSetup.cs`를 지우면 깨지는 곳

셋업 파일: `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs`(+ `.meta`). 112행 `private const int ExpectedAvailableCount = 15;` [확인]. 2026-11-26에 「밸런싱 · 새 지원 스킬 추가 때 쓸 수 있으니 유지」로 닫혔던 파일이다(`PROJECT_STATUS.md` 72행 [확인]). 이번 사용자 결정으로 번복된다.

코드에서 이 파일을 참조하는 곳은 회귀 스위트 7개 파일과 런타임 `SkillDefinition.cs` 하나뿐이다 [확인 — `git grep -l SupportSkillLoadoutSetup HEAD`, 문서 · 메모리 제외].

| # | 위치 | 내용 | 지우면 | 대체안 |
|---|---|---|---|---|
| ① | AirStrike:635-642 (LS-T9 ①), Meteor:455-461 (M-T8), SkillZones:354-362 (Z-T10), SupportNewStatuses:606-614 (S-T9), SupportRegen:537-545 (R-T9), SupportShield:358-366 (Sh-T9) — 6곳 [확인] | `typeof(SupportSkillLoadoutSetup)` 리플렉션으로 `ExpectedAvailableCount == 15` 확인 | **컴파일 오류** | 6곳 삭제 → 공용 검사 1개로 대체(아래) |
| ② | AirStrike:669-674 (LS-T9 ④, 670행에서 파일 읽기 [확인]), Meteor:462-468 (M-T8 표 줄), SmokeBomb:439-444 (E-T12 표 줄), SupportRegen:627-639 (TB-T2 `ValidateTideBlessingSetupGate` 함수 전체, 호출 85행 [확인]) — 4곳 | `File.ReadAllText("Assets/Editor/Setup/SupportSkillLoadoutSetup.cs")` | **실행 중 파일 없음으로 FAIL** | 삭제. 목적이 "셋업 도구를 다시 돌려도 자산이 꺼지지 않게"였으므로 도구가 없어지면 목적도 없어진다. 자산 자체의 계약은 M-T1 · E-T12 자산 검사 · TB-T1 · LS-T9 ②가 계속 본다 |
| ③ | 주석 · 실패 문구: Meteor:26 · 66 · 446 · 454, AirStrike:32-35 · 78-81 · 622-632 · 659 · 669, SkillZones:25 · 70 · 346, SmokeBomb:24 · 68 · 436, SupportNewStatuses:27 · 576, SupportRegen:29 · 35 · 40 · 83 · 506 · 559 · 561 · 563 · 626 · 646 · 684, SupportShield:23 [전달] | "run the setup menu first", PASS 문구 "setup count 15" 등 | 동작 영향 없음, 낡은 안내가 남음 | 문구 정리 |
| ④ | `Assets/_Project/Scripts/Infrastructure/Config/SkillDefinition.cs:189, 329` [확인] | 런타임 코드 주석이 셋업 도구를 언급("일회성 셋업 도구는 이 칸을 쓰지 않는다", "셋업 도구가 이 두 칸을 표 값으로 다시 쓴다") | 동작 영향 없음, 사실과 다른 주석이 남음 | 주석만 고침. **런타임 파일이라 사용자 확인 필요** |

**「15」라는 숫자를 어떻게 볼지:**
- 15는 사용 가능 스킬의 **개수**다. 스킬을 하나 더하거나 빼면 실패하므로 숫자로 다시 박지 않는다.
- 대신 "로드아웃의 모든 칸이 비어 있지 않고 사용 가능"을 검사하면 개수에 묶이지 않는다. 근거는 `GameSystemRules_Skills.md` 머리 설명(19행)의 「「사용 가능」이 꺼진 칸은 없다(규칙 7)」 [확인]와 규칙 7의 「사용 가능」 요소다.
- 이 검사는 지금 개별 자산 계약이 없는 **포격 지원과 EMP**까지 함께 덮는다 — 사용 가능 15개 중 이 둘만 스위트에 개별 검사가 없다 [전달 — grep 0건].
- 슬롯 수를 정확히 5로 고정하지 않는다. 규칙 4는 "최대 5개"다 [확인].
- 읽을 실제 자산: `Assets/_Project/Resources/Config/Skills/SkillLoadoutConfig.asset`, 사용 가능 여부 속성 `SkillData.IsAvailable`(`SkillData.cs:85`) [확인].

---

## 6. 문서 · 메모리에 남는 참조 (이번 작업에서 고치지 않음 — 목록만)

| 위치 | 내용 |
|---|---|
| `Assets/_Project/Docs/PROJECT_STATUS.md` 34행 | 「셋업 스크립트는 유지한다」 [전달] |
| 같은 문서 72행 | 「작업 완료 후 정리할 항목」의 「닫힘(2026-11-26) — 지우지 않고 유지한다」 [확인]. 이번 결정으로 번복 |
| 같은 문서 36 · 37 · 38행 | 셋업 도구를 언급하는 완료 이력 문장 |
| `GameSystemRules_Skills.md` 84행 | 이름은 「에디터 셋업 도구의 검사에서만 읽는다」 [확인]. 셋업 도구가 없어지면 낡은 문장이 된다 |
| `ROADMAP.md` 60행 | 임시값이 「셋업 도구 값 표에 있다」 [전달] |
| `ROADMAP.md` 72행 | 원소 공명을 「셋업 도구(유지)로 다시 넣는다」 [전달] |
| `WORK_HISTORY.md` 31행 | 이력 문장 — 이력이라 그대로 둘 가능성이 높다 |
| `.claude/MEMORY.md` 15 · 17 · 35행 | 「Setup tool … KEPT」 [전달] |
| game-programmer 메모리 `skill-system.md` | 83-85 · 112-114행, §11 「Setup tool kept for good」, §12 셋업 표 동기화 규칙(372행 부근) [전달] |
| game-programmer 메모리 `vfx-presentation.md` | 422행 [전달] |
| 과거 task 문서(2026-11-03 ~ 2026-12-21 Research/Plan 다수) | 이력 기록이라 소급 수정하지 않는다(WORKFLOW [11]) |

`GameSystemRules_Upgrade.md` 11 · 44행의 "셋업" 언급은 다른 도구(×10 업그레이드 적용) 이야기라 해당 없다 [전달 — 문맥상].

---

## 7. 이 조사에서 드러난 결정 사항과 사용자 답 (2026-12-21)

| # | 질문 | 사용자 답 |
|---|---|---|
| 1 | 자산 내용 검사의 숫자를 「정확한 값」 대신 「의미 범위」로 바꿀까? (값이 실수로 바뀐 것을 못 잡는 검출력 하락 포함) | 범위 검사로 변경 |
| 2 | 셋업 파일 삭제로 없어지는 「사용 가능 15개」 검사 6곳을 「실제 로드아웃 전 칸 사용 가능」 검사 1개로 바꿀까? | 전 칸 사용 가능 검사 1개로 대체 |
| 3 | 애니메이션 마커 시각 · 클립 길이 고정은? | 유지 |
| 4 | 셋업 파일 제거와 의존 검사 정리 | 제거 + 의존 검사 함께 정리 |

---

## 8. 예상 변경 파일

**삭제:** `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs` · `.cs.meta`

**회귀 스위트 수정** (`Assets/Editor/Tools/Combat/` 아래): `RunUnitActionSelfValidation.AirStrike.cs` · `.Meteor.cs` · `.SkillZones.cs` · `.SmokeBomb.cs` · `.SupportNewStatuses.cs` · `.SupportRegen.cs` · `.SupportShield.cs` · `.SupportBuffSkills.cs` · `RunUnitActionSelfValidation.cs`(쿨다운 14곳 · Inferno 지속 피해) · `.ServerProjectiles.cs`(투사체 속도) · `.VfxConnections.cs`(MushroomBomber)

**새 파일:** 공용 「로드아웃 전 칸 사용 가능」 검사용 partial 파일 1개(+ `.meta`)

**사용자 확인 후:** `Assets/_Project/Scripts/Infrastructure/Config/SkillDefinition.cs` 주석 2줄
