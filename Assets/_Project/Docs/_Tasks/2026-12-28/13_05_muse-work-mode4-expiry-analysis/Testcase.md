# Hexiege 모드 4 Client 피격 표현 만료 1건 — 로그 분석 및 원본 로그 공유

- 테스트 커밋: work `14eb052640ba767ff4f621866d31c9314ca671a8`
- 기존 테스트 보고서 커밋: `efcb9f4e`
- 분석 경기: 2026-12-28 10:31~10:39 KST, Host=SM-S901N, Client=SM-N971N
- 전투 모드: CommittedRouteCombat(모드 4), 이동 모드: ReducerAuthoritative(모드 1), combatSchema=14
- 실패 타격: keyUnit=1, instance=1, sequence=13, hit=0, victimKind=2, victimId=2, effectKind=1, ordinal=0
- 재현 경기: 실행하지 않음(사용자 보류 지시). 기존 로그의 시계 이력으로 원인 구분 가능.

## 공유 로그

- 파일: `mode4-expiry-logs-redacted.zip`
  - `host-RuntimeLog.redacted.txt` (원본 6,976,208바이트, 64,955줄)
  - `client-RuntimeLog.redacted.txt` (원본 32,271,493바이트, 388,102줄)
- zip 크기: 1,510,578바이트
- zip SHA-256: `36053aa295f338903c97614e554feb5a248d829228e3563e195bb2cab3733ca9`
- 가림 처리: 초대/로비 코드, sharedSessionKey/sessionKey, uid/playerId 등 식별자, 토큰·비밀번호·인증 관련 키 값, 이메일, IP, 전화번호 패턴, 기기 시리얼을 `[REDACTED]`로 교체. 가림 후 동일 패턴 재검색에서 잔존 0건 확인.
- 주의: 가림으로 sharedSessionKey 값은 로그 안에서 대조할 수 없음. 경기 구분은 시각과 아래 행 번호로 함.

## 동일 타격 시간표 (원시 로그 행 번호는 가림 전후 동일)

### Host (서버 시각 도메인)
- 7656행: TIMED-QUEUE enqueue serial=84, frame=15359, due=365.205113, attacker=1, instance=1, sequence=13, hit=0, target=building 2
- 7739행: TIMED-QUEUE dispatch serial=84, frame=15377, due=365.205113
- 결과 impactServer=365.225083, publishServer=365.225083 (Client 37597행에 기록된 직접 값)
- Host 로그에 이 키의 피해량·최종 HP·묶음 발행 전용 줄 없음.
- 15768행 coordinator-END: schedules=425, results=421, ready=421, failures=0, duplicates=0, bundles=419, releasedBundles=419, presentationWrites=415, verdict=EVIDENCE

### Client 수신·판정
- 37597행 expiry-timing-A: due=365.325083(impact+0.100), expiryLimit=365.825083(due+0.500), receiveLocal=516.061564, receiveFrame=15368, 수신 시점 NGO 서버 시각 샘플=365.416175, publishAfterLimit=False, receiveAfterLimitEstimate=False, decisionAfterLimit=True
- 62880행 UAS-EXPIRY-CLOCK seq=26083 stage=2, 63070행 seq=26088 stage=5: 결과 묶음 수신·수락 확인. 수신 시점 Client 시계로는 due를 0.091092초 지난 상태.
- 63336행 seq=26095 stage=13 frame=15368: 로컬 +0.003870초 사이 NGO 서버 시각이 365.416175 → 364.983270으로 -0.432905초 후퇴. 이로써 due보다 다시 앞당겨져 수신 프레임에서 Ready 판정이 나지 않고 pending 유지.
- frame=15376 local=516.326398 ngo=365.249907: due까지 0.075176초 남아 아직 판정 안 함.
- 64590행 seq=26128 stage=13 frame=15377: 로컬 +0.035955초 사이 NGO 서버 시각이 365.249907 → 365.983349로 +0.733442초 점프(로컬 경과 초과분 +0.697487초).
- 64666행 seq=26130 stage=8 Decision: status=Expired, intended=365.325083, observed=365.983349
- 37607~37637행 expiry-timing-B~D 및 coordinator-failure: receiveToDecisionLocal=0.300919초(9프레임, 최대 프레임 간격 0.042439초), 서버 시각 변화 +0.567174초, 잔차 +0.266256초, networkLateness=unproven
- 64853행 coordinator-END: schedules=425, results=421, ready=420, failures=1, duplicates=0, bundles=419, releasedBundles=418, presentationWrites=414, verdict=FAIL
- 64981행 END: dropped=0. dropped=73은 10:51:54 종료한 별도 경기의 진단 로그 누락 집계이며 이 건과 무관.

