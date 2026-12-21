# Research — 12/22 Play 업로드 준비: Muse 발견 7건과 goro 빌드 폴더 로컬 수정 정리

## 이 문서는 무엇인가 (먼저 읽기)

2026-12-22에 Google Play에 앱 묶음(AAB)을 올리기로 했다. 그 전에 Muse가 goro PC에서 점검하고 **고쳐야 할 것 7건**을 보고했다([Muse 보고](../16_09_muse-test-report/Testcase.md) 「발견한 문제」). 또 실제 빌드를 하는 goro의 `Hexiege-main` 폴더에는 **저장소에 올라가지 않은 로컬 수정**이 몇 개 남아 있었다.

이 문서는 두 가지를 조사한 결과다.

1. **7건 각각이 실제로 어떤 상태인지** — 코드를 읽어 확인하고, 업로드 전에 꼭 해야 하는지, 사용자가 정해야 하는지, 나중에 해도 되는지를 나눈다.
2. **goro 로컬 수정 중 무엇을 저장소에 반영해야 하는지** — 새 업로드 키에 맞춘 Google 로그인 설정처럼 반영해야 하는 것과, Unity가 저절로 만든 의미 없는 변경을 가른다.

사용자는 이 7건을 claude.ai 웹 Claude(이하 「듀엣」)에게도 넘겨 확인해 보고, 듀엣에서 할 수 있는 것은 듀엣에서, 나머지는 Claude Code에서 하기로 했다. 그래서 웹 확인이 필요한 항목(계정 삭제 정책, 데이터 안전 선언, 업로드 키 등록 상태)은 듀엣 결과를 기다리며 보류한다. 실제로 무엇을 고칠지는 [Plan.md](Plan.md)에 적는다.

> **사용자 지시 원문(2026-12-21, 메인 세션 전달):** 「뮤즈가 올린 7건과 로컬수정사항 파악하고 너가 판단해서 작업 진행해 task 문서 작성하고」 · 「7건 모두 듀엣한테 넘겨서 확인해보고 듀엣에서 작업할수있는건 듀엣에서 작업하고 나머지 너가 작업하자」.
>
> - 브랜치 `claude/release-prep-1222`(worktree `/home/user/wt-release`), 기준 main `7c4b482f`. **행 번호는 이 HEAD 기준**이다.
> - goro 빌드 폴더 `D:\Projects\Hexiege\Hexiege-main`은 main `7c48411b` 기준이다(메인 세션 확인값).
> - 표기: **[확인]** = 코드·파일을 직접 읽음, **(추정)** = 근거가 간접적임, **미확인** = 확인 수단이 없었음.
> - 이 조사에서 외부 웹은 쓰지 않았다(CLAUDE.md 규칙 9). git은 읽기만 했다.

---

## 1. 한눈에 보기

| Muse 발견 | 요약 | 분류 | 담당 |
|---|---|---|---|
| 1 서명 키 | ProjectSettings가 옛 키 `hexiege-release.keystore`를 가리킴 | 업로드 전 필수 — 설정 변경 + 사용자 확인 | Claude Code(설정) + 사용자(Play 등록 상태) |
| 2 버전 코드 | `AndroidBundleVersionCode: 1`, 규칙은 2001 | 업로드 전 필수 — 숫자 변경 | Claude Code |
| 3 계정 삭제 | 앱 안에 계정 삭제 기능 없음 | Play 정책 확인 필요 | 듀엣 결과 대기 |
| 4 전적 중복 | 강제 종료 시 전적이 두 번 셀 수 있음(코드로 확인) + 유실 경로 2개 추가 발견 | ~~수정 권장~~ 제외 — 다른 작업에서 수정, 사용자 2026-12-21 (5절 조사 내용은 참고용으로 유지) | 다른 작업 |
| 5 선언 불일치 | 분석 라이브러리 포함 vs 데이터 안전 선언·개인정보처리방침 | Play 정책 확인 필요 | 듀엣 결과 대기 |
| 6 키·산출물 추적 | 옛 keystore와 빌드 산출물이 공개 저장소에서 추적 중 | 사용자 확인 후 진행 | 보류 |
| 7 기타 4건 | 강제 판정 그리드 실패 무시 · 늦은 확인 실패 폐기 · GPGS 콜백 막힘 · 다른 PC google-services 낡음 | 일부 최소 수정, 일부 사용자 결정 | Claude Code + 사용자 |

---

## 2. 발견 1 — 서명 키 [확인]

**현재 값** (`ProjectSettings/ProjectSettings.asset`)

| 행 | 값 |
|---|---|
| 146 | `bundleVersion: 0.1.0` |
| 179 | `AndroidBundleVersionCode: 1` |
| 275 | `AndroidKeystoreName: '{inproject}: hexiege-release.keystore'` |
| 276 | `AndroidKeyaliasName: hexiege` |
| 288 | `androidUseCustomKeystore: 1` |

