# Testcase — 로그인을 「Play 게임즈 하나」로 바꾸기

## 무엇을 왜 시험하나 (쉬운 설명)

로그인 방법을 Play 게임즈 하나로 바꿨다. 앱을 켜면 저절로 로그인되고, 인터넷이 없어도 한 번 로그인했던 폰이면 AI 대전은 할 수 있다. 로그인에 실패하면 이유와 다시 시도하는 버튼이 나온다.

가장 중요하게 볼 것은 **계정이 섞이지 않는가**다. 다른 계정의 닉네임이나 전적이 보이거나, 지우려던 것과 다른 계정이 지워지면 안 된다.

**현재 상태:** 코드 구현 완료(프로필에 Play 게임즈 이름을 보여주는 변경 포함). Unity 컴파일 오류는 없고, 폰 한 대와 에디터로 시험했다. 16개 항목 중 PASS 14개, 일부 PASS 2개이며 미실시와 FAIL은 없다. 따로 세는 삭제 뒤 확인 두 항목은 SINGLE-16이 PASS, SINGLE-17이 일부 PASS다. 역시 따로 세는 발견 버그 수정 확인 열 항목(SINGLE-18~24, MULTI-2~4)은 코드 `6139c000`에서 모두 PASS다(PASS 10개, 미실시와 FAIL 없음). *(종전 「PASS 9개, 미실시 1개(SINGLE-24)」 — 2026-12-24에 SINGLE-24를 시험했다.)* **남은 것은 일부 PASS인 SINGLE-13, SINGLE-15, SINGLE-17뿐이며, 그래서 전체 완료는 아니다.** 바꾼 내용은 [Plan.md](Plan.md)에 있다.

**시험 환경:** 모두 2026-12-23 KST이고 SINGLE-24만 2026-12-24 KST다. 폰은 Galaxy Note10(SM-N971N) 한 대다.

- **옛 빌드:** 코드 `f5cfbdb`, Development Build, versionCode 2001, versionName 0.1.0, adb로 설치.
- **새 빌드:** 코드 `44567d2`(옛 로그인·Firebase 삭제 뒤, Google Play Games 플러그인 2.2.1), Development Build, `hexiege-login-test-2001-dev-gpgs221.apk`. 15:17에 빌드가 끝났고, 16:01에 기존 앱 위에 덮어 설치했다.
- **에디터:** Unity 6000.3.5f2, 새 빌드와 같은 코드 `44567d2`.
- **새 빌드에서 쓴 폰 계정:** 계정 A는 `PlayerId=cd82159821636fc1`, 계정 B는 `PlayerId=d5b51ed02d24ba60`이다. 계정 이름과 닉네임은 이 문서에 적지 않는다. 로그아웃과 계정 전환은 사용자 허락을 받아 작업 세션이 폰의 Play 게임즈 「게임 계정 변경」 화면에서 Hexiege 줄만 바꿔서 했다. 계정 A는 2026-12-24에 게임 안에서 삭제했고(SINGLE-24), 지금 폰은 같은 구글 계정으로 새로 만든 계정 `PlayerId=3379987a525e9418`로 로그인돼 있다.
- **버그 수정 빌드:** 코드 `6139c000`, 서명된 Development Build, versionCode 2001. 19:27에 컴파일 오류 0건을 확인했고 19:57에 빌드가 끝났다. 19:58에 Note10에 덮어 설치했다(앱 데이터 유지). 파일 크기는 263,559,345바이트로 직전보다 약 96MB 크지만, 늘어난 것은 APK 안의 빈 채움이고 내용은 약 27KB 늘었다.

