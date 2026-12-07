# 토끼 유닛 전투 후 원형 이동 진단 — 계획

전투가 끝난 토끼 유닛의 실제 Root·관측 Visual 이동과 경로 입력을 함께 남겨 사용자가 본 원형 이동을 구분한다. 이번은 관측 추가이며 이동/회전·전투·RPC를 교정하는 작업은 아니다.

**기존 동작 보존:** 기존 movement 본문은 관측 삽입 역변환 동일성을 확인한다. legacy spatial failure dump를 다시 호출해 연쇄 로그를 만들지 않는다.

**문서 역할**
- 목적·질문: bounded 증거로 관측 현상과 경로/수명·표시 경계를 나눈다.
- 포함: 승인된2파일 관측·예산·검증 대응·실기 절차/판정 한계.
- 제외·담당: 사용자 보고·규칙·이력은 [Research](Research.md). 원인 교정은 증거 후 별도 범위다.
- 원본·갱신: 이번 실행 계획 원본이며 source/fixture/통합 SDK·실기 결과 수신 때 갱신한다.

## 1. 승인과 source 관측

사용자의 새 문서·진단 추가 승인을 받아 최종 설계를 공유한다. 메인 GO 후 구현·source fixture/통합 SDK 검증을 완료했고 실기 로그 분석에서 Client Root 선회 표본을 확인했으며 서버 원인은 미확정이다. 제품은 [UnitView.cs](../../../../Scripts/Presentation/Unit/UnitView.cs)와 [UnitView.Movement.cs](../../../../Scripts/Presentation/Unit/UnitView.Movement.cs)2파일이다.

- Rabbit Single Begin을 추가하며 nonRabbit Single의 기존 동작은 유지한다. 신규 server Rabbit 일반 A* capture1hook만0.1초 gate를 hash/copy 전에 적용한다. 기존 resume Capture·매 frame legacy32 상세 history/copy/hash·Failure 내용은 변경하지 않는다.
- Client는 accepted StopCombatAnimation 이후 LateUpdate에서 Root/ObservedVisualRoot 순수 pose/yaw만 읽는다. PresentationPosition getter는 호출하지 않는다. local/world·canonical flip·role/unit/TraceGUID/Policy=rabbit-orbit-v1을 연결한다.
- 권위 측 path/phase known과 Client unknown을 분리한다. Client episode12초, phase/close/reengage·실제 종료를 구분한다. 신규 RPC·이동/회전속도·경로·행동 변경은 없다.
- 기존 GameEnd callback에서 static first guard 후 tracked512의 Rabbit 숫자 마감/process coverage를 처리한다. 새 이벤트 구독은 없고 메인 스레드 observer 예외는 원래 게임 동작과 격리한다.

## 2. suspect와 출력 예산

Root/Visual 각각 최소2초 뒤 평가하고 명목4초에 reset하는 geometry window에서 이동거리>=3tile, max XZ span<=2.5tile, 이동방향 누적 turn>=270을 만족하면 suspect Info 후보로 기록한다. 원인 확정·FAIL이 아니다. net displacement·goal/path/waypoint 변경 수를 기록하고 이런 변경 때문에 window를 reset하지 않는다.

기존 legacy32ring과 별개인 신규 Orbit32ring은 실제 Rabbit 관측 시 lazy 생성하고0.1초 표본의 최근 약3.2초 raw를 보관하며 실제 retained 시간을 기록한다.4초 전체 raw가 남는다는 보장은 없다. 기존 resume history를0.1초로 줄이면 상세 증거를 잃으므로 legacy32는 그대로 두고 새 Orbit32만 분리했다. 추가 보유 상한은 active Rabbit trace당32slots이며 heap byte/CPU는 미측정이다. 기존 tracked512/path3배열/Emit은 재사용하고 다른 unit/512 선할당이나 새 framework는 없다. 표본 간격은 실제 runtime/프레임에 따라 달라질 수 있다.

| 범위 | 최종 상한·내용 |
|---|---|
| dump | 물리160행.32sample compact1~2행과 route/corridor/pending8좌표 chunk를 포함해 잘림을 표시 |
| TraceGUID scope | Orbit dump2회+closure최대2행+coverage1행=최대323행 |
| 새 앱 process | 추가 Orbit4096행=일반4094+cap notice1+첫 GameEnd process coverage1 예약 |

모든 새 Orbit 행은 budget을 통과하고 실제 suspect 출력 때 소모하므로 늦은 유닛을 미리 배제하지 않는다. 기존 legacySpatial 출력은 별도이며 위 예산에 포함됐다고 주장하지 않는다. capped/drop/truncation/unknown·NoSuspectObserved는 증상 해결이나 관측 완전성의 증거가 아니다. raw UTF8<900을 검증한다.

## 3. 테스트와 자료 대응

