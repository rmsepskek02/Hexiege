# 토끼 유닛 전투 후 원형 이동 원인 분리 — 조사

전투가 끝난 뒤 토끼 유닛이 헥스 타일1개 정도 크기의 원을 그리며 이동한다는 사용자 관측을 로그로 구분한다. 이번은 원인 분류를 위한 진단이며 이동 계산·경로·회전·게임 규칙을 바꾸는 교정은 아니다.

**문서 역할**
- 목적·질문: 실제 경로 입력·복귀 상태·Root 이동/표시 중 어디서 관측이 생기는지 구분한다.
- 포함: 사용자 보고·기존 Trace·이력/규칙 근거·관측 한계와 현재 단계.
- 제외·담당: 정확 필드/cap·검증/실기 절차는 [Plan](Plan.md).
- 원본·갱신: 이번 진단 조사 원본이며 실제 재현/원시 로그·확정 설계 수신 때 갱신한다.

## 1. 승인과 현재 관측

2026-11-26 사용자는 다른 PC의 main에서 RabbitTrickster가 전투 후 타일1개 정도 원을 그리는 현상을 보고했고 진단 로그 추가·새 Task를 승인했다. 이번 실기에서 Client Root의 소형 선회 표본을 확인했다. 정확 source 해시 귀속·서버 목표/상태 원인은 미확정이다. 이전 이동 이슈와 동일 원인이라고 묶지 않는다. 전문 movement_diagnostics 담당의 최종 설계를 확정해 Plan에 공유했고 메인 GO 후2파일 구현·개발 검증을 완료했으며 문서 담당은 제품/Git를 변경하지 않는다.

## 2. 기존 source·이력

[UnitView.cs](../../../../Scripts/Presentation/Unit/UnitView.cs)640/655/671의 BeginPostCombatTrace/CapturePostCombatTrace/PostCombatTraceEvent와 [UnitView.Movement.cs](../../../../Scripts/Presentation/Unit/UnitView.Movement.cs)의 복귀 route/guard/진행·종결 입력이 이미 있다. 기존 UAS-PC-RECOVERY 기록을 우선 재사용해 필요한 관측 경계만 bounded로 보완할 계획이다. 단순 WARN/FAIL·회전각 차이만으로 사용자가 본 원형 이동의 원인을 확정하지 않는다.

[이전 최적화/이동 Research](../../2026-10-28/14_10_android-performance-correction/Research.md)의 PostCombat 사례와 일반 중심/큰 회전 분석은 기존 근거로 보존한다. 과거 합성 재현·62회 후보 거부나 정상 경계 결과를 이번 사용자 장면의 재현/해결로 재사용하지 않는다. 실제 역할·build/session·unit·route/scope가 같은지 먼저 구분해야 한다.

## 3. 규칙·진단 절차

[규칙 인덱스](../../../GameSystemRules.md)를 통해 [Units 이동/전투 복귀 계약](../../../GameSystemRules/GameSystemRules_Units.md)과 [CombatSynchronization](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md), [LogRules](../../../LogRules.md)를 읽었다. 서버 Root 단일 writer·checkpoint/인접/회전·corridor/공격 전환을 유지하고 Client 보간/Visual과 권위 이동 증거를 분리한다. 로그는 Dev/Editor bounded로 기존 기록 경로를 사용하며 이동 로직을 바꾸지 않는다.

`diagnose`의 재현 가능한 피드백 루프→재현 확인→반증 가능한 가설→표적 관측 순서를 적용한다. 현재 같은 증상 재현 루프가 없으므로 원인 가설을 확정하거나 바로 fix하지 않는다. 사용자 승인된 최소 로그로 실제 입력/상태를 확보한 뒤 설계 검증에 연결한다. 새 skill setup·이슈/QA/Testcase·메모리 문서는 만들지 않는다.

## 4. 병행 작업·후속 준비

path-neighbor 재사용3Domain은 구현·실제 CLR 검증을 완료했으며 최종 SDK는 진단 source freeze 뒤 통합 확인 완료했다. 힐러는 실기16표본 동등성을 확인했고 쿨다운은 runtime 미관측이며 개발 검증 근거는 각각 보존한다. 이번 진단 source와 Plan·검증 대응은 확정했고 이번 실기 증거를 분석했으며 새 성능 수치나 개선을 추정하지 않는다.

전용 진단 별칭은 `rabbit-postcombat-orbit-diagnostics`(40자 이내), 나중 통합1경기 별칭은 `combat-ui-path-orbit`이다. 통합4Task 대응과 실기 절차는 확정 Plan4절을 따른다. 현재 실기 로그 분석은 완료했고 증상 교정은 하지 않았다.

## 5. 진단 설계 검토 이력과 확정 범위

