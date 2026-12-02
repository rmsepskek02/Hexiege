# 경로 탐색 이웃 임시 목록 재사용 — 조사

경로를 찾는 노드마다 새로 만드는 최대6칸 이웃 목록의 임시 생성 부담을 줄일 수 있는지 확인한다. 같은 입력의 경로·방향·선택 우선순위를 유지하며 이동 규칙은 바꾸지 않는다.

**검증 전 보존:** 대체하는 기존 로직은 검증 전 주석 비활성화로 남긴다. 구조상 줄일 수 있는 생성식과 실제 byte/ms/FPS 측정은 구분한다.

**문서 역할**
- 목적·질문: A*/FlowField 이웃 목록의 반복 생성과 순서·수명 계약을 확인한다.
- 포함: 현재 source·기존 최적화와의 구분·승인/설계 상태·검증 경계.
- 제외·담당: 구체 변경·검증 대응은 [Plan](Plan.md)이 맡는다.
- 원본·갱신: 이번 조사 원본이며 확정 설계와 실제 결과 수신 때 갱신한다.

## 1. 승인과 현재 상태

2026-11-26 사용자는 앞선 두 최적화의 실기 확인이 현재 어려워 다른 최적화도 함께 진행하고 새 Task를 작성하도록 승인했다. 현재 source 조사를 기록하고 전문 담당 설계·메인 GO 후 구현을 적용했고 실제 source CLR·최종 통합 SDK 검증을 완료했고 이번 통합 실기 분석은 완료했지만 작업별 미관측·미측정 경계는 유지한다. 기존 힐러의 실기16표본 동등성과 쿨다운 runtime 미관측을 구분하며 이 Task로 실기 수용을 대신하지 않는다. 제품·다른 Task·Git·새 테스트/빌드를 문서 담당이 변경/실행하지 않는다.

## 2. 변경 전 source의 구체 반복

[HexGrid.GetWalkableNeighborCoords](../../../../Scripts/Domain/Hex/HexGrid.cs)244~258은 호출마다 capacity6의 새 List를 만들고 HexDirection0부터 Count까지 기존 순서로 Neighbor/TryGetValue/IsWalkable을 검사해 반환한다. [HexPathfinder](../../../../Scripts/Domain/Hex/HexPathfinder.cs)83은 A* 확장 노드마다 이를 호출한다. [HexFlowField](../../../../Scripts/Domain/Hex/HexFlowField.cs)101의 목적지 이웃 seed와122의 BFS 각 노드도 같은 API를 호출한다.

확인 대상은 이 반복 임시 List이며 경로 반환 List나 open/closed 구조 전체를 없애는 안이 아니다. direction 열거 순서·walkability·blocked 좌표·gScore/동률 우선순위·BFS seed/next 방향을 그대로 유지해야 한다. 확정 설계는 탐색 호출별 local scratch1개이며 기존 API 호환과 독립 결과 소유권을 유지한다.

이전 완료한 적 공간 후보 제한과 전투 후 이동 복귀6방향 조회는 다른 경로다. 이번 source에는 노드 단위 새 List 생성이 남아 있음을 확인했으며 전문 담당이 기존 UnitMovementUseCase620/727의 직접6방향 복귀 조회와 이번 노드별 List 반복이 다른 범위임을 확인했다. collider 제거는 필요성이 미확정이므로 자산을 삭제하지 않는다. AI CountUnits 병합도 별도 남은 후보지만 낮은 빈도 범위로, 현재는 노드 단위 반복 구조를 비용 규모 관점에서 검토한다. 절대 절감 ms1위라는 확정은 아니다.

## 3. 불변 계약·효과 한계

[규칙 인덱스](../../../GameSystemRules.md)와 [Units 이동 계약](../../../GameSystemRules/GameSystemRules_Units.md)의 checkpoint·타일 인접·corridor/권위 이동과 U-MOV-ALIGN을 확인했다. 실제 중심 순서·Root 이동/회전·270/안전 전이·공격 전환을 바꾸는 수정이 아니다. 입력과 순회 순서를 보존한 같은 경로/Flow 방향을 개발 자동 비교해야 한다.

노드 N회 확장에서 N번의 임시 목록 생성식이 있다면 재사용으로 후속 생성을 줄일 가능성이 있으나 scope는 각 Pathfind/Flow.Compute 호출 내부 local로 확정했다. 실제 문자열/객체 총량·GC byte·CPU/FPS는 측정 전 추정하지 않는다. 기존 private source harness를 재사용하는 범위로 검증하고 측정 인프라를 확대하지 않는다. 실제 게임·이동 시각·멀티/기기 검증은 source/fixture·SDK와 분리한다.

## 4. 설계 수신 후 Plan 작성

