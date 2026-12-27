# work 남은 검증 — 모드3/TIMED-QUEUE/Legacy 복귀/fixture (2026-12-28)

```text
환경
- PC: goro, D:\Projects\Hexiege\Hexiege-qa-1221, 브랜치 work, 코드 기준 834644c5 (HEAD 69c73f34 = 직전 보고서)
- Unity 6000.3.5f2 GUI, Android IL2CPP arm64, Development Build, 서명 유지(새 업로드 키)
- 기기: SM-S901N(Android 16)=Host, SM-N971N(Android 12)=Client. 전용 커스텀 방+초대 코드만 사용, 공개 매치메이킹 없음. 초대 코드는 보고서에서 제외
- 로컬 미커밋 변경(커밋 안 함, 테스트 후 복구): Game.unity _serverCombatPipelineMode 2→3(모드3 경기)→0(Legacy 경기)→2 복구 확인(git diff 없음), Development Build 체크→해제 복구, ProjectSettings 서명/versionCode 2002 기존 로컬 상태 유지

빌드
- 모드3: hexiege-work-mode3-dev.apk 166,064,713바이트, SHA-256 9D2DD64022AC1B4DBDDEAE21DAD51DBC348E94986D74F03A0A06938C54F812B8
- Legacy: hexiege-work-legacy-dev.apk 261,506,980바이트, SHA-256 7D7C9EB62856B469067EBA0EDED819C67F217235AE5A2CFFFDAD53789AD01BBB
- 두 APK 모두 apksigner 검증 PASS: SHA-1 9C:19:FB:A8:B7:FE:5E:84:2B:1A:CD:4F:51:58:DE:F5:3B:3F:D6:5A, SHA-256 5E:42:B0:2E:06:4C:DA:67:97:70:EC:DA:53:6B:7F:41:1A:D1:F2:19:2D:C0:16:2F:92:10:1A:CF:17:64:39:98 (새 업로드 키 일치)
- versionCode 2002 / 0.1.0, DEBUGGABLE 확인, 두 기기 adb install -r Success(데이터 유지)
- 진단 로그는 logcat이 아니라 기기 DevelopmentLogs/RuntimeLog.txt에 기록됨(GameLog.Dev 콘솔 중복 생략). 양쪽 파일 회수해 분석

경기 1 — DeterministicTimedScheduler(3)
- PASS 계약: 양쪽 UAS-ATTACK-SHADOW BEGIN pipelineMode=DeterministicTimedScheduler, combatSchema=14, observerSchema=c3-authoritative-result-presentation-shadow-v12, UnitMovementPipelineMode=ReducerAuthoritative, MovementSchemaRevision=1, BlueRace=0/RedRace=0(인간 vs 인간), sharedSessionKey 양쪽 일치
- PASS 맵: ThreeLane, Host/Client 해시 ab2fd0942d901ec6 일치, ResendCount=0, 양쪽 MapTransferSucceeded
- PASS 진행: 양쪽 TrainingCamp 건설, LittleKnight 생산·진군·영토 확장·건물/유닛 전투, 종료 시 영토 21/53, Host 패배/Client 승리 양쪽 일치
- PASS TIMED-QUEUE(Host RuntimeLog): enqueue 128 + dispatch 128 = 256줄, serial 1..128 전부 짝 존재, dispatch 누락 0
  - due 순서 위반 0건(dispatch 순서가 due 오름차순)
  - 동일 due 그룹 2개(serial 121/123, 122/124) 모두 낮은 serial 먼저 dispatch = FIFO PASS
  - targetKind building 70 / unit 58, hit 0/1 각 64, attacker 7기
  - 예: serial=1 enqueue frame=21175 due=297.8557563110441 attacker=2 sequence=1 hit=0 targetKind=building target=11 → dispatch frame=21178
  - 예: serial=2 hit=1 due=298.75575628720225 → dispatch frame=21205 (hit0 대비 due +0.9초, LittleKnight 0.25/1.15초 간격과 일치)
  - scope 유무 필드는 이 로그 줄에 없음(확인 불가로 기록)
- PASS 종료 집계: 양쪽 TimedDamageEffectChannel Stage=END DetailOverflow=0 Faults=0 Completeness=Bounded, AttackEffectIdentity Failures=0 CapacityRejects=0
- 관찰(문제점): Client WARN 21줄 — WAVE-DIAG clock-invalid 반복, UnitFactory InitializeUnitView 대상 없음 경고 다수, presentation-shadow-failure reason=unmatched 1건. Host WARN 1줄(UAS-ROOT-POSE summary INCOMPLETE). 게임 진행/판정에는 영향 없었으나 Android warning-zero는 아님

대표 3종 / 25종
- LittleKnight: 실기 PASS(위 TIMED-QUEUE hit0/hit1, 양쪽 생산·전투)
- RhinoBreaker(초월), Tank(인간 차량): 이번 실기 경기 미생산 — 미검증. 잠금/건물/종족 조건상 한 경기에서 분리 재현하지 못함
- 25종: 양쪽 coverage-manifest 5청크에 25종 전부 수신 확인(Supported/Unresolved/NotApplicableAttack 분류 포함). 실기 생산·공격은 LittleKnight만 확인, 나머지 24종 실기 미검증
- QuakeSpirit/InfernoSpirit/TorrentSpirit/BloomFairy 실기 미검증(fixture 근거는 아래)

혼합 치명타 / 동일 ID 교체 / 네이티브 scope
- 실기기에서 시점 제어가 안 돼 미검증으로 남김(PASS 처리 안 함)
- fixture 근거: GUI 메뉴 Hexiege/Combat/Run Full Regression Suite 실행(2026-12-28 02:28 KST경), Editor.log self-validation PASS 23줄, FAIL 0줄
  - 포함: UAS-AUTH-PRESENT, UAS-DIAG(25종 manifest·multi-hit/ordinal·scope 포함), PRODUCTION-TIMELINE(Quake/Torrent/Inferno/Fox 등), C2-AUTHORITY, C3-PRESENTATION-SHADOW, SERVER-PROJECTILE, BLOOM-HEAL-TIMELINE, 스킬 계열
  - ValidateNativeTorrentCorrelation 등 네이티브 scope fixture 실행 흔적 확인

경기 2 — Legacy(0) 복귀
- PASS 계약: 양쪽 pipelineMode=Legacy, combatSchema=14, sharedSessionKey 양쪽 일치(모드3 경기와 다른 키)
- PASS 맵: ThreeLane, 해시 1096110b8fdcf2b3 양쪽 일치, ResendCount=0
- PASS 진행: 양쪽 TrainingCamp 건설·LittleKnight 생산·진군·영토 변화(23/30) 관찰, TIMED-QUEUE 양쪽 0줄(모드3 잔류 없음)
- 이전 경기 타격/표현 유입이나 피해 중복 징후 없음. 단, 정밀 HP 중복 대조는 로그에 HP 원장이 없어 미검증

미검증으로 남은 것
- RhinoBreaker/Tank 분리 재현과 대표 3종 HP/시점 정밀 대조
- 25종 중 LittleKnight 외 24종 실기 공격 경로, 동시 전투 장면 종별 판정
- 혼합 치명타 우선순위/scope 사전 취소, 동일 숫자 ID 교체(2시점), 네이티브 종료 승인 경계 — fixture PASS와 별개로 실기 미검증
- PresentationShadow(1) 선택 경기, 역할 교대 모드3 경기(역할 교대는 직전 보고서 모드2에서 PASS)

문제점/주의
- goro D: 여유 공간이 빌드 중 0.26GB까지 떨어져 Unity Low disk space 경고 발생. 이번 빌드 산출물인 BackUpThisFolder_ButDontShipItWithYourGame 2개(모드3/Legacy, 각 약 1.18GB)만 삭제해 2.57GB 확보. 사용자 파일은 건드리지 않음
- Legacy APK가 모드3 APK보다 큼(261MB vs 166MB). 서명/설치/실행은 정상이라 원인 미조사로 기록
- 핵심 문서·StatsReference는 의도적으로 미갱신. 모드/서명/versionCode 로컬 변경은 커밋하지 않음
```
