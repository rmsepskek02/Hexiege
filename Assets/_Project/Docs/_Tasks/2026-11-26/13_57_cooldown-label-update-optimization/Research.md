# 쿨다운 숫자 갱신 최적화 — 조사

같은 남은 초 숫자를 매 frame 다시 문자열로 만들고 설정하는 반복을 줄인다. 숫자가 바뀔 때의 표시는 같게 유지하고 fill·숨김·입력·실제 쿨다운 계산은 그대로 둔다.

**검증 전 기존 로직 보존:** 대체하는 기존 한 줄은 검증 전 주석 비활성화로 남긴다. 예상 호출 감소와 실제 측정/수용을 구분한다.

**문서 역할**
- 목적·질문: 현재 숫자 갱신과 공유 caller·표시 계약을 확인한다.
- 포함: 승인 범위·source/규칙 근거·현재 상태와 성능 한계.
- 제외·담당: 구체 변경·테스트/진단 대응은 코드 담당 확정 설계 뒤 작성할 Plan.md가 맡는다.
- 원본·갱신: 이번 조사 원본이며 확정 설계/검증 결과 수신 때 갱신한다.

## 1. 승인과 현재 상태

2026-11-26 사용자가 새 Task 작성과 구현을 명시 승인했다. 현재 source를 읽어 Research를 작성했고 전문 담당 설계를 Plan에 공유하고 메인 GO 후1파일 구현·source fixture를 완료했다. 최종 source/hash 영수증·컴파일 연결 대조도 완료했으며 2026-12-02 실기에서 쿨다운 표본 동등성과 format/setter 호출 감소를 확인했으며 전체 CPU/GC/FPS는 미측정이다. 제품·힐러 Task/UnitCombatUseCase·다른 dirty·Git·새 실기/빌드는 문서 담당이 변경/실행하지 않는다.

## 2. 변경 전 source와 공유 경로

[SkillCooldownOverlay](../../../../Scripts/Presentation/UI/SkillCooldownOverlay.cs)71~88의 SetCooldown은 remaining/total<=0이면 숨기고, 양수면 표시·Clamp01(remaining/total) fill을 갱신한 뒤 매 호출 `Mathf.CeilToInt(remaining).ToString()`을 text에 대입한다. Awake는 잔여 text/fill을 초기화하고 Hide/ApplyVisible은 기존 CanvasGroup 또는 active 상태를 관리한다. 이번 목표는 같은 정수의 format/set 반복만 줄이는 것이다.

[BuildingSkillPanelUI.Update](../../../../Scripts/Presentation/UI/BuildingSkillPanelUI.cs)362~378은 열린 건물 panel에서 슬롯마다 같은 글로벌 쿨다운을 전달하고 미사용 슬롯은 숨긴다. 최대5slot 범위를 임의 확대하지 않는다. [MistShrinePanelUI.Update](../../../../Scripts/Presentation/UI/MistShrinePanelUI.cs)338도 같은 overlay를 사용하므로 물안개 버튼의 표시/자동모드·입력 가드는 보존해야 한다. 공유 컴포넌트 변경을 스킬 panel만의 동작으로 한정해 검증하지 않는다.

## 3. 규칙과 기대 효과 경계

[규칙 인덱스](../../../GameSystemRules.md)와 [Skills 규칙10](../../../GameSystemRules/GameSystemRules_Skills.md)을 읽었다. 쿨다운 중에만 스윕과 남은 초를 표시하고 사용 가능하면 숨기며 글로벌 쿨다운은 슬롯1~5에 적용된다. fill 매frame·숫자 올림·visible·입력·실제 쿨다운을 바꾸는 규칙 개정은 아니다. 진단은 [LogRules](../../../LogRules.md)의 bounded 개발 로그로 연결하며 정확 필드·cap은 전문 설계 수신 뒤 정한다.

이전5slot·30FPS·모두 활성 cooldown·정수 초 단조 감소 조건의150→약5format/초(해당 호출 약96.7%)는 예시 계산이지 실측치가 아니다. 패널 닫힘/쿨다운 없음/빈 slot은 효과가 줄거나0이며 실제 CPU/FPS/GC byte는 미측정이다. 실제 호출수·쓰기 수와 표시 동등성을 source 기반 비교한 뒤 검증 범위만 보고한다.

## 4. 후속 검증 준비