| 검증 항목 | 직접 자료/개발 검증 계획 | 한계 |
|---|---|---|
| 순수 관측·무간섭 | movement 원문 역변환 동일성·getter 금지·예외 격리 fixture | 실제 원형 이동 재현/원인 증명 아님 |
| geometry | Root/Visual 독립4초 집계·path변경 비reset·의심/비의심 경계 | 규칙 위반 자동 FAIL 아님 |
| 수명·역할 | Single/server/client·12초·close/reengage·GameEnd first guard | Client 권위 path/phase unknown |
| 예산·원문 완전성 |160/323/4096 실제 행 cap·UTF8·32ring retained/truncation | legacy 출력/4초 raw 전부 포함 아님 |
| 배포 경계 | Release 관측 제외·path3Domain과 최종 SDK4구성 통합 | SDK는 native/멀티 실기 수용 아님 |

현재 path-neighbor3Domain CLR 결과는 별도이며 최종 SDK는 진단 source freeze 뒤 path3Domain과 통합1회 확인 완료했다. 새 framework·이슈·QA/Testcase·메모리·규칙·Git 수정은 없다.

## 4. 이전 통합 실기 절차·종료 기준 — 2026-11-26 안내 이력

현재 사용자가 재현 가능한 환경을 가진다. Android Host+Editor Client 양쪽 같은 최신 Development build의 fresh 앱1경기를 권장한다. Rabbit이 살아남은 전투 뒤 평소 이동을 관찰한다. 토끼가 전멸하면 postcombat 이동은 미관측이므로 같은 경기에서 다시 생산하면 된다. 이어서 꽃요정 부상 아군 치료와 초월 지원 스킬의 쿨다운 panel 닫기/재열기도 함께 확인한다. 채팅 시점·정확90초를 요구하지 않는다. 결과로 진행 후 최신 세션을 통합 수집 메뉴로1ZIP 저장한다.

`combat-ui-path-orbit`은 이 Rabbit 진단, [경로 이웃 재사용](../14_17_path-neighbor-reuse/Plan.md), [쿨다운 UI](../13_57_cooldown-label-update-optimization/Plan.md), [힐러 존재 조회](../11_20_healer-presence-query-optimization/Plan.md)의4Task 대응 별칭이다. 이번 통합 분석은 네 Task의 각 Research/Plan에 해당 관측 범위만 반영한다.

개발 검증은 관측 무간섭·source 연결·bounded 필드/수명/출력 예산·통합 SDK 범위로 마감한다. 실제 장면과 로그가 연결되기 전 원형 이동의 원인·해결을 확정하지 않으며 unknown/소진/미관측은 별도 기록한다. 관측이 writer/실제 상태를 바꾸거나 예산/예외 경계가 깨지면 중단·교정한다.

로그올리기:combat-ui-path-orbit

## 최종 진단 구현·제한 검증 완료

최종 근거는 `.utmp/rabbit-orbit-diagnostics-20261126/FinalVerificationReceipt.json`(SHAE3440B70C49BDCC8B71A33FFB88ABEF0438F1FBA9A520E631920463FECBC76A9)과 SourcePreservationProof.json/FixtureResults.txt다. 실제 UnitView source A2214B9D…8BDCE2A·Movement BDE481A9…C56EC3B를 직접 대조했다. UnitView33개·Movement3개 승인 삽입 역변환은 Before exact, 신규 A* gate는 copy/hash 전, legacyFailure 재호출0·새 구독0이다. coverageReported1bool로 같은 Trace의 Begin/Retire 반복에도 coverage1회를 유지해 scope323 상한을 보존한다.

실제 geometry/time gate/budget/formatter 추출의8case24checks를 통과했다. owner identity metadata·log sink·pose 입력은 모델이며 native UnitView/Coroutine/NetworkTransform·실제 사용자 증상 재현은 아니다. Root circle/Visual-only/straight NoSuspect/goal변경/늦은 actor/client12초/log fault·retire/reopen·상한을 확인했다. 관측301scope행/global4096행,100byte header를 가정해 더한 최대795UTF8 byte는 fixture 표본값이지 실제 Unity 모든 행의 보편 native 상한이 아니다.

필드는 reducerSnapshotKnown이 참일 때만 simulationYaw/desiredYaw/phase를 known으로 읽고 네트워크 권위 flag로 오해하지 않는다. committedLocalOrReplicated·routeWaypoint(unknown 가능)·shadowDesired를 구분한다. firstTime/lastRetainedTime은 retained raw ring, triggerTime은 실제 발생 frame이다. goalChangesSampledEpisode/routeChangesSampledEpisode/checkpointTrueSamplesEpisode는 표본 episode 누적이며 모든 실제 전이 수가 아니다. 경로 좌표 payload는 최신값뿐이라 과거 hash만으로 전체 옛 경로를 복원할 수 없다.

