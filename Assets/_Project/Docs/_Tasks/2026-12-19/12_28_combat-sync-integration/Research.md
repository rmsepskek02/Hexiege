# 전투 동기화 전체 이행 조사

사용자는 작업 문서 작성과 즉시 구현을 승인했다. 전체 25종을 한 작업으로 다루고, 구현 중 자동 회귀를 수행한 뒤 최종 멀티 실기에서 역할을 교대한다.

## 현행 구조

- **B3 이동·방향**은 `NetworkGameFlow`가 경기별 모드를 선택하고 `UnitMovementPipelineModeLatch`가 고정한다. `UnitView.MovementAuthority`의 ReducerAuthoritative와 Legacy 경로의 사용 조건을 확인한다.
- **C1 공격 회차**는 `UnitActionSequencing`, `UnitAttackShadowCoordinator`, `NetworkUnitActionShadowState`에서 서버 회차의 연결 근거를 관리한다. 전투 모드 및 스키마·프로필 해시는 `CombatPipelineContractLatch`가 경기 단위로 고정한다.
- **C2 타격 결과**는 `NetworkCombatController`, `NetworkHealthSync`, 서버 투사체 및 특수 행동이 연결된다. 타격마다 실제 HP·상태를 쓰는 경로와 결과 전달 경로의 일치를 확인한다.
- **C3 화면 표현**은 `UnitAttackResultPresentationShadow`와 `HitPresentationQueue`를 함께 확인한다. 현행 `ResultPresentation`은 지원 유닛의 결과 표현과 미지원 유닛의 Legacy 표현을 유지할 수 있다. 25종 전환 게이트는 이 조건 아래의 개별 타격 단일 방출을 넘어서 전체 경기의 통합 상태를 검증한다.

