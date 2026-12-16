# 타워 발사 파티클 조회 재사용 — 계획·결과

타워 발사마다 반복하던 동일 인스턴스의 recursive ParticleSystem 조회를 최초1회로 줄인다. 같은 대상·순서·현재 상태를 읽으며 발사/피해/소리 로직은 바꾸지 않는다.

**사후 기록·기존 로직 보존:** 구현·개발 검증 후 승인받아 작성한 문서다. 실제 실행한 변경을 기록하며 사전 작성으로 주장하지 않는다. 이전 발사별 조회 줄은 주석으로 보존했다. 향후 작업은 사용자 요청대로 Task 문서부터 작성한다.

**문서 역할**
- 목적·질문: 반복 조회 제거와 재생 대상 보존을 검증한다.
- 포함: 실제 변경·검증 대응·완료 범위·후속 무효화 조건.
- 제외·담당: source/계층 근거는 [Research](Research.md), 제품 코드는 전문 담당 소유다.
- 원본·갱신: 이 Task 실행 기록 원본이며 미검증 연출/실기 결과 수신 때 갱신한다.

## 1. 실제 변경과 완료 범위

[VfxPoolItem.cs](../../../../Scripts/Presentation/Effects/VfxPoolItem.cs)에 pool item별 lazy ParticleSystem[] getter를 두고 Setup에서 무효화했다. [EffectManager.cs](../../../../Scripts/Presentation/Effects/EffectManager.cs)의 타워 caller1곳만 같은 recursive includeInactive 조회의 cache를 사용한다. 빈 결과도 재사용하며 다른 계층 조회·기존 제어 cache·VFX 재생 동작은 변경하지 않는다. 구현·CLR·SDK 검증은 완료했고 Editor 실제 연출·기기·성능은 미검증이다.

## 2. 테스트와 근거 대응

| 항목 | 실제 근거/결과 | 한계 |
|---|---|---|
| warm 조회 감소 | actual getter CLR60회 query60→1 | 총 heap 객체/GC byte/ms 측정 아님 |
| 대상·순서/상태 | root·inactive·deep 순서/참조·빈 cache·live isPlaying·개별 인스턴스·Setup refresh,6case130checks | native Unity query는 모델 |
| source 보존 | caller1곳 역적용 exact·pool cache/Setup 외 보존·다른438source 불변 | 전체 연출 수용 아님 |
| 배포 | SDK4 오류0·기존 warnings27/30/34/0 | 변경 runtime 기존 경고1·신규0,Editor 연출/실기 미검증 |

근거는 `.utmp/tower-particle-reuse-20261204/FinalVerificationReceipt.json`·Fixture.Results.txt·HierarchyAudit.json·PreservationProof.json·CompileResults.json이다. 제품 SHA는 VfxPoolItem `C1C02152FB0A3A2BC428AE8473DC7BF4BCCC3F65CEF6074766F95E100363D242`·EffectManager `F0F932C8F2186C62986564D4A2BCFBD4C5EDE1F18D0190F9BEC75FEB2BA0639C`다.

## 3. 후속 확인과 중단 조건

현재 고정 계층이 전제다. 동적 자식/ParticleSystem 추가·제거를 도입하면 반드시 해당 cache를 무효화/refresh한다. 참조 순서/멤버가 달라지거나 파괴 참조가 섞이면 그대로 수용하지 않는다. 사용 인스턴스별 recursive 배열과 pool high-water 보관 비용이 남는다. 실제 Editor/기기 타워 발사 연출과 성능은 별도 확인해야 하며 이번 getter fixture만으로 CPU/GC/FPS 향상이나 전체 VFX 정상 판정을 하지 않는다. 새 Testcase/상시 도구·규칙/메모리·Git 변경은 하지 않는다.

## 2026-12-05 동일 조건 CPU/GC 비교 계획·측정 범위

사용자가 동일 조건의 CPU/GC 비교를 승인했다. 선문서 요청에 따라 비교 실행 전 이 계획을 먼저 기록한다. 같은 Unity VFX 인스턴스·고정 계층·같은 반복 수에서 기존 recursive `GetComponentsInChildren<ParticleSystem>(true)`와 warm GetTowerParticleSystems getter를 비교한다. 최초 조회/배열 준비는 별도로 기록하고 warm 반복과 합산하지 않는다. ProfilerMarker와 할당 측정으로 직접 호출 구간을 비교하며 계측·반복 자체의 부하와 측정 환경/횟수를 함께 남긴다. 구체 임시 검증 수단은 전문 담당이 준비하며 제품/상시 계측 추가를 이 문서 작성으로 실행하지 않는다.

기존 경기의 BOLT Begin1~10과588프레임 자료는 타워 동작 관측·경기 frame 자료이며 이 두 조회 경로만의 CPU/GC에 귀속된 before/after 비교가 아니다. 그 자료를 호출 비용 감소나 전체 경기/FPS 개선 수치로 사용하지 않는다. 이번 동일 인스턴스 비교도 호출 구간의 제한 측정이며 전체 경기·Android GPU/FPS·다른 VFX·풀 전체 메모리로 확대하지 않는다. 계획 뒤 실제 Unity Editor EditMode 비교를 수행했으며 결과와 계측 한계는 아래에 기록한다.

## 2026-12-05 Unity Editor 동일 인스턴스 비교 결과

`.utmp/tower-particle-comparison-20261205/native-b943b8f2fdef4f6eadd5fa4ec9644f2e.json`과 대응 `-rows.csv`를 직접 읽고 CSV SHA256 `803c932f7ebbf359f261c1856d8b5b3a25f56d191468d8e29f4f0f8b375cdede` 및 중앙값을 검산했다. 같은 실제 prefab 인스턴스의 조회만 비교한 Editor EditMode 검사39개가 통과했다. 각 경로100회 warmup 후 ABBAABBA 순서로 batch당10000회, before/after 각4batch를 측정했다.

| prefab | 기존 recursive 조회 중앙값/호출 | warm getter 중앙값/호출 | 해당 조회 시간 감소 |
|---|---|---|---|
| pistoleer attack |0.9133µs|0.03571µs|96.09%|
| runespire attack |0.97631µs|0.045955µs|95.29%|

위 값은 batch별 호출당 시간의 중앙값이며 모든 개별 호출의 분포나 실제 경기 전체 CPU 개선율이 아니다. 첫 조회는 별도 행으로 남겼지만 JIT/cache 초기화가 섞일 수 있어 통제된 cold CPU 비교로 해석하지 않는다. 모든 측정 행의 managed thread allocation counter는 관측상0→0이었다. 알려진 수동 할당을 넣어 counter 감도를 확인하지 않았으므로 실제 무할당/GC 절감의 증거가 아니다. 따라서 이 자료로 GC byte 감소를 입증하지 않으며 Unity native 할당·cache 보관 배열 메모리까지0이라고 하지 않는다.

profilerRecording=false로 기록됐으므로 Profiler 녹화 자료를 수집했다고 주장하지 않는다. 직접 시간/스레드 할당 측정의 제한된 결과다. 실제 발사 재생·경기·Android·FPS·pool 전체 retained 메모리는 이번 비교 범위가 아니다. 고정 계층 전제·Setup 무효화·향후 동적 계층 변경 시 refresh 필요는 그대로 유지한다.
