# 경로 탐색 이웃 임시 목록 재사용 — 계획

이웃 좌표를 모으는 임시 List를 탐색 호출 안에서만 재사용한다. 같은 이웃 순서·A* 경로·Flow 방향을 유지하며 결과 목록과 dictionary의 소유권은 바꾸지 않는다.

**검증 전 기존 호출 보존:** 대체하는 호출 줄은 주석 비활성화로 남긴다. Grid의 원래 반복 본문은 삭제하지 않고 활성 공유 overload로 이동한다.

**문서 역할**
- 목적·질문: 임시 생성만 줄이면서 동일 경로 결과와 호출 독립성을 검증한다.
- 포함: 확정3파일 변경·검증 대응·효과/수용 경계.
- 제외·담당: source/기존 작업 대조는 [Research](Research.md). 이동 규칙과 runtime 진단은 변경하지 않는다.
- 원본·갱신: 실행 계획 원본이며 메인 GO·실제 결과 수신 때 갱신한다.

## 1. 승인과3파일 변경

사용자가 새 Task와 함께 진행을 승인했고 전문 설계를 메인에 공유·GO 후 구현했다. 메인 GO 후3Domain 구현을 적용했고 실제 source CLR 및 병행 진단을 포함한 최종 통합 SDK 검증을 완료했다. 이번 통합 실기 분석은 완료했지만 runtime 할당 계수·native 전범위 검증은 없다.

| 파일 | 구체 변경 | 불변 |
|---|---|---|
| [HexGrid](../../../../Scripts/Domain/Hex/HexGrid.cs) | GetWalkableNeighborCoords(coord,List destination) overload. Clear 후 기존i0..5/TryGetValue/IsWalkable/Add 본문 사용. 기존 반환 API는 새 cap6 List를 helper로 채움 |6방향 순서·walkability·반환 API 호환 |
| [HexPathfinder](../../../../Scripts/Domain/Hex/HexPathfinder.cs) | early return 뒤 local List1개를 loop 밖에 만들어 노드마다 채워 재사용 | open/closed·blocked·gScore·동률·owned path |
| [HexFlowField](../../../../Scripts/Domain/Hex/HexFlowField.cs) | Compute당 local1개. nonwalkable 목적지 seed enqueue 완료 후 같은 목록을 BFS에서 재사용 | seed 순서·목적지 정책·flow next/owned dictionary |

전역/shared scratch·lease를 만들지 않아 호출별 독립성을 유지한다. 기존 UnitMovementUseCase의 복귀6방향 완료 작업은 재구현하지 않는다. Units 이동의 인접/checkpoint·방향·안전·권위 규칙을 수정하지 않는다.

## 2. 테스트와 증거 대응

기존 private actual source 검증 수단을 재사용하고 Before/New3Domain 소스를 동일 입력으로 CLR 실행한다. Domain에서 GameLog/Application을 참조하지 않고 새 runtime logger/framework를 추가하지 않는다.

| 항목 | 직접 검증 출력 계획 | 미검증 경계 |
|---|---|---|
| 이웃 목록/순서 | 같은 grid 모든 좌표의 이웃 좌표열 exact·caller List Clear | runtime Unity 전체 맵 수용 아님 |
| A* 정답/우선순위 | 전체 path 좌표열 exact, start==goal·invalid·blocked·동률·연결 단절 | 실제 이동/시각·멀티 동기화 별도 |
| Flow seed/방향 | 성채/nonwalkable seed와 flowNext/GetPath exact | 실제 경기 모든 맵/호출 빈도 미측정 |
| 독립 수명/소유권 | 반복 호출·다른 grid·기존 owned 결과 불변 | 새 전역 cache/shared scratch 없음 |
| 임시 생성 감소 | source 생성식 계수와 CLI JSON/txt | GC byte·ms/FPS 측정 아님 |
| 현재 source 연결 | 추출 identity·SDK4구성 | SDK는 native/기기 수용 아님 |

## 3. 예상 효과·수용/중단 기준

