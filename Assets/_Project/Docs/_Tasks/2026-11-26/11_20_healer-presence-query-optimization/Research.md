# 힐러 부상 아군 존재 조회 최적화 — 조사

힐러가 사거리 안에 부상 아군이 있는지만 확인할 때 가장 우선인 실제 힐 대상을 끝까지 고르는 반복을 줄인다. 실제 힐 대상·회복량·주기·이동과 적 탐색은 유지한다.

**검증 전 기존 로직 보존:** 대체할 기존 로직은 검증 전 주석 비활성화로 보존한다. 예상 작업 감소를 실제 성능 개선이나 검증 PASS로 쓰지 않는다.

**문서 역할**
- 목적·질문: 존재 확인과 실제 힐 대상 선정의 반복을 구분하고 불변 조건을 확인한다.
- 포함: source 조사·규칙 근거·승인/설계/검증 상태.
- 제외·담당: 구체 변경과 테스트/진단 대응은 전문 설계를 받은 뒤 작성할 Plan.md의 책임이다.
- 원본·갱신: 이번 조사 원본이며 확정 설계·실제 검증 결과 수신 때 갱신한다.

## 1. 승인과 현재 상태

2026-11-26 사용자가 새 Task 작성과 구현 진행을 승인했다. 전문 설계를 Plan에 공유하고 메인 GO 후 제품1파일 구현·실제 source fixture/SDK 검증·최종 영수증/source 해시 대조를 완료했다. 현재 이번 통합 실기 분석을 완료했으며 작업별 관측 범위는 마지막 결과 절과 같다. 구체 source 설계는 코드 담당이 소유하며 문서 담당의 제품/Git 수정과 새 실기·빌드 실행은 없다. 기존 다른 dirty는 보존한다.

## 2. 변경 전 source 조사와 반복

아래는 수정 전 조사이며 현재 구현은5절과 최종 결과 절을 따른다. [UnitCombatUseCase](../../../../Scripts/Application/UseCases/UnitCombatUseCase.cs)의 변경 전 HasInjuredAllyInHealRange(1648 부근)는 FindInjuredAllyToHeal(...).HasValue를 소비한다. HasInjuredAllyInHealRangeAt(1655 부근)도 유효한 candidate X/Z 확인 뒤 같은 private ranking 탐색의 HasValue만 쓴다. private 탐색은 전체 Units.Values를 훑어 잃은 체력 비율 최대·동률 거리 최소를 갱신한다. bool 호출에는 최종 target ID가 필요 없지만 실제 대상 선정 API에는 이 순위가 필요하다.

현재 private 함수는 healer null/dead, 팀·생존·HP 필터, self 허용, world position/zero→Hex fallback, CalculateRangeLimits, dist>limit continue, lostRatio와 epsilon0.0001의 better 판정을 사용한다. 특히 NaN/Infinity와 비정상 MaxHp의 원문 의미를 임의로 일반화하지 않는다. 단순히 거리 필터를 통과했다는 이유로 true를 반환해 원문이 실제 선택하지 않는 입력을 수용하면 안 된다. At의 candidate X/Z NaN/Infinity 거절도 유지해야 한다.

## 3. 규칙과 예상 범위

[규칙 인덱스](../../../GameSystemRules.md)와 [Units 규칙33~36](../../../GameSystemRules/GameSystemRules_Units.md)을 읽었다. 같은 팀·생존·부상 아군만, 본인 포함·건물 제외·기존 월드 사거리, 실제 대상은 잃은 비율 최대/동률 거리 최소다. HoT/DoT 독립 시스템·힐러 유휴 감시·발동 준비를 포함하지 않는 기존 총 힐 주기는 바꾸지 않는다.

존재 true를 만드는 첫 원문 유효 선택 이후 종료할 수 있다면 U후보 중 j까지만 검사하고 나머지 U−j를 생략할 수 있다. false는 기존 전체 탐색이며 힐러/존재 조회가 없으면 효과0이다. 실제 빈도·j분포·CPU ms/FPS/GC byte는 미측정이다. 기존 전투 공간 제한·적 bool early-exit를 다시 구현하는 작업이 아니다.

