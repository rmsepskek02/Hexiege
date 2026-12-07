# 쿨다운 숫자 갱신 최적화 — 계획

같은 정수의 남은 초가 계속 표시되는 동안 문자열 생성과 text setter를 생략한다. fill은 계속 갱신하고 표시/입력/실제 쿨다운 동작은 유지한다.

**검증 전 보존:** 기존 ToString/text 대입1줄을 주석 비활성화로 남긴다. 사용자 문서·구현 승인은 이미 있으며 메인이 GO를 조율한다.

**문서 역할**
- 목적·질문: 한 공유 UI 컴포넌트를 같은 출력으로 갱신하면서 반복을 줄인다.
- 포함: 확정 변경·위험·진단/검증 대응·완료 기준.
- 제외·담당: source 조사·예시 한계는 [Research](Research.md). 힐러 기능·규칙 변경은 제외한다.
- 원본·갱신: 이번 실행 계획 원본이며 구현/검증 결과 수신 뒤 갱신한다.

## 1. 승인·구체 변경

사용자가 새 문서와 구현을 승인했고 전문 설계를 확정했다. 메인 GO 후 제품1파일 구현과 source fixture를 완료했고 최종 source/hash 영수증 대조도 완료했고 2026-12-02 실기에서 쿨다운 표본 동등성과 format/setter 호출 감소를 확인했으며 전체 CPU/GC/FPS는 미측정이다. 제품은 [SkillCooldownOverlay.cs](../../../../Scripts/Presentation/UI/SkillCooldownOverlay.cs)1파일만 변경한다.

1. 기존 guard/ApplyVisible/fill 계산·매 호출 갱신은 그대로 둔다. 기존 CeilToInt를 사용한다.
2. 정수·TMP 참조·cached string과 CurrentCulture identity/NegativeSign snapshot이 같으면 format/setter를 생략한다. 현재 TMP text가 외부에서 바뀌면 cached string으로 복구하고 format은 추가하지 않는다.
3. Awake/Hide/OnDisable/0이하/TMP 교체는 cache를 무효화한다. 숨김 때 text를 새로 지우지 않으며 기존 NaN/Inf 수치 함수 의미를 유지한다.
4. [Skills 규칙10](../../../GameSystemRules/GameSystemRules_Skills.md)과 [BuildingPanels 물안개 쿨다운](../../../GameSystemRules/GameSystemRules_BuildingPanelsUI.md)을 보존한다. BuildingSkillPanel/MistShrine 공유 caller·입력 가드·실제 cooldown은 변경하지 않는다.

## 2. bounded 개발 진단·검증 대응

Dev/Editor만 calls/format/skips/repair 최소 counter와 초기/same/diff/reset 범주에 분산한 최대16 동일 입력 expected text/fill 비교를 둔다. baseline format은 추가 진단 부하로 분리한다. 첫 실제 관측에 기존 GameEvents.OnGameEnd를1회 구독, OnDestroy 해제/summary fallback을 연결한다. Disable에서는 집계를 끝내지 않는다. component 수명 scope와 정확 최종 field는 구현 source로 정합한다. Release 진단은 통째로 제외하고 새 상시 도구 framework는 만들지 않는다.

| 확인 항목 | 직접 근거 계획 | 경계 |
|---|---|---|
| 정수 경계/동일 초·fill | 실제 Before/New source fixture text/fill·format/setter 계수 | fill 매 호출 동일·문자열 기대값 비교 부하는 별도 |
| Hide/Disable/reopen·TMP 교체 | cache 무효화·null/CanvasGroup 없음 비교 | 실제 Unity 화면은 fixture만으로 수용하지 않음 |
| 외부 writer·문화권 | cached string repair·locale/NegativeSign 입력 | 복구 format0·기존 표시 문자 유지 |
| NaN/Inf·0이하 | 기존 함수/guard와 동일 입력 대조 | 수치 의미를 새 정상화 정책으로 바꾸지 않음 |
| 진단/수명/Release | cap16·GameEnd/Destroy 멱등·4SDK/Release 제외 | 실기 전체 frame/시각·FPS 보장 아님 |

