# Muse 테스트 결과 보고 — 클로드 전달용 (2026-12-21, 밸런싱 제외)

> 클로드에게: 이 문서는 [04_57 테스트 지시문](../04_57_muse-editor-test-instructions/TestInstructions.md)에 대한 Muse 실행 결과다.
> 사용자 지시(2026-12-21)로 main에 병합해 전달한다. 밸런싱은 클로드가 새로 설계해 새 브랜치로 제공할 예정이라 제외했다.
> 아래 「발견한 문제」의 우선순위 1·2는 2026-12-22 AAB 업로드 전 확인이 필요하고, 3~7은 후속 작업 판단 재료다.
> GUI/실기기 항목은 Muse(SSH 무화면)가 관측할 수 없어 미실행으로 남겼다 — PASS로 간주하지 말 것.

- 실행 기준: main `3553f44a` (지시문 커밋). 보고 시점 main은 `9e242c0a`까지 진행됨(문서 동기화 커밋, 코드 무변경).
- 실행 환경: goro PC, 임시 워크트리 `D:\Projects\Hexiege\Hexiege-qa-1221`(detached HEAD, 임포트 완료 상태로 남겨둠), Unity 6000.3.5f2 배치 모드.

## 결론

- **PRE-1 배치 컴파일 PASS** (2026-12-21 15:14~15:56 KST, goro 재부팅 후 재실행): 종료 코드 0, `error CS` 0건, Missing Script 0건. 로그 `D:\Projects\Hexiege\qa-pre1.log`. 패키지 resolve 약 11분, 전체 임포트 포함 약 40분 소요(SpaceJunkCleaner 빌드와 경합 중이었으나 완료).
- **JDG-0 판정 하네스 PASS**: 종료 코드 0, **14개 시나리오 전부 PASS, FAIL 0**. 결과 `Hexiege-qa-1221\Logs\judgment-harness-results.txt`, 로그 `D:\Projects\Hexiege\qa-jdg0.log`.
  - 포기 전파(Host/Client), 성 파괴·두 번째 성 무시, 타이머 동기화
  - 정확히 70% 승리, 69% 서든데스 진입 후 70% 승리, 서든데스 중 성 파괴
  - 12분 강제 판정: 전부 동률 무승부, 타일→성HP→골드→킬 순서 판정
  - 프로토콜 버전 불일치 거절, 동일 버전 연결
- **정적 확인 PASS**: MPPM-1(패키지 버전 일치), VER-1(test 오브젝트 없음), 판정 상수(15/13/3/5초)·10분 70%/서든데스/12분/무승부·전적 멱등·프로토콜 v2 이중 체크·로그인 3경로·새 업로드 키 지문 포함, SD/FOLLOW/ART 로그 문자열 존재.
- **GUI 항목 전부 관측 불가** (SSH 무화면): MPPM-2·3, JDG-1~5, SD-1~9 화면·소리, LEAVE, REC, END, VER-2~6 실행, LOGIN 실행, ART 화면. PC 인터넷 끄기는 SSH가 끊겨 하지 않았다.
- **로직 단위 테스트 98개 재실행 불가**: 레포에 NUnit 테스트가 없다. 2026-12-17 일회성 테스트로 커밋되지 않았다. 하네스는 지시문 10개 vs 실제 14개 시나리오로, 실제 쪽이 더 많다.

## 발견한 문제 (우선순위순)