A* 확장 N>0의 이웃 임시 List 생성식 N→1, Flow의 BFS N+seed조회 S→1이 예상 구조다. 노드 수·6방향 검사 수는 그대로이며 결과 path/flow 소유 데이터 생성은 남는다. early return이면 scratch를 만들지 않는 기존 조건을 보존한다. 아래 fixture에서 List 생성식 실행 수를 확인했으나 GC byte/CPU ms/FPS는 미측정이다.

**개발 검증 당시 범위(2026-11-26 통합 실기 전):** 같은 입력의 이웃 순서·A* 전체 path·flow next/GetPath exact, 반복/독립 소유권과 조건별 생성 감소, source/결과 연결·4SDK 오류0을 확인한 범위로 개발 검증을 수용한다. 경로/동률·차단/seed 정책이나 이전 owned 결과가 달라지면 중단·교정한다. 처음에는 실기가 어려웠으나 이후 사용자가 가능하다고 알려, 별도 추가 경기를 강요하지 않고 Rabbit/힐러/UI 통합 fresh1경기에서 일반 이동도 함께 확인할 계획이다. 실제 정상 동작 실기 결과는 대기이며 CLR 결과를 runtime 전범위 수용으로 바꾸지 않는다. 현재 관측 범위는 아래 통합 실기 분석을 따른다.

힐러는 실기 존재 판정16표본 동등성을 확인했고 쿨다운은 진단·패널 실행 증거0으로 runtime 미검증이다. 새 Testcase/QA 문서·메모리·규칙·다른 dirty·Git/빌드는 변경하지 않는다.

## 최종 source·CLR·통합 SDK 검증 완료

private `.utmp/path-neighbor-reuse-20261126/FinalVerificationReceipt.json`(SHA6B02F45B46246305BEE50FF5158621DEDF87D7D296993AE516FE553F991F3564), PathFixture.Results.txt·FixtureSourceIdentity.json과 FinalSourceHashes/FinalSevenSourceHashes를 연결했다.11×21 synthetic open/틈 있는 장애물/분리 벽과 Pointy/Flat에서18,372검사·이웃1,398좌표·A*1,104query·Flow5,544좌표query의 이웃열/전체 path/flow next/GetPath exact를 확인했다. 실제 맵 generator 출력이나 native 게임 재현은 아니다. namespace 분리와 생성식/호출 counter 외 실제 Domain 본문을 사용했고 Domain 타입 모델은 없다.

Flow open231이웃 호출은 그대로231이며 cap6 List 생성식231→1, A* 통제 query229호출은 그대로229이며 생성식229→1, early return0→0이다. 노드/조회 수 감소가 아니며 결과 owned path/flow dictionary는 계속 생성한다. Grid 기존 loop exact, A*/Flow의 승인 교체를 역적용하면 Before 전체 exact다. local buffer/결과 수명 독립 검증이지 전체 경로 탐색 thread safety 증명은 아니다. 실제 heap 객체 총수·GC byte·CPU/FPS는 미측정이다.

Rabbit 진단까지 합친 최종431source(runtime395/Editor36) 전후 SHA stable·4SDK 오류0/기존 경고25·28·32·0을 확인했다. Domain3파일 경고0이며 통합7파일 Release의 기존 UnitView 경고2는 신규가 아니다. Release Rabbit5symbols metadata 부재와 힐러/쿨다운 source 보존도 확인했다. 구현·개발 검증과 이번 통합 경기 분석을 마감하며 runtime 할당·native 전범위 확인은 남긴다. 새 런타임 진단·이동/회전/경로 정책·Git/빌드는 변경하지 않았다.

## 2026-11-26 통합 실기 분석 결과

2026-11-26 통합 실기 원본은 `2026-11-26_22_54_combat-ui-path-orbit_01.zip`(604659byte, SHA256 `abdb696c5f56a967bd71dc0210cc18a6bca21f8d3f8c38a2ded4f32c377cc0a2`)이다. ArchiveIndex.json의8entry·9595678byte와 원문 SHA를 대조했다. Android Host Blue의4번 원문과 Editor Client Red의7번 원문은 shared session `9c7227cd110884cda0b6bf3b6cd77bc85ccfa4f0c42542993c4aa936789912c7`인 새1경기이며0·2번 Android 과거 세션은 합산하지 않는다. private 근거는 `.utmp/combat-ui-path-orbit-analysis-20261126/`이며 원본/기기 삭제·재명명·업로드·제품 교정은 실행하지 않았다.