관측 대상 source는 UnitView.cs/UnitView.Movement.cs2파일이며 이동 동작·새 RPC는 변경하지 않는다. Rabbit Single을 추가 관측하고 기존 server legacy 범위는 유지하며, 신규 일반 A* hook만0.1초 gate를 hash/copy 전에 적용하고 기존 resume Capture·legacy 상세 history/Failure는 매 frame 원문 그대로 유지한다. Client는 StopCombat 수신 뒤 LateUpdate의 순수 Root/Visual world/local pose·yaw·canonical flip만 읽고 서버 path/phase는 unknown으로 구분한다.

초기에는32ring 완전 공유를 검토했으나 legacy 상세 이력 손실을 막기 위해 기존 legacy32ring은 유지하고 실제 Rabbit 관측 때만 lazy compact Orbit32ring1개를 별도로 둔다. 기존 tracked512/path3배열/Emit은 재사용한다. 모든 unit/512에 새 ring을 선할당하지 않는다. spatialFailure trigger를 재사용해 추가 로그가 연쇄 발생하게 만들지 않는다.4초 geometry의 거리·bbox·누적 방향 변화는 root/visual 독립 suspect Info 후보이며 path/goal 변경 때 window를 초기화해 증거를 잃지 않는 방향이다. 이는 원형 이동 재현·오류 확정이 아니다.

1차 출력량 과다안은 채택하지 않았고 최종 예산은 [Plan](Plan.md)의 dump160/scope323/process4096으로 확정했다. 기존 GameEnd coverage와 미관측/퇴장 수명 구분도 최종 설계로 정합한다. path CLR 검증과 별개로 통합 SDK는 진단 source freeze 후 완료했다.

최종 ring 구분의 이유는 legacy 상세 이력 손실 방지다. 추가 보유는 active Rabbit trace당 compact32slots1개이며 실제 heap byte·CPU 비용은 미측정이다. 기존 path3배열/Emit·tracked512를 재사용하고 새 framework는 없다. dump160/scope323/process4096과2source 범위는 그대로다.

## 최종 진단 구현·제한 검증 완료

최종 근거는 `.utmp/rabbit-orbit-diagnostics-20261126/FinalVerificationReceipt.json`(SHAE3440B70C49BDCC8B71A33FFB88ABEF0438F1FBA9A520E631920463FECBC76A9)과 SourcePreservationProof.json/FixtureResults.txt다. 실제 UnitView source A2214B9D…8BDCE2A·Movement BDE481A9…C56EC3B를 직접 대조했다. UnitView33개·Movement3개 승인 삽입 역변환은 Before exact, 신규 A* gate는 copy/hash 전, legacyFailure 재호출0·새 구독0이다. coverageReported1bool로 같은 Trace의 Begin/Retire 반복에도 coverage1회를 유지해 scope323 상한을 보존한다.

실제 geometry/time gate/budget/formatter 추출의8case24checks를 통과했다. owner identity metadata·log sink·pose 입력은 모델이며 native UnitView/Coroutine/NetworkTransform·실제 사용자 증상 재현은 아니다. Root circle/Visual-only/straight NoSuspect/goal변경/늦은 actor/client12초/log fault·retire/reopen·상한을 확인했다. 관측301scope행/global4096행,100byte header를 가정해 더한 최대795UTF8 byte는 fixture 표본값이지 실제 Unity 모든 행의 보편 native 상한이 아니다.

필드는 reducerSnapshotKnown이 참일 때만 simulationYaw/desiredYaw/phase를 known으로 읽고 네트워크 권위 flag로 오해하지 않는다. committedLocalOrReplicated·routeWaypoint(unknown 가능)·shadowDesired를 구분한다. firstTime/lastRetainedTime은 retained raw ring, triggerTime은 실제 발생 frame이다. goalChangesSampledEpisode/routeChangesSampledEpisode/checkpointTrueSamplesEpisode는 표본 episode 누적이며 모든 실제 전이 수가 아니다. 경로 좌표 payload는 최신값뿐이라 과거 hash만으로 전체 옛 경로를 복원할 수 없다.

최소2초 뒤 suspect를 평가하고 명목4초 window를 reset하지만 프레임 gap에 따라 실제 windowSeconds가 달라질 수 있다. turn은 실제 위치 변위의 진행방향 누적이며 몸 yaw가 아니므로 제자리 몸 회전만으로 위치 orbit 검출을 보장하지 않는다. 기존 legacy32는 그대로, Orbit32는 Begin에서 lazy 생성/Retire 해제·다음 Begin 복원한다.0.1초 gate 때문에 retained 시간은 약3.2초일 뿐4초 전체 raw 보장은 없다. generation4096 상한은 Android process/Editor managed domain 세대이며 Domain Reload 시 reset한다.

