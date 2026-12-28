# 전투 동기화 전체 이행 계획

**Legacy 경로는 다음 경기 단위 복구를 위해 보존한다.** 권위·표현 경로의 최종 제거는 전체 검증과 사용자 수용 뒤 후속 정리 범위에서 판정한다.

## 범위 및 구현 순서

1. **기준선과 이동 권위**  
   `NetworkGameFlow`, `NetworkContext` 및 `UnitView.MovementAuthority`에서 모드 고정과 선택 경로를 확인한다. 전체 25종과 양 역할의 위치·정지·방향을 비교하고, 다음 경기 Legacy 복귀를 검증한다. 근거는 NET-AUTH-001, NET-ROOT-001, NET-FACING-001/002와 전환 규칙 10장이다.
2. **회차와 권위 결과의 연결**  
   `UnitAttackShadowCoordinator`, `NetworkUnitActionShadowState`, `NetworkCombatController`, `NetworkHealthSync`의 회차·타격 번호·결과 번호 전달과 결과 적용 지점을 연결한다. 근접 단타·연속·즉발·투사체·범위·상태는 기존 배율과 marker 계약을 따른다. BloomFairy의 전용 회복은 공통 분류와 관측 범위에 포함한다. 전용 서버 snapshot의 lifetime·sequence·revision을 유지하며 정규 AttackSequence와 C3 scope로 감싸지 않는다([SeparateHeal 계약](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md#separateheal--힐러-전용-값-동기화-분류-2026-10-03)). 취소·사망·지연·중복을 자동 회귀한다. 근거는 NET-ACTION-SEQ, NET-ACTION-IDEMPOTENT, NET-DELIVERY-HITSCAN/PROJECTILE/TRAVELING/TIMED, NET-CANCEL-001~005다.
3. **화면 표현과 경기 단위 전환**  
   신규 표현 스케줄러의 대상·시각과 `HitPresentationQueue`의 fallback 경계를 점검한다. 양쪽 역할에서 각 결과의 표현 방출이 한 번이며, 신규 권위 모드라면 경기 전체가 한 경로만 사용하도록 확인한다. 현재 모드의 미지원 fallback을 근거 없이 제거하지 않는다. 근거는 NET-AUTH-002, NET-TIME-001~005, NET-PRESENT-001~004와 전환 규칙 10장이다.
4. **자동 회귀와 최종 멀티 테스트**  
   기존 **Hexiege/Combat/Run Full Regression Suite**(배치 진입점 `Hexiege.Editor.Combat.RunUnitActionSelfValidation.Run`)로 공격 유형과 회차 계약을 확인한다. 최종 멀티 테스트는 커스텀 방의 두 클라이언트로 같은 시나리오를 역할을 교대해 실행한다. 대표 3종의 타격을 분리해서 확인한 뒤 전체 25종과 여러 유닛의 동시 교전을 포함한다. 같은 Host·Client 설정에서 다음 경기 Legacy 복귀까지 확인한다.

서버 피해·회복·상태의 기존 의미와 유닛 타이밍은 기준선 상태로 보존한다. 초기 점검에서 발견한 안전한 공통 경계부터 구현하며, 위 파일은 예상 영향 범위다. 변경 항목별 확정 파일 및 검증 결과는 구현 단계에서 이 계획에 갱신한다.

## 테스트 항목 ↔ 진단 로그

아래 진단값은 판정에 필요한 정보다. 기존 이벤트가 담는 값은 해당 로그를 재사용하고, 부족한 이벤트만 상태 변화에서 `GameLog`에 기록한다. 검색 시 구현 보고에 기록한 이벤트 키와 진단 버전으로 실행을 식별한다.

| 테스트 항목 | 로그 이름·카테고리 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| 경기 모드 및 다음 경기 Legacy 복귀 | Network 경기 선택 로그 | 경기 모드 확정과 다음 경기 시작 | Host·Client의 선택 모드, 스키마, 프로필 해시가 각각 일치. 다음 경기 선택한 Legacy 모드 적용 |
| 이동 후 정지·공격 전환 | Network 이동·행동 경계 로그 | 이동 시작·정지와 공격 확정 | 동일 유닛의 정지 방향·타겟 일치. 같은 공격 회차가 중복 생성되지 않음 |
| RhinoBreaker·LittleKnight 타격 | 전투 회차 및 Impact 결과 로그 | 권위 타격 확정과 결과 적용 | RhinoBreaker 1개, LittleKnight 타격 번호 2개. 기존 marker, 동일 최종 HP |
| Tank 발사·착탄 | 서버 투사체와 전투 결과 로그 | 발사 레코드 생성과 착탄 시 | 동일 공격 회차에 한 번의 발사·착탄·피해. 기존 발사 offset 유지 |
| 범위·지속 상태 및 동시 교전 | 권위 결과·C3 표현 로그 | 결과 확정과 실제 표현 방출 | 각 결과 키에 대한 HP·상태 적용과 표현 방출이 한 번. 일회 접촉·지속 틱은 기존 계약과 일치 |
| BloomFairy 전용 회복 | SeparateHeal snapshot과 기존 회복 진단 | 시전·snapshot 수신·모션 적용·회복 틱 | lifetime·sequence·revision이 같은 시전에 대응. 중복 재시작 없음. 실제 회복과 표현은 기존 계약을 충족 |
| 사망·취소·중복·지연 | 회차 취소·결과 거부·표현 로그 | 회차 종료·중복 감지·늦은 결과 수신 | 취소 이후 신규 타격 없음. 이미 커밋된 공격은 계약대로 처리. 중복 적용과 중복 표현 없음 |
| 양쪽 화면의 발사·피격 대응 | C3 표현 로그와 멀티 실기 | 디스패치 및 시각 확인 | 두 화면의 회차·타격 번호와 타겟 일치. 화면의 픽셀·가독성과 정밀 시각 대응은 실기에서 추가 확인 |

진단 로그 존속은 개발용을 제안한다. 형식은 [LogRules](../../../LogRules.md), 회차와 결과는 [전투 동기화 규칙](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md)을 따른다.

## 현재 실행 결과와 남은 게이트

| 실행 범위 | 현재 판정 | 근거 |
|---|---|---|
| 공통 공격 경로 분류 | 코드 반영 | `UnitAttackDeliveryPolicy`와 싱글·멀티 예약 및 `UnitView` 표시 소유권 분기 |
| 25종 운영 설정의 경로 검사 | **Unity PASS** | 타이머 16, 서버 투사체 7, 파도 1, 회복 1. `ValidateUnitAttackDeliveryRoutes`, `delivery-routes.log:629` |
| 전체 회귀 기준선 및 재실행 | **Unity 전체 회귀 PASS** | `baseline-suite.log:440`의 이동 동률 기대값을 `572680879`에 맞춤. 이후 이동·전술 지령 검사 통과 뒤 공습 LS-T9에서 중단(`verified-suite.log:2112673`). `aaf0276ff`에 따른 실제 자산 피해 120으로 과거 기대값 100을 교정. E-T12의 경기 시드 기대값을 밸런싱 모드의 결정적 시드와 일반 경기의 신선한 시드 계약에 맞춤. 이후 `schema14-full-suite.log:2122680` 경로 분류, 2123793행 투사체, 2124318행 TorrentSpirit, 2128243행 전체 PASS, 2128302행 Unity 정상 종료. 종료 코드 0 |
| 서버 투사체 7종의 네이티브 회차 연결 | **Unity 집중 PASS** | 발사·착탄·취소 회차 확인(`native-projectile.log:1662`). 해당 실행의 피해 writer와 wire 계약 유지 |
| TorrentSpirit의 네이티브 회차 연결 | **Unity 집중 PASS** | 예약 거부·생성·접촉·종료 확인(`final-combat-ValidateNativeTorrentCorrelation.log:1096`). 해당 실행의 피해·회복 writer와 wire 계약 유지 |
| 스키마 14 소스의 투사체·파도 집중 회귀 | **Unity 집중 PASS** | 투사체 7종 `schema14-ValidateNativeProjectileCorrelation.log:1652`, 정상 종료 1678행. TorrentSpirit `schema14-ValidateNativeTorrentCorrelation.log:927`, 정상 종료 951행. Host·Client 실제 전송과 화면 표현은 검증 대기 |
| 두 경기 연속 Legacy 복귀 검사 | **Unity 독립 회귀 PASS** | 경기 중 모드 변경 거부, 종료 후 계약 초기화, 다음 경기 Legacy 수락을 `schema14-legacy-rollback.log:492`에서 확인했다. 519행 Unity 정상 종료, 종료 코드 0. 전체 회귀용 복사본 이후 추가한 fixture의 별도 실행 결과 |
| QuakeSpirit 직접·범위 타격의 결과 순번 | **Unity 독립 회귀 PASS** | 직접 타격, 범위 유닛, 같은 숫자 ID의 범위 건물을 서로 다른 결과 순번으로 확인했다. `schema14-quake.log:544` PASS, 570행 정상 종료, 종료 코드 0 |
| InfernoSpirit 화상 회차 관측 | **Unity 통합 회귀 PASS** | 서버 화상 착탄·실제 피해 틱·갱신·scope 없는 효과로 교체를 `schema14-combat-final.log:2124536`에서 확인했다. 기존 피해 적용 경로와 네트워크 전송 계약 유지 |
| 최종 스키마 14 통합 회귀 | **Unity 전체 회귀 PASS** | `schema14-combat-final.log` 2122459행 25종 경로, 2123600행 투사체, 2124125행 TorrentSpirit, 2124191행 QuakeSpirit, 2124536행 InfernoSpirit, 2124548행 다음 경기 Legacy 복귀. 2128533행 정상 종료, 종료 코드 0 |
| 타이머 타격 권위 입력 결속 | **Unity 전체 회귀 PASS** | 현재 예약 토큰 및 결과 키의 공격자·회차·타격 번호를 정확히 대조한 뒤 기존 단일 피해 적용 경로를 사용한다. `timed-exact-restored.log:2128941` 실행 시점·승인·빗나감·결과 분류, 2124993행 다음 경기 Legacy 회귀, 2128978행 Unity 정상 종료. 종료 코드 0 |
| 서버 투사체 다중 타격 예약 원자성 | **Unity 전체 회귀 PASS** | 잘못된 원본 타이밍을 포함한 예약 묶음 전체를 거부하고, 실패 뒤 성공한 예약의 scope와 투사체 ID를 확인했다. `native-atomic-final.log:2124180` 투사체 7종 PASS, 2129078행 C2 PASS, 2129115행 Unity 정상 종료. 종료 코드 0 |
| 서버 투사체 종료 결과와 실제 HP의 비교 진단 | **Unity 전체 회귀 PASS** | `native-terminal-final.log`의 13건이 모두 `match=True`. 적중 10건(피해 10인 9건, 피해 60인 1건), 회피 2건, 대상 유실 1건. 발사 후 공격자 사망에도 착탄 유지, 같은 숫자 ID의 교체 대상에는 피해 없음. 진단만 추가했고 승인과 경기 모드 선택은 기존 계약 유지. 2124403행 투사체 PASS, 2129380행 Unity 정상 종료, 종료 코드 0 |
| TorrentSpirit 피해·회복 접촉 진단과 자연 종료 | **Unity 전체 회귀 PASS** | `native-contact-full.log` 2124483행 피해 10, 2124587행 최대 체력 회복 변화 0, 2124691행 최대 체력으로 제한된 실제 회복 10. 2124794행 자연 종료에서 수락 3, 변화 2, 변화 없음 1, 적용 미관측 0, 표현 순번 2. 투사체 2124262행과 TorrentSpirit 2125183행 PASS, Unity 2129635행 정상 종료, 종료 코드 0. 기존 결과 관측이며 모드 선택과 실기 검증 상태 유지 |
| InfernoSpirit 화상 종료와 대상 수명 경계 | **Unity 전체 회귀 PASS** | `inferno-completion-full.log` 2125620행 갱신 전 1회 × 50, 2125749행 scope 없이 덮어쓴 뒤 0회, 2125990행 공격자 사망 뒤 만료까지 3회 × 50, 2126218행 대상 수명 변경에서 0회. `match-pipelines-full.log:2126234` PASS |
| 이동·전투 경기 계약의 원자적 적용 | **Unity 전체 회귀 PASS** | 유효하지 않은 입력, 동일 계약 반복, 상충하는 선택, 경기 종료 초기화와 다음 경기 Legacy 수락을 확인했다. `match-pipelines-full.log:2126246` PASS, 2130231행 Unity 정상 종료, 종료 코드 0. 기존 모드 집합을 사용한다. |
| QuakeSpirit·InfernoSpirit 개별 효과 구성 | **Unity 전체 회귀 PASS** | QuakeAreaEffect의 직접·범위 결과와 InfernoBurnEffect의 착탄 후 화상 수명주기. `quake-inferno-effects-full.log:2125353` Quake, 2126249행 Inferno, 2126261행 경기 계약·Legacy 복귀 PASS, 2130246행 Unity 정상 종료 및 종료 코드 0. 실제 피해 적용은 기존 경로를 사용한다. |
| 타이머 권위의 단회 소비와 실제 투사체 피해 대상 확인 | **Unity 전체 회귀 PASS** | 잘못된 대상 타입은 승인 소모 없이 거절, 정상 대상은 HP·이벤트·결과 각각 1회, 재적용 거절. 유도 위치 조회 중 같은 숫자 ID를 가진 객체로 대상 교체 뒤 실제 적용 직전 원본 객체를 대조해 대상 유실로 확정했다. `writer-target-identity-full.log:2124261` 투사체, 2130104행 C2, 2130141행 Unity 정상 종료. `timed-single-writer-full.log:2130478` C2, 2130513행 정상 종료. 두 실행 종료 코드 0 |
| 절대 서버 시각 예약 실행 스케줄러 | 실험 후 되돌림 | 순수 큐 검사 PASS(`committed-timed-queue-full.log:2125954`, 종료 2129939행). LateUpdate로 옮긴 scope 타격과 scope 없는 기존 코루틴이 같은 프레임에서 치명타 순서를 바꿀 수 있으며 혼합 경로의 순서 동등성은 미검증이다. 기존 실행 단계 유지 |
| 최종 유지 코드의 회귀 | **Unity 전체 회귀 PASS** | `single-writer-final.log:2124422` 투사체, 2130265행 C2, 2130302행 Unity 정상 종료. 종료 코드 0 |
| 혼합 경로의 치명타 적용과 취소 | **Unity 전체 회귀 PASS** | 직접 호출한 두 순서 및 scope 타격 취소에서 HP 변경과 피해 이벤트가 각각 한 번이다. `mixed-lethal-full.log:2130174` C2 PASS, 2130211행 정상 종료, 종료 코드 0. 기존 스케줄을 사용하며 Play Mode의 프레임 내 순서와 실제 멀티플레이는 미검증 |
| 선택형 시간 기반 타격 스케줄러 | **Unity 전체 회귀 PASS** | 모드 3에서 scope 유무와 관계없이 같은 큐를 사용한다. 모드 협상·FIFO·프레임 경계·종료 정리는 `deterministic-timed-final.log:2126167`, 다음 경기 Legacy는 2126155행, C2는 2130115행, Unity 정상 종료는 2130152행이다. 종료 코드 0. Game 씬 기본값은 ResultPresentation(2)이며 실제 멀티플레이는 [Muse 검증 문서](MuseTest.md)에 따른다. |
| 전체 경기 권위·단일 표현 전환과 다음 경기 복구 | 미완 | 이번 구현은 경로 분류를 공유하며 기존 writer와 표현 경로를 유지함. 전체 전환과 다음 경기 Legacy 복구의 실측은 남아 있음 |
| 두 클라이언트 실제 로비와 Relay 연결 | 로비 통과, DTLS 연결 실패 | Firebase·UGS 인증, 방 생성·참가, Relay 할당·참가 API, 로컬 Netcode 시작 확인. 양쪽에서 `Failed to establish connection with the Relay server.`. `/workspace/scratch/hexiege-two-peer.cm4EIk/host-nullgfx.log:7868`, `/workspace/scratch/hexiege-two-peer.cm4EIk/client-nullgfx.log:5700`. Game 씬과 역할 교대는 미검증 |
| 25종 멀티 실기와 역할 교대 | 미검증 | Host·Client 양 역할의 실제 타격·최종 HP·피격 표현과 동시 교전 확인이 남아 있음 |
| 선택형 타이머 타격의 대상 객체 고정 | **Unity 전체 회귀 PASS** | 대상 객체 고정 fixture가 포함된 C2 `timed-work-publish.log:2130162`, Legacy 복귀 2126202행, 스케줄러 2126214행, Unity 정상 종료 2130199행. 종료 코드 0. 경기 전체 권위 이행과 main 병합은 남아 있다. |
| Muse 작업 브랜치 인계 | 배치 PASS 마커 확인 | `5817969bc` 인계의 `af00d5409` 결과. 정상 종료와 실제 Host·Client는 미검증 |
| 선택형 네이티브 공격 예약의 회차 scope | **Unity 전체 회귀 PASS** | 선택형 모드에서 유효한 공격 회차 scope 확인 후 예약한다. 기본 모드 동작 유지. `native-commit-gate-full.log:2124540` 투사체, 2125461행 TorrentSpirit PASS, 2130432행 Unity 정상 종료. 종료 코드 0. |
| 네이티브 투사체·TorrentSpirit 적용 승인 | **Unity 전체 회귀 PASS** | 발사 시 저장한 대상 타입·ID, 타격 번호, 전달 키와 착탄 scope 일치. 파도 접촉 전 허가 소비와 대상 객체 확인. 같은 ID 교체 유닛 적용 거부 및 별도 건물 단회 처리. `native-writer-permission-full.log:2124741`, 2125863행 PASS, 2130834행 정상 종료. 종료 코드 0. 전체 경로 권위 이행과 실제 Host·Client는 남아 있다. |
| 전체 공격 전달의 엄격 승인 | **Unity 전체 회귀 PASS** | `strict-all-deliveries-full.log:47223` BloomFairy, 2124513행 투사체, 2125652행 TorrentSpirit, 2126638행 스케줄러, 2130586행 C2 PASS, 2130623행 Unity 정상 종료. 배치 종료 코드 0. 대상 선정·추적·방향, 네이티브 정규 결과 종료, 실제 Host·Client는 남아 있다. |
| 승인 대상 유지와 네이티브 종료 진단 | 투사체 집중 PASS | retained-target-native-result-full.log:2125149 투사체 PASS, 2131259행 정상 종료, 종료 코드 0. |
| 최신 네이티브 종료 진단 | **Unity 전체 회귀 PASS** | native-completion-verified.log.gz 압축 해제 기준 47091행 Bloom, 2124923행 투사체, 2125710행 파도 종료(리비전 7, 수락 5, 실제 변화 3, 변화 없음 1, 적용 미관측 1, 표현 순번 3), 2126171행 TorrentSpirit, 2131105행 C2 PASS, 2131141행 Unity 정상 종료. 배치 종료 코드 0. 실제 Host·Client와 전체 권위 이행은 남아 있다. |
| 모드 4 커밋·표현 후보 | **Unity 전체 회귀 PASS** | committed-native-publish-final.log.gz 압축 해제 기준 2125046행 투사체, 2126392행 TorrentSpirit, 2127366행 Legacy, 2127378행 모드 협상과 스케줄러, 2131326행 C2 PASS, 2131362행 Unity 정상 종료. 종료 코드 0. 모드 4 후보는 기존 SimulationRoot 액추에이터를 사용한다. 시간 기반 표현은 C3가, 네이티브 경로는 각 경로의 발행자가 한 번씩 방출한다. Game 씬 기본값은 모드 2다. 실제 Host·Client 검증 뒤 기존 경로 제거를 검토한다. |
| 클라이언트 표현 만료 | Unity 전체 회귀 PASS | 3ff8ba121 실기 재현, 늦은 도착·정지·반복 입력, 모드 4·2 기기 확인. 최초 RPC 시각 쌍 및 로컬 경과 시간에 기반한다. client-expiry-clock-full.log.gz 압축 해제 기준 2127188행 수신 시각 PASS, 2131092행 표현 전체 PASS, 2131173행 Unity 정상 종료. 종료 코드 0. |
