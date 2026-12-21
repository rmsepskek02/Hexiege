# Plan — 회귀 스위트: 밸런스 수치를 고정값으로 비교하는 검사 정리

## 이 문서는 무엇인가 (먼저 읽기)

회귀 스위트(「Hexiege/Combat/Run Full Regression Suite」)는 게임의 약속이 코드에서 지켜지는지 한 번에 확인하는 자동 점검이다. 사용자는 이 점검을 유지하되 **밸런싱으로 숫자만 바꿨을 때 실패하지 않게** 고치기로 했다([Research.md](Research.md) 서두). 이번 작업은 세 가지다.

1. **밸런스 숫자를 박아 둔 점검을 고친다.** "쿨다운은 정확히 15초" 대신 "쿨다운은 0보다 크다", "공격력 증가 배율은 1보다 크다"처럼 **그 값의 뜻에 맞는 범위**만 확인한다. "실행 코드가 설정값을 그대로 적용하는가"를 보는 점검은 기대값을 **설정 파일에서 읽어 와** 비교하게 바꾼다 — 이쪽은 버그를 잡는 힘이 그대로다.
2. **구식 에디터 메뉴 `SupportSkillLoadoutSetup.cs`를 지운다.** 스킬 설정을 메뉴 안의 표 값으로 덮어쓰는 도구라, 다시 실행하면 밸런싱 값이 되돌아갈 위험이 있었다. 이 파일을 읽던 점검 10곳도 함께 정리하고, 그중 "사용 가능 스킬은 15개" 점검 6곳은 **"실제 스킬 설정의 모든 칸이 비어 있지 않고 사용 가능한가"** 를 보는 점검 하나로 바꾼다. 스킬을 더하거나 빼도 실패하지 않는다.
3. **애니메이션 타격 시점 · 클립 길이 고정은 그대로 둔다.** 밸런스가 아니라 사용자가 승인한 타이밍 보정 계약이기 때문이다.

> **사용자 결정 원문(2026-12-21, 메인 세션 전달):** 「회귀테스트는 실제로 유의미하다고하니 고정된 수치에 의해서 실패가 되지 않도록 수정하자」 · 「메뉴스크립트 제거하는데 문서작성은 생략하고 제거해」 · 셋업 파일 질문에 「제거 + 의존 검사 함께 정리」 · task 문서 질문에 「작성하고 진행」 · 범위 검사 질문에 「범위 검사로 변경」 · 15개 검사 질문에 「전 칸 사용 가능 검사 1개로 대체」 · 애니메이션 고정값 질문에 「유지」.
> 메뉴 제거 자체는 사용자가 문서 생략을 지시했지만, 회귀 검사와 얽혀 있어 이 Plan에 함께 기록한다.
> 브랜치 `claude/regression-robust-checks`(worktree `/home/user/wt-regress`), 기준 HEAD `98b3bdae`. 행 번호는 HEAD 기준이다.

---

## ⚠️ 기존 로직 제거 (WORKFLOW [4] — 최상단 기술)

이번 작업은 주석 처리(비활성화) 대신 **바로 삭제**한다. 사용자가 셋업 파일 「제거」와 「의존 검사 함께 정리」를 직접 결정했고, 삭제 대상은 게임 실행 코드가 아니라 에디터 도구와 그 도구를 읽는 점검이기 때문이다. 되돌릴 경로는 git 이력(`98b3bdae`)이다.

