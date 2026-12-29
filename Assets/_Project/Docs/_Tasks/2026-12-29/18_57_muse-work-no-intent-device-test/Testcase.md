# Muse 모드 4 NoIntent 판정 실기 재검증

직전 `f7470292` 실기에서는 초기 이동만 진행한 경기에서 `align=0`, `move=442`, `noIntent=0`을 기록하고 Host 종료 판정이 `FAIL`이었다. 후속 `a88a7866` 빌드에서는 NoIntent 표본이 없는 초기 이동 경기와 표본이 생긴 교전 경기를 각각 실행해 Host 종료 판정을 확인했다.

## 검증 환경

- `work`의 테스트 소스 `a88a78668f0a7b29e9dc41fccb85e6e5e4b4d19a`.
- Unity `6000.3.5f2`, Android ARM64 IL2CPP Development, `versionCode 2005`, 전용 패키지 `com.gorocompany.hexiege.muserole`.
- 양쪽 기기에 동일한 APK `hexiege-work-a88a7866-mode4-isolated.apk` 설치. SHA-256 `5B173F03B295EF113156D2C35FB89CDDA1DB212BF2A2168C3744923A45E74D10`.
- Host `SM-N971N`, Client `SM-S901N`. 두 경기 모두 전투 모드 4 `CommittedRouteCombat`, 이동 모드 1 `ReducerAuthoritative`, 전투 스키마 14.
- [민감 정보를 가린 Host·Client 이동 로그](muse-a88a7866-movement-evidence-redacted.zip). 아래 행 번호는 각 기기의 원본 `RuntimeLog.txt` 기준이다.

## 실기 결과

| 경기 | Host 표본 | Host 종료 판정 | 로그 근거 |
| --- | --- | --- | --- |
| 1 · 초기 이동만 관측 | `frames=214`, `align=0`, `move=214`, `noIntent=0` | **PASS** · `alignCoverage=not-observed`, `noIntentCoverage=not-observed`, `verdict=EVIDENCE` | Host 4981·5066행, Client 6359·6444행 |
| 2 · 양쪽 LittleKnight 교전 뒤 종료 | `frames=987`, `align=0`, `move=983`, `noIntent=4` | **PASS** · `alignCoverage=not-observed`, `noIntentCoverage=observed`, `verdict=EVIDENCE` | Host 11130·11215행, Client 15896·15981행 |

Host의 `gateFailures`, `stationaryWalkViolations`, `adapterFailures`, `droppedLogs`는 두 경기 모두 0이었다. Client는 두 경기 모두 `alignCoverage=not-applicable`, `noIntentCoverage=not-applicable`, `verdict=EVIDENCE`를 기록했다.

## Unity 자체 검증과 범위

- `muse-a88a7866-build.log` 548행에서 Root Pose Cross Audit 자체 검증 `PASS`를 확인했다. Host 로그에 NoIntent 표본이 없고 런타임 종료가 `EVIDENCE`인 fixture는 교차 감사에서 `INCONCLUSIVE`와 `missing-movement-no-intent-coverage`로 판정됐다.
- 동일 빌드 로그 809행에 이동 모드 1·전투 모드 4 씬 설정, 11891행에 `result=Succeeded errors=0`, 11952행에 Unity 종료 코드 0이 기록됐다.
- 이번 실기 검증은 두 조건의 NoIntent 종료 판정을 다룬다. 실기 교차 감사와 새 빌드의 공격 타이밍·표현 및 미지원 스키마 피어 차단은 이번 검증에서 실행하지 않았다.
