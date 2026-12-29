# Muse 모드 4 후속 실기 검증

2026-12-29 KST에 Android 실기 두 대로 비공개 커스텀 경기 네 판을 진행했다. 이동 정렬 표본이 있을 때와 없을 때의 종료 판정을 각각 확인했다. 대표 3종은 타격 실행과 HP 변화를 확인했고, 절대 오프셋과 표현의 확인 범위는 아래에 구분했다.

[민감 정보를 가린 Host·Client 로그](muse-f7470292-evidence-redacted.zip). 로그의 행 번호는 각 기기의 원본 `RuntimeLog.txt` 기준이다. ZIP에는 같은 경기의 Host `terminal-summary-*`와 `END`, Tank 투사체의 예약·발사·착탄·종료·표현 행이 포함된다. 전달 epoch는 양쪽에서 같은 별칭으로 치환했고, 투사체 번호·대상·리비전·조준 좌표·피해·표현 순번은 보존했다.

```text
[환경]
- 지시문 origin/work 119e9cb1. 빌드 소스 f7470292cee5be51b0341aef3bfe84df5711952e.
- Unity 6000.3.5f2, ARM64 IL2CPP Development, versionCode 2005.
- APK SHA-256 FACFB999E4DFDCFAB7391ED84E125E4FEDA1E9A3F187FF75D67D7D8DB2D4CBC3.
- 동일한 APK를 SM-N971N(Host), SM-S901N(Client)에 설치했다.
- 기존 앱 데이터를 보존하려고 별도 디버그 패키지
  com.gorocompany.hexiege.muserole을 사용했다. 양쪽 익명 로그인·로비 진입 성공.
- 4경기 모두 전투 모드 4 CommittedRouteCombat, 이동 모드 1 ReducerAuthoritative,
  전투 스키마 14. 게임 씬과 양쪽 실제 타격·피해 로그를 확인했다.
- main은 aea1fc50에서 12b4a914로 fast-forward했고 로컬 변경을 보존했다.
  실기 빌드는 Muse 지정 work 커밋 기준이다.

[이동]
PASS  1경기 인간 대 인간. frames=1464, align=17, move=1434, noIntent=13,
      alignCoverage=observed, verdict=EVIDENCE. Host 14205·14290행.
      유닛 0은 AlignToMove 진입 시 진행 목표와의 각도 오차가 60.000723°,
      Move 진입 시 6.850875°였다. Host 6903·6915행.
      Tank 유닛 2의 추격에서도 각도 오차 51.208279°→7.610546° 및
      AlignToMove→Move를 확인했다. Host 10816·10854행.
PASS  2경기 초월계 대 인간. align=5, alignCoverage=observed,
      verdict=EVIDENCE. Host 23922·24007행.
FAIL  3경기 초기 이동만 관측. frames=442, align=0, move=442, noIntent=0,
      alignCoverage=not-observed, verdict=FAIL. Host 29277·29362행.
      첫 Host 이동 오류 원문은 [UAS-MOVE-AUTH] END | … reason=network-despawn,
      role=host, alignCoverage=not-observed, verdict=FAIL.
      현행 판정은 Host noIntent=0을 독립적인 FAIL 조건으로 둔다.
PASS  4경기 첫 교전까지 진행. frames=914, align=0, move=910, noIntent=4.
      gateFailures=0, stationaryWalkViolations=0, spatialPreflightFailures=0,
      spatialCommitFailures=0. alignCoverage=not-observed, verdict=EVIDENCE.
      Host 36140·36225행 및 첨부 terminal-summary-*.
참고  3·4경기 초대 코드 자동 입력 불일치로 Client 참가를 재시도했다.
      첫 Client 오류는 RuntimeLog.txt 52608행의 “Lobby 참가 실패”다.
      정확한 코드를 다시 입력한 뒤 양쪽 모두 게임에 들어갔다.
      이 실패는 미지원 스키마 시험 결과로 사용하지 않았다.

[대표 3종]
PASS  LittleKnight, 1경기 공격자 Unit 0 → 대상 Unit 1, 인스턴스 2,
      회차 1, 타격 0·1. 서버 예약 시각 53.653098초, 54.553098초.
      두 타격을 따로 실행했고 예약 간격은 0.900초였다.
      Client 대상 HP 440→409→378(피해 31씩, 첫 전값은 피해량으로 역산).
      Host 5178·5248·5298행, Client 7939·8078행.
PASS  RhinoBreaker, 2경기 공격자 Unit 4 → 대상 Building 13, 인스턴스 5,
      회차 1, 타격 0. 예약 시각 124.084178초, 서버 예약·실행 1건.
      피해 70, Client 대상 HP 1500→1430(전값은 피해량으로 역산).
      Host 20766·20788·20811행, Client 44926행.
PASS  Tank, 1경기 공격자 Unit 2 → 대상 Building 5, 인스턴스 3,
      회차 1, 타격 0, 전달 키 E01:1. 서버 발사 193.917484초,
      착탄 194.540742초, 비행 0.623258초.
      revision=3, aimX=-0.28612543987125238, aimZ=0.95819216896115478,
      outcome=HitApplied, effect=1, ordinal=0, 피해 560, HP 818→258
      (전값은 피해량으로 역산). 양쪽 착탄 표현 impactVfx=1.
      Host 10948·10961·10986·10999·11024행, Client 24201·24261·24279·24312행.
      회차 2도 같은 방식으로 종료됐고 예약 로그에서 발사 로그까지 0.166초였다.
      Host 11260·11356·11453행, Client 24525·24585·24659·24692행.

[미검증]
- LittleKnight 0.25/1.15초, RhinoBreaker 1.05초, Tank 발사 0.1667초를
  동일 기준의 실제 공격 시작 시각에서 잰 절대 오프셋.
  시간 기반 타격의 큐 기한에는 overshoot 보정이 들어간다.
  관측 커밋 시각, 보정 전 시작 시각, 화면 시작 프레임을 모두 묶어 남기지 못했다.
- LittleKnight·RhinoBreaker의 양쪽 화면에서 회차별 표현이 정확히 한 번인지.
  서버 타격과 Client HP 전후를 대응했고 녹화도 확보했지만, 영상 프레임을
  공격 키와 대응해 횟수를 판정하지 못했다. Tank 착탄 표현은 양쪽 로그로 확인했다.
- 미지원 스키마 피어의 실기 접속 차단. 시험 APK 두 대 모두 스키마 14였고,
  확인 가능한 구형 APK는 원래 앱 ID의 2001로 현재 설치된 2004보다 낮다.
  그 APK의 정확한 호환성 조건도 식별되지 않아 기존 앱에 덮어쓰지 않았다.
  Unity fixture에서는 모드 3까지만 광고하는 피어의 모드 4 거부가 통과했다.
  실기 연결 차단과 구분한다. Fixture 로그 438행 PASS, 461행 종료 코드 0.
```

## 빌드 및 검증 참고

Unity Root Pose Cross Audit 자체 검증이 통과했다. 빌드 로그 `muse-f7470292-android-build-sdk.log` 14295행. 이동 모드 1·전투 모드 4 적용은 14813행, APK 빌드 성공은 25895행, Unity 종료 코드 0은 25956행에 기록됐다.

협상 보조 검증 로그는 `muse-f7470292-timed-scheduler-fixture.log`다. Host·Client 영상 6개는 로컬 자료 폴더의 `muse-knight-device-*.mp4`, `muse-rhino-device-*.mp4`, `muse-tank-device-*.mp4`에 있다. 기기 접미사 2는 Host, 1은 Client다.

격리 빌드에 필요한 Git 패키지 2개의 잠금 해시와 Unity 레지스트리 패키지 2개의 잠금 버전을 기존 QA 캐시와 대조해 사용했다. 외부 의존성 관리자와 Firebase SDK가 빠진 초기 컴파일은 실패했고, 기존 QA 로컬 SDK를 격리 체크아웃에 복사해 해결했다. 두 기기의 원래 앱은 이 재시험과 별도다.