| 제거 대상 | 안전한 근거 |
|---|---|
| `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs` + `.meta` | 에디터 전용 메뉴다. 코드에서 이 파일을 참조하는 곳은 회귀 스위트 7개 파일과 `SkillDefinition.cs` 주석뿐이다(Research 5절 [확인]). 게임 실행 경로는 이 파일을 쓰지 않는다. 2026-11-26 「유지」 결정(`PROJECT_STATUS.md` 72행)은 이번 사용자 결정으로 번복 |
| 리플렉션 `ExpectedAvailableCount == 15` 검사 6곳 — LS-T9 ①(AirStrike:635-642), M-T8(Meteor:455-461), Z-T10(SkillZones:354-362), S-T9(SupportNewStatuses:606-614), R-T9(SupportRegen:537-545), Sh-T9(SupportShield:358-366) | 지운 셋업 클래스를 참조해 **그대로 두면 컴파일 오류**다. 목적("사용 가능 스킬이 빠지지 않았나")은 P-2의 새 공용 검사가 실제 자산으로 대신 본다 |
| 셋업 파일 소스 글자 검사 4곳 — LS-T9 ④(AirStrike:669-674), M-T8 표 줄(Meteor:462-468), E-T12 표 줄(SmokeBomb:439-444), TB-T2(SupportRegen:627-639 함수 전체 + 85행 호출) | 지운 파일을 읽어 **그대로 두면 실행 중 FAIL**이다. 목적이 "셋업 도구를 다시 돌려도 자산이 꺼지지 않게"였으므로 도구가 없어지면 목적도 없어진다. 자산 자체의 계약은 M-T1 · E-T12 자산 검사 · TB-T1 · LS-T9 ②가 계속 본다 |

정확한 고정값 비교를 범위 비교로 바꾸는 것(P-1)은 검사 조건을 지우는 것이 아니라 바꾸는 것이다. 다만 **"값이 실수로 바뀐 것"을 잡는 힘은 없어진다** — 사용자가 감수하기로 했다(Research 7절 1번).

---

## 0. 근거로 읽은 규칙

`GameSystemRules.md` 인덱스를 먼저 읽고 아래 하위 문서를 열었다.

| 문서 · 위치 | 이 Plan에서 쓰는 곳 |
|---|---|
| `GameSystemRules_Skills.md` 「공통 규칙」 규칙 7(데이터 주도 설계) | P-1 · P-2 — 수치의 원본은 ScriptableObject 자산이다. 그래서 실행기 검사의 기대값은 자산에서 읽고, 「사용 가능」 요소를 공용 검사가 확인한다 |
| `GameSystemRules_Skills.md` 머리 설명(19행) 「「사용 가능」이 꺼진 칸은 없다(규칙 7)」 | P-2 — 새 공용 검사가 지키는 규칙 그 자체 |
| `GameSystemRules_Skills.md` 「공통 규칙」 규칙 4(건물당 스킬 수 최대 5개) | P-2 — 슬롯 수를 정확히 5로 고정하지 않는 근거 |
| `GameSystemRules_Skills.md` 「스킬 UI 패널」 규칙 9(3×3 그리드 슬롯 배치) | P-1 — 슬롯 위치 검사는 밸런스가 아니라 이 규칙이라 유지 |
| `GameSystemRules_Skills.md` 「스킬 메커니즘 타입」 규칙 11(타입 A) · 13(타입 C) · 28(지속 상태 구역) · 29(공습) | P-1 — 각 스킬의 상태 종류 뜻(공격력 증가 · 받는 피해 감소 · 둔화 · 빙결 · 회피 · 재생 · 쉴드 · 착탄 지연 · 직선 폭격)에서 범위를 정한다. 「추후 데이터로 확정할 항목」 절대로 수치는 확정이 아니다 |
| `GameSystemRules_Units.md` 「전투 연출 동기화 규칙」 규칙 17(타격 프레임 타이밍의 단일 출처) | P-3 · 유지 분류 — 타격 시점은 클립 이벤트가 출처다. 마커 시각 · 클립 길이 고정은 이 계약이라 유지하고, MushroomBomber 검사는 "설정 = 클립" 관계로 바꾼다 |
| `GameSystemRules_Units.md` 「특수 공격 시스템 규칙」 규칙 36(힐러 쿨다운 예외) | P-3 — BloomFairy만 설정 쿨다운이 실제 쿨다운이다. 범위 검사로 바꾸되 `isHealer`와 마커 검사는 유지 |
| `GameSystemRules_Units.md` 「특수 공격 시스템 규칙」 규칙 41 · 42(InfernoSpirit 지속 피해 · 유닛별 DoT 값 분리) | P-3 — Inferno 지속 피해 값은 따로 저장된 값이어야 한다. 정확한 값 대신 > 0으로 확인 |
| `WORKFLOW.md` [4] 「기존 로직 제거 규칙」 · 「테스트 항목 진단 로그 규칙」 | 최상단 제거 표, 6절 대응표 |

