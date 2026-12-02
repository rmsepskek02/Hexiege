# 힐러 부상 아군 존재 조회 최적화 — 계획

힐러가 부상 아군의 존재만 물을 때 첫 유효 선택에서 종료해 후속 순회를 줄인다. 실제로 누구를 회복할지는 기존 우선순위 검색을 그대로 사용한다.

**검증 전 기존 로직 보존:** bool2호출의 이전 코드는 주석 비활성화로 남긴다. 사용자 문서·구현 승인은 이미 받았으며 재승인 질문 없이 메인 GO로 진행한다.

**문서 역할**
- 목적·질문: 한 파일의 bool 검색 최적화를 기존 힐 동작과 같은 결과로 구현·검증한다.
- 포함: 확정 변경·진단 대응·예상 효과·완료/중단 기준.
- 제외·담당: source/규칙 조사 근거는 [Research](Research.md). 실제 힐 규칙·다른 최적화 변경은 제외한다.
- 원본·갱신: 이번 실행 계획 원본이며 구현/fixture/SDK/실기 결과에 따라 현재 상태를 갱신한다.

## 1. 승인과 수정 범위

사용자의 작성·구현 승인을 받아 전문 설계를 확정하고 계획을 공유했다. 메인 GO 후 구현·실제 source fixture/SDK 제한 검증을 완료했고 최종 source/hash 영수증 대조를 완료했으며 이번 실기에서 존재 판정 동등16표본을 확인했으며 힐 동작 전범위·순 성능은 미검증이다. 변경 제품은 [UnitCombatUseCase.cs](../../../../Scripts/Application/UseCases/UnitCombatUseCase.cs)1파일이다. [Units 규칙33~36](../../../GameSystemRules/GameSystemRules_Units.md)의 대상/순위·HoT·유휴 감시·주기는 바꾸지 않는다.

1. private FindInjuredAllyToHeal(..., bool stopAtFirstMatch=false)를 추가한다.
2. HasInjuredAllyInHealRange/At의 bool2호출만 true를 전달하고 이전 호출을 주석 보존한다.
3. 기존 foreach의 필터·거리·lostRatio·better식을 그대로 둔다. if(better) 안의 best=unit 직후 if(stopAtFirstMatch) return unit.Id를 둔다.
4. 실제 public Find는 기본false로 전체 ranking을 유지한다. 힐량·주기·이동·적 검색·권위/HP writer는 변경하지 않는다.

NaN/Inf·zero/Hex fallback·MaxHp 비정상 입력은 기존 predicate 의미를 그대로 따른다. 최초 거리 통과만으로 조기 반환하지 않고 원래 better가 실제 선택한 경우에만 종료한다.

## 2. bounded 개발 진단과 테스트 대응

Dev/Editor에만 실제 visit와 전체 Count상한을 집계하고 ordinary/override×found/not-found 각최대4, 총16 동일 입력 fullranking.HasValue 비교를 둔다. baselineCalls/inspections와 그 비교 추가부하는 따로 표시한다. 기존 ObserveCombatSpatialEnd 진입점에 HEAL-QUERY summary1행/UseCase scope GUID·coverage를 붙이고 분류 최초 bounded4행도 남긴다. 새 이벤트 구독은 없다. Release는 #if로 진단 전체를 제거한다. 진단은 개발 존속 제안이며 정확 field/source는 최종 구현에 맞춘다.

| 검증 항목 | 직접 자료/진단 대응 | 한계 |
|---|---|---|
| bool ordinary/At 동등 | 실제 Before/New 메서드 동일 입력 fixture + 최대16 runtime 비교 | 미관측 category는 coverage로 구분 |
| 실제 target ID/ranking | public Find/기본false의 동일 입력 ID·순서 대조 | bool true의 반환ID는 내부 존재 판정용이며 실제 target 선택 변경 아님 |
| 필터·거리·NaN/Inf/zero/MaxHp 경계 | source fixture bool·ID·검사 수 | engine/NGO·사용자 실기 미실행 |
| first/middle/last/none 작업량 | 실제 loop visit/baseline loop 대조 | 전체 Count−visit는 baseline 실측 절감 아님 |
| runtime 관측 | 최초4행 + End summary GUID/coverage/mismatch/fault | View 파괴 등 End 누락 가능·End 없음은 전체 수용 근거 아님 |
| 조건부 제거·컴파일 | SDK4구성/Release 진단 경계 확인 | SDK는 native/기기 성능 수용 아님 |