- 옛 키 `hexiege-release.keystore`는 저장소 루트에서 추적 중이다(`git ls-files`).
- goro의 `Hexiege`·`Hexiege-main` 두 폴더 ProjectSettings도 같은 옛 키 값이고 버전 코드도 1이다(goro에서 읽기로 확인).
- 그런데 Muse는 2026-12-21 09:22에 만든 `upload.aab`가 **새 키로 서명됐다**고 보고했다. 그 AAB가 어떤 설정으로 만들어졌는지(저장 안 된 에디터 설정 등)는 **미확인**이고, 그 AAB의 versionCode도 **미확인**이다(ProjectSettings 기준이면 1 — 추정).

**`{inproject}:` 접두어의 뜻** — Unity 6000.3.5f2 `UnityEditor.Android.Extensions.dll`을 IL로 풀어 확인.
- Keystore 선택 창은 프로젝트 루트 아래 파일이면 루트 기준 상대 경로로, Preferences의 「Keystores Dedicated Location」 아래면 그 폴더 기준으로, 둘 다 아니면 **절대 경로 그대로** 저장한다.
- 따라서 `{inproject}:`는 「프로젝트 루트 기준」이다. 손으로 쓴 `../keys/...` 상대 경로를 받는지는 **미확인**이다.
- 새 키는 프로젝트 밖에 있고 PC마다 위치가 다르다 — goro `D:\Projects\Hexiege\keys`, 다른 PC `D:\Dmain\dev\Portfolio\Hexiege\keys`. 절대 경로를 커밋하면 다른 PC 빌드가 깨진다.
- 저장소 안에 키스토어를 코드로 지정하는 곳은 없다. `Assets`·`Tools`의 .cs에 `keystoreName`·`keyaliasName`·`BuildPipeline.BuildPlayer` 등이 없고, `Assets/Plugins/Android`에 signingConfig 재정의도 없다.

**새 업로드 키 지문** — goro `D:\Projects\Hexiege\keys\upload_certificate.pem` SHA-1 `9C:19:FB:A8:B7:FE:5E:84:2B:1A:CD:4F:51:58:DE:F5:3B:3F:D6:5A`(메인 세션이 goro에서 확인). 4절 goro 로컬 수정의 새 OAuth 항목 `certificate_hash`와 같다.

**사용자 확인이 필요한 것**
- 옛 키가 지금 Play에 등록된 업로드 키인지, 새 키로 교체 등록이 끝났는지(발견 1의 「등록 상태」, 듀엣 확인 대상).
- Play App Signing을 쓰면 Play에서 설치된 앱은 업로드 키가 아니라 **앱 서명 키**로 서명된다(추정, 웹 미확인). 그러면 Google 로그인 OAuth 목록에 앱 서명 키 SHA-1도 있어야 한다. 기존 OAuth 4개의 hash(`5a0b7a5b…`, `d5484adf…`, `18e0325f…`, `4e427a39…`) 중에 앱 서명 키가 있는지는 사용자가 Play Console에서 확인해야 한다.

## 3. 발견 2 — 버전 코드 [확인]

- 규칙: [로그인 정리·버전 호환 Plan](../../2026-12-20/02_23_login-cleanup-version-compat/Plan.md) 9-2 — 빌드 번호 = 통신 번호 × 1000 + 출시 순번. 프로토콜 2의 출시는 2001, 2002 …이고 「다음 출시부터 2001」이라고 적혀 있다.
- 코드는 이미 이 규칙대로다.
  - `Scripts/Infrastructure/PlayAppUpdate.cs:83` 나눗수 1000.
  - `PlayAppUpdate.cs:96-105` — 스토어 최신 빌드 번호 ÷ 1000이 내 통신 번호보다 크면 필수 업데이트.
  - `Scripts/Infrastructure/Network/LobbyManager.cs:49` `GameProtocolVersion.Current = 2`.
- 판정은 스토어 쪽 번호만 보므로 첫 업로드를 1로 해도 기능은 돌지만 규칙과 어긋난다. 2001로 올릴 때 코드에서 맞출 것은 없다.
- Play에 이미 올린 빌드가 있는지(번호 충돌)는 문서에서 찾지 못해 **미확인** — 사용자 확인.

## 4. goro `Hexiege-main` 로컬 수정 (메인 세션이 goro에서 직접 확인)