## 4. 후속 설계·검증 연결

전문 담당에게 bool2경로와 실제 ranking API 보존·NaN 등 경계·기존 주석 보존·실제 source 동일 입력 비교·최소 bounded 진단 대응 설계를 요청했다. 확정 결과는 Plan의 파일/알고리즘·동등성·검사 수·진단 대응/미관측 범위·중단 기준으로 반영했다. 새 Testcase·QA 문서·메모리·규칙·상시 문서는 만들지 않는다.

## 5. 확정 설계와 관측 한계

제품 변경은 UnitCombatUseCase1파일이다. private FindInjuredAllyToHeal에 optional stopAtFirstMatch=false를 추가하고 bool2호출만 true를 넘긴다. 원 필터·거리·lostRatio·better 판정을 유지하며 if(better)의 best=unit 직후에만 true이면 unit.Id를 반환한다. 실제 public Find는 기본false로 기존 ranking을 유지한다. bool2호출의 이전 코드는 주석 보존한다.

개발 진단은 실제 loop visit와 전체 Units.Count 상한을 구분한다. Count−visit는 실제 baseline 절감으로 주장하지 않는다. ordinary/override×found/not-found 각최대4·총16 동일 입력에서 full ranking.HasValue를 대조하고 baselineCalls/inspections·mismatch/fault와 추가 비교 비용을 분리한다. 기존 ObserveCombatSpatialEnd에 HEAL-QUERY summary1행/UseCase scope GUID·coverage를 연결하고 분류 최초 bounded4행을 남긴다. 새 구독은 없으며 View 파괴 등으로 End가 없을 수 있다. Release는 조건부 전처리로 진단 전체를 제외한다. 실제 source fixture/SDK 결과와 진단 필드는 아래 결과 절에 연결했다. 사용자 실기·Unity 빌드는 미실행이며 최종 영수증·해시 대조도 완료했다.

## 구현·source 제한 검증 결과

private `.utmp/healer-presence-20261126/CompileResults.json`, FixtureReleaseResults.txt, FixtureDevelopmentResults.txt와 실제 진단 source를 직접 대조했다. runtime395/Editor36의 Editor/AndroidDev/Release/EditorTools 오류0·기존 경고25/28/32/0·변경 파일 경고0이다. 실제 Before/New 추출 메서드 비교 Release24case50assert·Dev27case54assert를 통과했다. 의존 UnitData/provider/mapper는 모델이며 Unity/NGO 실제 힐 게임 실행은 아니다.

9유닛의 통제 입력에서 첫 적격9→1, 중간9→5, 마지막9→9, 없음9→9 검사였다. bool과 실제 ranking ID, NaN/Inf·zero override·null provider·self/HP 및 실제 평가한 primary throw를 확인했다. 조기 true 뒤 더는 필요 없는 후속 provider가 throw하는 입력은 의도적으로 호출을 생략하므로 Before와 예외 여부가 다를 수 있다. 모든 예외가 동일하다는 보장이 아니며 실제 평가된 primary 예외 전파와 진단 fault 격리를 구분한다. 이 검사 감소는 실기 CPU/FPS/GC byte가 아니다.

개발 존속 진단은 `[HEAL-QUERY] COVERAGE`와 `SUMMARY`, Policy=heal-presence-v1, Scope GUID/ScopeLifetime=UseCase다. COVERAGE는 분류 최초 최대4행, ordinary false/true·override false/true 각4표본/총16을 비교한다. SUMMARY는 기존 End에서1회 멱등 출력하며 Calls/ProductVisits/CandidateUpper/PrimaryThrows, SamplesOrdinaryFalseTrueOverrideFalseTrue, Compared/DiagnosticBaselineCalls/Limit, SampleOptimizedVisits/SampleBaselineVisits, Mismatches/Faults/ReentrySkipped/Coverage를 제공한다. CandidateUpper는 전체 Count 상한이며 ProductVisits와의 차이를 실제 baseline 절감으로 쓰지 않는다. 표본 baseline 호출·검사 자체는 진단 추가부하다. Compared0은 NotExercised이며 category별0은 미관측이다.