## 3. 예상 효과와 종료 기준

true가 j번째 유효 선택에서 성립하면 U중 j까지만 검사해 이후 U−j를 생략할 수 있다. false/마지막 선택은 전체 검사이며 호출/힐러가 없으면 효과0이다. first/middle/last/none의 실제 통제 fixture는9→1/5/9/9로 확인했으며 아래 결과 절을 따른다. 이는 예상식과 분리한 실제 fixture 작업량이다. 실제 빈도·CPU/FPS/net GC·byte는 미측정이며 진단 baseline 비용을 순 이득으로 합산하지 않는다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** bool/실제 target ranking/경계 입력 동일과 조건부 검사 감소·false 유지, 현재 source와 결과 연결·4SDK 오류0을 확인한 범위에서 개발 검증을 마감한다. target 선택·힐 동작·예외/수치 의미가 달라지거나 진단이 원래 기능에 영향을 주면 중단하고 최소 교정한다. 새 Testcase/QA 문서·메모리·규칙·Git·새 상시 측정 framework는 만들지 않는다. 사용자 실기는 아직 미실행이며 어려운 채팅 시점·정확90초를 요구하지 않는다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 구현·source 제한 검증 결과

private `.utmp/healer-presence-20261126/CompileResults.json`, FixtureReleaseResults.txt, FixtureDevelopmentResults.txt와 실제 진단 source를 직접 대조했다. runtime395/Editor36의 Editor/AndroidDev/Release/EditorTools 오류0·기존 경고25/28/32/0·변경 파일 경고0이다. 실제 Before/New 추출 메서드 비교 Release24case50assert·Dev27case54assert를 통과했다. 의존 UnitData/provider/mapper는 모델이며 Unity/NGO 실제 힐 게임 실행은 아니다.

9유닛의 통제 입력에서 첫 적격9→1, 중간9→5, 마지막9→9, 없음9→9 검사였다. bool과 실제 ranking ID, NaN/Inf·zero override·null provider·self/HP 및 실제 평가한 primary throw를 확인했다. 조기 true 뒤 더는 필요 없는 후속 provider가 throw하는 입력은 의도적으로 호출을 생략하므로 Before와 예외 여부가 다를 수 있다. 모든 예외가 동일하다는 보장이 아니며 실제 평가된 primary 예외 전파와 진단 fault 격리를 구분한다. 이 검사 감소는 실기 CPU/FPS/GC byte가 아니다.

개발 존속 진단은 `[HEAL-QUERY] COVERAGE`와 `SUMMARY`, Policy=heal-presence-v1, Scope GUID/ScopeLifetime=UseCase다. COVERAGE는 분류 최초 최대4행, ordinary false/true·override false/true 각4표본/총16을 비교한다. SUMMARY는 기존 End에서1회 멱등 출력하며 Calls/ProductVisits/CandidateUpper/PrimaryThrows, SamplesOrdinaryFalseTrueOverrideFalseTrue, Compared/DiagnosticBaselineCalls/Limit, SampleOptimizedVisits/SampleBaselineVisits, Mismatches/Faults/ReentrySkipped/Coverage를 제공한다. CandidateUpper는 전체 Count 상한이며 ProductVisits와의 차이를 실제 baseline 절감으로 쓰지 않는다. 표본 baseline 호출·검사 자체는 진단 추가부하다. Compared0은 NotExercised이며 category별0은 미관측이다.