기존 UnitView 구독이 전부 사라지면 GameEnd process END도 누락될 수 있다. capped/drop/truncation/unknown/NoSuspectObserved·END 부재를 해결 PASS로 읽지 않는다. 최종 통합431source·SDK4오류0/기존25·28·32·0(통합7Release 기존2경고·신규 아님)과 Release5diagnostic symbols 부재를 확인했다. 구현·개발자 검증 완료/실기 Client Root 선회 관측·서버 원인 미확정이며 이동 로직·RPC·원인 교정은0이다.

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

Client의55논리 dump(110partrows·35unit/lifecycle·1086samples)를 재조립했고 해당 part 누락/중복/충돌/순서 문제는0이었다. 새 Orbit2592행은 process count와 일치하고 global cap/dropped rows/fault는0이다. 다만70suspect 중15회는 trace당2dump cap으로 억제되었으므로 전체 관측 누락0을 뜻하지 않는다. suspect는 Info 기하 조건이며55FAIL이 아니다.

53건은 Visual-only 기하,2건은 Root 포함이다. unit37은19점·1.984205초에서 signed 이동 heading−385.235°/RootYaw−391.498°·net/travel0.263·span0.8733×0.6172world로 Client 본체의 한 바퀴급 소형 선회를 관측했다. 정확 폐곡선이나 서버 원인·실제 화면 재현 증명은 아니다. unit46은32점·3.368557초, signed heading48.204° 대 absolute437.390°/RootYaw−6.359°로 왕복 후보이며 두 번째 완주 원으로 판정하지 않는다.

