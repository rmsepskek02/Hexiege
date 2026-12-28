# Hexiege work 모드4 실기 테스트 보고서

- 날짜: 2026-12-28
- 브랜치/커밋: `work` / `14eb0526`
- 지시문: `Assets/_Project/Docs/_Tasks/2026-12-19/12_28_combat-sync-integration/MuseTest.md`
- 빌드: Unity 6000.3.5f2, Development Build, IL2CPP arm64, versionCode 2002
- APK: `hexiege-work-mode4-dev.apk`, 261,506,980바이트, SHA-256 `48E863A5D5FDBD6C9D5466309FD24F18D4EB8194ED24BDE63A4C0EFECDFE8D31`
- 서명: 새 업로드 키 SHA-1 `9C:19:FB:A8:B7:FE:5E:84:2B:1A:CD:4F:51:58:DE:F5:3B:3F:D6:5A` 일치
- 기기: SM-S901N(Android 16), SM-N971N(Android 12), 두 기기 모두 `adb install -r` Success, 데이터 유지
- 격리 변경: Game 씬 `_serverCombatPipelineMode: 2 -> 4`, `_serverMovementPipelineMode: 1` 유지. 테스트 후 전투 모드를 2로 복구했고 Game.unity git diff 없음 확인.
- 초대 코드와 인증 정보는 보고서에 포함하지 않음.

## PASS

### fixture

- GUI `Hexiege > Combat > Run Full Regression Suite` 실행.
- Editor.log PASS 라인 22개, 실질 FAIL 0건.
- 포함: SERVER-PROJECTILE, LOCAL-TEAM, SKILL-BUFF/ZONE/ARMOR/BVFX/SHIELD/REGEN/MIST-CAP/LINE/AIM/METEOR/EVADE, Unit attack delivery routes(timed=16, projectile=7, wave=1, heal=1), Native projectile correlation 7종, Native Torrent correlation, Quake canonical ordinals, Inferno native burn scope, Next-match Legacy rollback, Deterministic timed scheduler, UAS-AUTH-PRESENT, BLOOM-HEAL-TIMELINE, UAS-DIAG, PRODUCTION-TIMELINE, C2-AUTHORITY, C3-PRESENTATION-SHADOW.

### 모드4 두 대 경기

- 커스텀 방 생성/코드 참가/Relay/Game 진입 성공. Host/Client 역할 교대 경기 포함.
- 모든 완료 경기 로그에서 `pipelineMode=CommittedRouteCombat`, `combatSchema=14` 확인.
- 이동 모드 `ReducerAuthoritative`, MovementSchemaRevision=1 확인.
- 맵 해시 Host/Client 일치, ResendCount=0:
  - `27af4689f63970d6`
  - `3f4b63bc09d50528`
  - `9a65358ffcb319db`
  - `0dda082c81b842e7`
  - `73c384bcf5fd7552`
  - `07f2a587d81c3aa6`
- 건설, 업그레이드, 생산, 진군, 영토 전환, 성 공격과 승패 표시 확인.

### 대표 3종

- LittleKnight: 생산 완료와 건물 공격 확인. TIMED-QUEUE serial 1 due=408.2086817078665(hit=0), serial 2 due=409.10868168402465(hit=1), 차이 0.9초로 0.25/1.15초 타격 간격과 일치. enqueue/dispatch 짝 확인.
- Tank: 생산 완료와 건물 대상 공격 시작 확인. 첫 경기 PROJECTILE-END 서버 집계 reserved=51, launched=51, hit=51, hitBuilding=51, targetLost=0, evaded=0, cancelled=0, verdict=PASS. 단, 이 집계에는 CannonCart 투사체도 포함되므로 Tank 단독 수치로 분리하지 않음.
- RhinoBreaker: 생산 완료, 유닛 대상 production-start-gate Ready, shadow-commit Accepted, legacy-schedule 상관 확인.

### 25종 생산과 공격 시작

아래 25종 모두 실기에서 생산 완료 로그와 공격 시작 게이트 또는 shadow-commit/profile-unresolved 공격 로그를 확인했다.