## 3. 수용·예상 효과·실기

동일 text/fill/visible/기존 입력 조건, 경계/재열기 복원과 format/setter 감소를 실제 source fixture로 확인하고4SDK 오류0 범위에서 개발 검증을 마감한다. 기대문자가 달라지거나 stale text·fill 변화·중복 구독/예외 간섭이 있으면 중단·교정한다. 정수 변화가 매 호출 일어나거나 활성 cooldown이 없으면 효과가 작거나0이며150→5는5slot30FPS 조건부 예시일 뿐 실측치가 아니다. CPU/FPS/GC byte는 미측정이다.

구현 뒤 통합 실기는 꽃요정+전투 유닛 일반 교전/치료와 스킬 사용 후 cooldown panel 열기·재열기를 관찰하고1ZIP으로 보관한다. 정확90초·채팅 시점은 요구하지 않는다. source/SDK·fixture·사용자 실기를 구분하며 현재 실기는 미실행이다. 새 Testcase/QA/메모리·힐러 Task·UnitCombatUseCase·다른 dirty·Git는 변경하지 않는다.

로그올리기:heal-cooldown-optimization

## 구현·fixture 결과 — 최종 영수증 대조 완료

private `.utmp/cooldown-label-20261126/FixtureReleaseResults.txt`와 FixtureDevelopmentResults.txt를 직접 확인했다. 실제 full component Before/New source를 사용한 Release5case289checks·Dev7case389checks를 통과했다. 같은 정수60호출의 format60→1/text setter60→1, fill write60→60을 관측했다. Unity/TMP/lifecycle/numeric API는 모델이며 native UI·NaN 변환 실증은 아니다. ToString 호출 수를 실제 새 string 객체 수/GC 할당 수와 같다고 보지 않는다. TMP setter 내부 guard나 runtime formatter cache가 있어 실제 순 CPU/FPS/GC byte는 별도 미측정이다.

4SDK395runtime/36Editor 오류0·기존 경고25/28/32/0·변경 경고0을 보고받았으며 최종 receipt/source 해시와의 연결도 직접 확인했다. 기존 힐러 Task/UnitCombatUseCase와 보호3파일 해시는 보존 범위다. 이번 source 결과만으로 실제 화면/사용자 기능을 수용하지 않는다.

실제 개발 로그는 `[COOLDOWN-LABEL] COVERAGE`/`SUMMARY`, Policy=cooldown-label-v1·ScopeLifetime=Component다. Calls는0값/null text도 포함하므로 Calls−Formats는 절감 수가 아니다. 정상 완료 숫자 경로의 Formats+Skips+Repairs가 과거 format 기회, 회피는 Skips+Repairs, TextSets는 Formats+Repairs 범위로 읽는다. 초기/same/changed/reset 최대16표본의 DiagnosticBaselineFormats는 진단 추가부하다. summary에는 Calls/Formats/TextSets/Skips/Repairs/MissingText·SamplesInitialSameChangedReset·Compared·TextMismatch/FillMismatch/VisibleMismatch/Faults/Coverage를 둔다. Compared0은 NotExercised다.405UTF8 byte는 이번 fixture 표본값이지 보편 상한은 아니다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** 첫 실제 관측 이후 component 한 수명의 최초 End summary만 보장하는 범위다. Disable은 집계를 닫지 않지만 같은 component를 재경기에 재사용하면 다음 경기 summary를 보장하지 않는다. 이번 통합 실기는 fresh 앱1경기를 기준으로 한다. 사용자 실기·Unity 빌드는 아직 미실행이며 최종 영수증에 연결된 범위만 수용한다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 최종 개발 검증 마감·실기 관측 범위

