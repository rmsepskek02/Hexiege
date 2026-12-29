# Muse 모드 4 실기기 역할 교대 검증

동일한 테스트 빌드를 두 Android 기기에 설치하고 직전 실기와 Host·Client를 바꿔 커스텀 경기 두 판을 진행했다. 경기 종료 판정, 전투 결과와 피격 표현 집계, 대표 유닛의 예약·실행을 확인했다.

## 환경

- 실기 일시 2026-12-29 08:51–09:01 KST. APK SHA-256 C38CCDE325ED284E8E2DEDDD32F85D6978707A7FAA7330B6F97105032353AF72.

- APK `hexiege-work-234133f7-mode4-dev.apk`, Unity `6000.3.5f2`, `versionCode 2004`. 두 기기에 같은 파일을 업데이트 설치했다. 기준 커밋 `234133f7e344980f9647cc52859edb8f3ef76a5c`는 기존 APK 이름과 직전 실기 보고의 빌드 기록으로 식별했다. APK 내장 커밋 표기는 별도로 확인하지 못했다.
- Host `SM-N971N`, Client `SM-S901N`. 두 경기 모두 전투 모드 4 `CommittedRouteCombat`, 이동 모드 1 `ReducerAuthoritative`, 전투 스키마 14.
- [가린 실기 로그 발췌](muse-role-flip-evidence-redacted.zip). ZIP에는 Host 31개·Client 28개 선택 행과 원본 스냅샷 해시가 들어 있다. 원문에서 공유 가능한 필드만 추출했다. 아래 행 번호는 각 기기의 원본 `RuntimeLog.txt` 기준이다.

## 1경기 · 인간 대 인간

- **PASS · 종료 판정** — Host 항복 후 Host 패배와 Client 승리가 일치했다.
- **PASS · 시각 후퇴 및 표현 집계** — Client가 경기 중 시각 후퇴 8회를 관측했다. 종료 시 `expired=0`, `clockExpired=0`, `failures=0`, `duplicates=0`이었다. 양쪽 피격 표현 집계는 539건으로 일치했고 Client의 전체 전투 진단 `dropped=0`이었다. Client 48768·49359·49487행, Host 12355행.
- **PASS · LittleKnight 두 타격 실행** — 첫 공격 회차에서 서버가 타격 번호 0·1을 예약하고 각각 실행했다. 예약 시각은 299.369초와 300.269초로 0.900초 간격이다. Host 5083–5168행.
- **PASS · Tank 발사와 착탄 구분** — Client 로그에서 동일한 공격 인스턴스 7, 회차 1, 타격 0의 발사와 착탄을 확인했다. 수신 로그 시각의 차이는 0.640초다. Client 44627·44771행. 경기 전체 투사체 전송은 Host 발사·착탄 각 10건, Client 전달 각 10건으로 집계됐다. Host 11711행, Client 48872행.

## 2경기 · 초월계 대 인간

- **PASS · 종료 판정** — Host 항복 후 Host 패배와 Client 승리가 일치했다.
- **PASS · RhinoBreaker 단타 실행** — 서버가 공격 인스턴스 10, 회차 1, 타격 0을 예약하고 실행했다. Host 18253·18300행.
- **PASS · 피격 표현 집계** — 양쪽 표현 집계는 57건으로 일치했고 `failures=0`, `duplicates=0`이었다. Client의 전체 전투 진단 `dropped=0`이었다. Host 20334행, Client 74953·75081행.
- **FAIL · Host 이동 권위 진단** — 경기 종료 후 `[UAS-MOVE-AUTH] END verdict=FAIL`이 기록됐다. 확인한 종료 집계의 `gateFailures=0`, `spatialPreflightFailures=0`, `spatialCommitFailures=0`이었으며 FAIL 원인은 미확정이다. Host 20197·20231·20282행.

## 미검증

- LittleKnight 0.25·1.15초, Tank 발사 0.1667초, RhinoBreaker 1.05초의 공격 시작 기준 검증. 공격 시작과 실행을 동일 시간 기준으로 맞춘 증거가 부족하다.
- 대표 유닛의 타격별 HP 전후값과 양쪽 화면 표시 횟수. 타격 단위 HP와 화면을 동시에 기록하지 못했다.
- 2경기의 시각 도약 조건에서 만료 회귀. 경기 중 시각 도약 표본을 관측하지 못했다.
- 미지원 스키마 피어의 경기 시작 전 거부. 별도 피어 빌드를 준비해 접속하지 않았다.