| 파일 | 변경 | 판단 | 근거 |
|---|---|---|---|
| `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml` | `default_android_client_id`를 `…-0at9umkj…`로 교체 | **반영** | 새 업로드 키용 OAuth 클라이언트다 |
| `Assets/StreamingAssets/google-services-desktop.json` | `oauth_client`에 1개 추가(`certificate_hash 9c19fba8…d65a`) | **반영** | 2절 새 업로드 키 SHA-1과 일치 |
| `Packages/packages-lock.json` | `com.unity.multiplayer.playmode 2.0.2` 항목 추가 | **반영** | manifest에는 이미 있는 패키지라 잠금 파일만 빠져 있었다 |
| `ProjectSettings/AndroidResolverDependencies.xml` | `com.google.android.play:app-update:2.1.0` 추가 | **반영** | mainTemplate.gradle에는 이미 있는 라이브러리다 |
| `Assets/_Project/Scripts/Infrastructure/Auth/MppmPlayerProfile.cs.meta` (untracked) | 새 파일, guid `226176e3a490d65489155e85226c31f1` | **반영** | 저장소에는 스크립트만 추적되고 meta가 없다 — PC마다 guid가 달라질 수 있다 |
| `Assets/Plugins/Android/mainTemplate.gradle` | 주석 속 줄번호 | 제외 | 저장소 쪽(10행)이 실제와 맞다 |
| `google-services-desktop.json.meta` | guid 재생성 | 제외 | 기존 guid를 유지해야 참조가 안 깨진다 |
| `.vscode`, DOTween·ProBuilder | 편집기 설정, 줄바꿈만 다름 | 제외 | 내용 변경 없음 |
| task 문서 `.meta` 50개 · `VirtualProjectsConfig.json` | Unity 자동 생성 | 제외(별도 제안) | 출시와 무관 |

- 이 변경은 Muse 발견 7의 「desktop-nq8ir46의 google-services 사본이 낡음(새 키 지문 없음)」도 해결한다. 저장소에 반영하면 다른 PC는 받아 오기만 하면 된다.
- 원본 diff 사본: scratchpad `goro-localmods.patch`, meta 사본 `MppmPlayerProfile.cs.meta`(메인 세션 보관).

## 5. 발견 4 — 전적 중복 기록 [확인]

**규칙**: `GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 4 — 경기 식별자로 같은 경기를 두 번 세지 않는다(멱등), 실패·종료 시 다음 접속에 다시 기록한다.

**실제 동작** (`Scripts/Infrastructure/Cloud/MatchRecordService.cs`)
- `FlushPendingAsync`(211-262)는 저장된 대기열을 메모리로 읽고(219) 한 건씩 Cloud Save에 반영한다. 성공하면 **메모리 목록에서만** 지우고(232-235), 로컬 저장은 루프가 끝난 뒤 한 번(250)만 한다.
- 서버 쪽 중복 방지는 `PlayerProfileService.cs:238-245` 한 곳으로, **마지막으로 기록한 경기 하나**(`lastRecordedMatchId`)만 기억한다.

**중복 시나리오**
1. 대기열에 A, B가 있다.
2. A 반영 → Cloud의 마지막 기록 = A. B 반영 → 마지막 기록 = B.
3. 250행 저장 전에 앱이 강제 종료된다. 로컬 대기열은 여전히 [A, B].
4. 다음 접속: A의 마지막 기록이 B라서 A를 또 센다 → 마지막 기록이 A가 되어 B도 또 센다.

대기열이 1건이면 안전하다(마지막 기록이 그 경기 자체라서).

**같은 자리에서 찾은 유실 경로 2개**
- (유실 ①) `FlushPendingAsync`는 Cloud 응답을 기다리는 동안 들고 있던 메모리 목록으로 250행에서 저장된 대기열을 **덮어쓴다**. 그 사이 `RecordConclusion`(96-101)이나 `RecoverStaleInProgress`(175-191)가 새 기록을 넣고 저장했다면 그 기록이 사라진다. 둘이 같은 잠금(`FlushGate`, 65행)을 쓰지 않기 때문이다. Cloud 응답이 아주 늦을 때 경기가 끝나야 하므로 확률은 낮다(추정).
- (유실 ②) `RecordConclusion`은 84행에서 진행 중 표시를 먼저 지우고, 101행에서 대기열을 저장한다. 그 사이 강제 종료되면 결과도 진행 중 표시도 남지 않아 **기록이 빠진다**.
- 오래된 진행 중 표시를 패배로 바꾸는 경로(175-191)는 대기열 저장 후 표시를 지우고, 같은 matchId는 `MatchRecordPolicy.cs:172-187` `TryEnqueue`가 걸러 주므로 문제 없다.

**테스트**: `MatchRecordPolicy`(순수 C#)를 검사하는 테스트·자가검증은 없다. `Tests/Editor`에는 `BalancingHarness.cs`, `JudgmentNetworkHarness.cs`만 있고, 하네스는 대기열 키를 지우기만 한다(`JudgmentNetworkHarness.cs:114-115`).

## 6. 발견 7 — 코드 3건 [확인]

**7-1. 12분 강제 판정에서 그리드 읽기 실패를 무시**
- `Scripts/Infrastructure/Network/NetworkGameEndController.cs:647`이 `TryGetTileCounts`의 성공/실패를 버린다. 실패하면 양쪽 타일이 0으로 같아져 본기지 체력 → 골드 → 킬 순 비교로 넘어간다(648-667).
- 10분 체크포인트(563)와 서든데스 점검(625)은 실패를 명시적으로 처리하는 것과 대조된다.
- 실패 조건은 그리드 서비스가 없거나 타일 수가 0일 때다(700-711). 경기 도중 그리드가 사라지는 경로는 찾지 못했다 — 출시 차단은 아니다(추정).
- 규칙 `GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 3은 비교 순서만 정하고 읽기 실패는 다루지 않는다. 실패 시 결과를 어떻게 할지는 규칙 결정이다.