---

## 1. 담당과 순서

| 순서 | 항목 | 담당 | 파일 |
|---|---|---|---|
| 1 | P-1 ~ P-4 검사 수정 · 셋업 파일 삭제 · 새 공용 검사 | game-programmer | Research 8절 목록 |
| 2 | 컴파일 · 회귀 스위트 · 검출력 확인(5절) | game-programmer (결과 검토는 메인 세션) | — |
| 3 | P-5 `SkillDefinition.cs` 주석(주석만) | game-programmer — 결정 2026-12-21: 주석만 정리, 사용자 「주석인데 실행코드야?」 | `Assets/_Project/Scripts/Infrastructure/Config/SkillDefinition.cs` |
| 4 | 완료 후 문서 반영(8절) | document-manager | 8절 목록 |

---

## 2. 변경 항목

### P-1. 스킬 자산 검사 — 범위 검사 · 자산 기대값으로 (근거: 스킬 규칙 7 · 11 · 13 · 28 · 29)

| 검사 ID | 파일:행 | 바꾸는 방법 |
|---|---|---|
| LS-T9 ② | AirStrike:654 | 직선 길이 · 폭 · 간격 · 쿨다운 > 0, 1 ≤ 폭격 횟수 ≤ `SkillData.MaxLineStrikeCount`, 첫 지연 ≥ 0 |
| M-T1 | Meteor:503, 507 | 자산의 지연 · 피해 · 반경 · 쿨다운 · 화상(초당 · 지속) · 예고 기준 시간 > 0. fixture 상수(`MeteorDamage` 등)는 자산 비교에 쓰지 않고 fixture 전용으로 남긴다 |
| Z-T9 | SkillZones:306-307, 320-323 | 지속 · 반경 · 쿨다운 > 0, 수액 늪 0 < 배율 < 1. **서리 감옥 배율 0(빙결)은 그대로 정확히 비교** |
| E-T12 자산 | SmokeBomb:513-517 | 0 < 회피 ≤ 1, 지속 · 반경 · 쿨다운 > 0 |
| S-T6 | SupportNewStatuses:483 | 반복 횟수를 자산 `Duration`으로 계산 |
| S-T7 | SupportNewStatuses:518, 529 | 실행기 기대값 = 자산 값 |
| S-T8 | SupportNewStatuses:547, 569 | 대지의 갑주 0 < 배율 < 1 · 지속 · 쿨다운 > 0, 전술 지령 공격력 > 1 |
| B-5 | SupportBuffSkills:52-65(표), 176, 195 | 176행 자산 내용: 배율 > 1, 지속 · 쿨다운 > 0 / 195행 실행기: 기대값 = 자산 값. 표의 고정 숫자는 범위 검사에 필요 없으면 정리 |
| R-T6 | SupportRegen:438-442 | 실행기 기대값 = 자산 주 효과 · 추가 효과 값 |
| R-T8 | SupportRegen:481-488 | 구조(추가 효과 3줄 · 대상 · 종류) 유지, 재생 > 0, 배율 > 1, 지속 · 쿨다운 > 0 |
| TB-T1 | SupportRegen:648-655 | 구조 유지, 재생 > 0, 증폭 > 1, 지속 · 쿨다운 > 0. `Tide*` 상수는 TB-T3 fixture 전용으로 남김 |
| TB-T4 | SupportRegen:695-699 | 실행기 기대값 = 자산 값 |
| Sh-T8 | SupportShield:308, 312, 340-342 | 자산 내용: 유닛 · 건물 쉴드 · 지속 · 쿨다운 > 0 / 실행기: 기대값 = 자산 값 |