cache 초기화/숨김/재열기·정수 변화·같은 정수·total/fill 변화·공유 MistShrine·null UI 참조/기존 수치 경계·진단 무간섭을 설계에서 확인해야 한다. bounded 개발 진단과 실제 source 동일 입력 비교·컴파일/Release 경계·실기 한계의 대응표는 확정 Plan에서 작성한다. 아래 source fixture의 제한 검증은 완료했고 native/실기 수용은 아직 없다. 새 Testcase·QA 문서·메모리·다른 문서는 만들지 않는다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** 후속 통합 실기 계획은 꽃요정과 전투 유닛의 일반 교전/치료, 스킬 사용 후 쿨다운 panel 열기·닫기·재열기 확인이다. 실제 절차는 Plan 확정 뒤 안내하며 한 ZIP의 로그 작업명은 `heal-cooldown-optimization`을 사용한다. 현재는 실기 미실행이다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 5. 확정 설계

SkillCooldownOverlay1파일에서 guard/ApplyVisible/fill은 유지한다. CeilToInt 정수·TMP 참조·cached string·문화권 키(CurrentCulture identity/NegativeSign snapshot)를 사용해 조건이 같으면 ToString/text setter를 생략한다. 외부 writer로 현재 TMP text가 달라졌으면 cached string으로 복구하며 추가 format은 하지 않는다. Awake/Hide/OnDisable/0이하/TMP 교체는 무효화하되 숨김 때 기존과 달리 text를 새로 지우지 않는다. NaN/Inf는 기존 수치 함수를 그대로 따른다. 기존 ToString1줄은 주석 보존한다.

Dev/Editor만 calls/format/skips/repair와 최대16 동일 입력 expected text/fill 비교를 두고 baseline format 추가부하를 별도 집계한다. 첫 실제 관측에 기존 GameEvents.OnGameEnd를1회 구독하고 OnDestroy에 해제·summary fallback을 두며 Disable에서 집계를 닫지 않는다. scope는 component 수명이며 Release 진단 전체를 제외한다. 구현과 아래 fixture 결과는 확인했고 최종 source/hash 영수증 대조도 완료했다.

## 구현·fixture 결과 — 최종 영수증 대조 완료

private `.utmp/cooldown-label-20261126/FixtureReleaseResults.txt`와 FixtureDevelopmentResults.txt를 직접 확인했다. 실제 full component Before/New source를 사용한 Release5case289checks·Dev7case389checks를 통과했다. 같은 정수60호출의 format60→1/text setter60→1, fill write60→60을 관측했다. Unity/TMP/lifecycle/numeric API는 모델이며 native UI·NaN 변환 실증은 아니다. ToString 호출 수를 실제 새 string 객체 수/GC 할당 수와 같다고 보지 않는다. TMP setter 내부 guard나 runtime formatter cache가 있어 실제 순 CPU/FPS/GC byte는 별도 미측정이다.

4SDK395runtime/36Editor 오류0·기존 경고25/28/32/0·변경 경고0을 보고받았으며 최종 receipt/source 해시와의 연결도 직접 확인했다. 기존 힐러 Task/UnitCombatUseCase와 보호3파일 해시는 보존 범위다. 이번 source 결과만으로 실제 화면/사용자 기능을 수용하지 않는다.

실제 개발 로그는 `[COOLDOWN-LABEL] COVERAGE`/`SUMMARY`, Policy=cooldown-label-v1·ScopeLifetime=Component다. Calls는0값/null text도 포함하므로 Calls−Formats는 절감 수가 아니다. 정상 완료 숫자 경로의 Formats+Skips+Repairs가 과거 format 기회, 회피는 Skips+Repairs, TextSets는 Formats+Repairs 범위로 읽는다. 초기/same/changed/reset 최대16표본의 DiagnosticBaselineFormats는 진단 추가부하다. summary에는 Calls/Formats/TextSets/Skips/Repairs/MissingText·SamplesInitialSameChangedReset·Compared·TextMismatch/FillMismatch/VisibleMismatch/Faults/Coverage를 둔다. Compared0은 NotExercised다.405UTF8 byte는 이번 fixture 표본값이지 보편 상한은 아니다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** 첫 실제 관측 이후 component 한 수명의 최초 End summary만 보장하는 범위다. Disable은 집계를 닫지 않지만 같은 component를 재경기에 재사용하면 다음 경기 summary를 보장하지 않는다. 이번 통합 실기는 fresh 앱1경기를 기준으로 한다. 사용자 실기·Unity 빌드는 아직 미실행이며 최종 영수증에 연결된 범위만 수용한다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 최종 개발 검증 마감·실기 관측 범위

