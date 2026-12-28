# work 234133f7 만료 수정 실기기 재검증

- 일시: 2026-12-28 22:24–23:25 KST
- 기준 커밋: `234133f7` Prevent client hit presentation expiry on server clock jumps
- 기기: Host SM-S901N, Client SM-N971N (전용 커스텀 방만 사용, 공개 매치메이킹 없음)
- 빌드: Unity GUI Development Build, versionCode 2004, 서명 SHA-1 `9c19fba8…b3fd65a` (새 업로드 키 일치), 두 기기 `install -r` 성공·2004 확인
- fixture 배치 회귀: PASS (Client arrival clock PASS 포함, 선행 실행)
- 각 경기: 양쪽 TrainingCamp 건설 → LittleKnight 생산 → 전진·영토 확장 → 상대 성/건물 공격·피격 → Host 항복, 양쪽 판정 일치

## 결과 요약

| 경기 | 전투 모드 | 이동 모드 | combatSchema | 맵 해시 | HashMatch | coordinator failures | duplicates | expired | Client 시계 후퇴 관측 | 판정 |
|---|---|---|---|---|---|---|---|---|---|---|
| 모드4 | CommittedRouteCombat | ReducerAuthoritative | 14 | ab477058773bee0b | True | 0 | 0 | 0 | 6회 (게임 중) | PASS |
| 모드2 (기본) | ResultPresentation | ReducerAuthoritative | 14 | 924afa7404bc1790 | True | 0 | 0 | 0 | 10회 (게임 중) | PASS |
| Legacy (모드0) | Legacy | ReducerAuthoritative | 14 | e0b7bf7a54080508 | True | 0 | 0 | 0 | 5회 (게임 중) | PASS |

이동 스키마(MovementSchemaRevision)는 세 경기 모두 1.

## 모드4 (CommittedRouteCombat)

- 빌드 성공 22:36 (31m 09s), APK 166,100,349 bytes. 실제 출력 파일명은 저장 대화상자 기본값이었던 `hexiege-work-mode4-dev.apk`였고, `builds/hexiege-work-234133f7-mode4-dev.apk`로 복사해 사용.
- 경기 22:49–22:55, 양쪽 TrainingCamp + LittleKnight 생산, 성 공격으로 HP 감소 확인 (화면 HP 표기 감소, Client AttackHit 로그 99건), 영토 46/53 일치 시점 확인, Host 항복 → Host 패배 / Client 승리 일치.
- Client coordinator snapshot (game-end): `expired=0, failures=0, duplicates=0, clockExpired=0, clockAnomalies=6`, `clock-invalid=6, clock-recovered=6`.
- Client 시계 후퇴 6회 관측 (backward=True): Δ 0.387 / 0.210 / 0.168 / 0.192 / 0.268 / 0.235초. 전부 clock-recovered로 복귀했고, 그 구간 피격 표현 만료(Expired)는 0건. 게임 종료 후에도 후퇴 2회 추가 관측·복구.
- Host/Client `Failures=`·`Faults=` 전수 최대 0. COMBAT-OPT BundleCalls 888/888 성공, BundleFailure 0.
- **만료 회귀 검증됨**: 이전 만료 사례와 같은 Client ServerTime 후퇴→전방 점프가 실제로 관측됐고, 수정 후 만료 0건으로 표현이 유지됐다.

## 모드2 (ResultPresentation, 기본값)

- Game.unity `_serverCombatPipelineMode: 4→2` 후 재빌드 성공 23:00 (2m 29s), 설치·2004 확인.
- 경기 23:04–23:14, 양쪽 건설·생산·교전, 영토 일치 시점 확인 (42/34 종료 시점 양쪽 동일), Host 항복 판정 일치.
- Client coordinator snapshot: `expired=0, failures=0, duplicates=0, clockExpired=0, clockAnomalies=10`.
- Client 시계 후퇴 10회 관측 (Δ 0.166–0.448초), 전부 복구, 만료 0건. 종료 후 1회 추가 관측·복구.
- COMBAT-OPT BundleCalls 810/810 성공.

## Legacy (모드0 복귀)

- `_serverCombatPipelineMode: 2→0` 재빌드 성공 23:18 (2m 27s), 설치·2004 확인.
- 경기 23:18–23:24, 양쪽 건설·생산·교전, 성 HP 감소 확인 (14350 → 8685 화면 표기), 영토 36/38 일치 시점 확인, Host 항복 판정 일치.
- Client coordinator snapshot: `expired=0, failures=0, duplicates=0, clockExpired=0, clockAnomalies=5`.
- Client 시계 후퇴 5회 관측 (Δ 0.167–0.311초), 전부 복구, 만료 0건.
- COMBAT-OPT BundleCalls 956/956 성공.
- **Legacy 복귀 정상**: 모드4/2 이후 Legacy 경기가 정상 진행·종료됐다.

## 피격 표현 누락/중복

- 세 경기 모두 coordinator `failures=0, duplicates=0, expired=0`, AttackEffectIdentity END `Failures=0`, TimedDamageEffectChannel END `Faults=0`.
- HP 기록: 로그에 HP 수치 라인은 별도로 남지 않아, 화면 HP 표기 감소(모드4·Legacy 성 HP)와 AttackHit 로그 건수(모드4 Client 99, 모드2 65, Legacy 73)로 피격 발생을 확인했다. 대표 유닛 HP 정밀 대조는 이번 범위에서 미실시.

## 정리 상태

- Game.unity `_serverCombatPipelineMode` 0→2 복구, `git diff` 없음 확인.
- Development Build 체크 해제 완료 (Release 상태, "Patching is disabled for Release builds" 표시 확인).
- 로컬 미커밋 수정(ProjectSettings versionCode 2004·업로드 키 등 기존 로컬 수정)은 커밋하지 않고 보존.
- 핵심 문서/StatsReference 미갱신.
- 가린 로그: `expiry-fix-device-logs-redacted.zip` (모드4/모드2/Legacy × Host/Client RuntimeLog 6개). 초대코드/sessionKey/uid/PlayerId/토큰을 `[REDACTED]`로 치환, 이메일/IP/전화/시리얼 패턴 재검색 잔존 0.

## 미검증/남은 항목

- 모드1 경기, 구버전 피어 거부, 대표 3종 HP/타이밍 정밀 대조는 이번 범위 외로 미검증.