공통: 사용 가능 · 조준 방식 · 메커니즘 · 상태 종류 · 대상 · 추가 효과 줄 수 · 슬롯 위치 · 이름 검사는 바꾸지 않는다(밸런스가 아님 — 규칙 7 · 9).

### P-2. 「로드아웃 전 칸 사용 가능」 공용 검사 신설 (근거: 스킬 규칙 7 · 머리 설명 19행 · 규칙 4)

- **위치:** 회귀 스위트의 **새 partial 파일 1개(+ `.meta`)**, `Assets/Editor/Tools/Combat/` 아래. 파일 이름은 기존 `RunUnitActionSelfValidation.<이름>.cs` 형식을 따르며 구현 시 정한다. 스위트 실행 목록에 한 번 등록한다.
- **읽는 것:** 실제 `Assets/_Project/Resources/Config/Skills/SkillLoadoutConfig.asset`의 **세 종족(인간 · 정령 · 초월) 로드아웃**.
- **통과 조건:** 세 종족 로드아웃이 모두 있고, 각 로드아웃의 **모든 칸이 비어 있지 않으며** 그 스킬이 **사용 가능**(`SkillData.IsAvailable`)이다.
- **고정하지 않는 것:** 사용 가능 스킬 개수(15), 슬롯 수(5). 규칙 4는 「최대 5개」다.
- **실패 문구:** 어느 종족 · 몇 번 칸이 비었는지 / 사용 불가인지를 적는다.
- 이 검사는 개별 자산 검사가 없는 **포격 지원 · EMP**의 사용 가능 여부도 함께 덮는다(Research 5절).

### P-3. 유닛 · 투사체 설정 검사 (근거: 유닛 규칙 17 · 36 · 41 · 42)

| 대상 | 파일:행 | 바꾸는 방법 |
|---|---|---|
| 생산 타임라인 공격 쿨다운 13곳 | `RunUnitActionSelfValidation.cs` 1142 · 1258 · 1363 · 2071 · 2160 · 2272 · 2394 · 2512 · 2627 · 2735 · 2838 · 2952 · 7577 | 유한한 값이고 > 0 |
| BloomFairy | `RunUnitActionSelfValidation.cs:1965` | `isHealer` 유지, 쿨다운 > 0, 마커 검사 유지 |
| InfernoSpirit 지속 피해 | `RunUnitActionSelfValidation.cs:8676-8677` | 초당 피해 · 지속 > 0 |
| 투사체 속도 | `RunUnitActionSelfValidation.ServerProjectiles.cs:1238-1246` | 유닛 7종 · 인간 탑 속도가 각각 유한하고 > 0 |
| MushroomBomber | `RunUnitActionSelfValidation.VfxConnections.cs:86-92` | 설정 타격 시각 == 클립 마커 시각, 설정 쿨다운 == 클립 길이. 클립 마커 1초 · 길이 3초 고정은 유지 |

**유지(바꾸지 않음):** 생산 타임라인의 애니메이션 마커 시각 · 클립 길이 고정(Research 3절) — 사용자 결정 「유지」.

### P-4. 셋업 파일 삭제와 문구 정리

- `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs` · `.meta` 삭제.
- 최상단 표의 리플렉션 6곳 · 소스 글자 검사 4곳 삭제(TB-T2는 함수와 85행 호출 모두).
- 회귀 스위트의 셋업 언급 주석 · 실패 문구 · PASS 문구 정리(Research 5절 ③ 목록 — 예: "run the setup menu first", "setup count 15"). 동작 영향 없음.

### P-5. 런타임 주석 — 결정 2026-12-21: 주석만 정리, 사용자 「주석인데 실행코드야?」

