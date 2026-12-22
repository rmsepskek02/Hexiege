# Plan — 12/22 Play 업로드 준비: 서명·버전 설정, goro 로컬 수정 반영

## 이 문서는 무엇인가 (먼저 읽기)

내일(2026-12-22) Google Play에 앱을 올리기 전에 **저장소에서 할 수 있는 일**을 정리한 계획이다. 조사 내용은 [Research.md](Research.md)에 있다. 처음에는 네 가지를 계획했으나, 3번(전적 중복)은 사용자 지시로 이번 범위에서 뺐다(아래 3번 참고). 이번에 하는 일은 1·2·4번 세 가지다.

1. **goro 빌드 폴더에만 있던 필요한 수정을 저장소에 옮긴다.** 새 업로드 키로 Google 로그인이 되게 하는 설정 두 파일과, Unity 패키지·안드로이드 라이브러리 목록·스크립트 meta처럼 빠져 있던 파일이다. 그래야 어느 PC에서 받아 빌드해도 같은 결과가 나온다.
2. **빌드 설정을 출시용으로 맞춘다.** 빌드 번호를 규칙대로 2001로 올리고, 서명 키 별칭을 새 키 이름으로 바꾸고, 옛 키를 가리키던 경로는 **비워 둔다.** 옛 경로가 남아 있으면 실수로 옛 키로 서명된 빌드가 나올 수 있고, 새 키는 PC마다 놓인 위치가 달라 커밋할 공통 경로가 없기 때문이다. 빌드하는 PC에서 그때 키를 고른다.
3. ~~**전적이 두 번 세지거나 사라지는 버그를 고친다.**~~ **제외 — 다른 작업에서 수정, 사용자 2026-12-21**. 앱이 기록 도중 강제 종료되면 같은 경기가 두 번 세질 수 있고 드물게 기록이 빠질 수도 있다는 조사 결과는 [Research.md](Research.md) 5절에 다른 작업 참고용으로 남겨 둔다.
4. **값을 정하지 않아도 되는 작은 안전장치 두 개를 넣는다.** Google 로그인 대기 중 예외가 나도 화면이 멈추지 않게 하고, 12분 강제 판정에서 맵 정보를 못 읽으면 운영 로그를 남긴다.

계정 삭제·데이터 안전 선언·옛 키 정리·업로드 키 등록 상태는 claude.ai 웹 Claude(듀엣) 확인 결과를 기다리며 **이번 범위에 넣지 않는다**. 판정 규칙을 해석해야 하거나 숫자를 정해야 하는 항목도 사용자 결정 전까지 보류한다.

> **사용자 지시 원문(2026-12-21, 메인 세션 전달):** 「뮤즈가 올린 7건과 로컬수정사항 파악하고 너가 판단해서 작업 진행해 task 문서 작성하고」 · 「7건 모두 듀엣한테 넘겨서 확인해보고 듀엣에서 작업할수있는건 듀엣에서 작업하고 나머지 너가 작업하자」.
> 아래 P-1~P-4의 범위와 보류 구분은 이 지시에 따라 **메인 세션이 판단한 안**이다.
> **추가 지시(2026-12-21):** 「4번 전적 중복은 다른 작업에서 고치니 빼 줘」 → P-3은 이번 범위에서 제외한다.
> 브랜치 `claude/release-prep-1222`(worktree `/home/user/wt-release`), 기준 main `7c4b482f`. 행 번호는 이 HEAD 기준이다.

---

## ⚠️ 기존 로직 제거 (WORKFLOW [4] — 최상단 기술)