fixture에서16quota·4coverage/End1멱등·fault 격리를 확인했다.423UTF8 byte는 해당 fixture 표본의 최대값일 뿐 모든 값의 보편 상한은 아니다. View 파괴로 End가 누락될 수 있어 COVERAGE 개별 기록과 같은 Scope를 연결한다. Release 진단 제외와 실제 대상 선택 유지 범위로만 수용하며 사용자 실기·Unity 빌드·실제 빈도/순 성능은 미검증이다. 최종 source/hash 통합 영수증을 아래와 같이 직접 대조 완료했다.

## 최종 개발 검증 마감·실기 관측 범위

최종 근거는 `.utmp/healer-presence-20261126/FinalVerificationReceipt.json`(SHAE4581BABB84DBDC419F94D3C65E944A7C3C4C544C78BF8086478285C70B4C970)과 RankingPreservationProof.json/ReleaseDiagnosticProof.json이다. 제품 UnitCombatUseCase source SHA1B0B4F509A6F4F0E1DA9F5D88F035D69A0108D086A707E18F62336DCEC8AC695를 직접 대조했다. runtime395/Editor36 membership과 컴파일 뒤 source 변화0·4구성 오류0을 확인했다. 승인된 parameter/probe/early-return을 역제거하면 원 ranking 본문 exact, public ranking wrapper·range calculation 동일이다. 실제 Release DLL331members 검사에서 진단 member0으로 진단 호출 제외를 확인했다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** DiagnosticBaselineCalls는 시도 수이고 Compared/표본 visit 합계는 성공한 비교만 집계한다. stateful provider의 baseline 추가 읽기는 snapshot 보장이 아니다. probe/int[4]/GUID는 UseCase당 Dev/Editor 진단 비용이며 실제 순 이득·GC byte를 증명하지 않는다. 개발 검증과 이번 실기 로그의 제한된 분석을 마감한다. 현재 native Unity/NGO/HP writer·힐량/주기·시각 자연스러움·기기 성능·빌드는 미실행/미검증이다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

힐러 Android Calls4186·ProductVisits122011·CandidateUpper122455를 관측했다. CandidateUpper는 전체 Count 상한이지 실제 절감량이 아니다. ordinary/override×found/notfound4범주 각4회, 총16개의 동일 입력 대조에서 baseline236→optimized176으로60회(25.4237%) 표본 검사가 감소했고 Mismatches/Faults/PrimaryThrows/ReentrySkipped는0이었다. 추가 baseline16call·236visit은 진단 부하다. Editor Calls0은 권위 Client 경로의 NotExercised로 구분한다. 실기 존재 판정 동등성과 이16표본의 검사 감소만 확인했으며 전체4186호출의 절감률·힐량/주기·HP writer 전범위·CPU/FPS/netGC·메모리/열은 입증하지 않았다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`; 상세 수치와 한계는 이 결과 절을 원본으로 한다.

## 2026-11-27 사용자 범위 확인·후속 상태

이번 실기의16표본 존재 판정 동등성과 검사 감소를 확인했고 사용자는 잘 적용된 작업을 다음 테스트에서 제외하도록 요청했다. 힐러는 후속 필수 테스트에서 제외한다. 전체 힐 동작·CPU/FPS 전범위 수용이나 순 성능 측정 완료라는 뜻은 아니다.

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

힐러는 앞선 실기16표본의 존재 판정 동등성·검사 감소 확인으로 후속 필수 테스트에서 제외한 상태를 유지한다. 이번 경기는 힐러 전범위 재검증이나 CPU/FPS 추가 측정으로 세지 않는다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