최종 근거는 `.utmp/cooldown-label-20261126/FinalVerificationReceipt.json`(SHAA80C18526F18DFAC58A0BC67F8778FCCD7D83A0C35AFF4DCC8C122CFFAE36D37), PreservationProof.json과 ReleaseDiagnosticProof.json이다. 제품 source SHA4500B25152A4CEBB6779C6233753A40744FD11C3D7CC4684734C1B7123AD47F9를 직접 대조했다. runtime395/Editor36·4SDK 오류0/기존 경고25·28·32·0·변경 경고0을 확인했고 ApplyVisible·양수 visible/fill 본문은 exact, UnitCombatUseCase·caller2개는 byte exact다. Release 실제 member17개 검사에서 진단 member/Observe method0을 확인했다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** 구현·개발자 source 검사/모델 fixture는 완료했다. 매 호출 CurrentCulture/NumberFormat·현재 text getter와 cache 검사라는 추가 작업도 있으므로 순 CPU 절감은 미측정이다. 실제 GC byte·새 string 객체·TMP rebuild·FPS를 format 호출 감소와 동일시하지 않는다. native UI/NaN변환·사용자 실기·Unity 빌드는 미실행이다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

양쪽 원문에서 쿨다운 진단0행, SlotLabels/MistUseUI 지표0이었다. 이번 runtime 캐시 실행·숫자/게이지·재열기 동등성은 미검증이다. 로그 분석 당시에는 누락 원인을 미확정으로 두고 구현 실패나 사용자 미수행을 단정하지 않았다. 이후 사용자가 구체 안내 부족으로 쿨다운 테스트를 진행하지 않았다고 직접 확인했다. runtime 표시/성능 검증은 여전히 남아 있다. 현재 Game scene의6개 Overlay enabled·참조 연결은 source 자료로서 설치된 runtime 실행 증거가 아니다. 기존 모델 fixture의60call format60→1·textsetter60→1·fill60→60과 이번 미관측은 구분한다. CPU/TMP rebuild/FPS/GC byte·새 string 객체 수는 여전히 미측정이다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`; 상세 수치와 한계는 이 결과 절을 원본으로 한다.

## 2026-11-27 사용자 범위 확인 — 당시 미진행 사유·후속 안내 이력

사용자가 쿨다운은 구체 안내를 받지 못해 진행하지 않았다고 직접 확인했다. 이전 로그의0행은 구현 실패 증거가 아니며 2026-11-27 당시에는 이전 회차의 미진행 사유가 확인된 상태였다. 당시에는 source 확인 후 구체 안내 예정이었으며 이후 Plan의 절차를 제공하고2026-12-02 실기 관측을 완료했다.

다음 테스트 범위는 토끼 서버 원인 관측과 쿨다운 표시 두 항목만이다. `rabbit-cooldown-check`(21자)는 [토끼 진단](../18_48_rabbit-postcombat-orbit-diagnostics/Plan.md)과 이 Task를 연결하는 새 별칭이다. 이전 `combat-ui-path-orbit`은 이미 수집한4Task 통합 경기 이력으로 보존한다. 힐러 재검증·꽃요정 재생산·경로 별도 테스트·채팅 동기화는 요구하지 않는다. 구체 UI 절차와 서버 진단 구현/검증 근거는 전문 담당 확정 후 반영한다.

로그올리기:rabbit-cooldown-check

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

Host5scope+Client5scope에서 정상 숫자 경로의 과거 format/setter 기회1825회 중 Formats/TextSets65회, Skips1760회·Repairs0으로1760회(96.44%)를 생략했다. Calls3215에는 숨김/0값 경로도 있어 Calls−Formats를 절감 수로 쓰지 않는다. 동일 입력 표본105회에서 Text/Fill/VisibleMismatch·Faults는0이며 추가 DiagnosticBaselineFormats105회는 진단 부하다. Host350→25, Client1475→40의 기회 감소를 합친 값이며 string 객체 수/GC byte/TMP rebuild/CPUms/FPS 절감 측정은 아니다.

양쪽5개 스킬 표시와 숲의 포효 발동·패널 재열기 로그를 확인했고 사용자는 육안 큰 문제가 없다고 보고했다. 연속15초 모든 frame이나 정확0/만료 순간의 표시 전부를 입증하지 않는다. 후반23:14:10.270 순풍 MoveSpeedMul1.3×8초는 별도 이동 조건으로 구분한다. 이전11/26 로그0행과11/27 안내 부족 미진행은 당시 이력이며 현재 쿨다운은 관측 범위 내 적용 확인이다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