최소2초 뒤 suspect를 평가하고 명목4초 window를 reset하지만 프레임 gap에 따라 실제 windowSeconds가 달라질 수 있다. turn은 실제 위치 변위의 진행방향 누적이며 몸 yaw가 아니므로 제자리 몸 회전만으로 위치 orbit 검출을 보장하지 않는다. 기존 legacy32는 그대로, Orbit32는 Begin에서 lazy 생성/Retire 해제·다음 Begin 복원한다.0.1초 gate 때문에 retained 시간은 약3.2초일 뿐4초 전체 raw 보장은 없다. generation4096 상한은 Android process/Editor managed domain 세대이며 Domain Reload 시 reset한다.

기존 UnitView 구독이 전부 사라지면 GameEnd process END도 누락될 수 있다. capped/drop/truncation/unknown/NoSuspectObserved·END 부재를 해결 PASS로 읽지 않는다. 최종 통합431source·SDK4오류0/기존25·28·32·0(통합7Release 기존2경고·신규 아님)과 Release5diagnostic symbols 부재를 확인했다. 구현·개발자 검증 완료/실기 Client Root 선회 관측·서버 원인 미확정이며 이동 로직·RPC·원인 교정은0이다.

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

Client55dump 재조립은 완전하지만70suspect 중15회는 trace당2dump cap으로 억제됐다. 53Visual-only/2Root 포함이며 unit37의 한 바퀴급 선회는 관측됐고 unit46은 왕복 후보이다.55suspect를55FAIL로 읽지 않는다. Host starts122/windows1/suspects0은 해결 증거가 아니며 Client의 goal/path/phase Unknown과 Host raw 부재로 서버 원인은 미확정이다. 이 분석 당시 이동 교정·새 테스트 요구는 없었다. 이후 승인된 서버 원인 진단 보강은 아래 현재 계획으로 구분한다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`·`OrbitAnalysisReceipt.json`(SHA256 `584961083AC898B7CC4730EAC910ACDE29AAA42E5F724BC90B6D6D539FF16ADF`)·`OrbitReassemblyProof.json`·`OrbitMetrics.json`·`OrbitRootCases.json`; 상세 수치와 한계는 [Research](Research.md).

## 2026-11-27 사용자 범위 확인 — 당시 후속 계획 이력

사용자가 승인한 서버 원인 분리 진단 rabbit-orbit-v2 설계를 확정했다. 이번 수정 대상은 UnitView.cs와 UnitView.MovementAuthority.cs의2파일이며 기존 Movement.cs의v1 hook은 유지한다(누적 관련 source는3파일). 메인 GO 후 이번2파일 구현·실제 source 추출 fixture를 완료했고 최종 통합4SDK까지 완료했고 2026-12-02 v2실기 로그 분석을 완료했으며 토끼는 추가 관찰 상태다. 이동/회전/탐색 동작 교정은 이번 승인 범위가 아니다.

다음 테스트 범위는 토끼 서버 원인 관측과 쿨다운 표시 두 항목만이다. `rabbit-cooldown-check`(21자)는 [쿨다운 표시](../13_57_cooldown-label-update-optimization/Plan.md)과 이 Task를 연결하는 새 별칭이다. 이전 `combat-ui-path-orbit`은 이미 수집한4Task 통합 경기 이력으로 보존한다. 힐러 재검증·꽃요정 재생산·경로 별도 테스트·채팅 동기화는 요구하지 않는다. 쿨다운의 구체 UI 절차는 아래와 같으며 서버 진단v2 구현·fixture·SDK 근거는 아래 완료 절과 같으며 이번 실기 수집·분석은 완료했고 재현 원인 규명을 위한 추가 관찰을 유지한다.

### 다음 쿨다운 확인 절차 — source·scene 확인, native UI 미확인

1. 초월에서 자기 팀의 일반 빈 타일(광산·건물 없음)에 **건설목록 다섯 번째200골드 스킬 건물**을 짓는다. 내부 식별은 WillowShrine/BuildingType.MagicBuilding5이며 한국어 건물명은 확인되지 않아 임의로 붙이지 않는다. 별도 연구 전제는 없다.
2. 건물을 열면 버튼은1수액늪·2재생의뿌리·3신목의각성·4숲의포효·5숲의순풍 순서다. **네 번째 ‘숲의 포효’**를 사용한다. 조준이 필요 없고 공격력1.5배8초·쿨다운15초다. 다섯 번째 숲의순풍은 이동속도1.3배여서 토끼 관측에 혼입하지 않도록 이번에는 사용하지 않는다.
3. 발동 직후 패널이 자동으로 닫히는 것은 정상이다. 즉시 같은 건물을 다시 눌러5개 공유 숫자/게이지를 확인하고2~3초 뒤 닫았다 다시 열어 이어지는지 본다. 발동 후 약15초에 표시가 사라지는지 확인한다. 숫자0이나 정확15부터의 표시·성공 토스트는 요구/보장하지 않는다.
4. 토끼 전투 후 이동 관측과 함께 결과로 진행한 뒤 `Hexiege/Logs/Collect Device Logs and Create ZIP`에서 최신 세션을 저장한다. 힐러·경로 재검증과 꽃요정 재생산은 필요 없다. 채팅 시점 동기화는 요구하지 않는다.

source 대응은 `[SKILL-PANEL] SlotLabels`의 Race=Trans/SkillCount=5/S4=숲의포효, Host `[SKILL-BUFF] BuffApplied`의 Kind=AttackPowerMul/MagMilli=1500/DurationMs=8000/Slot=3(0기준)이다. `[COOLDOWN-LABEL]` coverage/End summary의 TextMismatch·FillMismatch·VisibleMismatch/Faults와 Formats/Skips를 대조한다. 이 값만으로 화면 미관·모든 UI 수명을 판정하지 않는다. 절차는 source·scene 확인 범위이며 실제 native 화면 확인 결과는 아직 없다.

로그올리기:rabbit-cooldown-check

## Orbit v2 구현·개발 fixture 완료 — 통합 SDK 완료·2026-12-02 실기 분석 완료·추가 관찰

짧은 전투·추격·복귀 Begin/Finish는 관측 boundary로 남기되 기존 Orbit의4초 구간과 ring을 reset하지 않는다. 최초 Authority Chase 또는 Client accepted Start부터 시작하고 실제 Retire/GameEnd/disable/death에서만 종료한다. Client12초는 최근 Start/Stop boundary에서 연장하되 기하 구간은 reset하지 않는다. legacyActive/history/Failure는 바꾸지 않는다.

shared ApplyMovementAuthorityFrame의 기존 개발 진입점에서 Rabbit0.1초 due token에 before Root/yaw/frame을 담고, 기존 finally에서 after Root와 **실제 입력 인자** desiredTarget/candidate/nextTarget/corridor[pathIndex] waypoint/source command destination/pursuit/trackingTargetID/directionCommitted를 관측한다. due gate는 copy/hash보다 앞선다. phase/intent는 known snapshot을 순수 읽기한다. 실제 return enum이나 gameplay 성공을 추정하지 않고 writerStateCommitObserved/exceptionObserved와 faulted를 구분한다. 목표 재검색·새 RPC·새 logger/framework는 추가하지 않는다.

NetObjectId는 IsSpawned 등 known 조건에서만 기록한다. 기존 NetworkUnit.TryReadAttackPresentationClock을 재사용해 NGO 현재/Client 추정 serverTime을 연결한다. 그 generation 출력은 실제 attack phase lifetime을 나타내는 atkLifetime 축약이며 원 packet 전송 시각이나 다른 세대값으로 확대 해석하지 않는다.

RootWindowAttempted/VisualWindowAttempted를 독립 관리해 Visual 먼저 발견 후 Root 문턱을 넘는 경우를 예약한다. Visual-only scope최대1/Root 예약1/총2dump다. server Host가 NoSuspect여도 samples>0이면 기존 Retire coverage1행에 netId/time from-to/clock 종류/local windows/root geometry suspect windows/latest writer context known-frame을 남긴다. scope coverageReported1회 보호와480byte 이하 payload 검증을 적용하고 모든 새 행을 기존 global4k budget에 통과시킨다. Client NoSuspect 전체 raw는 추가하지 않는다.

| 검증 대상 | 직접 개발 증거 계획 | 해석 한계 |
|---|---|---|
| Begin/Finish 반복 | boundary 반복 후 구간/ring 비reset | runtime 서버 원인 확정 아님 |
| 실제 writer 맥락 | 진입 인자·finally after Root·예외 격리 | 반환/공격 완료 추정 금지 |
| Root 후기 발견 | Visual 먼저/Root 나중 예약 slot fixture | 모든 선회 검출 보장 아님 |
| Host 무의심 coverage | samples>0·1회·known/unknown·payload cap | NoSuspect=정상 판정 아님 |
| 무간섭·배포 | 관측 삽입 역변환 same gameplay·Release 제외·예산 검증 | 개발 fixture는 native 실행이 아니며12/02 실기 로그 관측은 아래 결과 절로 구분 |

geometry0.1초/min2~명목4초/32pose·dump160행·scope2dump/323행·generation4096행과 threshold는 유지한다. 구현·개발 fixture·최종 통합 SDK와2026-12-02 실기 수집·분석은 완료했다. 재현 원인 규명을 위한 추가 관찰을 유지한다. 이 보강 자체는 원인 fix나 증상 해결을 뜻하지 않는다.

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