최종 근거는 `.utmp/cooldown-label-20261126/FinalVerificationReceipt.json`(SHAA80C18526F18DFAC58A0BC67F8778FCCD7D83A0C35AFF4DCC8C122CFFAE36D37), PreservationProof.json과 ReleaseDiagnosticProof.json이다. 제품 source SHA4500B25152A4CEBB6779C6233753A40744FD11C3D7CC4684734C1B7123AD47F9를 직접 대조했다. runtime395/Editor36·4SDK 오류0/기존 경고25·28·32·0·변경 경고0을 확인했고 ApplyVisible·양수 visible/fill 본문은 exact, UnitCombatUseCase·caller2개는 byte exact다. Release 실제 member17개 검사에서 진단 member/Observe method0을 확인했다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** 구현·개발자 source 검사/모델 fixture는 완료했다. 매 호출 CurrentCulture/NumberFormat·현재 text getter와 cache 검사라는 추가 작업도 있으므로 순 CPU 절감은 미측정이다. 실제 GC byte·새 string 객체·TMP rebuild·FPS를 format 호출 감소와 동일시하지 않는다. native UI/NaN변환·사용자 실기·Unity 빌드는 미실행이다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

## 이전 통합 사용자 실기와 로그 별칭 — 2026-11-26 안내 이력

`heal-cooldown-optimization`은 이 쿨다운 UI Task와 [이전 힐러 존재 조회 Task](../11_20_healer-presence-query-optimization/Plan.md)를 함께 확인하는1ZIP 별칭이다. 기존 힐러 Task 문서는 수정하지 않는다.

1. fresh Development 앱의1경기에서 초월 꽃요정+전투 유닛을 생산하고 평소처럼 교전·부상 아군 치료를 관찰한다.
2. 초월 지원 스킬을 사용해 쿨다운 panel을 열고 숫자·게이지를 확인한 뒤 닫았다 재열어 표시가 정상인지 본다. 물안개를 위해 다른 종족 추가 경기를 강제하지 않으며 그 공유 경로는 source 검증 범위로 구분한다.
3. 결과 화면으로 진행하고 `Hexiege/Logs/Collect Device Logs and Create ZIP`에서 최신 세션을 선택해1ZIP으로 저장한다. component 수명 최초 End만 요약하므로 fresh 앱1경기를 사용한다. 채팅 시점·정확90초는 요구하지 않는다.

로그올리기:heal-cooldown-optimization

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