[전투 동기화 규칙 10장](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md#10-현재-구조에서의-전환-규칙)은 경기 중 또는 유닛 단위로 권위 경로를 전환하는 방식과 근거 없는 Legacy 제거를 금지한다. 대표 유닛은 검증 사례로 사용한다.

## 25종 현행 분류

| 유형 | 유닛과 현재 경로 |
|---|---|
| 즉발 원거리 3종 | Pistoleer, Assault, Sniper — TimerImpact |
| 근접 단타 7종 | SpearMan, EmberSpirit, DustSpirit, BoulderSpirit, TideSpirit, BearGuard, RhinoBreaker — TimerImpact |
| 근접 연속 3종 | LittleKnight, FlameSpirit, LionKnight — TimerImpact |
| 근접 범위 2종 | BattleAxe, QuakeSpirit — TimerImpact와 개별 범위 동작 |
| 특수 연출 연결 1종 | RabbitTrickster — TimerImpact |
| 원거리 투사체 7종 | Tank, CannonCart, InfernoSpirit, StreamSpirit, FoxMagician, EagleArcher, MushroomBomber — 서버 투사체. InfernoSpirit은 지속 화상, MushroomBomber는 유도와 상태 결과 포함 |
| 파도와 전용 회복 2종 | TorrentSpirit — ActiveWave의 대상별 접촉 피해·회복. BloomFairy — 타이머 기반 전용 지속 회복 |

현재 범용 Sequencer의 지원 등록은 타이머 기반 16종이다. 서버 투사체 7종과 TorrentSpirit은 범용 회차 스케줄에 아직 연결되지 않은 별도 서버 경로이고, BloomFairy는 SeparateHeal을 사용한다. 세 범주는 기존 권위 경로를 유지하며 통합 범위와 동기화 증거를 확인한다. BloomFairy는 `NotApplicableAttack / SeparateHealPipeline`에 해당한다. 공통 분류와 관측에서 회복의 별도 경로를 확인하되, 힐러의 서버 snapshot에 있는 lifetime·sequence·revision을 정규 AttackSequence 또는 C3 scope로 감싸지 않는다. [SeparateHeal 계약](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md#separateheal--힐러-전용-값-동기화-분류-2026-10-03)을 적용한다.

자산 marker, 개별 승인 및 상태 효과의 근거는 [유닛별 현행 표](../../../Assets/UnitCombatAssetMatrix.md)에 있다. 대표 확인은 RhinoBreaker의 1.05초 단타, LittleKnight의 0.25초와 1.15초 두 타격, Tank의 0.1667초 발사와 서버 착탄이다. 개별 수용과 전역 이행은 모두 기록한다.

## 구현 진입 조건

기존 [회차 구현 계획](../../2026-07-22/13_26_unit-action-sequence-implementation/Plan.md)과 [이력](../../../History/ImplementationVerificationHistory.md)에 기록된 집중 PASS를 기준으로 삼는다. B3 동작, C1 회차, C2 결과, C3 표현 가운데 이미 갖춰진 계약과 회귀 도구를 재사용하고 전역 승인에 필요한 미관측 범위를 찾는다.

## 첫 구현 경계와 관측

`UnitAttackDeliveryPolicy.Resolve`가 타이머 타격, 서버 투사체, 이동 파도, 회복 시전을 구분한다. 싱글 공격 예약(`UnitCombatUseCase`), 멀티 공격 예약·실행(`NetworkCombatController`), 애니메이션 타격 지점의 표현 소유권 판단(`UnitView`)이 공통 정책을 사용한다. 기존 경로가 피해·회복·상태를 계속 적용하며, 공격 스키마·경기 모드·타격 시각은 기존 계약을 따른다.

실제 `UnitStatsConfig.asset`의 25개 설정을 읽은 Unity 검증에서 타이머 16, 서버 투사체 7, 파도 1, 회복 1의 분류와 프로필 일치를 확인했다. 투사체·파도·회복이 타이머 Sequencer 지원으로 잘못 분류되지 않는 조건과 대표 3종의 유형도 검사했다. 로그 `/workspace/scratch/hexiege-combat-baseline.oki1iG/delivery-routes.log:629`에 `[UAS-DIAG] Unit attack delivery routes PASS: timed=16 projectile=7 wave=1 heal=1`이 있다.

변경 전 전체 회귀는 이동 장애물 탈출의 동률 결정 fixture에서 실패했다. 이전 기대값은 좌표 우선 경로였지만 `572680879`는 목표 상대 방향 순서를 사용한다. 로그 `/workspace/scratch/hexiege-combat-baseline.oki1iG/baseline-suite.log:440`에 실패가 남았다. 해당 검사의 기대값과 오류 문구를 현행 계약으로 갱신했으며, 이후 전체 회귀는 이동 검증과 전술 지령 관련 검사를 지나 공습 자산 LS-T9에서 중단됐다. `verified-suite.log:2112673`의 이전 기대값 100과 현행 자산의 120이 달랐다. 현행 값은 `aaf0276ff`의 밸런스 변경에 근거하며, LS-T9 기대값·실패 문구를 120으로 맞췄다. 이 교정은 아래 스키마 14 전체 회귀에 포함됐다.

Unity 집중 검사에서 서버 투사체 7종의 발사·착탄·취소가 네이티브 공격 회차로 이어지는 것을 확인했다(`native-projectile.log:1662`). TorrentSpirit 집중 검사도 예약 거부·생성·접촉·종료의 네이티브 회차 연결을 통과했다(`final-combat-ValidateNativeTorrentCorrelation.log:1096`). 해당 실행의 피해 writer와 네트워크 wire 계약은 기존과 같다. 이후 스키마 14 소스에 투사체 RPC scope 전달을 반영했다. 두 클라이언트의 실제 전송과 피격 표현을 대조한 실기 기록은 현재 없다.

연막탄 자동 검사 E-T12의 시드 fixture도 현행 경기 시작 계약과 대조해 교정했다. 밸런싱 모드는 결정적 시드를 사용하고 일반 경기는 신선한 시드를 사용한다. 세 fixture 교정분을 포함한 스키마 14 전체 회귀가 Unity 배치 종료 코드 0으로 통과했다. `schema14-full-suite.log` 2122680행에서 경로 분류, 2123793행에서 투사체 7종, 2124318행에서 TorrentSpirit, 2128243행에서 전체 self-validation PASS를 확인했다. 2128302행은 Unity 정상 종료다. 두 경기 연속 Legacy 복귀 fixture는 이 실행용 복사본을 만든 뒤 추가했고, 별도 Unity 배치 검사에서 종료 코드 0으로 통과했다. `schema14-legacy-rollback.log` 492행에서 진행 중 경기 모드 변경 거부, 경기 종료 후 계약 초기화, 다음 경기 Legacy 수락을 확인했다. 519행은 Unity 정상 종료다.

스키마 14의 소스가 포함된 Unity 복사본에서 두 집중 검사를 다시 실행했다. 서버 투사체 검사는 `schema14-ValidateNativeProjectileCorrelation.log:1652`에 7종 발사·착탄·취소 PASS, 1678행에 정상 종료를 남겼다. TorrentSpirit 검사는 `schema14-ValidateNativeTorrentCorrelation.log:927`에 예약 거부·생성·접촉·종료 PASS, 951행에 정상 종료를 남겼다. 이 결과는 동일 소스의 자동 검사 범위다. 두 클라이언트의 실제 전송·표현, 경기 전체 권위 전환은 별도 검증이 남아 있다.

스키마 14 소스의 QuakeSpirit 독립 Unity 배치 검사는 정상 종료했다. `schema14-quake.log:544`에 직접 타격·범위 유닛 타격·같은 숫자 ID의 범위 건물 타격이 서로 다른 권위 결과 순번으로 통과한 기록이 있고, 570행은 정상 종료다. 종료 코드는 0이다.

InfernoSpirit은 기존 서버 지속 피해 경로에서 네이티브 공격 scope를 화상 부여·갱신·실제 피해 틱 진단에 이어 붙였다. 진단 범위의 변경이며 피해 적용 경로와 네트워크 전송 계약은 유지했다. QuakeSpirit과 InfernoSpirit 변경을 포함한 최종 통합 회귀는 Unity 배치 종료 코드 0으로 통과했다.

최종 로그는 `schema14-combat-final.log`다. 2122459행에서 25종 경로 분류, 2123600행에서 투사체 7종, 2124125행에서 TorrentSpirit, 2124191행에서 QuakeSpirit 결과 순번, 2124536행에서 InfernoSpirit 화상 착탄·틱·갱신·scope 없는 효과로 교체, 2124548행에서 다음 경기 Legacy 복귀의 PASS를 확인했다. 2128533행은 Unity 정상 종료다. 실제 Host·Client 경기와 역할 교대는 미검증이며, 경기 전체 gameplay authority 이행은 미완이다.

타이머 타격은 커밋된 예약과 Sequencer dispatch의 토큰이 같고, 권위 결과 키의 공격자 인스턴스·회차·타격 번호가 현재 dispatch에 대응할 때 그 결과를 기존 단일 피해 적용 경로에 넘긴다. 예약 없는 기존 경로와 비교 관측의 의미는 보존했다. `timed-exact-restored.log:2128941`에서 절대 서버 시간의 실행 시점, 승인된 타격의 단일 피해 적용, 전투 조건에 따른 빗나감, 결과 분류를 확인했고, 2124993행에는 다음 경기 Legacy 복귀 PASS가 있다. 2128978행은 Unity 정상 종료이며 배치 종료 코드는 0이다.

서버 투사체의 여러 타격은 전체 예약을 검증한 후 커밋한다. `native-atomic-final.log:2124180`의 투사체 7종 검사에는 잘못된 원본 타이밍의 예약 묶음을 전부 거부하는 경우와, 실패 뒤 성공한 예약이 회차 scope와 투사체 ID를 올바르게 유지하는 경우가 포함된다. 2129078행 C2 PASS, 2129115행 Unity 정상 종료를 확인했고 전체 회귀 종료 코드는 0이다. 실제 Host·Client 양방향 경기와 모든 공격 경로의 경기 단위 권위 이행은 검증이 남아 있다.

`native-terminal-final.log`의 최종 전체 회귀에서 scope가 있는 서버 투사체 종료 진단 13건의 `match=True`를 확인했다. 적중 10건은 피해 10씩 9건과 피해 60인 1건이며, 회피 2건과 대상 유실 1건은 피해 경로 호출과 HP 변화가 없었다. 발사 후 공격자가 사망해도 유지되는 착탄과 같은 숫자 ID로 교체된 대상에 피해를 적용하지 않는 경우도 포함했다. 이 진단은 기존 종료 결과와 실제 HP 변화를 읽어 비교한다. 게임플레이 승인과 경기 모드 선택은 기존 계약을 유지한다. 2124403행은 투사체 7종 PASS, 2129380행은 Unity 정상 종료이며 종료 코드는 0이다. 실제 Host·Client 역할 교대는 후속 검증 범위다.

TorrentSpirit 파도가 자연 종료한 회차의 서버 접촉 진단을 `native-contact-full.log`에서 확인했다. 2124483행 적 피해 10, 2124587행 최대 체력 아군 회복량 0, 2124691행 최대 체력으로 제한된 아군 회복량 10이 같은 회차에 기록됐다. 자연 종료인 2124794행에서 접촉 수락 3건, 실제 변화 2건, 변화 없음 1건, 피해·회복 적용 미관측 0건, 표현 순번 2건을 확인했다. 이 변경은 기존 피해·회복 결과를 관측하며 경기 모드 선택을 유지한다. 투사체 PASS는 2124262행, TorrentSpirit PASS는 2125183행, Unity 정상 종료는 2129635행이며 전체 회귀 종료 코드는 0이다. 실제 Host·Client 관측과 역할 교대는 남아 있다.

InfernoSpirit 화상 종료 진단에서 기존 회차가 갱신되기 전에 피해 50의 틱 1회가 기록됐다(`inferno-completion-full.log:2125620`). scope 없는 효과가 덮어쓴 회차는 피해 틱 0회(2125749행)였다. 공격자가 사망한 뒤에도 만료까지 50 피해를 주는 틱 3회가 진행됐고(2125990행), 대상 인스턴스 수명이 바뀌면 틱과 피해 없이 종료됐다(2126218행). 통합 회귀 `match-pipelines-full.log:2126234`에서 InfernoSpirit 검사가 통과했다.

이동·전투 설정을 한 경기 계약으로 적용하는 검사에서 유효하지 않은 입력, 같은 설정의 반복, 상충하는 선택, 경기 종료 시 초기화와 다음 경기 Legacy 수락을 확인했다. `match-pipelines-full.log:2126246`에 PASS가 기록됐고 2130231행은 Unity 정상 종료다. 통합 회귀 종료 코드는 0이다. 기존 모드 집합을 사용하며 실제 Host·Client 경기와 역할 교대는 검증 대기 상태다.

QuakeSpirit의 즉발 범위 판정은 `QuakeAreaEffect`에 연결했다. 주 대상 직접 타격 뒤 별도 유닛·건물 범위 후보를 수집하고 실제 피해는 기존 적용 함수를 사용한다. InfernoSpirit의 `InfernoBurnEffect`는 착탄 후 살아 있는 적 유닛을 골라 기존 설정의 화상 초당 피해량과 지속시간을 서버 지속 피해 적용 경로에 전달한다. 발사 후 공격자가 이미 사망한 투사체의 착탄도 기존 조건으로 처리한다.

두 효과 변경 뒤 `quake-inferno-effects-full.log` 2125353행에서 Quake 결과 순번, 2126249행에서 Inferno 화상 범위, 2126261행에서 경기 계약 초기화와 다음 경기 Legacy 복귀의 PASS를 확인했다. 2130246행은 Unity 정상 종료이며 전체 회귀 종료 코드는 0이다. 두 개별 효과의 구성 경계 이행을 확인한 결과이며 경기 전체 권위 통합과 실제 Host·Client 실기는 남아 있다.

타이머 타격은 예약의 권위를 한 번만 소비한다. 같은 숫자 ID로 잘못된 대상 타입을 전달한 경우에는 승인은 소모되지 않고 피해도 적용되지 않으며, 정확한 대상을 전달할 때 HP·피해 이벤트·정규 결과가 각각 한 번 생긴다. 같은 승인을 다시 전달해도 추가 적용 없이 거부된다. 서버 투사체는 유도 위치 조회 중 같은 숫자 ID의 새 객체로 대상이 교체된 상황을 주입해 확인했다. 실제 피해 적용 직전의 원본 객체 확인이 교체를 감지하고, 원래 공격 회차와 투사체 키로 대상 유실을 반환하며 교체 객체의 HP를 유지했다.

`writer-target-identity-full.log:2124261`의 투사체 7종과 2130104행 C2가 PASS이고 2130141행에서 Unity가 정상 종료했다. `timed-single-writer-full.log:2130478`의 C2도 PASS이고 2130513행은 정상 종료다. 두 전체 회귀 종료 코드는 0이다. 현재 타이머의 서버 절대 시각에 따른 승인 검사는 통과했으며, 경기 전체 전환, 절대 서버 예약을 실행하는 스케줄러 이행, 실제 Host·Client 역할 교대는 남아 있다.

절대 서버 시각 예약 큐를 실험했다. `committed-timed-queue-full.log:2125954`의 단위 검사는 실행 시각, 프레임 경계, FIFO 및 초기화·재사용을 통과했고 2129939행에서 Unity가 정상 종료했다. 실험안은 scope가 있는 타격을 LateUpdate에서 실행하고 scope 없는 기존 코루틴은 다른 프레임 단계에서 실행하게 된다. 같은 프레임에 닿는 두 경로의 치명타 순서를 바꿀 수 있고, 두 경로를 섞은 프레임 순서는 이 검사에서 검증하지 않았다. 실험 코드를 되돌리고 타이머 피해 예약의 기존 실행 단계를 유지했다.

되돌린 뒤 유지된 코드로 Unity 전체 회귀를 다시 실행했다. `single-writer-final.log:2124422`에서 투사체, 2130265행에서 C2, 2130302행에서 Unity 정상 종료를 확인했다. 종료 코드는 0이다.

같은 대상을 쓰러뜨릴 수 있는 scope 타격과 scope 없는 기존 타격을 지정된 순서로 호출했다. scope 타격 우선, 기존 타격 우선, scope 타격 취소의 세 사례에서 HP 변경과 피해 이벤트가 한 번만 발생했다. `mixed-lethal-full.log:2130174` C2 PASS, 2130211행 Unity 정상 종료 및 종료 코드 0을 확인했다. 이 fixture는 호출 순서를 직접 정한다. Play Mode 스케줄러가 같은 프레임에 두 타격을 실제로 어떤 순서로 실행하는지와 Host·Client 실기는 검증이 남아 있다. 기존 예약 실행 경로는 유지했다.

Codex Cloud에서 격리한 Host와 Client 두 인스턴스로 실제 연결을 시도했다. 둘 다 Firebase·UGS 인증과 로비에 도달했다. Host의 방 생성과 Client의 참가, Relay 할당·참가 API, 로컬 Netcode 시작까지 확인했다. 이후 두 인스턴스의 DTLS 연결이 `Failed to establish connection with the Relay server.`로 종료됐다. 근거는 `/workspace/scratch/hexiege-two-peer.cm4EIk/host-nullgfx.log:7868`, `/workspace/scratch/hexiege-two-peer.cm4EIk/client-nullgfx.log:5700`이다. Game 씬, 양쪽 화면의 타격 시점·HP·피격 표현, 역할 교대와 다음 경기 Legacy 복귀는 이 실행에서 확인하지 못했다. 경기 모드 변경은 관찰하지 않았다.

캐시를 준비한 뒤 초기 Recorder 오류를 넘겼다. GUI 두 인스턴스 실행에서는 Client 종료 무렵 OOM 카운터가 1 증가했다. 저메모리 헤드리스 실행에서는 새 OOM 없이 Relay 전송 단계까지 도달했다.

최종 회귀에서는 별도 경기 모드 `DeterministicTimedScheduler`(3)를 켰을 때 시간 기반 일반 타격이 회차 scope 유무에 관계없이 동일한 서버 절대 시각 큐를 사용한다. 기존 Game 씬의 기본값은 `ResultPresentation`(2)이다. `deterministic-timed-final.log:2126167`에서 경기 모드 협상, 동시 만기 FIFO, 프레임 경계와 경기 종료 정리를, 2126155행에서 다음 경기 Legacy를, 2130115행에서 C2 PASS를 확인했다. 2130152행은 정상 종료이며 Unity 종료 코드는 0이다. 검증 범위는 시간 기반 일반 타격 예약과 실행이다. 경기 전체 권위 전환과 실제 두 클라이언트 전투는 미검증이다. Relay 연결은 추가로 재시도하지 않았다. [Muse 검증 문서](MuseTest.md)는 `f10c6999d`와 별도 코드 패치를 기준으로 실제 전투 절차를 제공한다.

선택형 타이머 모드의 최신 변경은 예약 때 잡은 대상 객체를 보존한다. 같은 숫자 ID의 다른 객체로 교체되면 타격 자세 평가 전과 최종 피해 적용 직전의 확인에서 해당 타격을 거부한다. 교체 객체에는 피해·피해 이벤트·피격 표현이 발생하지 않아야 한다. 최신 전체 배치 회귀는 종료 코드 0으로 통과했다. `timed-work-publish.log:2126202`에서 Legacy 복귀, 2126214행에서 스케줄러, 2130162행에서 대상 객체 고정 fixture가 포함된 C2, 2130199행에서 Unity 정상 종료를 확인했다. 구현 범위는 모드 3의 시간 기반 일반 타격이며 경기 전체 권위 이행과 main 병합은 남아 있다.

작업 브랜치 `5817969bc`의 Muse 인계 보고에는 `af00d5409` 배치 검사의 PASS 마커가 있다. Unity 정상 종료와 실제 Host·Client 전투는 확인되지 않았다. 후속 변경은 선택형 모드에서 서버 네이티브 투사체와 TorrentSpirit의 예약 전에 유효한 공격 회차 scope를 요구한다. 기본 모드는 기존 동작을 유지한다. 전체 배치 종료 코드는 0이다. `native-commit-gate-full.log:2124540`에서 투사체, 2125461행에서 TorrentSpirit PASS를 확인했고 2130432행은 Unity 정상 종료다.

선택형 모드의 네이티브 투사체는 발사 때 저장한 대상 타입·ID, 타격 번호, 전달 키가 종료 scope와 일치할 때 피해 적용을 승인한다. TorrentSpirit은 접촉 전에 유효한 허가 소비와 현재 대상 객체의 동일성을 확인한다. 같은 숫자 ID의 교체 유닛에는 적용하지 않으며, 같은 숫자 ID의 별도 건물은 한 번 처리한다. `native-writer-permission-full.log:2124741` 투사체, 2125863행 TorrentSpirit PASS, 2130834행 Unity 정상 종료를 확인했다. 종료 코드는 0이다. 패치는 `5817969bc` 기준이며 전체 공격 경로의 권위 이행과 실제 Host·Client 검증은 남아 있다.

전체 공격 전달의 최신 엄격 승인 회귀가 통과했다. `strict-all-deliveries-full.log:47223` BloomFairy, 2124513행 투사체, 2125652행 TorrentSpirit, 2126638행 스케줄러, 2130586행 C2 PASS, 2130623행 Unity 정상 종료. 배치 종료 코드 0. `hexiege-strict-admission-834644c51.patch` 적용 검사를 통과했다. 대상 선정·추적·방향의 소유권, 네이티브 정규 결과 종료, 실제 Host·Client 전투는 남아 있다.

타이머는 승인 대상 객체를 예약과 적용까지 유지한다. 투사체는 실제 조준점·리비전으로 커밋·발사·종료를 연결한다. 실제 피해 Hit, Evaded, 대상 유실 Miss를 구분하며 HP 변화 없는 결과는 미분류다. retained-target-native-result-full.log:2125149 투사체 PASS, 2131259행 정상 종료, 종료 코드 0. TorrentSpirit 접촉·종료를 포함한 최신 배치는 진행 중이다. 전체 권위와 실제 Host·Client 검증은 남아 있다. 패치는 834644c51 기준으로 다시 생성할 예정이다.

최종 네이티브 종료 진단 전체 회귀가 통과했다. native-completion-verified.log.gz 압축 해제 기준 47091행 Bloom, 2124923행 투사체, 2125710행 파도 종료(리비전 7, 수락 5, 실제 변화 3, 변화 없음 1, 적용 미관측 1, 표현 순번 3), 2126171행 TorrentSpirit, 2131105행 C2 PASS, 2131141행 Unity 정상 종료. 배치 종료 코드 0. 실제 Host·Client 전투와 전체 권위 이행은 남아 있다.

모드 4 최종 후보의 Unity 전체 회귀가 통과했다. committed-native-publish-final.log.gz 압축 해제 기준 2125046행 투사체, 2126392행 TorrentSpirit, 2127366행 Legacy, 2127378행 모드 협상과 스케줄러, 2131326행 C2 PASS, 2131362행 Unity 정상 종료. 종료 코드 0. 모드 4 후보는 기존 SimulationRoot 액추에이터를 사용한다. 시간 기반 표현은 C3가, 네이티브 경로는 각 경로의 발행자가 한 번씩 방출한다. Game 씬 기본값은 모드 2다. 실제 Host·Client 검증 뒤 기존 경로 제거를 검토한다. hexiege-committed-route-834644c51.patch 적용 검사 통과.

3ff8ba121 모드 4 실기에서 클라이언트 표현 만료를 확인했다. 나머지 경고의 결함 여부는 미확인이다. 로컬 수정은 최초 RPC 진입의 서버·로컬 시각 쌍과 이후 로컬 경과 시간으로 표현 만료를 판정한다. 서버 권위 타격 예약 시각은 유지한다. 실제 로그 재현·실제 지연·프레임 정지·반복 입력의 전체 배치 검증은 통과했고 모드 4·2 기기 재검증은 남아 있다.

client-expiry-clock-full.log.gz 압축 해제 기준 2127188행 수신 시각 PASS, 2131092행 표현 전체 PASS, 2131173행 Unity 정상 종료. 종료 코드 0. hexiege-client-expiry-3ff8ba121.patch 적용 확인. 기기 재검증은 남아 있다.
