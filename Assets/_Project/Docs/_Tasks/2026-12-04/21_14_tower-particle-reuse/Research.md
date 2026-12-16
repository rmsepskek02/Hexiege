# 타워 발사 파티클 조회 재사용 — 조사

같은 타워 발사 VFX 인스턴스에서 매번 자식 ParticleSystem을 다시 찾는 반복을 줄인다. 재생 대상의 순서·비활성 자식 포함 범위와 실제 파티클 상태는 유지한다.

**사후 작성:** 이번 문서는 구현·개발 검증 뒤 사용자의 별도 Task 작성 승인으로 작성했다. 사전 계획서였다고 소급하지 않는다. 사용자는 향후에는 Task 문서부터 작성하도록 요청했다.

**문서 역할**
- 목적·질문: 타워 발사 경로의 반복 조회와 cache 안전 전제를 확인한다.
- 포함: source·고정 계층 근거·검증 결과·한계.
- 제외·담당: 변경/검증 대응은 [Plan](Plan.md), 전체 VFX 기획·다른 최적화는 제외한다.
- 원본·갱신: 이 Task 조사 원본이며 실제 후속 검증으로 갱신한다.

## 1. 구현과 조사 근거

제품은 [VfxPoolItem.cs](../../../../Scripts/Presentation/Effects/VfxPoolItem.cs)의 GetTowerParticleSystems(51~52행)·Setup cache 무효화와 [EffectManager.cs](../../../../Scripts/Presentation/Effects/EffectManager.cs)의 타워 발사 caller1곳(1121~1122행)이다. 기존 GetComponentsInChildren<ParticleSystem>(true)를 같은 pool item에서 lazy 배열로 재사용하며 이전 조회 줄은 주석으로 보존했다. 기존 _childSystems는 root/direct-child/fallback-one 범위라 recursive includeInactive-all과 같지 않아 그대로 대체하지 않았다.

연결된 vfx_pistoleer_attack/vfx_runespire_attack prefab과 관련 수명 코드 감사에서 현재 ParticleSystem 추가/제거·자식 SetParent에 의한 멤버 변경은 확인하지 않았다. 현재 고정 계층을 전제로 하며 미래 동적 자식 추가/제거에는 cache 무효화/refresh가 필요하다. Setup에서 무효화하고 사용된 pool item마다 배열1개를 보유하므로 보관 메모리 tradeoff가 있다.

## 2. 개발 검증 결과·현재 경계

직접 읽은 `.utmp/tower-particle-reuse-20261204/FinalVerificationReceipt.json`·HierarchyAudit.json·Fixture.Results.txt가 근거다. 실제 getter 추출·모델 native component query의 CLR6case130checks를 통과했다. 고정 인스턴스60조회→1을 확인했고 root/inactive/deep 순서·참조·빈 배열·현재 isPlaying 상태·인스턴스 독립·Setup 재조회 범위를 검사했다. 전체 EffectManager/VFX lifecycle·Unity native 연출 실행은 아니다.

SDK4구성 오류0·전체 기존 경고27/30/34/0이다. 변경2파일 runtime 경고1은 기존 EffectManager _initialPoolSizePerType CS0414이며 신규 경고가 아니다. 다른438source 불변·전체440source 컴파일 전후 stable, EffectManager caller1곳 역적용 시 원문 exact를 확인한 개발 범위다. Editor 연출·기기·빌드는 미검증이다. 최초 개발 fixture에서는 CPU/GC를 측정하지 않았고 이후 Editor 조회 구간 비교만 아래 범위로 수행했다. 전체 경기/FPS·총 heap 객체 수는 측정하지 않았다. 기존 게임플레이 경보·공격 타이밍·HP·사운드 수용을 이번 검사로 닫지 않는다.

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