**7-2. 끊김 구간이 끝난 뒤 도착한 인터넷 확인 실패를 버림**
- `Scripts/Application/Services/InGameLinkProbeSchedule.cs:325-351` `Complete`는 구간이 끝난 뒤 도착한 결과를 Stale로 처리해 실패 횟수에도, 다음 구간으로 넘기는 보관 값에도 넣지 않는다.
- 2026-11-26 설계에는 명시된 동작이었으나([인게임 이탈 판정 Plan](../../2026-11-26/10_31_ingame-leave-judgment/Plan.md)), 2026-12-17에 「정상 신호가 5초 유지될 때까지 실패 기록 보관」으로 규칙이 바뀌었다(`GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 1). 늦게 온 실패는 여전히 버려져, 끊겼다 붙기를 짧게 반복하면 실패가 쌓이지 않는 작은 틈이 남는다.
- 판정은 15초 연속 끊김에서만 나므로 영향은 제한적이다(추정). 늦게 온 실패를 셀지는 **규칙 해석**이다.

**7-3. GPGS 콜백에 상한 시간 없음**
- `Scripts/Infrastructure/Auth/FirebaseAuthService.Google.cs:71-114`가 콜백 결과를 기다리는데 상한이 없다. 호출하는 화면(`LoginSelectView.cs:102-139`, `ProfileView.cs:533-560`)은 로딩 표시를 켜고 버튼을 끈 채 기다린다.
- 플러그인은 인증·코드 발급 모두 성공·실패 콜백을 부르므로(`AndroidClient.cs:83-117, 184-209`, `PlayGamesPlatform.cs:321-333`) 정상 경로는 막히지 않는다.
- 실제로 남는 막힘: **우리 콜백 안(81-112)에서 예외가 나면** 결과가 영영 정해지지 않는다. 예: web client ID 미설정 시 `RequestServerSideAccess`가 던지는 `InvalidOperationException`(`AndroidClient.cs:190`). 예외를 잡아 빈 값으로 끝내는 것은 값 결정이 필요 없다.
- 상한 시간(몇 초)을 두는 것은 계정 선택 화면에 머무는 시간까지 포함되므로 사용자 결정이다. `AuthSystemRules.md`에는 타임아웃 규정이 없다.

## 7. 듀엣 확인 대기 · 보류 항목

| 항목 | 왜 보류인가 |
|---|---|
| 발견 3 계정 삭제 | Play 정책 요구 범위(앱 안 기능인지, 웹 요청 경로로 충분한지)는 웹 확인 대상 |
| 발견 5 데이터 안전 선언 | firebase-analytics 포함·Unity Analytics 켜짐·Crashlytics 없음과 선언·방침 문구 대조, AD_ID 병합 매니페스트 확인 — 웹·Play Console 확인 대상 |
| 발견 6 옛 keystore·빌드 산출물 추적 해제 | 추적 해제 커밋을 다른 PC가 받으면 **그 PC에서 옛 키 파일이 지워진다**. 옛 키가 지금 Play에 등록된 업로드 키인지 확인 전에는 하지 않는다. 실행 전 백업 필수. 사용자는 출시 전 정리하기로 결정한 상태(2026-12-15, Muse 보고) |
| 발견 1 업로드 키 등록 상태 | Play Console 확인 대상 |

## 8. 사용자에게 확인할 것

1. Play App Signing 앱 서명 키의 SHA-1이 Google 로그인 OAuth 목록(기존 4개 hash)에 있는가.
2. Play에 이미 올린 빌드가 있다면 그 빌드 번호.
3. 옛 키 `hexiege-release.keystore`가 현재 Play에 등록된 업로드 키인가(새 키로 교체 등록이 끝났는가).