1. **ProjectSettings 서명 키가 구 keystore를 가리킴** (`{inproject}: hexiege-release.keystore`, alias hexiege). 재빌드 전 새 키(`D:\Projects\Hexiege\keys\hexiege-upload.keystore`, alias `hexiege-upload`)로 재지정 필수. 단, 2026-12-21 09:22 빌드된 `upload.aab`(143,598,314 bytes)는 새 키 서명 확인됨 — 출처 HEAD 확인 후 12-22 그대로 업로드 가능.
2. **버전코드 1** — 규칙상 프로토콜 2 첫 출시 = 2001. 업로드 전 확인 필요.
3. **앱 내 계정 삭제 기능 없음** (미인증 가입 취소만 구현). Play 정책 대응 필요.
4. **전적 중복 기록 조건부 가능**: 대기열 2건 이상 반영 후 로컬 저장 전 강제 종료 시 중복 기록될 수 있다.
5. **선언 불일치**: firebase-analytics 라이브러리 포함·Unity Analytics 켜짐·Crashlytics 없음 vs 데이터 안전 선언/개인정보처리방침 기재가 어긋난다. AD_ID 병합 매니페스트 확인 필요.
6. 구 keystore가 공개 저장소에 추적 중이고 `.gitignore`에 keystore 규칙이 없으며, 빌드 산출물 718파일이 추적 중이다. 사용자는 출시 전 정리하기로 결정한 상태(2026-12-15).
7. 기타: 12분 강제 판정 그리드 읽기 실패 무시, 구간 종료 후 도착한 확인 실패 폐기, GPGS 콜백 타임아웃 없음, desktop-nq8ir46의 google-services 사본이 낡음(새 키 지문 없음).

## 항목별 결과

| ID | 결과 | 근거 |
|---|---|---|
| PRE-1 | PASS (재실행) | 배치 종료 코드 0, error CS 0건, Missing Script 0건 |
| JDG-0 | PASS (재실행) | 14/14 PASS, FAIL 0 — 포기 전파, 성 파괴, 타이머 동기화, 70%/69% 서든데스, 서든데스 성 파괴, 12분 무승부·타일·성HP·골드·킬 판정, 프로토콜 버전 거절/연결 |
| MPPM-1 | PASS (정적) | MPPM 2.0.2, NGO 2.9.2, multiplayer 2.0.0, auth 3.6.0, core 1.16.0. packages-lock은 로컬 수정 상태 |
| VER-1 | PASS (정적) | Login.unity test 0건, Missing Script 흔적 0건 |
| VER-2~6, LOGIN-1~4 | 관측 불가 (실행) | 로그 문자열·값은 코드에서 확인 |
| MPPM-2·3, JDG-1~5, SD-1~9, ART-1~3 | 관측 불가 | GUI/소리 필요. 로그 문자열은 확인, SD-9 옛 코드는 호출 끊긴 채 잔존 |
| LEAVE-0~5, REC-1~3, END-1~3 | 관측 불가 | MPPM GUI 필요 |
| FOLLOW-1~3 | 관측 불가 (실행) | arcHeight 0.90은 unitType 26 단 1건 확인 |

## 빌드/배포 준비 상태

- goro `Hexiege-main` = main, `settingsTemplate.gradle` 존재, Library 임포트 완료, D 드라이브 여유 73.6GB (2026-12-21 확인 시점).
- 오늘 AAB 새 키 서명 일치. 재빌드 시 키스토어 재지정 + 비밀번호 사용자 입력 필요.
- 임시 워크트리 `Hexiege-qa-1221`은 남겨뒀다(재사용 가능). 배치 실행이 그 워크트리에 Unity 자동 생성 파일 수정(packages-lock, ProjectSettings 일부, .meta 다수)을 만들었으나 본 프로젝트 영향 없고 커밋하지 않았다.
- Hexiege-main의 기존 로컬 수정(9파일)과 untracked .meta 등은 이 보고 커밋에 포함하지 않고 그대로 보존했다.

## 실기기 불가 항목 (명시)

이탈 실기기 시나리오(와이파이/백그라운드/간헐 연결), 수치 확정(15/13/3/5초), 전적 실제 Cloud Save 반영, Google 로그인 실기기, 버전 불일치 팝업, Play 업데이트, SafeArea 등 — 지시문 5절 목록 그대로 유지. 사용자 실기기 테스트 또는 클로드 후속 판단이 필요하다.