- 범위: `Assets/_Project/Scripts/Infrastructure/Config/SkillDefinition.cs` 189 · 329행 + 61 · 158 · 253 · 354행 — 같은 파일에서 지운 셋업 도구를 언급하는 주석 전부. **주석만** 고치고 코드(필드 · 기본값 · 동작)는 바꾸지 않는다.
- (종전 「미결 — 런타임 파일이라 사용자 확인 전에는 고치지 않는다」 → 2026-12-21 사용자 「주석인데 실행코드야?」로 주석 정리 결정)

---

## 3. 범위 밖 — 제안만 (이번에 고치지 않음, 규칙 6)

| 제안 | 이유 |
|---|---|
| 스키마 상수 `PresentationContractSchemaRevision == 13`이 7개 파일에 중복 | 밸런스와 무관(멀티플레이 형식 버전)이라 유지. 한 곳으로 모으면 스키마 올릴 때 7곳을 고칠 필요가 없어진다 |
| 소스 글자로 배선 · 순서를 보는 검사 약 100개 | 밸런싱으로는 실패하지 않는다. 리팩터링에 약하다(줄바꿈까지 비교하는 SkillZones:371-372 · SupportNewStatuses:594 · SupportBuffSkills:262 등). 동작 검사로 바꾸는 것은 별도 작업 |
| `Assets/Editor/Tools/TorrentWaveProductionValidation.cs:39-42` Torrent 프리팹 · 클립 내용 해시 고정 | 에셋을 다시 만들면 실패. 밸런싱과 무관 |
| 고정값이지만 유지로 분류한 것: 스키마 13, `SkillMechanicType` 값, 슬롯 위치 · 이름, Sh-T10 건물 타입 목록, `SkillDefinition` 코드 기본값, fixture 상수 | Research 3절 이유 |

---

## 4. 위험 요소

| 위험 | 대응 |
|---|---|
| 범위 검사로 바꾼 곳은 "값이 실수로 바뀐 것"을 못 잡는다 | 사용자 감수 결정. 실행기 경로 검사는 자산 기대값으로 바꿔 검출력을 유지한다 |
| 공용 검사가 너무 느슨하면(예: 로드아웃이 아예 없어도 통과) 의미가 없다 | 세 종족 로드아웃이 모두 있어야 하고 칸이 하나도 없으면 실패하게 만든다. 5절 검출력 확인으로 실제 FAIL을 본다 |
| fixture 상수와 자산 비교가 같은 상수를 공유하던 곳(M-T1 · TB-T1)에서 fixture 쪽 검사가 함께 바뀜 | fixture 상수는 그대로 두고 자산 비교에서만 빼낸다 |
| 셋업 파일 삭제 후 다른 곳의 숨은 참조 | 코드 참조는 Research 5절이 전부다 [확인]. 배치 컴파일 exit 0으로 확인 |
| 작업 트리 행 번호가 HEAD와 다름 | 이 Plan의 행 번호는 HEAD `98b3bdae` 기준 위치 안내다 |

---

## 5. 검증

| # | 항목 | 통과 기준 |
|---|---|---|
| V-1 | Unity 배치 컴파일 | exit 0 |
| V-2 | 회귀 스위트 실행 | 전체 PASS. 기준: HEAD에서 PASS 줄 23개 [전달] — 공용 검사 추가 · 검사 삭제로 줄 수는 바뀔 수 있으며, 바뀐 수와 이유를 보고한다 |
| V-3 | 공용 검사의 검출력 | 사용 불가 칸 또는 빈 칸을 넣은 fixture, 혹은 임시 조작(되돌림 포함)으로 **새 공용 검사가 FAIL하는 것**을 확인. 방식은 game-programmer가 가능한 방법으로 정하고 보고한다 |
| V-4 | 범위 검사의 검출력(가능한 범위에서) | 예: 의미에 어긋난 값(받는 피해 배율 ≥ 1 등)에서 해당 검사가 FAIL하는지. 방식은 game-programmer 재량, 수행 여부를 보고한다 |
| V-5 | 셋업 참조 잔존 | `git grep SupportSkillLoadoutSetup` 결과가 문서 · 메모리만 남음(P-5로 `SkillDefinition.cs` 주석도 정리) |