fixture에서16quota·4coverage/End1멱등·fault 격리를 확인했다.423UTF8 byte는 해당 fixture 표본의 최대값일 뿐 모든 값의 보편 상한은 아니다. View 파괴로 End가 누락될 수 있어 COVERAGE 개별 기록과 같은 Scope를 연결한다. Release 진단 제외와 실제 대상 선택 유지 범위로만 수용하며 사용자 실기·Unity 빌드·실제 빈도/순 성능은 미검증이다. 최종 source/hash 통합 영수증을 아래와 같이 직접 대조 완료했다.

## 최종 개발 검증 마감·실기 관측 범위

최종 근거는 `.utmp/healer-presence-20261126/FinalVerificationReceipt.json`(SHAE4581BABB84DBDC419F94D3C65E944A7C3C4C544C78BF8086478285C70B4C970)과 RankingPreservationProof.json/ReleaseDiagnosticProof.json이다. 제품 UnitCombatUseCase source SHA1B0B4F509A6F4F0E1DA9F5D88F035D69A0108D086A707E18F62336DCEC8AC695를 직접 대조했다. runtime395/Editor36 membership과 컴파일 뒤 source 변화0·4구성 오류0을 확인했다. 승인된 parameter/probe/early-return을 역제거하면 원 ranking 본문 exact, public ranking wrapper·range calculation 동일이다. 실제 Release DLL331members 검사에서 진단 member0으로 진단 호출 제외를 확인했다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** DiagnosticBaselineCalls는 시도 수이고 Compared/표본 visit 합계는 성공한 비교만 집계한다. stateful provider의 baseline 추가 읽기는 snapshot 보장이 아니다. probe/int[4]/GUID는 UseCase당 Dev/Editor 진단 비용이며 실제 순 이득·GC byte를 증명하지 않는다. 개발 검증과 이번 실기 로그의 제한된 분석을 마감한다. 현재 native Unity/NGO/HP writer·힐량/주기·시각 자연스러움·기기 성능·빌드는 미실행/미검증이다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 이전 사용자 실기 절차 — 2026-11-26 통합 관측 전 안내 이력

1. 새 Development 앱에서 초월로 단일 경기도 가능하다. 꽃요정과 전투 유닛을 생산해 평소처럼 교전한다.
2. 부상 아군을 치료하는 동작을 관찰하고 결과 화면까지 진행한다. 정확90초·채팅 시점·어려운 경계 재현은 요구하지 않는다.
3. `Hexiege/Logs/Collect Device Logs and Create ZIP`에서 최신 실행 세션을 선택해 저장한다. 실제 힐량/주기·표시는 이번 fixture에서 검증한 것이 아니므로 사용자 관측과 로그를 구분해 판단한다.

로그올리기:heal-presence-query

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

Android16표본에서 존재 판정 불일치/진단 fault0, baseline236→176(60회·25.4237%)를 확인했다. Calls4186 전체 절감률로 확대하지 않으며 추가 baseline16call/236visit은 별도 부하다. Editor Calls0은 Client 권위 검색 미실행으로 구분한다. 힐량·주기·전체 HP 동작·순 CPU/FPS/GC는 미검증이다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`; 상세 수치와 한계는 [Research](Research.md).

## 2026-11-27 사용자 범위 확인·후속 상태

이번 실기의16표본 존재 판정 동등성과 검사 감소를 확인했고 사용자는 잘 적용된 작업을 다음 테스트에서 제외하도록 요청했다. 힐러는 후속 필수 테스트에서 제외한다. 전체 힐 동작·CPU/FPS 전범위 수용이나 순 성능 측정 완료라는 뜻은 아니다.

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

힐러는 앞선 실기16표본의 존재 판정 동등성·검사 감소 확인으로 후속 필수 테스트에서 제외한 상태를 유지한다. 이번 경기는 힐러 전범위 재검증이나 CPU/FPS 추가 측정으로 세지 않는다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
