# UI 클릭 판정 임시 객체 재사용 — 조사

UI 위 클릭인지 확인할 때 매번 준비하는 입력 데이터와 결과 목록을 같은 입력 처리 인스턴스에서 재사용해 반복 생성을 줄인다. 실제 raycast·클릭 차단 판정과 게임 클릭 동작은 유지한다.

**검증 전 기존 로직 보존:** 대체할 기존 생성·호출 줄은 검증 전 주석 비활성화로 남긴다.

**문서 역할**
- 목적·질문: 클릭 시 임시 객체 생성과 재사용 안전 조건을 확인한다.
- 포함: source 근거·승인 범위·위험·현재 단계.
- 제외·담당: 실행 계획·검증 대응은 [Plan](Plan.md), 제품 설계·구현은 game-programmer가 맡는다.
- 원본·갱신: 이번 조사 원본이며 실제 구현·검증 결과로 갱신한다.

## 1. 승인과 현재 상태

사용자가 별도 Task Research/Plan 작성과 구현 진행을 승인했다. 처음 확인한 실제 KST2026-12-04 03:14를 폴더명으로 유지했다. D 프로젝트 I/O 오류로 첫 저장 시도는 미확인이었고 접근 회복 후 기존 두 파일이 없는 것을 확인해 저장했다. 현재 InputHandler1파일 구현과 실제 source CLR·4SDK 개발 검증을 완료했다. Unity 싱글의 제한된 직접 UI 검증을 완료했으며 Android·성능은 미검증이다. 문서 담당은 제품/Git/다른 기존 작업을 변경하지 않는다.

## 2. 변경 전 source 직접 확인

[InputHandler.cs](../../../../Scripts/Presentation/Input/InputHandler.cs)의 IsPointerOverUI(조사 당시547행)는 EventSystem.current가 없으면 기존 Dev.Warn 뒤 false를 반환한다. 정상 경로는 PointerEventData를 새로 만들고 position을 입력한 뒤 새 List<RaycastResult>로 EventSystem.current.RaycastAll을 호출하고 results.Count>0을 반환한다(562~568행). UI 위 클릭 판정을 생략하는 최적화가 아니다.

클릭마다 이 두 생성식을 거치는 구조가 대상이다. 목록 내부 backing·Unity 내부 생성까지 포함한 총 heap 객체2개 절감으로 단정하지 않는다. 실제 클릭 빈도·GC byte·CPUms/FPS는 미측정이며 프레임마다 반복되는 작업이라고 과장하지 않는다.

## 3. 보존 조건·위험

- 같은 EventSystem의 warm 호출에서 재사용하되 교체·부재 시 기존 시스템 참조와 판정 의미를 보존한다.
- 매 호출 입력 상태/결과 목록을 초기화하고 이전 UI 대상 참조가 남지 않게 한다. Reset은 새 객체 초기 상태와 의미가 같은지 확인한다.
- raycaster callback 재진입이 사용 중 scratch를 덮어쓰지 않아야 한다. 예외에도 정리하며 원래 예외를 임의로 삼키지 않는다.
- 실제 RaycastAll·결과 순서·터치/마우스 좌표·기존 UI 포함 판정은 유지한다. 결과 컨테이너 재사용은 게임 입력 정책 변경이 아니다.

## 4. 검증 경계

실제 source CLR9case357checks·SDK4오류0을 확인했다. 이후 Unity 싱글 직접 확인 범위는 마지막 결과 절과 같으며 Android 실기는 미검증이다. 기존 힐러·쿨다운·경로 최적화의 성과를 이 작업에 합산하지 않는다. 실제 source before/new 비교와 EventSystem 수명·재진입·예외 검증의 제한 결과는 아래에 기록한다. UI 실제 수용과 순 성능은 개발 검사와 구분한다.

## 2026-12-04 구현·개발 검증 결과

실제 [InputHandler.cs](../../../../Scripts/Presentation/Input/InputHandler.cs)1파일에 인스턴스별 PED/List 재사용을 적용했다. 같은 EventSystem의 정상 warm 호출은 재사용하고 시스템 교체·null·disable에서 이전 참조를 해제한다. 재진입은 독립 임시 입력/목록, 예외는 finally 정리 뒤 기존 전파를 유지한다. 기존 RaycastAll·Count>0·null 경고/false와 다른 게임 입력 분기는 보존하며 이전 생성 줄2개를 주석으로 남겼다.

private `.utmp/ui-click-raycast-reuse-20261204/Fixture.Results.txt`·`FixtureIdentity.json`·`CompileResults.json`과 실제 source를 직접 대조했다. 제품 SHA256은 `224af4863cdbfb6c70e0b3162cc6f91705c36a381aa45a422c9e2a244606a044`다. 실제 메서드4개/cache필드 및 로컬 UGUI PointerEventData/BaseEventData 본문을 추출한 CLR9case357checks를 통과했다. EventSystem/native Unity vector 경계는 모델이다. 정상60회에서 PED 생성식60→1·List 생성식60→1을 확인했으며 이는 총 heap 객체/GC byte 측정이 아니다. 교체/재진입/변형 입력의 조건별 생성은 그대로 필요하다.

SDK Editor/AndroidDev/AndroidRelease/EditorTools는 모두 exit0·오류0·InputHandler 경고0이다. 전체 기존 경고27/30/34/0과 Release의 기존 UnitView2경고를 구분한다. 새 상시 로그·도구·RPC는 추가하지 않았다. Reset/상태 복원·Clear와 cache 검사 자체 비용도 있으므로 순 CPU/GC byte/FPS 개선을 주장하지 않는다. 개발 fixture 당시에는 Unity/native 입력·실기·빌드를 실행하지 않았으며 이후 직접 Unity 싱글 확인 범위는 아래에 구분한다. 개발 구현·source/SDK 검사 범위로 마감하고 실제 기능 수용은 별도다.

## 2026-12-04 Unity 싱글 직접 확인

메인 세션이 컴퓨터유즈로 Unity 싱글에서 직접 검증했다. 설정 버튼 조작 시 배경 타일이 동시에 선택되는 현상은 관측하지 않았고 광산 패널을 확인했다. 결과→로비→새 경기로 진행한 뒤 설정과 광산을 다시 확인했다. 이 제한된 직접 UI 검증은 성공했으며 모든 raycaster/기기/예외 경계의 전범위 수용은 아니다. Android·CPU/GC byte/FPS는 미측정/미검증이다.

최종 source/보존 근거는 `.utmp/ui-click-raycast-reuse-20261204/FinalVerificationReceipt.json`(SHA256 `9D8D2A1C0CD401E8A84A57F1B0A8CC36711498D4D8D077D06D5ED06E30E154E9`)이다. 다른439source 불변·승인 변경 역변환 Before exact를 확인한 개발 범위이며 field reset 비용과 List high-water 용량 상주도 남는다. 외부 raycaster가 전달된 PED를 영구 보관하는 비계약 사용은 보장하지 않는다. 사용자가 테스트 뒤 병합·push를 요청했으며 실행은 메인 세션 담당이다. 이 문서 갱신 시점 병합·push 완료를 미리 주장하지 않는다.