**시험 뒤 바뀐 것:** 옛 로그인 화면과 Firebase 코드를 지웠다. 아래 결과 가운데 「새 빌드」나 「에디터」라고 적은 것만 지운 뒤 코드 `44567d2`의 결과이고, 나머지는 지우기 전 코드 `f5cfbdb`의 결과다. 그 뒤 시험에서 찾은 버그 다섯 가지를 고쳤고, 그 결과(코드 `6139c000`)는 [발견 버그 수정 확인](#발견-버그-수정-확인)에 있다. 지운 뒤 다시 본 것과 남은 것은 [삭제 뒤 새 빌드에서 확인할 것](#삭제-뒤-새-빌드에서-확인할-것)에 있다.

---

## 시작 전 확인

- [x] **Unity에서 컴파일 오류가 없는가.** 특히 UGS Authentication 3.6.0의 다음 네 가지는 패키지 원본을 보지 못하고 썼으므로 이름과 모양이 맞는지 확인한다: `SessionTokenExists`, `SignInWithGooglePlayGamesAsync`, `GetPlayerInfoAsync`, `GetGooglePlayGamesId`
  - 확인: 에디터와 Android release/development 플레이어 스크립트 모두 컴파일 오류 0건. 네 가지 모두 패키지에 있다.
- [x] **개발 빌드(Development Build)로 만들었는가.** 아래에서 볼 진단 로그는 에디터와 개발 빌드에만 남는다. 정식 빌드로 시험하면 로그로 판정할 수 없다.
- [ ] **Unity 대시보드의 Google Play Games 제공자에 등록한 클라이언트 ID가 저장소의 새 값과 같은가.** 다르면 로그인이 실패할 수 있다. 대시보드 값을 직접 대조하지 않아 체크하지 않았다. 다만 폰에서 실제 로그인은 성공했다.
  - 새 값: `896888428641-gpq0tce72f76cvqmpj0tbr73fj4s3596.apps.googleusercontent.com`
- [x] **계정 삭제 시험(SINGLE-7)에 쓸 시험용 Play 게임즈 계정이 있는가.** 삭제는 되돌릴 수 없다. → 새 앱에서 만든 시험용 계정으로 했다.
- [x] **옛 앱이 깔린 폰이 있으면 SINGLE-5를 가장 먼저 한다.** 앱을 지우거나 새 앱을 깔고 나면 다시 하기 어렵다. → SINGLE-5를 가장 먼저 했다.

## 로그 보는 법

- 검색어는 `[PGS-LOGIN]`이다. 그 뒤에 이벤트 이름이 나오고, 값은 `이름=값`으로 적힌다.
- `PlayerId`는 원래 값이 아니라 알아볼 수 없게 바꾼 값이다. 같은 계정이면 같은 값이 나오므로 같은지 다른지만 비교한다.
- `Mode=Silent`는 앱이 알아서 한 로그인, `Mode=Interactive`는 버튼을 눌러서 한 로그인이다.
- 글자가 잘 읽히는지, 메뉴가 흐려 보이는지, 버튼 배치가 어색하지 않은지는 로그로 알 수 없으므로 눈으로 본다.

**모든 폰 시험에 공통:** 폰 로그에 `UgsSessionMissingAnonymousFallback`이 한 줄이라도 있으면 `FAIL`이다. 폰에서 익명 계정이 만들어졌다는 뜻이다. → 옛 빌드 `f5cfbdb`의 폰 로그에서는 0건이다. 새 빌드 `44567d2`의 폰 로그(16:01 설치 뒤부터 17:03까지 실행 13번, 로그 13개)에서도 모두 0건이고, 같은 날 시험 구간의 에디터 로그도 0건이다.

**이제 나오지 않는 로그:** 「Android 가 아니라 GooglePlayGames 활성화를 건너뛴다」는 코드 `f5cfbdb` 빌드까지 폰에서도 나왔지만 로그인 실패와 관계없었다. 이 로그를 남기던 코드를 지웠으므로 삭제 뒤 새 빌드에서는 나오지 않는다. 나오면 옛 빌드가 설치된 것이다. → 새 빌드 `44567d2`의 폰 로그(16:01~16:59, 로그 10개)에서는 0건이다.

## 한눈에 보기

| TC | 시험 내용 | 결과 |
|---|---|---|
| SINGLE-1 | 새 설치 로그인 | PASS |
| SINGLE-2 | 재실행 | PASS |
| SINGLE-3 | 비행기 모드와 복구 | PASS |
| SINGLE-4 | 새 설치 오프라인 | PASS |
| SINGLE-5 | 옛 앱 위에 덮어 설치 | PASS |
| SINGLE-6 | 계정 바꾸기 | PASS |
| SINGLE-7 | 계정 삭제와 새로 시작 | PASS |
| SINGLE-8 | 로그인 창 닫기 | PASS |
| SINGLE-9 | 다시 시도 | PASS |
| SINGLE-10 | 로비에서 로그인 | PASS |
| SINGLE-11 | 잠긴 메뉴 각각의 안내 | PASS |
| SINGLE-12 | 제한된 로비에서 AI 대전 끝까지 하고 돌아오기 | PASS |
| SINGLE-13 | 닉네임 없는 계정으로 로비에서 로그인 | 일부 PASS(빈 닉네임 프로필 미확인) |
| SINGLE-14 | 에디터에서 계정 삭제가 막히는가 | PASS |
| SINGLE-15 | 프로필의 계정 이름 | 일부 PASS(긴 이름, 특수 글자 남음) |
| MULTI-1 | 에디터 실행 뒤 폰과 한 판 | PASS |

SINGLE-16(PASS)과 SINGLE-17(일부 PASS)은 이 표에 넣지 않고 [삭제 뒤 새 빌드에서 확인할 것](#삭제-뒤-새-빌드에서-확인할-것)에 따로 적는다. 성능(PERF-) 항목은 없다.

---

## 테스트 케이스

### SINGLE-1: 새 설치 로그인

**전제:** 앱이 깔려 있지 않다. 인터넷이 된다. 폰의 Play 게임즈에 로그인돼 있고, 이 계정으로 새 앱을 쓴 적이 없다.

**동작:**
1. 앱을 설치하고 켠다.
2. 화면을 눌러 시작한다.
3. 닉네임을 정한다.

**기댓값:**
- 로그인 버튼을 누르지 않아도 로그인되고 "Tap to Start"가 나온다.
- 닉네임 화면이 나오고, 정하면 로비로 간다.
- 로비의 모든 메뉴가 밝다.
- 프로필 탭에 정한 닉네임이 보이고, 계정 이름 칸에는 폰에 로그인된 Play 게임즈 이름이 보인다. 이름 대신 "Play 게임즈 계정"이 나오면 이름을 받지 못한 것이므로 결과에 적는다.
- 로그아웃·연동 버튼은 없고 계정 삭제 버튼은 있으며, 빈자리가 어색하지 않다.

**볼 로그:**
1. `SessionCleared` — `HadToken=False`
2. `SignIn` — `Mode=Silent, Result=Success, FirstLogin=True`
3. `NextStep` — `Step=NicknameSetup, From=AutoLogin`

`FirstLogin=False`가 나오면 폰의 백업 기능이 예전 앱 데이터를 되살린 것일 수 있다. 앱 데이터를 지우고 다시 한다.

**결과:** PASS (새 빌드 `44567d2`)

- 앱을 삭제하고 같은 APK를 16:56:24에 새로 설치한 뒤 계정 B로 했다.
- 16:56:30 `HadToken=False` → `Silent`, `Success`, `FirstLogin=True`, `PlayerId=d5b51ed02d24ba60` → `Step=NicknameSetup, From=AutoLogin`. 버튼을 누르지 않아도 로그인됐다.
- 계정 B의 닉네임을 정하니 로비로 갔고 메뉴가 모두 밝았다.
- 프로필: 닉네임은 방금 정한 것, 계정 이름은 계정 B의 Play 게임즈 이름, 전적은 0이다. 로그아웃·연동 버튼은 없고 계정 삭제 버튼은 있으며, 빈자리가 어색하지 않다.
- **조건이 다른 점:** 계정 B는 같은 날 재설치 직전에 새 앱으로 로그인한 적이 있다. 닉네임은 정하지 않았다.

---

### SINGLE-2: 재실행

**전제:** SINGLE-1을 마쳤다. 인터넷이 된다.

**동작:**
1. 앱을 완전히 끈다.
2. 다시 켜고 화면을 눌러 시작한다.

**기댓값:**
- 닉네임 화면 없이 로비로 간다.
- 닉네임과 전적이 그대로다.

**볼 로그:**
1. `SessionCleared` — `HadToken=True`
2. `SignIn` — `Mode=Silent, Result=Success, FirstLogin=False`. `PlayerId`가 SINGLE-1과 **같다**
3. `NextStep` — `Step=Lobby, From=AutoLogin`

**결과:** PASS

- 10:22 로그: `HadToken=True` → `Silent`, `Success`, `FirstLogin=False` → `Step=Lobby`. `PlayerId=ec621e523fb9ab7f`로 SINGLE-5와 같다.
- SINGLE-5에서 정한 닉네임이 그대로다.
- 이때는 SINGLE-1을 하기 전이라 SINGLE-5 뒤에 했고, `PlayerId`도 SINGLE-5와 비교했다.

---

### SINGLE-3: 비행기 모드와 복구

**전제:** 한 번 로그인한 폰이고 닉네임이 있다. 앱을 완전히 껐다.

**동작:**
1. 비행기 모드를 켜고 와이파이도 끈다.
2. 앱을 켜고 화면을 눌러 시작한다.
3. 흐린 메뉴 하나를 눌러 안내를 확인하고 닫는다.
4. 로비에 있는 채로 비행기 모드를 끄고 인터넷에 연결한다.
5. 아무것도 누르지 않고 1분쯤 기다린다.
6. 프로필 탭을 연다.

**기댓값:**
- 인터넷이 없어도 로비로 들어간다.
- 흐린 메뉴를 누르면 "인터넷에 연결되면 할 수 있어요"가 나온다.
- 연결하면 메뉴가 저절로 밝아진다. 이때 로그인 창은 뜨지 않는다.
- 프로필에 원래 닉네임과 전적이 보인다.
- 안내 창을 띄워 둔 채로 연결됐다면 창은 저절로 닫히지 않는다. 이것이 정상이다.

**볼 로그:**
1. `SignIn` — `Mode=Silent, Result=Offline`
2. `OfflineLobby` — `Entered=True, From=AutoLogin`
3. `NextStep` — `Step=RestrictedLobby, From=AutoLogin`
4. `LockedMenu` — `Reason=Offline`
5. 연결한 뒤 `SignIn` — `Mode=Silent, Result=Success`. `PlayerId`가 SINGLE-2와 **같다**
6. `Reconnected` — `Retry=0`. 서버 연결에 실패해 다시 시도했다면 1 이상이 나온다

**결과:** PASS

- `Offline` → `OfflineLobby Entered=True` → `RestrictedLobby`, `LockedMenu Reason=Offline`.
- 연결한 뒤 `Silent`, `Success`로 로그인됐고 `PlayerId`가 같다. `Reconnected Retry=0`.
- 메뉴가 저절로 밝아졌고 로그인 창은 뜨지 않았다. 닉네임과 전적도 그대로다.

---

### SINGLE-4: 새 설치 오프라인

**전제:** 앱이 깔려 있지 않다.

**동작:**
1. 앱을 설치한다. 아직 켜지 않는다.
2. 비행기 모드를 켜고 와이파이도 끈다.
3. 앱을 켠다.
4. 「로그인 다시 시도」를 누른다.

**기댓값:**
- "Tap to Start" 없이 바로 안내 화면이 나온다.
- "처음 로그인할 때는 인터넷이 필요해요. 연결한 뒤 다시 시도해 주세요."가 잘리거나 버튼과 겹치지 않고 읽힌다.
- 버튼은 「로그인 다시 시도」 하나뿐이다. 「AI 대전 하기」는 보이지 않는다.
- 다시 시도해도 같은 안내가 남는다.

**볼 로그:**
1. `SignIn` — `Mode=Silent, Result=Offline, FirstLogin=True`
2. `FailScreen` — `AiButton=False`
3. 버튼을 누른 뒤 `SignIn` — `Mode=Interactive, Result=Offline`, 이어서 `FailScreen` — `AiButton=False`

**결과:** PASS

**새 빌드 `44567d2`, 실제 새 설치(전제와 같은 조건):** PASS

- 앱을 삭제하고 새로 설치한 뒤, 비행기 모드를 켜고 와이파이를 끈 채로 켰다.
- 처음 켤 때 앱 화면보다 먼저 Google 로그인 창(「프로필 없음」)이 떠서 취소했다. Play 게임즈에서 Hexiege를 로그아웃해 둔 상태여서일 수 있으나 원인은 확인하지 않았다.
- 취소한 뒤: 17:01:03 `Silent`, `Offline`, `FirstLogin=True` → `FailScreen AiButton=False`.
- 다시 눌렀을 때: 17:01:16 `Interactive`, `Offline` → `FailScreen AiButton=False`.
- 안내 문구는 잘리거나 겹치지 않고, 버튼은 하나다.
- 이 실행에는 `SessionCleared` 줄이 없었다.

**옛 빌드 `f5cfbdb`:** PASS(조건 다름)

- **조건이 다른 점:** 앱을 새로 설치하지 않고 `pm clear`로 앱 데이터를 지워 처음 상태를 만들었다.
- **주의:** 이 삭제는 "앱 데이터를 지우지 않는다"는 조건을 어긴 것이다. 폰 안의 앱 설정과 옛 Firebase 로그인 정보는 백업되지 않아 되돌릴 수 없다.
- 앱을 켰을 때: `Silent`, `Offline`, `FirstLogin=True` → `FailScreen AiButton=False`.
- 다시 눌렀을 때: `Interactive`, `Offline` → `FailScreen AiButton=False`.
- 버튼은 「로그인 다시 시도」 하나다. 안내는 두 줄이고 "연/결한"에서 줄이 바뀌지만, 잘리거나 겹치지 않는다.
- 연결한 뒤 다시 시도하니 `Interactive`, `Success`로 기존 계정(`ec621e523fb9ab7f`)의 로비에 들어갔다.

---

### SINGLE-5: 옛 앱 위에 덮어 설치

**전제:** 이번 변경 전 앱이 깔려 있고, 게스트나 Google 계정으로 로그인해 닉네임이 있다. 새 앱은 옛 앱과 같은 서명으로 만들었다.

**동작:**
1. 옛 앱의 닉네임과 전적을 적어 둔다.
2. 앱을 지우지 않고 새 앱을 덮어 설치한다.
3. 앱을 켜고 화면을 눌러 시작한다.
4. 닉네임 화면이 나오면 새 닉네임을 정하고 프로필 탭을 연다.

**기댓값:**
- 옛 닉네임과 전적이 보이지 않는다. 기존 기록은 옮기지 않기로 했다.
- 이 Play 게임즈 계정으로 새 앱을 쓴 적이 없으면 닉네임 화면이 나온다.

**볼 로그:**
1. `SessionCleared` — `HadToken=True`
2. `SignIn` — `Mode=Silent, Result=Success, FirstLogin=True`
3. `NextStep` — `Step=NicknameSetup, From=AutoLogin`. 이미 새 앱에서 닉네임을 정한 계정이면 `Step=Lobby`

**결과:** PASS

- 옛 앱은 versionCode 1, 옛 닉네임이 있고 전적은 0이었다. 덮어 설치에 성공했다.
- `HadToken=True` → `Silent`, `Success`, `FirstLogin=True` → `Step=NicknameSetup`.
- 새로 정한 닉네임이 보이고 옛 닉네임은 보이지 않는다. 새 닉네임은 SINGLE-13의 1~3번을 한 뒤에 정했다.
- 옛 전적이 0이라, 기록이 섞이지 않는지는 닉네임으로만 판단했다.

---

### SINGLE-6: 계정 바꾸기

**전제:** 계정 A로 로그인했고 닉네임이 있다. 폰에 다른 Play 게임즈 계정 B가 있다.

**동작:**
1. 계정 A의 닉네임과 전적을 적어 두고 앱을 완전히 끈다.
2. 폰의 Play 게임즈에서 이 게임에 쓰는 계정을 B로 바꾼다.
3. 앱을 켜고 로비까지 들어가 프로필 탭을 연다.
4. 앱을 끄고 계정을 A로 되돌린 뒤 다시 확인한다.

**기댓값:**
- B로 들어갔을 때 A의 닉네임과 전적이 보이지 않는다. 계정 이름 칸에도 A가 아니라 B의 Play 게임즈 이름이 보인다.
- A로 돌아오면 원래 닉네임과 전적이 그대로이고, 계정 이름도 A의 것이다.

**볼 로그:**
- B: `SignIn` — `Result=Success`. `PlayerId`가 A와 **다르다**
- 다시 A: `SignIn` — `Result=Success`. `PlayerId`가 처음 A와 **같다**

앱을 끄지 않고 계정만 바꾸면 반영되지 않을 수 있다.

**결과:** PASS (새 빌드 `44567d2`)

SINGLE-1에서 새로 설치한 앱으로 했고, 매번 앱을 완전히 끈 뒤 계정을 바꿨다.

| 시각 | 계정 | `SignIn` | `PlayerId` | 닉네임 | 전적 | 계정 이름 |
|---|---|---|---|---|---|---|
| 16:57:50 | A | `Success` | `cd82159821636fc1` | 계정 A의 닉네임 | 2전 1승 1패 | 계정 A의 Play 게임즈 이름 |
| 16:58:35 | B | `Success` | `d5b51ed02d24ba60` | 계정 B의 닉네임 | 0전 | 계정 B의 Play 게임즈 이름 |
| 16:59:22 | 다시 A | `Success` | 처음 A와 같음 | 처음 A와 같음 | 처음 A와 같음 | 처음 A와 같음 |

- B로 들어갔을 때 A의 기록은 보이지 않았다.

---

### SINGLE-7: 계정 삭제와 새로 시작

> **주의: 계정 삭제는 되돌릴 수 없다. 반드시 시험용 계정으로 한다.**

**전제:** 시험용 Play 게임즈 계정으로 로그인했고 닉네임이 있다. 인터넷이 된다.

**동작:**
1. 프로필 탭에서 계정 삭제를 누르고, 확인 창에서 취소한다.
2. 다시 계정 삭제를 누르고 삭제를 누른다.
3. 안내 화면이 나오면 버튼을 누르지 않고 앱을 완전히 껐다 켠다.
4. 비행기 모드로 한 번 더 껐다 켜 본 뒤, 다시 인터넷에 연결한다.
5. 「새로 시작하기」를 누른다.
6. 닉네임을 정하고 프로필 탭을 연다.

**기댓값:**
- 취소하면 아무것도 지워지지 않는다.
- 삭제하면 "계정을 삭제했어요"와 「새로 시작하기」만 보인다. 「AI 대전 하기」는 없다.
- 껐다 켜도, 인터넷이 없어도 같은 화면이 나온다. 저절로 로그인되지 않는다.
- 새로 시작하면 닉네임 화면이 나오고, 옛 닉네임과 전적은 보이지 않는다.

**볼 로그:**
1. `Delete` 세 줄 — `Stage=Precheck, Result=Ok` → `Stage=CloudSave, Result=Ok` → `Stage=UgsAccount, Result=Ok`
2. `AutoSkipped` — `Reason=AccountDeleted`. 삭제 직후와 앱을 다시 켤 때마다 나온다
3. 「새로 시작하기」를 누르기 전에는 `SignIn`이 **없다**
4. 누른 뒤 `SignIn` — `Mode=Interactive, Result=Success, FirstLogin=True`. `PlayerId`가 삭제 전과 **다르다**
5. `NextStep` — `Step=NicknameSetup, From=RetryButton`

`Delete`의 `Result`가 `NotSignedIn`, `AccountMismatch`, `NotLinked`, `Failed`면 삭제가 멈춘 것이다. `Stage=Precheck`에서 멈췄으면 아무것도 지워지지 않았다.

**결과:** PASS

- 취소: `Delete` 로그가 없고 계정이 그대로다.
- SINGLE-5의 계정 삭제: `Precheck`, `CloudSave`, `UgsAccount` 모두 `Ok` → `AutoSkipped Reason=AccountDeleted`. "계정을 삭제했어요"와 「새로 시작하기」만 보였다.
- 인터넷이 되는 상태로 처음 다시 켰을 때는 통신사 팝업에 가려 검은 화면이었고 로그도 없어 판정하지 못했다.
- 비행기 모드로 다시 켰을 때: `AutoSkipped`만 있고 `SignIn`은 없다.
- 새로 시작: `Interactive`, `Success`, `FirstLogin=True` → `Step=NicknameSetup, From=RetryButton`. `PlayerId=73cb8b2987f906e6`으로 삭제 전과 다르다. 닉네임은 새로 정한 것이고 전적은 0이다.
- 인터넷이 되는 상태의 재실행을 다시 보려고 이 계정도 앱에서 삭제했다(세 단계 모두 `Ok`). 다시 켜니 `AutoSkipped`만 있고 `SignIn`은 없다.
- 그 뒤 다시 시작한 계정은 `PlayerId=cd82159821636fc1`이다.

---

### SINGLE-8: 로그인 창 닫기

**전제:** 한 번 로그인한 폰이다. 인터넷이 된다. 폰의 Play 게임즈에서 이 게임에 자동으로 로그인되지 않는 상태다.

이 상태를 만드는 방법은 확인하지 못했다. Play 게임즈 앱의 자동 로그인 설정을 끄거나 폰에서 Play 게임즈 계정을 빼는 방법을 먼저 해 본다. 쓴 방법을 결과에 적는다.

**동작:**
1. 앱을 켠다.
2. 안내 화면에서 「로그인 다시 시도」를 누른다.
3. 로그인 창이 뜨면 로그인하지 않고 닫는다.
4. 가능하면 새로 설치한 폰에서도 1~3을 해 본다.

**기댓값:**
- "Play 게임즈로 로그인하면 시작할 수 있어요."가 나온다.
- 한 번 로그인한 폰에는 「AI 대전 하기」가 보이고, 새로 설치한 폰에는 보이지 않는다.
- 로딩 표시에서 멈추지 않고 버튼을 다시 누를 수 있다.
- 두 버튼 모두 글자가 바뀌어 있고, 익명 버튼은 보이지 않는다.

**볼 로그:**
1. 앱을 켤 때 `SignIn` — `Mode=Silent, Result=SignInRequired`, 이어서 `FailScreen`
2. 창을 닫은 뒤 `SignIn` — `Mode=Interactive, Result=SignInRequired`
3. `FailScreen` — 한 번 로그인한 폰은 `AiButton=True`, 새로 설치한 폰은 `AiButton=False`

`Result=ServerUnavailable`이 나오면 창을 닫은 것을 다른 실패로 본 것이므로 `FAIL`로 적고 로그를 남긴다.

**결과:** PASS

- 상태를 만든 방법: 사용자가 폰의 Play 게임즈에서 Hexiege만 로그아웃했다.
- 로그아웃한 뒤 처음 켤 때는 버튼을 누르지 않아도 Play Games 프로필 선택 화면이 떴다. 취소하니 `Silent`, `SignInRequired` → `FailScreen AiButton=True`.
- 「로그인 다시 시도」를 누르고 창을 취소하니 `Interactive`, `SignInRequired` → `FailScreen AiButton=True`.
- 문구와 버튼 두 개가 기대대로이고, 버튼을 다시 누를 수 있다.
- 한 번 취소한 다음 다시 켤 때는 창 없이 바로 실패 안내가 나왔다.
- 위 결과는 옛 빌드 `f5cfbdb`에서 1~3번을 한 것이다.
- 4번 PASS(새 빌드 `44567d2`): Hexiege를 로그아웃하고 앱을 삭제한 뒤 17:00에 새로 설치해서 했다. 17:02:27 `Silent`, `SignInRequired`, `FirstLogin=True` → `FailScreen AiButton=False`. 「로그인 다시 시도」를 누르고 창을 취소하니 17:02:49 `Interactive`, `SignInRequired` → `FailScreen AiButton=False`. 버튼은 「로그인 다시 시도」 하나다.

---

### SINGLE-9: 다시 시도

**전제:** SINGLE-8 직후라 로그인 실패 안내 화면이 보인다. 인터넷이 된다.

**동작:**
1. 「로그인 다시 시도」를 누르고 이번에는 로그인한다.
2. 앱을 끄고 SINGLE-8의 1번까지 다시 해서 안내 화면을 띄운다.
3. 비행기 모드를 켜고 「로그인 다시 시도」를 누른다.

**기댓값:**
- 1번: 로그인되고 로비로 바로 간다. 닉네임이 없으면 닉네임 화면으로 간다.
- 3번: 한 번 로그인한 폰이면 제한된 로비로 간다.

**볼 로그:**
- 1번: `SignIn` 한 줄 — `Mode=Interactive, Result=Success`, 이어서 `NextStep` — `Step=Lobby, From=RetryButton`(닉네임이 없으면 `Step=NicknameSetup`)
- 3번: `SignIn` — `Mode=Interactive, Result=Offline` → `OfflineLobby` — `Entered=True, From=RetryButton` → `NextStep` — `Step=RestrictedLobby, From=RetryButton`

**결과:** PASS

- 3번 PASS(옛 빌드 `f5cfbdb`): `Interactive`, `Offline` → `OfflineLobby Entered=True, From=RetryButton` → `Step=RestrictedLobby, From=RetryButton`.
- 1번 PASS(새 빌드 `44567d2`): 실패 화면에서 「로그인 다시 시도」를 누르고 로그인 창에서 계정 A로 계속했다. 16:52:54 `Interactive`, `Success`, `PlayerId=cd82159821636fc1` → `Step=Lobby, From=RetryButton`. 메뉴가 모두 밝았다.
- 참고: 옛 빌드에서 SINGLE-4 뒤 안내 화면에서 다시 시도해 로그인한 것은 성공했다. 다만 SINGLE-8 상태에서 한 것은 아니다.

---

### SINGLE-10: 로비에서 로그인

**전제:** 한 번 로그인한 폰이고 계정에 닉네임이 있다. 인터넷은 되지만 로그인 실패 안내 화면이 나온 상태다(SINGLE-8의 방법).

**동작:**
1. 「AI 대전 하기」를 눌러 로비로 간다.
2. 흐린 메뉴를 누르고 「닫기」를 누른다.
3. 다시 누르고 「로그인」을 누른 뒤 로그인 창을 닫는다.
4. 다시 누르고 「로그인」을 누른 뒤 이번에는 로그인한다.
5. 프로필·랭킹 탭과 커스텀 게임을 열어 본다.

**기댓값:**
- 흐린 메뉴를 누르면 "로그인하면 할 수 있어요"와 「로그인」·「닫기」가 나온다.
- 3번에서는 "Play 게임즈로 로그인하면 시작할 수 있어요."가 나오고 메뉴는 흐린 채로 남는다.
- 4번에서는 메뉴가 모두 밝아지고 5번이 정상으로 열린다.

**볼 로그:**
1. `NextStep` — `Step=RestrictedLobby, From=AiButton`
2. 누를 때마다 `LockedMenu` — `Reason=LoginFailed`
3. 창을 닫은 뒤 `SignIn` — `Mode=Interactive, Result=SignInRequired`
4. 로그인한 뒤 `SignIn` — `Mode=Interactive, Result=Success`

**결과:** PASS

- 1~3번: `Step=RestrictedLobby, From=AiButton`, `LockedMenu Reason=LoginFailed`. 로비에서 창을 취소하니 `Interactive`, `SignInRequired`와 "Play 게임즈로 로그인하면 시작할 수 있어요."가 나왔고 메뉴는 흐린 채였다.
- 4번: `Interactive`, `Success`, `PlayerId=cd82159821636fc1`. 메뉴가 모두 밝아졌다.
- 5번: 프로필, 랭킹, 커스텀 게임이 열렸다.
- 순서가 다른 점: 4번은 SINGLE-9의 3번으로 들어간 로비에서 인터넷을 다시 연결한 뒤 했다. 연결하니 `Silent`, `SignInRequired`가 나오고 안내가 "로그인하면 할 수 있어요"로 바뀌었다.
- 그 뒤 앱을 다시 켜니 `Silent`, `Success` → `Step=Lobby`.

---

### SINGLE-11: 잠긴 메뉴 각각의 안내

**전제:** 인터넷이 없어 들어간 제한된 로비(SINGLE-3의 2번)다.

**동작:**
1. 커스텀 게임, 랜덤 매칭, 상점 탭, 프로필 탭, 랭킹 탭을 차례로 한 번씩 누르고 안내를 닫는다.
2. 싱글플레이, 전투 탭, 설정 탭을 눌러 본다.
3. 로그인하지 못해 들어간 제한된 로비(SINGLE-10의 1번)에서 1·2를 다시 한다.

**기댓값:**
- 다섯 메뉴는 모두 흐리게 보이고, 눌러도 화면이 바뀌지 않는다.
- 인터넷이 없을 때는 다섯 메뉴 모두 "인터넷에 연결되면 할 수 있어요"와 확인 버튼이 나온다.
- 로그인하지 못했을 때는 다섯 메뉴 모두 "로그인하면 할 수 있어요"와 「로그인」·「닫기」가 나온다.
- 싱글플레이, 전투 탭, 설정 탭은 밝고 평소처럼 열린다.

| 메뉴 | 인터넷 없음 | 로그인하지 못함 |
|---|---|---|
| 커스텀 게임 | PASS | PASS |
| 랜덤 매칭 | PASS | PASS |
| 상점 탭 | PASS | PASS |
| 프로필 탭 | PASS | PASS |
| 랭킹 탭 | PASS | PASS |

**볼 로그:**
- 인터넷 없음: `LockedMenu` — `Reason=Offline`이 다섯 줄
- 로그인하지 못함: `LockedMenu` — `Reason=LoginFailed`가 다섯 줄

어느 메뉴를 눌렀는지는 로그에 남지 않으므로 위 표의 순서대로 누른다.

**결과:** PASS

- 다섯 메뉴 모두 두 상태에서 기대한 안내가 나왔고 화면은 바뀌지 않았다.
- `LockedMenu`는 `Reason=Offline` 다섯 줄, `Reason=LoginFailed` 다섯 줄이다.
- 싱글플레이, 전투 탭, 설정 탭은 열렸다.

---

### SINGLE-12: 제한된 로비에서 AI 대전 끝까지 하고 돌아오기

**전제:** 비행기 모드로 들어간 제한된 로비다.

**동작:**
1. 싱글플레이에서 난이도를 골라 AI 대전을 시작한다.
2. 경기 중 설정에서 프로필을 열어 본다.
3. 경기를 끝까지 하고 로비로 돌아온다.
4. 흐린 메뉴를 하나 누른다.
5. AI 대전을 한 번 더 시작하고, 경기 중에 인터넷을 연결한 뒤 끝내고 돌아온다.
6. 1분쯤 기다린다.
7. 로그인하지 못해 들어간 제한된 로비(SINGLE-10의 1번)에서도 1·3·4를 한다.

**기댓값:**
- 경기가 멈추지 않고 결과 화면까지 간다.
- 경기 중 프로필에는 "로그인 정보를 확인할 수 없습니다."가 나온다. 정상이다.
- 돌아온 로비도 제한된 상태이고 오류 창이 뜨지 않는다.
- 5번 뒤에는 로비에서 메뉴가 저절로 밝아진다.
- AI 대전 결과는 전적에 더해지지 않는다.

**볼 로그:**
- 4번: `LockedMenu` — `Reason=Offline`. 비행기 모드인 동안에는 새 `SignIn`이 없다
- 6번: `SignIn` — `Mode=Silent, Result=Success`, 이어서 `Reconnected`
- 7번: `LockedMenu` — `Reason=LoginFailed`

경기가 끝까지 됐는지는 로그인 로그에 남지 않으므로 눈으로 본다.

**결과:** PASS

- 1~4번: 비행기 모드에서 AI 대전(어려움)을 결과 화면까지 했다. 경기 중 프로필에는 "로그인 정보를 확인할 수 없습니다."가 나왔다. 돌아온 로비는 제한된 상태였고 `LockedMenu Reason=Offline`이다.
- 5~6번: 두 번째 경기(쉬움) 중에 인터넷을 연결하고 포기로 끝냈다. 로비에서 `Silent`, `Success` → `Reconnected Retry=0`. 메뉴가 밝아졌고 전적은 0 그대로다.
- 7번: 로그인하지 못한 상태에서 AI 대전(어려움)을 결과 화면까지 했다. 돌아온 뒤 `LockedMenu Reason=LoginFailed`다.

---

### SINGLE-13: 닉네임 없는 계정으로 로비에서 로그인

**전제:** 새로 설치한 폰에서, 닉네임을 정한 적이 없는 Play 게임즈 계정으로 앱을 켜 닉네임 화면까지 갔다. 닉네임을 정하지 않고 앱을 완전히 껐다. 이러면 「한 번 로그인했지만 닉네임이 없는」 상태가 된다.

**동작:**
1. 비행기 모드로 앱을 켜 제한된 로비로 들어간다.
2. 인터넷을 연결하고 기다린다.
3. 화면이 바뀌면 눌러 시작하고, 닉네임 화면에서 뒤로가기를 눌러 본다.
4. 닉네임을 정하지 않고 앱을 끈다.
5. SINGLE-10의 방법으로 제한된 로비에 들어가 「로그인」 버튼으로 로그인한다.
6. 닉네임 화면이 나오면 건너뛴다.

**기댓값:**
- 2번과 5번 모두 로그인 화면으로 돌아가고, "Tap to Start"를 거쳐 닉네임 화면이 나온다.
- 닉네임 화면에서는 뒤로가기가 듣지 않는다.
- 건너뛰면 "사용자_"로 시작하는 이름이 정해지고 로비로 간다. 메뉴가 모두 밝고, 로그인 화면으로 다시 돌아가지 않는다.
- 닉네임이 빈 채로 프로필을 보게 되면 로비와 인게임 프로필 모두 닉네임 자리에 「게스트」가 아니라 「사용자」가 나온다. 단, 로비를 쓰기 전에 닉네임 화면을 거치므로 폰에서 이 상태를 만드는 방법은 아직 모른다. 보지 못했으면 「미확인」으로 적는다.

**볼 로그:**
1. 로비에서 `SignIn` — `Result=Success`(2번은 `Mode=Silent`, 5번은 `Mode=Interactive`)
2. `NextStep` — `Step=LoginScene, From=Lobby`
3. 로그인 화면에서 `SignIn` — `Mode=Silent, Result=Success`
4. `NextStep` — `Step=NicknameSetup, From=AutoLogin`

5번에서 폰의 자동 로그인을 꺼 두었다면 3이 `Result=SignInRequired`가 되고 실패 안내 화면이 나올 수 있다. 그때는 「로그인 다시 시도」로 이어 가고 결과에 적는다.

**결과:** 일부 PASS(빈 닉네임 프로필 미확인)

- 1~3번 PASS(옛 빌드 `f5cfbdb`): `Silent`, `Success` → `Step=LoginScene, From=Lobby` → 다시 `Silent`, `Success` → `Step=NicknameSetup`. 닉네임 화면에서 뒤로가기는 듣지 않았다.
- 6번은 따로 확인했다: 계정을 삭제하고 새로 가입할 때 건너뛰니 「사용자_」로 시작하는 이름(`사용자_영숫자 6자#숫자 4자`)으로 정해졌고 로비 메뉴가 밝았다.
- 5번 PASS(새 빌드 `44567d2`): 계정 B로 닉네임 화면까지 갔다가 정하지 않고 껐다. Hexiege를 로그아웃한 뒤 제한된 로비로 들어가 「로그인」에서 계정 B를 골랐다.
  - 16:55:04 `LockedMenu Reason=LoginFailed` → 16:55:40 `Interactive`, `Success`, `PlayerId=d5b51ed02d24ba60` → `Step=LoginScene, From=Lobby` → 16:55:42 `Silent`, `Success` → `Step=NicknameSetup, From=AutoLogin`.
  - 이번에는 닉네임 화면에서 건너뛰지 않았다.
- 닉네임이 빈 프로필: 미확인. 이 상태를 만드는 방법을 모른다.

---

### SINGLE-14: 에디터에서 계정 삭제가 막히는가

**전제:** Unity 에디터에서 로그인 화면부터 실행해 로비까지 들어왔다.

**동작:**
1. 프로필 탭에서 계정 삭제를 누르고 삭제를 누른다.
2. 실행을 멈췄다가 다시 실행한다.

**기댓값:**
- 삭제되지 않고 "로그인 상태를 확인하지 못해 계정을 삭제하지 못했습니다."가 나온다. **막히는 것이 정상이다.** 에디터의 개발용 계정은 Play 게임즈에 연결돼 있지 않기 때문이다.
- 다시 실행해도 같은 닉네임과 전적이 나온다.

**볼 로그:**
- `Delete` — `Stage=Precheck, Result=NotLinked`. `Stage=CloudSave`나 `Stage=UgsAccount`는 **없다**
- 다시 실행한 뒤 `SignIn` — `Result=Success`. `PlayerId`가 앞과 **같다**

**결과:** PASS (에디터, 코드 `44567d2`)

- 16:14:09 `Silent`, `Success`, `FirstLogin=True`, `PlayerId=6861c16388a8f7a8`. 에디터 계정의 닉네임이 있고 전적은 1전 0승 1패다.
- 삭제를 누름: 16:14:55 `Delete Stage=Precheck, Result=NotLinked`. "로그인 상태를 확인하지 못해 계정을 삭제하지 못했습니다. 앱을 다시 시작한 뒤 시도해 주세요."가 나왔다.
- 실행을 멈췄다 다시 실행: 16:15:52 `PlayerId`가 같고 `FirstLogin=False`다. 닉네임과 전적도 그대로다.
- 에디터 로그에 `SessionCleared`는 0건이다.
- 안내 창에 글자 없는 빨간 버튼이 함께 보였다([QA](#qa)의 별도 발견 2).

---

### SINGLE-15: 프로필의 계정 이름

**전제:** 폰에서 로그인해 로비까지 들어왔고 닉네임이 있다. 인터넷이 된다. 가능하면 Play 게임즈 이름이 긴 계정과, 특수 글자가 든 계정도 준비한다.

**동작:**
1. 폰의 Play 게임즈 앱에서 지금 계정의 이름을 확인한다.
2. 게임의 로비에서 프로필 탭을 연다.
3. AI 대전을 시작하고, 경기 중 설정에서 프로필을 연다.
4. 이름이 긴 계정과 특수 글자가 든 계정으로도 2·3을 한다. 계정을 바꾸는 방법은 SINGLE-6과 같다.
5. Unity 에디터에서도 로그인 화면부터 실행해 2·3을 한다.

**기댓값:**
- 폰에서는 로비와 인게임 프로필의 계정 이름이 모두 1번에서 본 이름과 같다. 긴 이름은 아래처럼 끝이 줄어들 수 있다.
- 긴 이름은 줄을 바꿔 보이고, 칸을 넘으면 끝이 「…」으로 줄어든다. 칸 밖으로 나가거나 다른 글자·버튼과 겹치지 않는다.
- 특수 글자가 깨지지 않는다(아래 알려진 한계의 글자는 제외). 이름 때문에 글자 색이나 크기가 바뀌지 않는다.
- 에디터에서는 "Play 게임즈 계정"이 나온다. **이것이 정상이다.** 개발용 계정에는 Play 게임즈 이름이 없기 때문이다.

**알려진 한계(실기 미확인):** 본문 폰트에 한자·이모지·일부 악센트 글자가 없어, 이런 글자는 □로 보일 수 있다. 보이면 어떤 글자였는지 결과에 적는다.

**볼 로그:** 없다. 이름은 개인 정보라 로그에 남기지 않으므로 **눈으로만 판정한다.** 다르게 보이면 화면을 찍어 남긴다. 긴 이름이나 특수 글자가 든 계정을 준비하지 못했으면 그 부분은 「미확인」으로 적는다.

**결과:** 일부 PASS(긴 이름, 특수 글자 남음)

- 폰(옛 빌드 `f5cfbdb`): 로비와 인게임 프로필 모두 계정 A의 Play 게임즈 이름이고, Play Games 프로필 선택 화면의 이름과 같다.
- 5번 PASS(에디터, 코드 `44567d2`): 로비와 인게임 프로필 모두 "Play 게임즈 계정"이다.
- 폰(새 빌드 `44567d2`): 계정 B도 로비 프로필에 계정 B의 Play 게임즈 이름이 맞게 나왔다.
- 긴 이름과 특수 글자는 미확인. 그런 이름의 계정이 없다.

---

### MULTI-1: 에디터 실행 뒤 폰과 한 판

**전제:** 에디터와 폰이 같은 코드로 만들어졌고 둘 다 인터넷이 된다.

**동작:**
1. 에디터를 로그인 화면부터 실행한다. 닉네임 화면이 나오면 정한다.
2. 폰에서 앱을 켜고 로비로 들어간다.
3. 한쪽이 커스텀 게임 방을 만들고 다른 쪽이 들어가 한 판을 끝까지 한다.
4. 양쪽 프로필 탭에서 전적을 본다.
5. 가능하면 방을 만드는 쪽을 바꿔 한 번 더 한다.

**기댓값:**
- 에디터는 Play 게임즈 창 없이 개발용 계정으로 로그인된다.
- 경기가 끝까지 진행되고 양쪽 전적이 자기 결과대로 한 판씩 늘어난다.

**볼 로그 (양쪽):**
1. `SignIn` — `Result=Success`. 두 쪽의 `PlayerId`가 서로 **다르다**
2. 「진행 중 경기 표시를 적었다」 — `MatchId`가 서로 **같다**
3. 「전적 기록 완료」 — 2와 같은 `MatchId`. 이긴 쪽은 `Outcome=Win`, 진 쪽은 `Outcome=Loss`

에디터 로그에는 `SessionCleared`가 없는 것이 정상이다. 에디터에서는 같은 계정을 유지하려고 토큰을 지우지 않는다.

**결과:** PASS (폰 새 빌드와 에디터, 둘 다 코드 `44567d2`)

방을 만드는 쪽을 바꿔 두 판을 했다.

| 판 | 방장(Blue) | 참가(Red) | 끝난 방법 | 폰 | 에디터 | 기록 완료 |
|---|---|---|---|---|---|---|
| 첫 판 | 폰 | 에디터 | 에디터가 「게임 포기」 | `Outcome=Win`, 1승 0패 | `Outcome=Loss`, 0승 2패 | 16:20:04 |
| 둘째 판 | 에디터 | 폰 | 폰이 「게임 포기」 | `Outcome=Loss`, 1승 1패 | `Outcome=Win`, 1승 2패 | 16:22:32 |

- 두 판 모두 양쪽 전적이 자기 결과대로 한 판씩만 늘었고, 프로필 화면의 숫자도 맞다.
- 두 쪽의 `PlayerId`는 서로 다르다.
- 두 판 모두 포기로 끝냈다. 성이 파괴될 때까지 한 판은 없다.
- **「볼 로그」 2번과 다른 점:** 양쪽 `MatchId`가 서로 같다고 적었지만 실제로는 다르다. 코드가 기기마다 새로 만들고(`NetworkGameEndController.cs` 362줄), 각 기기가 자기 결과를 자기 전적에 기록하기 때문이다. 앱 결함이 아니라 이 문서의 기댓값이 틀린 것이다. 한 기기 안에서는 경기 시작 표시와 기록 완료의 `MatchId`가 같다.

| 판 | 폰 `MatchId` | 에디터 `MatchId` |
|---|---|---|
| 첫 판 | `7aeabc729b334d0f86ee40b26482e7f8` | `3ce442eb5a9e43fabfc29834d7c80f2a` |
| 둘째 판 | `861ee866e8124d888b2351ef992a8889` | `6106fc5663f84736bec5c7c6af54f97f` |

---

## 확인하지 못한 것

- **긴 이름과 특수 글자가 든 이름.** 그런 이름의 계정이 없어 보지 못했다(SINGLE-15).
- **옛 전적이 있는 앱 위에 덮어 설치.** 시험한 옛 계정은 전적이 0이라 닉네임으로만 판단했다(SINGLE-5).
- **닉네임이 빈 프로필.** 이 상태를 만드는 방법을 몰라 보지 못했다(SINGLE-13).
- **업데이트 안내.** 스토어에서 설치한 앱이 아니어서 보지 못했다(SINGLE-17).
- **성이 파괴될 때까지 한 멀티 경기.** 두 판 모두 포기로 끝냈다(MULTI-1). → 이후 MULTI-3의 첫 경기에서 확인했다(코드 `6139c000`).
- **대시보드의 클라이언트 ID.** 저장소 값과 직접 대조하지 않았다. 폰에서 로그인은 성공했다.
- **다른 폰.** 폰은 Galaxy Note10 한 대로만 시험했다.

**알려진 한계:** 와이파이는 붙어 있지만 실제 인터넷이 안 되는 곳에서는 앱이 인터넷이 있다고 본다. 이때 인터넷 안내 대신 "Play 게임즈로 로그인하면 시작할 수 있어요."나 "서버에 연결하지 못했어요. 잠시 뒤 다시 시도해 주세요."가 나올 수 있다.

## 삭제 뒤 새 빌드에서 확인할 것

2026-12-23 KST에 옛 로그인 화면 5개와 Firebase 코드·설정 파일을 지웠다([Plan.md](Plan.md) 8절). 새 로그인 동작을 바꾸려는 것은 아니지만 로그인 화면과 빌드 설정을 크게 고쳤으므로, 새 빌드로 아래를 다시 본다.

**위 결과 가운데 「새 빌드」나 「에디터」라고 적은 것은 삭제 뒤 코드 `44567d2`의 결과이고, 나머지는 모두 삭제 전 코드 `f5cfbdb` 빌드의 결과다.** 나머지 가운데 삭제 뒤 코드에서 다시 본 것은 SINGLE-17에 적는다. 아래 두 항목은 위 표의 16개에 넣지 않고 따로 센다.

### SINGLE-16: 삭제 뒤 컴파일과 빌드 (goro PC)

**전제:** 새 커밋을 받았다. [Plan.md](Plan.md) 8-3의 순서대로 PC에 남은 Firebase 폴더를 **먼저** 지웠다.

**동작:**
1. Unity로 프로젝트를 열고 컴파일이 끝나기를 기다린다.
2. Login 씬을 열어 빠진 스크립트가 있는지 본다.
3. Android Resolver를 돌린다.
4. `Assets/Plugins/Android/mainTemplate.gradle`과 `ProjectSettings/AndroidResolverDependencies.xml`에서 `firebase`를 검색한다. 대소문자는 가리지 않는다.
5. 개발 빌드(Development Build)를 만든다.

**기댓값:**
- 컴파일 오류가 없다.
- Login 씬이 열리고 "Missing Script" 표시나 경고가 없다.
- 두 설정 파일에 Firebase 패키지나 파일 줄이 없다. `play-services-base` 줄 끝의 출처 주석에만 `Assets/Firebase` 글자가 남아 있을 수 있다.
- 빌드가 끝까지 된다.

Resolver가 `play-services-base` 줄까지 뺐으면 결과에 적는다. 이 줄이 꼭 필요한지는 확인하지 못했으므로, 빠진 것만으로 실패로 보지 않고 빌드와 폰 로그인이 되는지로 판단한다.

| 확인할 것 | 결과 |
|---|---|
| 컴파일 | PASS |
| Login 씬 열기(빠진 스크립트 없음) | PASS |
| Resolver 뒤 두 설정 파일에 Firebase 줄 없음 | PASS |
| 빌드 | PASS |

**결과:** PASS (코드 `44567d2`, Unity 6000.3.5f2)

- 컴파일 오류는 0건이다.
- Login 씬을 에디터에서 열었다. `Editor.log`에 missing script 문구가 0건이고, 씬이 쓰는 스크립트 GUID 23개를 모두 확인했다.
- 두 설정 파일에 Firebase 줄이 없다. `play-services-base` 줄도 두 파일에 없다.
- 개발 빌드가 오류 없이 끝났다(15:17 완료, 32분 24초).

### SINGLE-17: 삭제 뒤 폰 화면 다시 보기

**전제:** SINGLE-16에서 만든 빌드를 폰에 설치했다. 한 번 로그인한 폰이고 닉네임이 있다.

**동작과 기댓값:**

| 확인할 것 | 하는 방법 | 기댓값 | 볼 로그 | 결과 |
|---|---|---|---|---|
| 재실행 자동 로그인 | SINGLE-2 | 버튼 없이 로그인되고 로비로 간다 | `SignIn` — `Mode=Silent, Result=Success` → `NextStep` — `Step=Lobby` | PASS |
| 로그인 실패 화면 | SINGLE-8 | 안내 문구와 「로그인 다시 시도」·「AI 대전 하기」가 제자리에 보이고 눌린다. 옛 화면이 비치지 않는다 | `SignIn` — `Result=SignInRequired` → `FailScreen` — `AiButton=True` | PASS |
| 첫 닉네임 화면 | 닉네임이 없는 계정으로 켠다(SINGLE-1, 또는 시험용 계정으로 SINGLE-7) | 닉네임 화면이 나오고, 정하면 로비로 간다 | `NextStep` — `Step=NicknameSetup` | PASS |
| 프로필 탭 | 로비에서 연다 | 닉네임·전적·계정 이름이 보인다. 로그아웃·연동 버튼은 없다 | 없음(눈으로 본다) | PASS |
| 계정 삭제 버튼 | 프로필 탭에서 누르고 확인 창에서 취소한다. 실제 삭제는 시험용 계정으로만 한다 | 확인 창이 나오고, 취소하면 아무것도 지워지지 않는다 | 취소하면 `Delete`가 **없다** | PASS |
| 업데이트 안내 | Play 스토어에서 설치한 앱보다 새 버전이 스토어에 있을 때 켠다 | 업데이트 안내 창이 나온다 | 검색어 `[APP-UPDATE]`, `PopupShown` | 미확인 |

PC에서 직접 설치한 빌드는 업데이트를 확인할 수 없어 안내 없이 바로 로그인하는 것이 정상이다. 스토어 설치로 시험하지 못했으면 업데이트 안내는 「미확인」으로 적는다. `[APP-UPDATE]` 로그도 개발 빌드에만 남으므로, 정식 빌드라면 눈으로만 본다.

**결과:** 일부 PASS(업데이트 안내 미확인, 나머지 다섯 가지는 PASS)

- 새 빌드 `44567d2`를 16:01에 기존 앱 위에 덮어 설치하고 시험했다.
- 재실행 자동 로그인 PASS: `SessionCleared HadToken=True` → `Silent`, `Success`, `FirstLogin=False`, `PlayerId=cd82159821636fc1` → `Step=Lobby`.
- 프로필 탭 PASS: 계정 A의 닉네임과 Play 게임즈 이름이 보인다. 로그아웃·연동 버튼은 없다.
- 계정 삭제 버튼 PASS: 확인 창에서 취소했고 `Delete` 로그가 없다.
- 업데이트 안내 미확인: 스토어에서 설치한 앱이 아니어서 `[APP-UPDATE] Checked`가 `Reason=Error:AggregateException`으로 끝났다.
- 로그인 실패 화면 PASS: 16:52:01 `Silent`, `SignInRequired` → `FailScreen AiButton=True`. "Play 게임즈로 로그인하면 시작할 수 있어요."와 버튼 두 개가 제자리에 보였고, 옛 화면은 비치지 않았다. 「AI 대전 하기」를 누르니 16:52:13 `Step=RestrictedLobby, From=AiButton`이고 싱글플레이와 설정만 밝았다.
- 첫 닉네임 화면 PASS: 계정 B로 16:53:51 `Step=NicknameSetup`이고 화면도 확인했다. 닉네임을 정해 로비로 가는 것은 SINGLE-1에서 확인했다.
- 앱이 꺼지는 일은 없었다.

### 이때 함께 할 남은 테스트

| TC | 남은 부분 |
|---|---|
| SINGLE-13 | 닉네임이 빈 프로필(만드는 방법을 모른다) |
| SINGLE-15 | 긴 이름, 특수 글자 |
| SINGLE-17 | 업데이트 안내(스토어에서 설치한 앱이 있을 때) |

## 발견 버그 수정 확인

시험에서 찾은 버그를 고쳤다(2026-12-23 KST, [Plan.md](Plan.md) 9절). 코드 `6139c000`으로 컴파일하고 빌드해 같은 날 시험했고, SINGLE-24만 2026-12-24에 같은 빌드로 시험했다. **열 항목 모두 PASS이며 미실시와 FAIL은 없다.** *(종전 「PASS 9개, 미실시 1개(SINGLE-24)」)* 폰은 Note10(계정 A), 상대는 Unity 에디터(에디터 계정)다. 아래 열 항목도 위 표의 16개에 넣지 않고 따로 센다.

- 로그는 개발 빌드와 에디터에만 남는다.
- **멀티 항목은 폰과 에디터 모두 새 코드여야 한다.** 한쪽이 옛 코드면 그쪽은 예전처럼 멈출 수 있다.
- 프로필의 「마지막 접속」도 고쳤다. 지난번에 게임을 끈(화면에서 내린) 시각이 나와야 하며 SINGLE-20~24에서 본다. 「-」는 새 빌드로 처음 켰을 때와 계정을 삭제하고 새로 시작했을 때만 정상이다.
- 「마지막 접속」 로그의 `EndUtc`는 세계 표준시라 화면의 한국 시각보다 9시간 이르다. 화면에는 분까지만 나온다.

### SINGLE-18: 서든데스 표시 오류

**전제:** 새 코드로 만든 빌드나 에디터다. 2번은 멀티 경기라 상대가 필요하다. 서든데스는 경기 시작 10분 뒤라, 경고까지 보려면 9분 30초를 넘겨야 한다.

**동작:**
1. AI 대전을 시작해 끝까지 한다.
2. 멀티 경기를 시작해 왼쪽 위의 파랑·빨강 타일 수를 본다.
3. 경기를 계속해 「서든데스 30초 전!」 경고와 서든데스의 빨간 테두리를 본다.
4. 서든데스 중에 경기를 끝내고 결과 화면을 본다.

**기댓값:**
- 경기를 열 때 `NullReferenceException`이 나지 않는다.
- 타일 수와 경고 글자에 외곽선이 있고 잘 읽힌다.
- 결과 화면에서는 경고와 빨간 테두리가 꺼져 있다.

**볼 로그:** 검색어 `[SDHUD-1220]`
- 멀티 경기 시작 때 `Event=Outline` — `Text=BlueCount`와 `Text=RedCount`가 한 줄씩, `Rev=2`
- 경고가 처음 뜰 때 `Event=Outline` — `Text=Warning`. 그 전에 끝난 경기에는 **없는 것이 정상이다**
- 4번에서 `Event=GameEndCleanup`
- AI 대전에는 이 표시가 나오지 않으므로 `Event=Outline`도 없다. 오류가 없는지만 본다

**결과:** PASS

- 1번: 폰에서 AI 대전(어려움)을 끝까지 했다. 20:06:12에 패배로 끝났고 예외는 0건이다.
- 2번: 멀티에서 폰과 에디터 모두 `Event=Outline`이 `Text=BlueCount`, `Text=RedCount`로 나왔다(`Width=0.25`, `Rev=2`, 20:17:37 등). 글자가 잘 읽힌다.
- 3번 경고: 20:35:01에 폰 화면에서 「서든데스 30초 전!」을 봤다. 에디터는 `Event=Warning`, `ElapsedSec=570.0`과 `Event=Outline`, `Text=Warning`, `Rev=2`를 로그로만 확인했다. 경고가 3초뿐이라 에디터 화면은 찍지 못했다.
- 3번 테두리: 20:35:31에 양쪽 화면에서 빨간 테두리를 봤다. `Border On=True`.
- 4번: 12분 강제 판정으로 무승부가 됐다. 20:37:31 양쪽 `GameEndCleanup SuddenDeath=True`이고, 결과 화면에 경고와 테두리가 없다.
- 새 코드로 시험하는 동안 폰과 에디터 모두 `NullReferenceException`은 0건이다.

### SINGLE-19: 계정 삭제 실패 창의 버튼

**전제:** Unity 에디터에서 로그인 화면부터 실행해 로비까지 들어왔다. 에디터에서는 계정 삭제가 첫 단계에서 막히게 되어 있어 계정을 지우지 않고 실패 창을 볼 수 있다. SINGLE-14와 함께 하면 된다.

**동작:**
1. 프로필 탭에서 계정 삭제를 누르고 삭제를 누른다.
2. 실패 안내 창의 버튼을 본 뒤 「확인」을 누른다.

**기댓값:**
- 제목 「알림」, 안내 문구, 「확인」 버튼 하나가 보인다. 글자 없는 버튼이 없다.
- 「확인」을 누르면 창이 닫히고 프로필 화면에 그대로 있다.

**볼 로그:** `[PGS-LOGIN]` `Delete` — `Stage=Precheck, Result=NotLinked`. 버튼 모양은 눈으로 본다.

**결과:** PASS

- 에디터 20:07:52 `Stage=Precheck, Result=NotLinked`.
- 제목 「알림」, 안내 문구, 「확인」 버튼 하나가 보였다. 누르면 프로필로 돌아온다.

### SINGLE-20: 마지막 접속 — 새 빌드 첫 실행

**전제:** 새 코드로 만든 개발 빌드를 폰에 설치했고 아직 한 번도 켜지 않았다. 이 계정은 다른 기기에서도 새 빌드로 로그인한 적이 없다.

**동작:**
1. 인터넷이 되는 상태로 앱을 켜서 로비까지 들어간다.
2. 프로필 탭을 연다.

**기댓값:** 「마지막 접속」이 「-」다. 지난번에 끈 시각을 적어 둔 적이 없기 때문이다.

**볼 로그:** `[PGS-LOGIN]` `LastEndUpload` — `Result=NoRecord`

**결과:** PASS

- 첫 실행에서 「마지막 접속」이 「-」이고 `LastEndUpload Result=NoRecord`다.

### SINGLE-21: 마지막 접속 — 끄고 다시 켜기

**전제:** SINGLE-20에 이어서 한다. 로그인된 상태로 로비에 있다.

**동작:**
1. 홈 버튼으로 앱을 내리고 그 시각을 적어 둔다.
2. 앱을 다시 열지 말고 최근 앱 목록에서 밀어 강제 종료한다.
3. 1~2분 기다렸다가 다시 켜고 프로필 탭을 연다.

**기댓값:** 「마지막 접속」이 1번에서 적어 둔 시각이다. 다시 켠 시각이 아니다.

**볼 로그:** `[PGS-LOGIN]`
1. 앱을 내릴 때 `LastEndRecorded` — `Reason=Pause, Recorded=True`
2. 다시 켜서 로그인한 뒤 `LastEndUpload` — `Result=Saved`. `EndUtc`가 1과 같다

**결과:** PASS

- 19:59:04 홈으로 내림: `LastEndRecorded Reason=Pause`, `EndUtc=10:59:04Z`.
- 19:59:10 강제 종료, 20:00:25 재실행: `LastEndUpload Result=Saved`이고 `EndUtc`가 같다.
- 화면에는 2026-12-23 19:59로 나왔다.

### SINGLE-22: 마지막 접속 — 내렸다 올려도 그대로

**전제:** SINGLE-21에 이어서 한다. 프로필에 시각이 나와 있고 그 값을 적어 두었다.

**동작:**
1. 홈 버튼으로 앱을 내리고 1분 넘게 기다렸다가 다시 올린다. 앱을 끄지 않는다.
2. 다른 탭에 갔다가 프로필 탭을 다시 연다.
3. AI 대전을 시작해 설정 안의 프로필을 연다.

**기댓값:**
- 2번의 「마지막 접속」이 적어 둔 값 그대로다.
- 3번에서도 같은 값이 나온다.

**볼 로그:** `[PGS-LOGIN]` `LastEndRecorded` — `Reason=Pause`. 새 시각이 적히는 것이 정상이며, 이 시각은 다음에 앱을 새로 켰을 때 나온다. 화면 값이 그대로인지는 눈으로 본다.

**결과:** PASS

- 20:00:57에 홈으로 내렸다가 20:02:15에 돌아왔다. 앱은 다시 시작되지 않았다.
- 로비 프로필과 경기 중 프로필 모두 19:59 그대로다.
- 참고: 경기 중 프로필의 이름표는 「최근 접속 종료」로, 로비의 「마지막 접속」과 다르다.

### SINGLE-23: 마지막 접속 — 비행기 모드로 켰다가 연결

**전제:** 로그인된 상태로 로비에 있다.

**동작:**
1. 홈 버튼으로 앱을 내리고 그 시각을 적어 둔 뒤 강제 종료한다.
2. 비행기 모드를 켜고 앱을 켜서 제한된 로비로 들어간다.
3. 비행기 모드를 끄고 인터넷에 연결해 저절로 로그인되기를 기다린다.
4. 프로필 탭을 연다.

**기댓값:** 「마지막 접속」이 1번에서 적어 둔 시각이다.

**볼 로그:** `[PGS-LOGIN]`
1. `OfflineLobby`
2. 연결된 뒤 `Reconnected`와 `LastEndUpload` — `Result=Saved`. `EndUtc`가 1번에서 내린 시각이다
3. 로그인되기 전에 앱을 내리면 `LastEndRecorded`가 **없는 것이 정상이다**

**결과:** PASS

- 20:08:09에 홈으로 내렸다. 비행기 모드로 20:09:18에 켜니 `SignIn Result=Offline`, `OfflineLobby`가 나왔다.
- 20:09:57에 인터넷을 연결했다. 20:10:19 `Reconnected`, `LastEndUpload Result=Saved`, `EndUtc=11:08:09Z`.
- 화면에는 20:08로 나왔다.

### SINGLE-24: 마지막 접속 — 계정 삭제 뒤 새로 시작

> **주의: 계정 삭제는 되돌릴 수 없다. 반드시 시험용 계정으로 한다.** SINGLE-7을 새 빌드로 다시 할 때 함께 하고, 다섯 항목 중 마지막에 한다.

**전제:** 시험용 계정으로 로그인했고 프로필의 「마지막 접속」에 시각이 나온다.

**동작:**
1. 프로필 탭에서 계정을 삭제한다.
2. 「새로 시작하기」를 누르고 닉네임을 정한다.
3. 프로필 탭을 연다.

**기댓값:** 「마지막 접속」이 「-」다. 삭제한 계정의 시각이 나오지 않는다.

**볼 로그:** `[PGS-LOGIN]`
1. `Delete` 세 줄이 모두 `Result=Ok`
2. 새로 시작한 뒤 `LastEndUpload` — `Result=NoRecord`. `PlayerId`가 삭제 전과 다르다

폰에 적어 둔 옛 계정의 기록이 지워졌다는 로그는 따로 없다.

**결과:** PASS (2026-12-24 KST, Note10, 코드 `6139c000`). *(종전 「미실시」)*

- 삭제 전: 13:10:17 자동 로그인 `Silent`, `Success`, `PlayerId=cd82159821636fc1`(계정 A). 프로필은 5전 2승 3패, 「마지막 접속」은 2026-12-23 23:39였다.
- 삭제: 사용자 동의를 받고 게임 안에서 했다. 13:12:22~13:12:24 `Delete` 세 줄(`Precheck`, `CloudSave`, `UgsAccount`)이 모두 `Result=Ok`이고, 13:12:26 `AutoSkipped Reason=AccountDeleted`가 나왔다. 화면에는 "계정을 삭제했어요"와 「새로 시작하기」만 보였다.
- 새로 시작: 같은 구글 계정으로 13:12:35 `SignIn Mode=Interactive, Result=Success, PlayerId=3379987a525e9418, FirstLogin=True`. `PlayerId`가 삭제 전과 다르다. 이어서 `LastEndUpload Result=NoRecord, EndUtc=(none)`, `NextStep Step=NicknameSetup, From=RetryButton`이 나왔다.
- 절차와 다른 점: 2번의 닉네임은 직접 정하지 않고 「건너뛰기」로 넘겨, 자동으로 붙은 새 닉네임을 썼다.
- 새 계정의 프로필은 전적 0, 「마지막 접속」 「-」다. 옛 닉네임, 전적, 시각은 나오지 않았다.
- 이 실행의 앱 로그에 `UgsSessionMissingAnonymousFallback`과 ERROR 줄은 0건이다.
- 휴대폰의 구글 계정과 다른 서버 계정은 지우지 않았다.

### MULTI-2: 경기 시작 전에 상대가 나감

**전제:** 폰과 에디터 모두 새 코드이고 로비에 있다. 에디터가 Host가 되어야 한다. 커스텀 게임은 방을 만든 쪽이 Host다. 랜덤 매칭은 역할을 고를 수 없으므로 로그로 확인한다.

**재현 방법 (둘 중 하나):**
- **가. 에디터의 첫 로딩이 30초를 넘는 경우 — 랜덤 매칭에서만 된다.** 2026-12-22 시험에서는 에디터의 첫 경기 로딩이 약 33초 걸려 일어났다. 폰이 준비 시간 초과로 먼저 나간다. 로딩이 30초 안에 끝나면 재현되지 않는다.
  - *(2026-12-25 덧붙임)* 이 방법은 이제 통하지 않는다. 접속 30초와 로딩 60초를 따로 재도록 바꿔, 32~33초 걸리는 로딩으로는 취소되지 않는다. 로딩이 60초를 넘어야 폰이 먼저 나간다. [랜덤 매칭 로딩 시간 Plan](../../2026-12-25/21_33_random-match-loading-timeout/Plan.md)
- **나. 로딩 중에 폰 앱을 종료하는 경우 — 랜덤 매칭과 커스텀 게임 모두 된다.** 에디터가 경기 화면을 불러오기 시작한 뒤, 경기가 시작되기 전에 최근 앱 목록에서 폰 앱을 밀어 끈다. 이때는 에디터가 끊김을 **늦게 알 수 있다**(연결 제한 시간 60초). 바로 돌아오지 않아도 실패로 적지 말고 1분 넘게 기다린다.

**동작:**
1. 위 방법으로 경기 시작 전에 폰이 나가게 한다.
2. 에디터 화면을 본다. 「가」로 했으면 폰 화면도 본다.
3. 안내를 닫고 양쪽 프로필의 전적을 본다. 「나」로 했으면 폰 앱을 다시 켠다.
4. 같은 두 기기로 다시 매칭해 한 판을 한다.
5. 가능하면 커스텀 게임에서도 하고, 폰이 방을 만든 상태에서 로딩 중에 에디터 실행을 멈춰 폰 쪽도 본다.

**기댓값:**
- 남은 쪽은 경기 화면이 열린 뒤 저절로 로비로 돌아가고 「경기를 시작할 수 없습니다.」와 「확인」 버튼 하나가 나온다. 접속 화면에 갇히지 않는다.
- 결과 화면이 나오지 않고 양쪽 전적이 그대로다. AI 대전이 대신 시작되지도 않는다.
- 안내는 한 번만 나온다. 다시 매칭하면 경기가 정상으로 시작된다.

**볼 로그 (남은 쪽):** 검색어 `[DISC-DIAG]`
1. `PreStartWaitBegin` — `Source=Random` 또는 `Custom`
2. `PreStartDisconnect` — 끊김을 알았을 때. `PreStartAbort` 전에 온다. 끊김 알림이 따로 오지 않으면 없을 수 있다
3. `PreStartAbort` — `Reason=PeerLeft`(남은 쪽이 Host), `HostLost`(남은 쪽이 Client) 또는 `NetworkStopped`, `Action=BackToLobby`
4. `ResultShown`과 `PreStartWaitEnd`는 **없다**

「가」에서 먼저 나간 폰에는 「랜덤 최초 경기 준비 실패」 — `Reason=PreparationDeadline`이 남는다. *(2026-12-25 덧붙임: 로딩 60초를 넘겨 나간 경우의 사유는 이제 `LoadingDeadline`이다.)*

경기가 이미 시작됐거나(`PreStartWaitEnd`가 있음) `PreStartWaitBegin`이 없으면 이 상황이 재현된 것이 아니다. `FAIL`이 아니라 「재현 안 됨」으로 적는다.

**결과:** PASS(방법 「나」)

| 경기 | 남은 쪽 | 로그 |
|---|---|---|
| 랜덤 | 에디터(Client) | 20:12:57 `PreStartWaitBegin Source=Random` → 폰 종료 → 20:13:20 `PreStartDisconnect` → 20:13:22 `PreStartAbort Reason=NetworkStopped, WaitedSec=24.6` |
| 커스텀 | 에디터(Host) | `PreStartWaitBegin Source=Custom` → 20:16:18 `PreStartDisconnect`(`ProtocolTimeout`) → `PreStartAbort Reason=PeerLeft, WaitedSec=60.5` |
| 커스텀 | 폰(Host) | 20:46:00 `PreStartWaitBegin Source=Custom` → 에디터 실행 중지 → 20:46:01 `PreStartDisconnect` → `PreStartAbort Reason=PeerLeft, WaitedSec=1.1` |

- 세 번 모두 결과 화면 없이 「경기를 시작할 수 없습니다.」와 「확인」 하나가 나왔고 전적은 그대로다.
- 이후 다시 매칭하면 경기가 정상으로 시작됐다.
- **재현 안 됨 1회:** 20:43 시도는 맵 전송 단계에서 끊겨 `PreStartWaitBegin`이 없다(`MapTransferFailed: Disconnected`). 같은 안내와 함께 로비로 돌아왔다.
- 방법 「가」는 하지 않았다.

### MULTI-3: 정상 경기, 재경기, 복귀 뒤 재매칭

**전제:** MULTI-2와 같다. 두 기기 모두 인터넷이 된다.

**동작:**
1. 랜덤 매칭으로 경기를 시작해 끝까지 한다.
2. 결과 화면에서 재경기를 해 끝까지 한다.
3. 로비로 돌아와 다시 매칭해 경기를 시작한다.
4. 커스텀 게임으로도 한 판 한다.
5. 경기가 시작된 뒤 한쪽이 게임을 포기한다.

**기댓값:**
- 네 경기가 모두 시작되고, 중간에 로비로 돌아가지 않는다.
- 「경기를 시작할 수 없습니다.」가 나오지 않는다. 로비로 돌아왔을 때도 나오지 않는다.
- 시작한 경기의 승패와 전적은 예전처럼 한 판에 한 번씩 기록된다.

**볼 로그 (양쪽):** 검색어 `[DISC-DIAG]`
- 새로 매칭한 경기마다 `PreStartWaitBegin` → `PreStartWaitEnd` — `Result=MatchStarted`가 한 쌍
- 재경기에는 이 두 줄이 **없는 것이 정상이다**
- `PreStartAbort`는 **없다**

**결과:** PASS(재경기는 포기로 끝냄)

| 경기 | 시작 | 끝 | 전적 |
|---|---|---|---|
| 1. 랜덤 | 20:17:37 | 20:23:54 성 파괴. 폰 승, 에디터 패 | 양쪽 한 번씩 기록 |
| 2. 로비로 돌아온 뒤 랜덤 재매칭 | 20:25:31 | 20:37:31 무승부 | 넣지 않음([Network](../../../GameSystemRules/GameSystemRules_Network.md) 규칙과 같다) |
| 3. 2의 결과 화면에서 재경기(에디터 요청, 폰 수락) | 2에 이어서 | 20:39:26 폰이 포기. 에디터 승, 폰 패 | 양쪽 한 번씩 기록 |
| 4. 커스텀(폰이 방장) | 20:41:06 | 20:41:54 폰이 포기. 에디터 승, 폰 패 | 양쪽 한 번씩 기록 |

- 새로 매칭한 세 경기(1·2·4)는 양쪽 모두 `PreStartWaitBegin` → `PreStartWaitEnd Result=MatchStarted`가 한 쌍씩 나왔다. `PreStartAbort`는 0건이다.
- 재경기(3)에는 `PreStart` 줄이 없다. 정상이다.
- **제한:** 재경기는 싸워서 끝까지 하지 않고 포기로 끝냈다.
- 1의 결과 화면에서 한 재경기 요청은 시간 안에 수락하지 못해 로비로 돌아왔다. 시험 조작이 늦은 것이다.

### MULTI-4: 이동 검사 판정

**전제:** MULTI-3을 하면서 함께 본다. 양쪽 모두 유닛을 뽑아 싸우게 한다.

**동작:**
1. 유닛이 움직이고 싸우는 경기를 끝까지 하고 결과 화면을 거쳐 로비로 돌아온다.
2. 유닛을 뽑지 않고 바로 포기하는 짧은 경기도 한 판 한다.

**기댓값:**
- 1번은 `EVIDENCE`가 나온다. 자료가 일부 모자라면 `INSUFFICIENT`이고, 무엇이 모자란지 적혀 있다.
- 2번은 `INSUFFICIENT`가 나올 수 있다. 검사할 유닛이 없었다는 뜻이며 오류가 아니다.
- 어느 쪽이든 `FAIL`이 나오면 실제 위반일 수 있으므로 그 줄을 그대로 남긴다.

**볼 로그 (양쪽):** 검색어 `[UAS-MOVE-AUTH]`, `END` 줄
- `verdict` — 위 기댓값
- `violations` — `none`이어야 한다. 아니면 위반 이름과 횟수가 나온다
- `missing` — 모자란 자료의 이름
- `observed` — 실제로 본 양
- `violations`가 아예 없는 줄은 옛 코드의 로그다

**결과:** PASS

- 싸운 경기(MULTI-3의 1): 양쪽 `verdict=EVIDENCE`, `violations=none`, `missing=none`.
  - Host `observed=frames:27023|align:66|move:26923|noIntent:34|coverageEntries:7|unitsRetired:16`
  - Client `observed=clientReplicatedSamples:62|presentationFrames:99317|presentationFramesWithRevision:99317`
- 유닛 없는 세 경기: 양쪽 `INSUFFICIENT`, `violations=none`. 기댓값대로다.
- `FAIL`은 0건이다.

## 사용자가 정한 것 (2026-12-23 KST)

확인을 기다리던 세 가지가 모두 정해졌다.

| 질문 | 결정 |
|---|---|
| 프로필의 계정 이름 칸에 무엇을 보여줄까 | 로그인한 사람의 Play 게임즈 이름. 이름을 얻지 못하면 "Play 게임즈 계정"(이 대체 표시는 구현 처리이며 사용자 결정이 아니다) |
| 계정을 삭제한 폰에서 인터넷 없이 AI 대전을 열어 줄까 | 지금처럼 막음. 다시 로그인해야 열림 |
| 예전 Google·이메일 계정을 어떻게 할까 | 새 로그인이 폰에서 확인된 뒤 별도 작업으로 한꺼번에 정리. 지우기 전에 개수를 보여주고 다시 물음. 지금은 아무것도 지우지 않음 |

## QA

**2026-12-23 KST, 옛 빌드 `f5cfbdb` 폰 시험:** PASS 9개, 일부 PASS 3개, 미실시 4개. FAIL은 없다.

**2026-12-23 KST, 새 빌드 `44567d2` 폰·에디터 시험까지 더한 지금:** PASS 14개, 일부 PASS 2개(SINGLE-13, SINGLE-15). 미실시와 FAIL은 없다. 새로 PASS가 된 것은 SINGLE-1, SINGLE-6, SINGLE-9, SINGLE-14, MULTI-1이다. 따로 세는 SINGLE-16은 PASS, SINGLE-17은 일부 PASS다. 자세한 내용은 각 항목의 결과에 있다.

**2026-12-23 KST, 버그 수정 빌드 `6139c000` 폰·에디터 시험:** 따로 세는 열 항목(SINGLE-18~24, MULTI-2~4) 중 PASS 9개, 미실시 1개(SINGLE-24). FAIL은 없다. SINGLE-24는 계정을 실제로 지우는 시험이라 사용자 확인을 기다린다. 위 16개 항목은 이 빌드로 다시 세지 않았다.

**2026-12-24 KST, 같은 빌드 `6139c000` 폰 시험:** 사용자 동의를 받아 SINGLE-24를 시험했고 PASS다. 이로써 따로 세는 열 항목(SINGLE-18~24, MULTI-2~4)은 모두 PASS이며 미실시와 FAIL은 없다.

시험을 마친 뒤 17:03:16에 계정 A로 다시 로그인해 두었다(`Interactive`, `Success` → `Step=Lobby, From=RetryButton`). **이어 적음 (2026-12-24 KST):** 계정 A는 그 뒤 SINGLE-24에서 삭제했다. 지금 폰은 새 계정 `PlayerId=3379987a525e9418`로 로그인돼 있다.

**새 빌드 폰 로그의 ERROR 줄:** 16:01 실행에서만 3건이고 나머지 실행은 0건이다. 3건은 별도 발견 1의 예외와 관측용 로그 `UAS-MOVE-AUTH verdict=FAIL`이다.

**별도 발견 1:** AI 대전을 시작할 때 `NullReferenceException`이 난다.
- 위치: `SuddenDeathHudUI.Awake` → `ApplyOutline` → TMP `outlineWidth`
- 확인한 경기 로그에 남았고, 경기는 끝까지 진행됐다.
- 서든데스 표시가 정상인지는 확인하지 못했다. 원인도 조사하지 않았다.
- 새 빌드 `44567d2`에서도 경기를 시작할 때 나고, 에디터에서도 난다. 경기는 진행됐다.
- 자세한 위치: `SuddenDeathHudUI.cs` 531줄 `ApplyOutline`(206줄 `Awake`에서 부른다). 폰에서는 그 아래가 `TMP_Text.set_outlineWidth` → `SetOutlineThickness`다.
- **이어 적음 (2026-12-23 KST):** 원인을 찾아 코드를 고쳤다(커밋 `364e6b4`). **수정·확인됨:** 코드 `6139c000`에서 SINGLE-18 PASS, 예외 0건.

**별도 발견 2:** 계정 삭제 실패 안내 창에 글자 없는 빨간 버튼이 함께 보인다.
- 원인: `ProfileView.ShowAlert`(`ProfileView.cs` 619줄 근처)가 버튼 두 개짜리 `ShowConfirm`을 취소 글자만 비워(`cancelLabel: string.Empty`) 부른다.
- 버튼 하나짜리 `UIManager.ShowAlert`가 이미 있다. 이번에는 고치지 않았다.
- **이어 적음 (2026-12-23 KST):** 코드를 고쳤다(커밋 `69ac1ba`). **수정·확인됨:** 코드 `6139c000`에서 SINGLE-19 PASS.

**별도 발견 3 (버그 수정 빌드 시험 중):** 멀티 경기 HUD의 남은 시간이 숫자에 따라 마지막 글자가 아랫줄로 밀린다.
- 예: 「09:4」와 「6」이 두 줄로 나뉜다. 폰과 에디터 모두 그렇다.
- 원인은 조사하지 않았고 고치지 않았다.

**별도 발견 4 (버그 수정 빌드 시험 중):** 첫 멀티 경기 뒤 로비로 돌아올 때 폰에 Lobby 나가기 실패 경고가 났다.
- 20:24:54, `LobbyManager`, `LobbyServiceException`, HTTP 404. 개발 빌드 콘솔이 화면 아래에 떴다.
- 진행에는 지장이 없었다. 원인은 조사하지 않았고 고치지 않았다.

---

로그 올리기: 작업명 play-games-login