| 제거·변경 대상 | 안전한 근거 |
|---|---|
| ~~`MatchRecordService.cs` `FlushPendingAsync` 루프 끝 `if (changed) SaveQueue(queue);`(250행)~~ — **제외 — 다른 작업에서 수정, 사용자 2026-12-21**. 이번에는 이 줄을 건드리지 않는다 | (아래는 제외 전 근거, 다른 작업 참고용) 이 한 줄이 중복(강제 종료 시 미저장 반영 여러 건)과 유실 ①(들고 있던 목록으로 덮어쓰기)의 원인이다(Research 5절). 같은 저장을 **반영 성공마다 한 건씩** 하는 방식(P-3)으로 대체하므로 저장 자체가 없어지지 않는다. 주석 처리로 남겨 두고 [6] 사용자 확인 뒤 삭제한다(비활성화 우선) |
| `ProjectSettings.asset` `AndroidKeystoreName` 옛 키 경로 값 | 설정 값 변경이지 로직 삭제는 아니다. 되돌릴 경로는 git 이력(`7c4b482f`) |

---

## 0. 근거로 읽은 규칙

`GameSystemRules.md` 인덱스를 먼저 읽고 아래 원본을 열었다.

| 문서 · 위치 | 이 Plan에서 쓰는 곳 |
|---|---|
| `GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 4(전적 기록) — 「경기 식별자로 같은 경기를 두 번 세지 않는다(멱등)」 · 「실패하거나 기록 중 앱이 종료되면 다음 접속 때 다시 기록한다」 · 「강제 종료 패배」 | P-3(제외 — 다른 작업에서 수정, 사용자 2026-12-21) |
| `GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 3(시간 판정) — 12분 강제 판정 비교 순서 | P-4 ② (판정 순서는 바꾸지 않는다) |
| `GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 1 — 실패 기록 보관 | 보류 항목 7-2 |
| `AuthSystemRules.md` 「Google 로그인」 규칙 1(로그인 흐름) | P-1(새 업로드 키 OAuth), P-4 ①(실패 시 빈 결과로 로그인 실패 처리 흐름을 탄다) |
| [로그인 정리·버전 호환 Plan](../../2026-12-20/02_23_login-cleanup-version-compat/Plan.md) 9-2 — 빌드 번호 = 통신 번호 × 1000 + 출시 순번 | P-2 |

서명 키·OAuth·패키지 잠금 파일은 게임 규칙이 아니라 빌드 설정이라 GameSystemRules 근거가 없다(P-1, P-2의 키 항목).

---

## P-1. goro 로컬 수정 반영 (Research 4절)

메인 세션이 goro에서 확인한 diff 그대로 옮긴다.

| 파일 | 변경 |
|---|---|
| `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml` | `default_android_client_id` → `896888428641-0at9umkjmk9rengmli79iammhmjvg2tt.apps.googleusercontent.com` |
| `Assets/StreamingAssets/google-services-desktop.json` | `oauth_client` 맨 앞에 새 업로드 키 항목 1개 추가(`certificate_hash 9c19fba8b7fe5e842b1acd4f5158def53b3fd65a`). 기존 4개는 유지 |
| `Packages/packages-lock.json` | `com.unity.multiplayer.playmode 2.0.2` 항목 추가 |
| `ProjectSettings/AndroidResolverDependencies.xml` | `com.google.android.play:app-update:2.1.0` 추가 |
| `Assets/_Project/Scripts/Infrastructure/Auth/MppmPlayerProfile.cs.meta` (신규) | guid `226176e3a490d65489155e85226c31f1` |

- 효과: 새 업로드 키로 서명한 빌드에서 Google 로그인이 되고, Muse 발견 7의 「다른 PC의 google-services 사본이 낡음」도 함께 해결된다.
- 반영하지 않는 것: mainTemplate.gradle 주석 줄번호, `google-services-desktop.json.meta` guid 재생성, `.vscode`, DOTween·ProBuilder 줄바꿈, task 문서 `.meta` 50개·`VirtualProjectsConfig.json`. 마지막 두 가지는 출시와 무관해 **별도 제안**으로 남긴다.

## P-2. ProjectSettings 출시 설정 (Research 2·3절)

| 행 | 현재 | 변경 |
|---|---|---|
| 179 `AndroidBundleVersionCode` | 1 | **2001** |
| 276 `AndroidKeyaliasName` | `hexiege` | **`hexiege-upload`** |
| 275 `AndroidKeystoreName` | `'{inproject}: hexiege-release.keystore'` | **빈 값** |
| 146 `bundleVersion` | 0.1.0 | 유지 |

- **버전 코드 2001** — 규칙 9-2. 코드는 이미 맞다(`PlayAppUpdate.cs:83`·`96-105`, `GameProtocolVersion.Current = 2`). 코드 변경 없음.
- **키 경로를 비우는 이유**
  - 옛 키 경로가 남아 있으면 실수로 옛 키 서명 빌드가 나올 수 있다.
  - 새 키의 절대 경로가 PC마다 달라(goro `D:\Projects\Hexiege\keys`, 다른 PC `D:\Dmain\dev\Portfolio\Hexiege\keys`) 커밋할 공통 값이 없다. 프로젝트 밖 파일은 절대 경로로 저장된다(Research 2절, IL 확인).
- **빌드 PC 절차**: Player Settings → Publishing Settings에서 그 PC의 `keys\hexiege-upload.keystore`를 고르고 비밀번호를 입력한다. **이 로컬 변경은 커밋하지 않는다.**
- 키 경로가 비어 있을 때 빌드가 실패해 키 선택을 강제하는지는 **(추정)** — 빌드 PC에서 확인한다.
- 범위 밖 개선 제안(실행하지 않음): (C) 빌드 전처리 에디터 스크립트로 프로젝트 기준 `../keys/hexiege-upload.keystore` 절대 경로를 빌드 때 자동 지정. 새 파일이 필요해 이번 범위에 넣지 않는다.

## P-3. 전적 중복·유실 수정 — `MatchRecordService.cs` (Research 5절, 규칙 4) — 제외

> **제외 — 다른 작업에서 수정, 사용자 2026-12-21**: 「4번 전적 중복은 다른 작업에서 고치니 빼 줘」. 이번 브랜치에서는 `MatchRecordService.cs`를 수정하지 않는다. 아래 내용은 제외 전 계획으로, 다른 작업 참고용으로 남긴다.

1. **반영 성공마다 그 한 건만 저장된 대기열에서 빼고 즉시 저장한다.**
   - `FlushPendingAsync`에서 Cloud 반영이 성공(새로 기록 또는 이미 기록됨)할 때마다, 저장된 대기열을 **다시 읽어** 그 matchId만 빼고 바로 저장(`SaveQueue` = `PlayerPrefs.Save`)한다. 예: 헬퍼 `RemoveStoredRecord(matchId)`.
   - 루프 끝 `if (changed) SaveQueue(queue);`(250행)는 주석 처리로 비활성화한다(최상단 표).
   - 효과(중복): 저장되지 않은 반영은 언제나 마지막 1건뿐이고, 그 1건은 Cloud의 마지막 기록과 같아 다시 세지 않는다. 순서는 기존 실패 시 `break`로 지켜진다.
   - 효과(유실 ①): 들고 있던 목록으로 덮어쓰지 않으므로 그 사이 들어온 새 기록이 사라지지 않는다.
2. **`RecordConclusion`에서 대기열 저장을 진행 중 표시 삭제보다 먼저 한다.**
   - 현재 84행 `ClearInProgress` → 101행 `SaveQueue` 순서를 바꿔, 결과가 대기열에 저장된 뒤 진행 중 표시를 지운다.
   - 효과(유실 ②): 그 사이 강제 종료돼도 결과가 대기열에 남거나 진행 중 표시가 남는다. 둘 다 남는 경우는 다음 실행에서 `TryEnqueue`가 같은 matchId를 걸러 한 번만 기록된다(`MatchRecordPolicy.cs:172-187`).
   - 기록 대상이 아닌 결과(무승부 등)도 진행 중 표시는 지워야 한다(규칙 4 「강제 종료 패배」 — 정상 확정은 패배로 바뀌면 안 된다). 순서를 바꿀 때 이 경로가 빠지지 않게 한다.
- 범위 밖(바뀌지 않음): 여러 기기에서 같은 계정을 쓰는 경우.

## P-4. 발견 7 중 값 결정이 필요 없는 것 (Research 6절)

| 항목 | 이번에 하는 것 | 보류(사용자 결정) |
|---|---|---|
| 7-3 GPGS 콜백 | ① `FirebaseAuthService.Google.cs`의 두 콜백 본문(인증 결과, Server Auth Code 결과)을 try/catch로 감싸 예외 시 운영 로그를 남기고 `TrySetResult(string.Empty)` — 기존 「실패/취소 시 빈 문자열」 계약을 그대로 탄다 | 상한 시간(몇 초) — 계정 선택 화면 체류 시간이 포함돼 값 결정 필요 |
| 7-1 강제 판정 그리드 | ② `NetworkGameEndController.cs:647`에서 그리드 읽기 실패 시 **운영 Warn 로그만** 남긴다. 판정 정책(비교 순서·결과)은 바꾸지 않는다 | 실패 시 결과를 무승부로 할지, 타일 기준만 건너뛸지 — 규칙 3 결정 |
| 7-2 늦은 확인 실패 | 없음 | 늦게 도착한 실패를 셀지 — 규칙 1 해석 |

- 로그는 `GameLog` 경유, `key=value` 형식, 상태 변화 시점에만(LogRules §1.4·§1.14). 운영 로그에 필요한 이벤트 키는 LogRules §1.5를 따른다 — 기존 키(`GooglePlayGamesAuthFailed` 등)를 쓸지 새 키를 둘지는 game-programmer가 LogRules에 맞춰 정하고 보고한다.

---

## 5. 보류 — 듀엣 결과 대기

| Muse 발견 | 보류 이유 |
|---|---|
| 3 계정 삭제 | Play 정책 요구 범위 확인 필요 |
| 5 데이터 안전 선언 | 선언·개인정보처리방침과 포함 라이브러리 대조, AD_ID 확인 필요 |
| 6 옛 keystore·빌드 산출물 추적 해제 | 추적 해제 커밋을 받으면 각 PC에서 옛 키 파일이 지워진다. 옛 키가 Play 등록 업로드 키인지 확인 전 보류. **실행 전 백업 필수** |
| 1 업로드 키 등록 상태 | Play Console 확인 필요 |

## 6. 수정 파일 목록

| 파일 | 항목 |
|---|---|
| `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml` | P-1 |
| `Assets/StreamingAssets/google-services-desktop.json` | P-1 |
| `Packages/packages-lock.json` | P-1 |
| `ProjectSettings/AndroidResolverDependencies.xml` | P-1 |
| `Assets/_Project/Scripts/Infrastructure/Auth/MppmPlayerProfile.cs.meta` (신규) | P-1 |
| `ProjectSettings/ProjectSettings.asset` | P-2 |
| ~~`Assets/_Project/Scripts/Infrastructure/Cloud/MatchRecordService.cs`~~ | ~~P-3~~ 제외 — 다른 작업에서 수정, 사용자 2026-12-21 |
| `Assets/_Project/Scripts/Infrastructure/Auth/FirebaseAuthService.Google.cs` | P-4 ① |
| `Assets/_Project/Scripts/Infrastructure/Network/NetworkGameEndController.cs` | P-4 ② |

아키텍처 제약: 모두 Infrastructure 계층 안의 변경이다. `MatchRecordPolicy`(Application, 순수 C#)는 바꾸지 않는다. P-3 제외로 `MatchRecordService.cs`도 이번에는 바꾸지 않는다(2026-12-21).

## 7. 위험 요소

- **키 경로 빈 값**: 빈 값일 때 Unity가 빌드를 막는지, 디버그 키로 조용히 서명하는지 **미확인**. 빌드 PC에서 확인하고, 업로드 전 AAB 서명 지문을 새 키 SHA-1과 대조한다.
- **Play App Signing**: Play에서 설치한 앱은 앱 서명 키로 서명된다(추정, 웹 미확인). 앱 서명 키 SHA-1이 OAuth 목록에 없으면 Play 설치본에서 Google 로그인이 실패할 수 있다 — 사용자 확인 8절 1번.
- ~~**P-3 저장 횟수 증가**~~(제외 — 다른 작업에서 수정, 사용자 2026-12-21): 반영 성공마다 `PlayerPrefs.Save`를 부른다. 대기열은 보통 몇 건이라 부담은 작다(추정).
- ~~**P-3 테스트 없음**~~(제외 — 다른 작업에서 수정, 사용자 2026-12-21): 전적 정책 테스트가 저장소에 없어 자동 검증이 불가능하다. 정적 검토와 로그로 확인한다.

## 8. 검증

| 단계 | 방법 | 판정 |
|---|---|---|
| 컴파일 | 컨테이너 Unity 사본 배치 컴파일 | exit 0, `error CS` 0건 |
| 회귀 | 회귀 스위트 실행 | PASS(현재 24줄) |
| ~~P-3 정책 확인~~ | 제외 — 다른 작업에서 수정, 사용자 2026-12-21 | — |
| 빌드 PC(사용자 실기) | 새 키 선택 → AAB 빌드 → 서명 지문·versionCode 2001 확인 → 설치본 Google 로그인 | 지문 `9C:19:FB:…:D6:5A`, versionCode 2001, 로그인 성공 |

### 테스트 항목 ↔ 진단 로그 (WORKFLOW [4])

| 테스트 항목 | 로그 이름(카테고리·이벤트) | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| ~~전적 반영 후 즉시 대기열 저장~~ | 제외 — 다른 작업에서 수정, 사용자 2026-12-21 | — | — |
| ~~결과 저장 후 진행 중 표시 삭제~~ | 제외 — 다른 작업에서 수정, 사용자 2026-12-21 | — | — |
| GPGS 콜백 예외 | `Auth` / 운영 Warn(키는 P-4 참고) | 콜백 안 예외 발생 시 | `Stage=SignIn` 또는 `Stage=ServerAuthCode`, `Exception=…` — 정상 경로에서는 나오지 않아야 함 |
| 강제 판정 그리드 읽기 실패 | `Network` / 운영 Warn(키는 P-4 참고) | 12분 강제 판정 시 실패한 경우만 | 정상 경기에서는 나오지 않아야 함 |
| ~~강제 종료 중복 방지~~ | 제외 — 다른 작업에서 수정, 사용자 2026-12-21 | — | — |

존속 제안: 신규 Warn 두 개는 운영(`Ops`) 존속 — 실패 신호라 출시 빌드에도 남긴다. 최종 결정은 사용자.

## 9. 사용자 확인 목록

1. Play App Signing 앱 서명 키의 SHA-1이 Google 로그인 OAuth 목록(기존 4개 hash `5a0b7a5b…`, `d5484adf…`, `18e0325f…`, `4e427a39…`)에 있는가.
2. Play에 이미 올린 빌드가 있다면 그 빌드 번호(2001과 충돌 여부).
3. 옛 키 `hexiege-release.keystore`가 현재 Play에 등록된 업로드 키인가.
4. 보류 결정 항목: 7-1 실패 시 판정 정책, 7-2 늦은 실패 계수, 7-3 상한 시간.

---

## 변경 이력

- 2026-12-21: 사용자 지시 「4번 전적 중복은 다른 작업에서 고치니 빼 줘」에 따라 P-3(`MatchRecordService.cs` 수정)을 이번 범위에서 제외로 표시하고, 기존 로직 제거 표·근거 규칙 표·수정 파일 목록·위험 요소·검증표·로그 대응표의 관련 줄을 같은 방식으로 정리했다(삭제 아님). 조사 근거는 Research 5절에 남긴다.