- 인간 8종: LittleKnight, SpearMan, BattleAxe, Pistoleer, Assault, Sniper, CannonCart, Tank
- 정령 9종: EmberSpirit, FlameSpirit, InfernoSpirit, TideSpirit, StreamSpirit, TorrentSpirit, DustSpirit, BoulderSpirit, QuakeSpirit
- 초월 8종: RabbitTrickster, RhinoBreaker, BearGuard, FoxMagician, EagleArcher, LionKnight, MushroomBomber, BloomFairy

## FAIL / 문제

- Client 로그에 UAS coordinator-END `failures=1`, `duplicates=0`, `verdict=FAIL` 1건이 있었다. schedules=425, results=421, ready=420, pending=0, bundles=419, releasedBundles=418.
- Client 로그에 UAS END `dropped=73`, `clientAccepted=33`, `verdict=FAIL` 1건이 있었다. 경기 진행과 승패 표시는 됐지만 warning-zero 또는 observer PASS로 볼 수 없다.
- 정령 경기 1회는 외부 Google 인증 프롬프트가 두 기기 전면에 떠서 연결이 끊겼고, 재시작 후 다시 진행했다. 게임 내부 판정 실패로 분류하지 않음.
- 재접속 시도 1회에서 Relay allocation invalid 오류가 표시돼 앱 재시작 후 새 방으로 진행했다.
- Development Build 체크 해제는 Unity GUI 포커스 문제로 이번 보고서 작성 시점에 확인하지 못했다. Game 씬 모드 복구는 완료했다.

## 미검증

- 모드4 미지원 구버전 피어 거부: 구버전 APK 삭제 설치가 필요할 수 있어 진행하지 않음.
- 모드1 PresentationShadow 경기와 모드4 후 Legacy 복귀 경기: 씬 변경과 재빌드가 필요해 진행하지 않음. Legacy 복귀 자체는 2026-12-28 02:34 보고서에서 모드3 후 검증 완료.
- 대표 3종 HP/시점 정밀 대조: LittleKnight due 간격은 확인했지만, 세 종 모두의 HP 변화 시점을 양쪽 로그로 정밀 대조하지는 않음.
- C3 피격 표현 정확히 1회, Quake/Inferno/Torrent/Bloom 중복 없음의 정밀 판정: 생산과 공격 시작은 확인했지만 표현 중복을 전수 대조하지 않음. 위 coordinator FAIL 때문에 PASS로 주장하지 않음.
- fixture 전용 항목의 실기 재현: 치명타 순서, 사전 취소, 토큰/타임라인 없는 타격 거부, 같은 숫자 ID 대상 교체, 위조 투사체 종료, 파도 snapshot, 액추에이터 불일치. fixture PASS로만 기록.
- 동시 전투의 정량 대조와 Hit/Evaded/TargetLost 전수 분류.

## 로그 발췌

```text
[UAS-ATTACK-SHADOW] BEGIN | role=host, pipelineMode=CommittedRouteCombat, combatSchema=14
[UAS-ATTACK-SHADOW] BEGIN | role=client, pipelineMode=CommittedRouteCombat, combatSchema=14
MapTransferSucceeded | ResendCount=0, HostHash=27af4689f63970d6, ClientHash=27af4689f63970d6, HashMatch=True
[TIMED-QUEUE] stage=enqueue, serial=1, due=408.2086817078665, hit=0, targetKind=building
[TIMED-QUEUE] stage=enqueue, serial=2, due=409.10868168402465, hit=1, targetKind=building
[PROJECTILE-END] side=server role=Host reserved=51 launched=51 hit=51 hitBuilding=51 targetLost=0 evaded=0 cancelled=0 verdict=PASS
[UAS-ATTACK-SHADOW] production-start-gate | unitType=RhinoBreaker, targetKind=Unit, result=Ready
[UAS-ATTACK-SHADOW] shadow-commit | unitType=RhinoBreaker, status=Accepted
[UAS-ATTACK-SHADOW] coordinator-END | schedules=425, results=421, ready=420, failures=1, duplicates=0, verdict=FAIL
[UAS-ATTACK-SHADOW] END | role=client, clientAccepted=33, dropped=73, verdict=FAIL
```

## 의도적으로 업데이트하지 않은 것

- 핵심 문서(PROJECT_STATUS, ROADMAP, GDD, TDD 등)와 StatsReference는 업데이트하지 않았다.
- 기존 로컬 수정 파일은 커밋하지 않았다. 보고서 파일만 커밋한다.
