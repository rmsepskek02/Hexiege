# Muse 병합본 Android 스모크 테스트

2026-12-30 KST에 지정 병합본을 Android 실기 두 대에서 검증했다. 등록된 앱 ID로 서명한 APK를 두 기기에 설치한 뒤 로그인, 비공개 커스텀 경기 한 판, 교전·피격, 결과 화면과 종료 진단까지 확인했다. **최종 판정 PASS**.

[민감 정보를 가린 실기 로그](muse-532b3785-smoke-evidence-redacted.zip). 행 번호는 각 기기의 원본 `RuntimeLog.txt` 기준이다. 첨부에 Host의 `terminal-summary-*` 및 `END` 전체 행이 들어 있다.

```text
[빌드와 설치]
- 소스: origin/work의 532b3785f65c4cdf7cd2012fef1aa651b42afc27.
- Unity 6000.3.5f2 / Android ARM64 IL2CPP Development / versionCode 2005.
- 등록 앱 ID com.gorocompany.hexiege, 등록된 업로드 키로 서명.
- 동일 APK SHA-256:
  7C9B6CBFFE1D20AA1746F16A697AB99C55E584FDD6C73D69C45EEBEFDFBB9D9D
- 두 기기로 전송한 APK의 SHA-256 일치. 양쪽에서 pm install -r --user 0 성공,
  기존 앱 데이터 보존.
- muse-532b3785-original-id-build.log 966행 씬 모드 적용, 12137행 빌드 성공,
  12199행 Unity 종료 코드 0.

[한 경기 실기 결과]
PASS  Host SM-N971N(Android 12), Client SM-S901N(Android 16).
      양쪽 Play 게임즈 로그인 성공과 로비 화면을 확인했다.
      Host 133행, Client 84행 [PGS-LOGIN] Success.
PASS  양쪽 전투 모드 4 CommittedRouteCombat, 이동 모드 1 ReducerAuthoritative,
      전투 스키마 14로 동일 경기장에 진입했다.
      Host 3406·3572행, Client 1607·1641행.
PASS  인간 대 인간 비공개 경기 한 판에서 양쪽 LittleKnight를 2기씩 생산해
      교전과 피격을 확인했다. Host 첫 타격 실행 4997행, Client 피해 적용 및 HP
      갱신 10287행.
PASS  약 07:50 KST에 Host 포기로 종료했다. Host 패배, Client 승리 화면이
      일치했고 확인 후 두 기기 모두 로비로 돌아갔다.
PASS  Client 표현 expired=0, failures=0, duplicates=0, dropped=0.
      12542행 만료 0, clockAnomalies=1, clockExpired=0.
      13469행 ready=27, failures=0, duplicates=0, pending=0.
      13501행 presentationEmits=27, failures=0, duplicateAttempts=0.
      13597행 dropped=0.
PASS  Host 이동 진단에 실제 위반 없음. Host terminal-summary-*는
      7042·7059·7076·7093·7110행, END는 7127행.
      verdict=INSUFFICIENT, violations=none, missing=align.
      observed=frames:1828|align:0|move:1820|noIntent:8|coverageEntries:6|
      unitsRetired:4|postGameHandoffSuppressed:0
      정렬 표본 부족은 이번 합격 기준에서 실패로 집계하지 않는다.
      Client 이동 END 13382행은 EVIDENCE, violations=none.

[초기 설정 차단과 복구]
- 별도 디버그 패키지 com.gorocompany.hexiege.muserole의 동일 APK를 두 기기에
  설치했다. 스트리밍 설치는 상세 오류 없이 실패했고, 파일 전송 후 패키지
  관리자로 설치하자 양쪽 모두 성공했다.
- 별도 패키지의 APK SHA-256
  11A7F957FC4B85B0E64F41E01A120A0AC61E84D8892E3D84C95A85B326A79595
- muse-532b3785-build.log 1441행 Root Pose Cross Audit 자체 검증 PASS,
  2314행 씬 이동 모드 1·전투 모드 4 적용, 13560행 빌드 성공,
  13622행 Unity 종료 코드 0.
- 별도 패키지 첫 차단은 Play 게임즈 로그인. Host 133행, Client 84행 원문
  “GPGS 인증 실패 | Event=GooglePlayGamesAuthFailed, Stage=SignIn,
  Mode=Silent, Status=Canceled”.
- 대화형 재시도는 Host 295행 시간 초과, 309행 ServerUnavailable, 420행
  Interactive Canceled. Client는 각각 246·260·371행. Host Android logcat
  SignInPerformer는 statusCode=DEVELOPER_ERROR를 반환했다.
  정확히 어떤 인증 설정이 거부 원인인지는 확인하지 못했다.
- 등록 앱 ID와 호환 서명의 APK로 바꾼 뒤 양쪽 로그인과 경기 시험을 완료했다.

[범위]
- 병합본 두 실기기 한 경기. 대표 타격 정밀 계측과 미지원 피어 접속 차단은
  이번 시험에서 실행하지 않았다.
```