---

## 6. 테스트 항목 ↔ 진단 로그 (WORKFLOW [4])

이번 작업은 에디터 회귀 스위트만 바꾸고 게임 실행 경로는 바꾸지 않는다. 그래서 게임 런타임 진단 로그(`GameLog`)를 새로 넣지 않고, 회귀 스위트가 Unity 콘솔 · 배치 로그에 남기는 PASS/FAIL 줄로 판정한다.

| 테스트 항목 | 로그 이름 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| V-1 컴파일 | Unity 배치 로그 · 종료 코드 | 배치 실행 종료 | exit 0, 컴파일 오류 없음 |
| V-2 스위트 | 회귀 스위트 PASS/FAIL 줄 | 각 검사 묶음 종료 | FAIL 줄 0, 전체 PASS |
| V-3 공용 검사 | 새 공용 검사의 PASS 줄 / 실패 문구(종족 · 칸 번호) | 검사 실행 시 | 정상 자산: PASS / 조작 시: 해당 종족 · 칸을 적은 FAIL |
| V-4 범위 검사 | 해당 검사 ID(예: S-T8)의 FAIL 문구 | 검사 실행 시 | 조작 시 FAIL |

사용자 실기 테스트 항목은 없다(게임 동작 변경 없음).

---

## 7. 결정 기록

| # | 결정 | 출처 |
|---|---|---|
| D-1 | 자산 내용 검사의 밸런스 수치는 의미 범위 검사, 실행기 검사는 자산 기대값 | 사용자 「범위 검사로 변경」 |
| D-2 | `ExpectedAvailableCount == 15` 6곳 삭제 → 전 칸 사용 가능 공용 검사 1개(새 partial), 슬롯 수 고정 안 함 | 사용자 「전 칸 사용 가능 검사 1개로 대체」. 새 partial 파일 배치는 메인 세션 지시 |
| D-3 | 애니메이션 마커 시각 · 클립 길이 고정 유지 | 사용자 「유지」 |
| D-4 | 셋업 파일 삭제, 소스 글자 검사 4곳 삭제 | 사용자 「제거 + 의존 검사 함께 정리」 |
| D-5 | `SkillDefinition.cs` 주석만 정리(189 · 329 · 61 · 158 · 253 · 354행) | 사용자 「주석인데 실행코드야?」(2026-12-21) |

---

## 8. 완료 후 문서 반영 (document-manager — 이번 작업에서는 하지 않음)

| 위치 | 반영할 내용 |
|---|---|
| `Assets/_Project/Docs/PROJECT_STATUS.md` 34행 | 「셋업 스크립트는 유지한다」 → 삭제됨 |
| 같은 문서 72행 | 「닫힘(2026-11-26) — 유지」 줄을 이번 삭제 결정으로 고침(상태 줄이라 그 자리에서 고치고 날짜 조각을 남김) |
| `Assets/_Project/Docs/ROADMAP.md` 60행 | 임시값이 「셋업 도구 값 표에 있다」 → 자산이 원본 |
| `Assets/_Project/Docs/ROADMAP.md` 72행 | 원소 공명을 「셋업 도구(유지)로 다시 넣는다」 → 자산 직접 편집 등으로 고침 |
| `Assets/_Project/Docs/GameSystemRules/GameSystemRules_Skills.md` 84행 | 이름을 읽는 곳 「에디터 셋업 도구의 검사」 → 회귀 스위트의 로드아웃 대조 등 실제와 맞게 (규칙 문서라 사용자 승인 필요) |
| `.claude/MEMORY.md` 15 · 17 · 35행 | 「Setup tool … KEPT」 상태 줄을 그 자리에서 고침 |
| game-programmer 메모리 `skill-system.md`(83-85 · 112-114행, §11, §12 셋업 표 동기화 규칙) · `vfx-presentation.md` 422행 | 셋업 도구 삭제와 공용 검사 신설 반영 |
| `WORK_HISTORY.md` | 이번 작업 항목 추가(31행 이력 문장은 이력이라 유지) |
| 과거 task 문서 | 소급 수정하지 않는다(WORKFLOW [11]) |