쿨다운 진단·패널 지표는 양쪽0으로 runtime 실행/표시 동등성은 미검증이다. 로그 분석 당시에는 구현 실패·사용자 미수행을 단정하지 않았다. 이후 사용자가 안내 부족으로 미진행했다고 직접 확인했다. source 연결과 기존 모델 fixture는 runtime 증거를 대신하지 않는다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`; 상세 수치와 한계는 [Research](Research.md).

## 2026-11-27 사용자 범위 확인 — 당시 미진행 사유·후속 안내 이력

사용자가 쿨다운은 구체 안내를 받지 못해 진행하지 않았다고 직접 확인했다. 이전 로그의0행은 구현 실패 증거가 아니며 2026-11-27 당시에는 이전 회차의 미진행 사유가 확인된 상태였다. 전문 담당이 실제 UI 이름·진입 경로를 source·scene에서 확인해 아래 구체 절차로 확정했다. 그 안내 작성 당시 native UI 실행은 미확인이었으며 최신 사용자/로그 관측은12/02 결과 절을 따른다.

다음 테스트 범위는 토끼 서버 원인 관측과 쿨다운 표시 두 항목만이다. `rabbit-cooldown-check`(21자)는 [토끼 진단](../18_48_rabbit-postcombat-orbit-diagnostics/Plan.md)과 이 Task를 연결하는 새 별칭이다. 이전 `combat-ui-path-orbit`은 이미 수집한4Task 통합 경기 이력으로 보존한다. 힐러 재검증·꽃요정 재생산·경로 별도 테스트·채팅 동기화는 요구하지 않는다. 쿨다운의 구체 UI 절차는 아래와 같으며 서버 진단 설계·구현/검증 근거는 전문 담당 확정 후 반영한다.

### 다음 쿨다운 확인 절차 — source·scene 확인, native UI 미확인

1. 초월에서 자기 팀의 일반 빈 타일(광산·건물 없음)에 **건설목록 다섯 번째200골드 스킬 건물**을 짓는다. 내부 식별은 WillowShrine/BuildingType.MagicBuilding5이며 한국어 건물명은 확인되지 않아 임의로 붙이지 않는다. 별도 연구 전제는 없다.
2. 건물을 열면 버튼은1수액늪·2재생의뿌리·3신목의각성·4숲의포효·5숲의순풍 순서다. **네 번째 ‘숲의 포효’**를 사용한다. 조준이 필요 없고 공격력1.5배8초·쿨다운15초다. 다섯 번째 숲의순풍은 이동속도1.3배여서 토끼 관측에 혼입하지 않도록 이번에는 사용하지 않는다.
3. 발동 직후 패널이 자동으로 닫히는 것은 정상이다. 즉시 같은 건물을 다시 눌러5개 공유 숫자/게이지를 확인하고2~3초 뒤 닫았다 다시 열어 이어지는지 본다. 발동 후 약15초에 표시가 사라지는지 확인한다. 숫자0이나 정확15부터의 표시·성공 토스트는 요구/보장하지 않는다.
4. 토끼 전투 후 이동 관측과 함께 결과로 진행한 뒤 `Hexiege/Logs/Collect Device Logs and Create ZIP`에서 최신 세션을 저장한다. 힐러·경로 재검증과 꽃요정 재생산은 필요 없다. 채팅 시점 동기화는 요구하지 않는다.

source 대응은 `[SKILL-PANEL] SlotLabels`의 Race=Trans/SkillCount=5/S4=숲의포효, Host `[SKILL-BUFF] BuffApplied`의 Kind=AttackPowerMul/MagMilli=1500/DurationMs=8000/Slot=3(0기준)이다. `[COOLDOWN-LABEL]` coverage/End summary의 TextMismatch·FillMismatch·VisibleMismatch/Faults와 Formats/Skips를 대조한다. 이 값만으로 화면 미관·모든 UI 수명을 판정하지 않는다. 이 절차를 작성할 당시 source·scene 확인 범위였으며, 이후2026-12-02 사용자 육안 큰 문제 없음 보고와 로그 표본 확인을 받았다.

로그올리기:rabbit-cooldown-check

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

Host5scope+Client5scope에서 정상 숫자 경로의 과거 format/setter 기회1825회 중 Formats/TextSets65회, Skips1760회·Repairs0으로1760회(96.44%)를 생략했다. Calls3215에는 숨김/0값 경로도 있어 Calls−Formats를 절감 수로 쓰지 않는다. 동일 입력 표본105회에서 Text/Fill/VisibleMismatch·Faults는0이며 추가 DiagnosticBaselineFormats105회는 진단 부하다. Host350→25, Client1475→40의 기회 감소를 합친 값이며 string 객체 수/GC byte/TMP rebuild/CPUms/FPS 절감 측정은 아니다.

양쪽5개 스킬 표시와 숲의 포효 발동·패널 재열기 로그를 확인했고 사용자는 육안 큰 문제가 없다고 보고했다. 연속15초 모든 frame이나 정확0/만료 순간의 표시 전부를 입증하지 않는다. 후반23:14:10.270 순풍 MoveSpeedMul1.3×8초는 별도 이동 조건으로 구분한다. 이전11/26 로그0행과11/27 안내 부족 미진행은 당시 이력이며 현재 쿨다운은 관측 범위 내 적용 확인이다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