이번 경기에는 이웃 List runtime 생성 계수가 없어 기존 Domain CLR18372검사 및 통제 생성식 감소와 구분한다. runtime 할당·GC byte/ms/FPS는 미측정이며 추가 실기 절차를 일괄 요구하지 않는다.

직접 근거: `HealerCooldownAnalysis.json`·`ArchiveIndex.json`; 상세 수치와 한계는 [Research](Research.md).

## 2026-11-27 사용자 범위 확인·후속 상태

기존 실제 Domain source 동등성18372검사를 완료한 경로 이웃 재사용은 사용자의 범위 정리에 따라 후속 필수 테스트에서 제외한다. 이번 실기의 runtime GC byte/할당 계수·ms/FPS는 여전히 미측정이며 기존 개발 검증을 실기 정량 측정으로 바꾸지 않는다.

## 2026-12-02 실기 결과·현재 수용 범위

2026-12-02 원본 `2026-12-02_23_18_rabbit-cooldown-check_01.zip`은281552byte/SHA256 `7207143085222235e34c0910850287116b79fbe4b18e5ae139556c1664082221`이며6entry의 byte/SHA 검증을 확인했다. private 근거는 `.utmp/rabbit-cooldown-analysis-20261202/ArchiveIndex.json`·`CooldownAnalysis.json`·`OrbitAnalysisReceipt.json`이다.

경로 이웃 임시 List 재사용은 기존 실제 Domain source18372검사 완료·후속 필수 테스트 제외를 유지한다. 이번 경기 일반 이동을 runtime 할당/GC byte·ms/FPS 감소 증명으로 확대하지 않는다.

**2026-12-02 분석 당시 이력:** 사용자는 특이사항이 없으면 최신 main 병합·push를 승인했으나 이번 경기의 별도 spatialFatalPreflight2건이 확인되어 당시 병합·push는 진행하지 않았다. 원인·영향은 미확정이며 종료 직전 발생했다는 이유로 무해하다고 판단하지 않는다. 관측 코드가 원인이라는 근거도 없다. 원격 main21fe3b9852ce5818704cc921e3bc8b03977fb750을 fetch로 확인했고 작업 HEAD는dfa2b1d4다. pull/merge/push는 실행하지 않아 충돌 해결 완료 상태도 아니다. 제품/설정/Git/원본 데이터 변경·삭제는 문서 담당이 하지 않았다.

**현재 통합 상태:** 사용자가 위 특이사항을 확인한 뒤 main 병합·pull 충돌 관리·push 진행을 명시 재승인했다. root가43파일 원본 백업 뒤 최신 main21fe3b98을 pull하고 opt83c9ceae를 합성했다. WORK_HISTORY 콘텐츠 충돌1건은 양쪽 이력 보존으로 해결했고 PROJECT_STATUS 양쪽 내용도 보존했다. 통합 commit `18e9f4b36dd16494d7d7e2cabc3e1281e03589aa`(parents21fe3b98+83c9ceae)를 main에 push했고 server refs/heads/main exact 일치로 원격 검증을 완료했다.8제품 source는 opt 검증본과 같고 나머지는 원격 원문을 보존했다. 합성 runtime403/Editor37·440source/524refs의4SDK 오류0·기존 경고27/30/34/0을 확인했다. 증가2경고는 incoming main NetworkGameEndController의 기존 style obsolete RPC 경고이며 최적화 신규 경고는0이다(Release 기존 UnitView2경고 유지). Release 지정10진단 심볼 부재를 확인했다. 근거는 `.utmp/main-integration-20261202/`이다. 이는 native 재빌드나 새 실기 결과가 아니며 이번 문서 후속 커밋·push 완료를 미리 뜻하지 않는다. 이동거부2건의 원인 미해결·토끼 추가 관찰과 각 최적화의 검증 한계는 그대로 유지한다.