---

## 9. 구현 결과 (game-programmer 구현 보고 원문 요약, 2026-12-21)

**파일 변경**

- 삭제: `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs` · `.meta`.
- 신규: `RunUnitActionSelfValidation.SkillLoadoutAvailability.cs` · `.meta` — 검사 **SL-T1**. `SkillLoadoutConfig.asset`을 SerializedObject로 읽어, 세 종족이 각각 1항목씩 있고 칸 수가 1~5이며 모든 칸이 비어 있지 않고(non-null) 사용 가능(IsAvailable)인지 확인한다. `Run()`에서 `ValidateSmokeBombSkill` 다음에 등록했고, 현재 자산에서 15칸을 확인한다.
- 수정: 회귀 스위트 11개 파일.
  - 리플렉션 검사 6곳 · 셋업 파일 읽기 4곳 삭제. `ValidateMeteorSourceAndSetupGates` → `ValidateMeteorSourceGates`로 이름 변경.
  - 자산 계약 범위 검사로 변경: LS-T9 ②, M-T1, Z-T9, E-T12, S-T8, B-5 176, R-T8, TB-T1, Sh-T8 계약.
  - 실행기 기대값을 자산에서 읽도록 변경: S-T6, S-T7, B-5 195, R-T6, TB-T4, Sh-T8 실행기.
  - fixture 상수를 자산 비교에서 분리.
  - 유닛 쿨다운 13곳 + BloomFairy → `UnitConfigCooldownUsable`. Inferno DoT · 투사체 속도 → `IsFinitePositive`. MushroomBomber는 관계 검사.
- P-5: `SkillDefinition.cs` 주석만 정리(D-5).

**검증 (V-1 ~ V-4)** — 컨테이너의 Unity 사본에서 실행.

| # | 결과 |
|---|---|
| V-1 | exit 0, `error CS` 0건 |
| V-2 | PASS 24줄(이전 23 + SL-T1) |
| V-3 | EMP `_isAvailable=0` → SL-T1 FAIL, exit 1. 인간 slot2 null → SL-T1 FAIL. 이때는 사본에서만 SL-T1을 `Run()` 맨 앞으로 임시로 옮겼다 — `GetLoadout`이 빈 칸을 당겨 E-T12가 먼저 실패하기 때문 |
| V-4 | `GlobalStatusChangeExecutor`가 배율을 무시하게 조작 → S-T7 FAIL. 스킬 자산 13개 · 유닛 값을 다른 유효 값으로 바꿈 → exit 0, PASS 24(밸런싱으로 실패하지 않음 확인) |

모든 조작은 원복을 확인했다. 실행 로그는 scratchpad(저장소 밖)에 두었다.

**남은 것**

- 옛 placeholder 스킬 자산(`Skill_*_Bomb/Buff/Dot/Freeze/Heal/Slow`, `Skill_Spirit_ElementalResonance`)이 쓰이지 않은 채 남아 있다 — 범위 밖 제안(규칙 6).
- 문서 · 메모리 후속은 8절 목록.

---

## 변경 이력

| 날짜 | 내용 |
|---|---|
| 2026-12-21 | P-5를 「미결」에서 「주석만 정리」 결정으로 갱신(범위 189 · 329 · 61 · 158 · 253 · 354행), 1절 · V-5 · D-5 동기화, 9절 「구현 결과」 추가 |
