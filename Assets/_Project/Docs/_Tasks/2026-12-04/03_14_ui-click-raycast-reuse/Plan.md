# UI 클릭 판정 임시 객체 재사용 — 계획

같은 클릭 판정을 유지하며 warm 호출에서 PointerEventData와 RaycastResult 목록을 반복 생성하는 부담을 줄인다. EventSystem 교체·재진입·예외에서도 이전 결과가 다음 판정에 섞이지 않도록 한다.

**검증 전 기존 로직 보존:** 이전 생성·호출 줄은 검증 전 주석 비활성화로 보존한다. 제품 설계·구현은 전문 담당 범위이며 결과 확인 전 완료로 표기하지 않는다.

**문서 역할**
- 목적·질문: 임시 객체 재사용과 같은 입력 판정을 함께 검증한다.
- 포함: 승인 범위·국소 변경·위험·테스트/증거 대응·완료 기준.
- 제외·담당: source 조사와 I/O 경위는 [Research](Research.md), 제품 설계·구현은 game-programmer 담당이다.
- 원본·갱신: 이번 실행 계획 원본이며 실제 결과에 따라 현재 상태를 갱신한다.

## 1. 승인과 수정 범위

사용자가 별도 문서 작성과 구현 진행을 최종 승인했고 전문 담당의 InputHandler1파일 구현·실제 source CLR·4SDK 개발 검증을 완료했다. Unity 싱글의 제한된 직접 UI 검증을 완료했으며 Android 수용은 미검증이다. 변경 대상은 [InputHandler.cs](../../../../Scripts/Presentation/Input/InputHandler.cs)의 UI 클릭 raycast 준비·정리이며 입력 정책·UI 배치·게임 클릭 명령·raycaster 자체는 바꾸지 않는다.

## 2. 승인된 국소 접근

인스턴스 수명 내 warm 입력 데이터/결과 목록을 재사용하고 EventSystem 교체 시 참조를 갱신한다. 호출마다 필요한 이벤트 상태와 좌표·결과 목록을 초기화한다. 재진입 중 같은 scratch를 덮어쓰지 않는 보호와 예외 정리를 적용한다. RaycastAll 및 Count>0 판정·없는 EventSystem의 경고/false 의미를 보존한다. 확정 구현은 EventSystem/PED/List/busy4필드이며 재진입은 별도 임시 PED/List를 사용한다. OnDisable은 필드 참조를 해제하고 진행 중 local의 정리는 finally에 맡긴다. 실제 UGUI Reset이 used만 초기화하므로 생성자 기본값을 복원하고 selectedObject 전역 선택 상태는 건드리지 않는다. pointerPress/lastPress 또는 hovered 변형으로 재사용 의미를 보존할 수 없는 경우 PED를 폐기해 다음 호출을 fresh로 처리한다.

새 상시 계측·logger·framework는 추가하지 않는다. 기존 생성·호출 줄은 주석 비활성화로 보존하고 나머지 게임 입력 분기가 바뀌지 않았는지 source로 대조한다.

## 3. 검증과 증거 대응

| 항목 | 직접 개발 검증 계획 | 한계 |
|---|---|---|
| UI 위/아래·결과 순서 | 실제 before/new 메서드 동일 입력 반환·호출 대조 | 모든 Canvas/native 입력 수용 아님 |
| EventSystem 부재·교체 | 원래 분기·새 시스템 연결·이전 참조 해제 | Unity 전체 수명 실행과 구분 |
| 재진입·예외 | scratch 독립·정리·원래 예외 의미 검사 | 모델 밖 모든 engine callback 보장 아님 |
| 생성식 감소 | cold/warm/교체·재진입 조건별 생성 경로 대조 | 실제 총 heap 객체·GC byte/ms/FPS 아님 |
| 제품 보존·배포 | 승인 diff·source/SDK 검사 | 컴파일만으로 모바일 클릭 PASS 아님 |

위 항목의 실제 source CLR9case357checks와 SDK4개발 검증을 완료했다. Unity/native·모든 engine callback 전범위 수용은 아니다. 기존 runtime 로그만으로 임시 생성 감소와 클릭 판정 전범위 동등성을 증명하지 않는다. 실제 산출 경로와 검증 범위는 아래 최종 결과를 따른다.