## 수치 요약
- 수신→판정 Client 로컬 경과: 0.300919초
- 같은 구간 Client가 본 서버 시각 변화: +0.567174초 (잔차 +0.266256초)
- 잔차 구성: 수신 직후 -0.432905초 후퇴 → 정상 진행 → 마지막 프레임 +0.733442초 점프
- 만료 한계 초과량: 0.158266초, due 기준 초과량: 0.658266초
- due~만료 한계 구간 안에 들어간 판정 Tick이 한 번도 없었음.

## 원인 판단
- 가장 근거 있는 원인: Client NGO ServerTime 동기화 보정이 수신 직후 후퇴했다가 판정 직전 크게 전진했고, 표현 Coordinator가 보정되지 않은 원시 NGO 시각을 그대로 판정에 사용해 due~만료 한계 구간을 한 프레임에 건너뜀.
- 근거: 결과는 한계 전에 발행·수신됨. 프레임 정지 아님(최대 간격 0.042439초, RPC→브리지 0.000118초). 소스상 canonical 판정 시각은 네트워크 활성 시 NetworkManager.ServerTime.Time을 그대로 반환하고, TickCoordinator는 단조성·점프 제한·평활화를 하지 않음. Coordinator.Tick은 now<due면 대기, now>due+0.5면 Expired.
- 같은 Client 로그의 후속 경기에서도 Expired 2건이 같은 후퇴→전진 점프 패턴으로 기록됨(11:17:34 instance=17 sequence=54 hit=1, 11:22:52 instance=17 sequence=213 hit=1). 세 건 모두 observed 소수부가 .983 부근.
- 배제하지 못한 원인: NGO 시각 후퇴·전진의 근본 원인(네트워크 지터 재추정, Relay 경로, NGO 보정 주기)은 NGO 내부 샘플(RTT, 오프셋 추정값)이 없어 구분 불가. 실제 전송 지연 크기도 Client 시계 오프셋이 섞여 확정 불가. 다만 늦은 수신이 직접 원인이라는 설명은 로그가 지지하지 않음.

## HP·표현 확인 여부
- 피격 표현: Client 1건 누락 확인(Host ready=421/presentationWrites=415 vs Client ready=420/presentationWrites=414, duplicates=0이라 중복 없음). hit=1은 같은 Tick에서 Ready 처리.
- HP: 이 타격 키에 연결된 HP 변화 미확인. Client 건물 2 HP는 186→156→126으로 30씩 감소하나 키 연결이 없어 특정 불가. HP 미적용으로 볼 근거 없음.

## 수정 후보 (이번 작업에서 코드 변경 없음)
1. UnitAttackResultPresentationShadowBridge.TickCoordinator 또는 GameBootstrapper의 canonical clock 바인딩에서 판정용 시각에 단조성 보장 또는 프레임당 전진량 제한(로컬 경과+허용 오차) 적용.
2. AuthoritativeAttackPresentationCoordinator.Tick의 Expired 판정에서, 직전 Tick이 due 전이고 이번 Tick이 한계를 넘겼으며 시계 점프가 감지된 경우 점프량을 CatchUp 판정에서 제외하거나 Ready 처리. 진짜 늦은 패킷까지 살리지 않도록 점프 감지 조건 병행.
3. CatchUpSeconds=0.5를 늘리는 방식은 이번 점프량(+0.733초)보다 커야 효과가 있어 근본 대책으로 부적합.

## 수정 후 확인 기준
1. 이번 샘플열(365.416175 → 364.983270 → 365.249907 → 365.983349) 재생 시 이 키가 Expired가 아닌 Ready 1회, duplicates=0, presentationWrites가 Host와 일치.
2. 후속 경기 Expired 2건 샘플열도 Ready 처리.
3. 시계 점프 없이 실제로 한계를 넘겨 도착한 결과는 여전히 Expired.
4. HP 적용 경로와 observer 성격(gameplayWrites=0) 불변.
5. 실기기 모드 4 + 이동 모드 1 경기에서 coordinator-END failures=0, 양쪽 ready·presentationWrites 일치, 역할 교대에서도 동일.

## 추가 진단 (NGO 보정 근본 원인 확정 시)
- 시점: 결과 수신 직후, 매 프레임 판정 Tick 직전·직후, 시계 샘플이 로컬 경과 대비 50ms 이상 어긋난 순간.
- 필드: 타격 키, 로컬 단조 시각, 프레임 번호, 판정에 실제 사용한 서버 시각, 직전 샘플 대비 서버/로컬 변화량, 새 시계 샘플 적용 여부, NGO RTT·오프셋 추정값(접근 가능하면), anchor revision.