전문 담당에게 기존 List API 호환·6방향 순서·A*/BFS 정답/우선순위·재진입 수명·같은 입력 actual source 비교·최소 진단 대응안을 요청했다. 확정안을 Plan의 파일 목록·동일 입력 비교·완료/중단 기준으로 연결했다. 새 Testcase·QA 문서·메모리·규칙은 만들지 않으며 현재 구현을 적용했고 최종 검증 결과와 영수증을 아래처럼 수신·대조했다.

## 5. 확정 범위

제품은 Domain의 HexGrid/HexPathfinder/HexFlowField3파일이다. Grid는 caller가 준 List를 Clear한 뒤 원래6방향 enum 순서·TryGetValue·IsWalkable로 채우는 overload를 추가한다. 기존 반환 API도 새 List(cap6)에 같은 helper를 사용해 호환한다. 기존 반복 본문을 활성 공유 helper로 옮기는 것이며 삭제하지 않는다.

A*는 early return 뒤 탐색당 local1개로 노드 사이 재사용, Flow.Compute는 local1개를 nonwalkable 목적지 seed enqueue가 끝난 뒤 BFS에 순차 재사용한다. static/shared scratch·lease는 없고 결과 owned path/flow dictionary는 새로 반환한다. 기존 호출 줄은 주석 보존한다. 예상 생성식은 A* 확장 N>0일 때 N→1, Flow N+seed조회 S→1이며 실제 노드/6방향 검사량·순서·동률·목적지 정책은 같다. 실제 fixture 수치는 아래 최종 결과 절을 따른다. Domain→Application 로그 역참조·새 runtime 진단 없이 private actual source CLI로 검증한다.

## 최종 source·CLR·통합 SDK 검증 완료

private `.utmp/path-neighbor-reuse-20261126/FinalVerificationReceipt.json`(SHA6B02F45B46246305BEE50FF5158621DEDF87D7D296993AE516FE553F991F3564), PathFixture.Results.txt·FixtureSourceIdentity.json과 FinalSourceHashes/FinalSevenSourceHashes를 연결했다.11×21 synthetic open/틈 있는 장애물/분리 벽과 Pointy/Flat에서18,372검사·이웃1,398좌표·A*1,104query·Flow5,544좌표query의 이웃열/전체 path/flow next/GetPath exact를 확인했다. 실제 맵 generator 출력이나 native 게임 재현은 아니다. namespace 분리와 생성식/호출 counter 외 실제 Domain 본문을 사용했고 Domain 타입 모델은 없다.

Flow open231이웃 호출은 그대로231이며 cap6 List 생성식231→1, A* 통제 query229호출은 그대로229이며 생성식229→1, early return0→0이다. 노드/조회 수 감소가 아니며 결과 owned path/flow dictionary는 계속 생성한다. Grid 기존 loop exact, A*/Flow의 승인 교체를 역적용하면 Before 전체 exact다. local buffer/결과 수명 독립 검증이지 전체 경로 탐색 thread safety 증명은 아니다. 실제 heap 객체 총수·GC byte·CPU/FPS는 미측정이다.

Rabbit 진단까지 합친 최종431source(runtime395/Editor36) 전후 SHA stable·4SDK 오류0/기존 경고25·28·32·0을 확인했다. Domain3파일 경고0이며 통합7파일 Release의 기존 UnitView 경고2는 신규가 아니다. Release Rabbit5symbols metadata 부재와 힐러/쿨다운 source 보존도 확인했다. 구현·개발 검증과 이번 통합 경기 분석을 마감하며 runtime 할당·native 전범위 확인은 남긴다. 새 런타임 진단·이동/회전/경로 정책·Git/빌드는 변경하지 않았다.

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

이번 통합 경기에는 이웃 List 생성 횟수 runtime 계수가 없다. 따라서 일반 이동 로그를 기존 실제 Domain source CLR18372검사의 경로 동등성이나 List 생성 감소에 대한 추가 runtime 증명으로 쓰지 않는다. 기존 통제 Flow231→1/A*229→1 생성식 감소와 이웃 조회 횟수 불변은 개발 검증 범위로 유지한다. 실제 경로 전범위 수용·GC byte/ms/FPS·runtime 할당 감소는 미측정/미검증이며 이번 분석에서 새 이동 정책 교정은 없다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`; 상세 수치와 한계는 이 결과 절을 원본으로 한다.

## 2026-11-27 사용자 범위 확인·후속 상태

기존 실제 Domain source 동등성18372검사를 완료한 경로 이웃 재사용은 사용자의 범위 정리에 따라 후속 필수 테스트에서 제외한다. 이번 실기의 runtime GC byte/할당 계수·ms/FPS는 여전히 미측정이며 기존 개발 검증을 실기 정량 측정으로 바꾸지 않는다.

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

경로 이웃 임시 List 재사용은 기존 실제 Domain source18372검사 완료·후속 필수 테스트 제외를 유지한다. 이번 경기 일반 이동을 runtime 할당/GC byte·ms/FPS 감소 증명으로 확대하지 않는다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