## 4. 완료·중단 기준

동일 입력 판정·순서·EventSystem 교체·재진입·예외 정리 보존과 warm 생성식 회피를 source 비교로 확인하고 필요한 컴파일을 통과한 범위로 개발 검증을 마감한다. 실제 UI 클릭 수용과 순 성능은 별도 기록한다. 입력 의미 변경·참조 잔존·재진입 훼손이 있거나 큰 입력 구조 개편이 필요하면 범위를 넓히지 않고 메인에 보고한다. 새 Testcase/QA/메모리·Git 변경은 하지 않는다.

## 2026-12-04 구현·개발 검증 결과

실제 [InputHandler.cs](../../../../Scripts/Presentation/Input/InputHandler.cs)1파일에 인스턴스별 PED/List 재사용을 적용했다. 같은 EventSystem의 정상 warm 호출은 재사용하고 시스템 교체·null·disable에서 이전 참조를 해제한다. 재진입은 독립 임시 입력/목록, 예외는 finally 정리 뒤 기존 전파를 유지한다. 기존 RaycastAll·Count>0·null 경고/false와 다른 게임 입력 분기는 보존하며 이전 생성 줄2개를 주석으로 남겼다.

private `.utmp/ui-click-raycast-reuse-20261204/Fixture.Results.txt`·`FixtureIdentity.json`·`CompileResults.json`과 실제 source를 직접 대조했다. 제품 SHA256은 `224af4863cdbfb6c70e0b3162cc6f91705c36a381aa45a422c9e2a244606a044`다. 실제 메서드4개/cache필드 및 로컬 UGUI PointerEventData/BaseEventData 본문을 추출한 CLR9case357checks를 통과했다. EventSystem/native Unity vector 경계는 모델이다. 정상60회에서 PED 생성식60→1·List 생성식60→1을 확인했으며 이는 총 heap 객체/GC byte 측정이 아니다. 교체/재진입/변형 입력의 조건별 생성은 그대로 필요하다.

SDK Editor/AndroidDev/AndroidRelease/EditorTools는 모두 exit0·오류0·InputHandler 경고0이다. 전체 기존 경고27/30/34/0과 Release의 기존 UnitView2경고를 구분한다. 새 상시 로그·도구·RPC는 추가하지 않았다. Reset/상태 복원·Clear와 cache 검사 자체 비용도 있으므로 순 CPU/GC byte/FPS 개선을 주장하지 않는다. 개발 fixture 당시에는 Unity/native 입력·실기·빌드를 실행하지 않았으며 이후 직접 Unity 싱글 확인 범위는 아래에 구분한다. 개발 구현·source/SDK 검사 범위로 마감하고 실제 기능 수용은 별도다.

## 2026-12-04 Unity 싱글 직접 확인

메인 세션이 컴퓨터유즈로 Unity 싱글에서 직접 검증했다. 설정 버튼 조작 시 배경 타일이 동시에 선택되는 현상은 관측하지 않았고 광산 패널을 확인했다. 결과→로비→새 경기로 진행한 뒤 설정과 광산을 다시 확인했다. 이 제한된 직접 UI 검증은 성공했으며 모든 raycaster/기기/예외 경계의 전범위 수용은 아니다. Android·CPU/GC byte/FPS는 미측정/미검증이다.

최종 source/보존 근거는 `.utmp/ui-click-raycast-reuse-20261204/FinalVerificationReceipt.json`(SHA256 `9D8D2A1C0CD401E8A84A57F1B0A8CC36711498D4D8D077D06D5ED06E30E154E9`)이다. 다른439source 불변·승인 변경 역변환 Before exact를 확인한 개발 범위이며 field reset 비용과 List high-water 용량 상주도 남는다. 외부 raycaster가 전달된 PED를 영구 보관하는 비계약 사용은 보장하지 않는다. 사용자가 테스트 뒤 병합·push를 요청했으며 실행은 메인 세션 담당이다. 이 문서 갱신 시점 병합·push 완료를 미리 주장하지 않는다.