모든 core는 Client/Flipped이며 phase·goal·wp·route·outcome은 Unknown이다. Host starts122/windows1/suspects0은 pursuitFinish/newBegin 분절과 양립하며 정상/해결 보장이 아니다. 해당 시각 Host goal/target/current waypoint raw가 없고 unit37의22:51:44.556 단발 Chase Move→AlignToMove 기록도 원인 증거가 아니다. Visual LateUpdate 순서/보간 영향도 분리해야 한다. 이번 원문은 Canyon First nonce1의1경기이며 후속 경기 firstEnd guard 소진은 일반 한계일 뿐 실제 후속 경기가 있었다고 확정하지 않는다. 서버 목표·상태 원인은 미확정이고 교정은 하지 않았다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`·`OrbitAnalysisReceipt.json`(SHA256 `584961083AC898B7CC4730EAC910ACDE29AAA42E5F724BC90B6D6D539FF16ADF`)·`OrbitReassemblyProof.json`·`OrbitMetrics.json`·`OrbitRootCases.json`; 상세 수치와 한계는 이 결과 절을 원본으로 한다.

## 2026-11-27 사용자 범위 확인 — 당시 후속 계획 이력

사용자가 승인한 서버 원인 분리 진단 rabbit-orbit-v2 설계를 확정했다. 이번 수정 대상은 UnitView.cs와 UnitView.MovementAuthority.cs의2파일이며 기존 Movement.cs의v1 hook은 유지한다(누적 관련 source는3파일). 메인 GO 후 이번2파일 구현·실제 source 추출 fixture를 완료했고 최종 통합4SDK까지 완료했고 2026-12-02 v2실기 로그 분석을 완료했으며 토끼는 추가 관찰 상태다. 이동/회전/탐색 동작 교정은 이번 승인 범위가 아니다.

다음 테스트 범위는 토끼 서버 원인 관측과 쿨다운 표시 두 항목만이다. `rabbit-cooldown-check`(21자)는 [쿨다운 표시](../13_57_cooldown-label-update-optimization/Plan.md)과 이 Task를 연결하는 새 별칭이다. 이전 `combat-ui-path-orbit`은 이미 수집한4Task 통합 경기 이력으로 보존한다. 힐러 재검증·꽃요정 재생산·경로 별도 테스트·채팅 동기화는 요구하지 않는다. 구체 UI 절차와 서버 진단 구현/검증 근거는 전문 담당 확정 후 반영한다.

로그올리기:rabbit-cooldown-check

확정v2는 경계 반복으로 끊기던 서버 관측을 이어 actual writer 인자·Root 전후·식별/clock과 Host NoSuspect coverage를 연결한다. 기존 기하 threshold·32pose·4k 예산과 legacy 증거는 보존하며 구체 변경·검증 대응은 [Plan](Plan.md)의 Orbit v2 확정 설계를 따른다. v2제품 구현과 실제 source 추출 fixture는 완료했으며 통합 SDK도 완료했고 2026-12-02 v2실기 분석은 완료했고 원인은 미확정이다. native/실기 원인 재현·해결은 확인하지 않았다.

### 2026-11-27 v2 source freeze·개발 fixture 근거

`.utmp/rabbit-orbit-v2-20261127/FinalVerificationReceipt.json`(SHA256 `7D54C612B63E144C4CF319AEDEB2EB1DE6053206D61767C76D66F9D61F7CDF86`)을 직접 대조했다. UnitView SHA `CA0027F00F11C235367BD01054C4041E4754D70929A46BD6AD535C060E81BE71`, Authority SHA `72B688E4EB2B0104A942EBB9C79A5CB9EFD1D3368E7B0FDB9D0296A6B46BFAFD`이며 승인 삽입 역변환39+2개는 원문 exact다. 새 Root return 동작은 불변이고 Writer/A* due gate는 독립이어서 한 gate가 다른 표본 기회를 소비하지 않는다.

실제 geometry/gate/budget/formatter 추출14case38checks를 통과했다. owner metadata·sink·pose/writer 입력은 모델이며 native coroutine/NGO 실행이나 증상 재현/교정 PASS가 아니다. normalKnownWriter32개 입력에서 core32+writer32 논리 표본(각64물리행)을 보존했고 총160행 내 나머지 latest path70행은 Drop으로 표시했다. 모든 원시 경로가 완전하다는 뜻이 아니다. scope323/global4096은 유지하며 fixture global4096행·100byte header 가정 포함 최대794UTF8 byte는 표본값이지 실기 전범위 상한 측정이 아니다.

Host coverage는 actual localFrom/To와 peerFrom/To의 known을 분리하고 atkLifetime을 기록한다. NoSuspect coverage는 전체 서버 궤적을 대신하지 않는다. ring32는4초 raw 전부가 아니며 unknown/truncation·구독 부재·managed-generation 최초 GameEnd 한계도 유지한다. CPU/GC/프레임 시간·진단 순부하는 미측정이다. 현재 v2 구현·개발 fixture 완료/최종 통합 SDK와2026-12-02 실기 분석은 완료했으며 원인 규명·완치 판정은 하지 않는다.

### 최종 통합 SDK 완료·v2 2026-12-02 실기 분석 완료·추가 관찰

`.utmp/rabbit-orbit-v2-20261127/validation/FinalVerificationReceipt.json`의 SHA256 `5616DE0A428ADD131BA8FC435176C81770938C0456C0536E6F8ADA6F19F06FAD`를 직접 검산했다. runtime395/Editor36·총431source의 컴파일 전후 SHA가 모두 stable이고 직전 대비 이번2source 외429개는 동일하다.4구성 오류0·경고25/28/32/0이며 정규화 경고 메시지는 기존과 exact, 신규0이다. 통합8파일 Release에는 기존 UnitView2경고가 있으므로 전체 변경 파일 경고0으로 주장하지 않는다. Release 실제 DLL에서 RabbitWriterContext 등을 포함한 지정10진단 심볼 부재를 확인했다.

관측 fixture의 최종값은 담당 원본14case38checks를 따른다(통합 compile 영수증 limitations에 남은37은 중간값이며 그 단계에서 fixture를 재실행한 결과가 아니다). 최종 source CA0027F0…E81BE71/72B688E4…46BFAFD와 기존 Movement v1·힐러·쿨다운·경로 source 보존을 구분했다. 구현·개발 fixture·SDK 검증은 완료했으며 v2실기 로그는 확보·분석했으며 서버 원인 규명·증상 교정은 미완료다. 이번 단계 Unity UI/native·기기·빌드는 실행하지 않았다. 당시 다음 절차였던 Rabbit+쿨다운 두 항목은 `rabbit-cooldown-check`로2026-12-02 수행·분석 완료했다. 쿨다운 추가 필수 재테스트는 요구하지 않으며 토끼는 사용자 추가 관찰 상태다.

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

Host4198samples·91windows에서 Root suspect0, Client25dump는 모두 VisualOnly/Root0이었다.25/25 netId와 peer time 구간을 Host coverage에 연결했다. 이는 이번 제한 관측의 Root 원형 조건 미검출이며 이전 선회 현상의 완치/Root 문제 교정 완료가 아니다. Host dump0이라 상세 서버 Root/phase/desiredTarget 연속 raw는 없고 Visual LateUpdate/보간·표본 누락 한계도 남는다. 사용자는 육안 큰 문제는 없다고 보고했으나 토끼는 추가 관찰하기로 했다.

별도로 unit35/netId50 RabbitTrickster(Red)에23:14:21.874·21.935 spatialFatalPreflight2건이 있었고 committed hex(5,15)와 Root/candidate hex(5,16), status InvalidInput/preflight Success가 기록됐다. 경기 종료23:14:22.668 약0.8초 전이며 terminalFatalCount2·END FAIL을 누락하지 않는다. observer 원인이나 위치 orbit 증거는 아니며 원인·영향은 미확정이다. 후반 순풍1.3배8초 조건도 기본 이동과 분리한다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
