# Plan — 뮤즈 테스트 보고 발견 7건 처리 (2026-12-22)

## 무엇을 왜 하나 (쉬운 설명)

뮤즈 테스트에서 나온 7건 가운데 **저장소 안에서 고칠 수 있는 것**을 새 브랜치에서 고친다.
출시 준비에 바로 걸리는 것(서명 키 · 버전코드 · Play 정책의 계정 삭제)을 먼저 하고, 전적이 두 번 세어지는 문제와 경기 판정 · 로그인의 작은 결함을 이어서 고친다.
Play Console 양식 · 개인정보처리방침 · 비밀번호 · 다른 PC의 파일처럼 **사용자만 할 수 있는 일**은 끝의 「사용자 작업」에 모았다.
조사 근거는 [Research.md](Research.md).

- 브랜치: `claude/muse-findings-fixes` (main `7c4b482` 기준). main 병합은 사용자가 말할 때만.
- 이 환경에는 Unity가 없다. 모든 변경은 **컴파일 · 실행 미확인**이며 마지막 절의 확인 순서로 사용자가 확인한다.

## 🔁 계획 변경 (2026-12-22 01:22 KST — 범위 축소)

다른 작업(「헥시즈 클라우드」 세션, 브랜치 `claude/release-prep-1222`)이 같은 뮤즈 보고를 다루며 빌드 PC 로컬 수정 · 버전코드 2001 · 서명 설정 · 발견 4를 반영할 계획이라, 같은 줄을 두 번 고치지 않도록 나눴다(사용자 「시작해」, 2026-12-22 01:22 KST).

- **이 브랜치에서 한 것:** 3절 계정 삭제, 7-A 12분 판정, 7-C Google 로그인 대기 시간.
- **이 브랜치에서 빼고 넘긴 것:** 1절 서명 키 · 2절 버전코드 · 6절 추적 해제(그쪽 또는 업로드 키 확인 뒤), 4절 전적 중복(아침에 그쪽 브랜치를 보고 다시 정함). 4절 수정안은 패치로 남겼다(`/mnt/project-files/hexiege-muse-findings/finding4-matchrecord-flush.patch`, 저장소 밖 공유 폴더).
- **3절에서 바꾼 것:** `MatchRecordService.ForgetOwnerAsync`(삭제한 계정의 로컬 대기 항목 정리)는 4절과 같은 파일이라 넣지 않았다. 남은 대기 항목은 계정 식별자가 달라 다른 계정 전적에 들어가지 않는다(AuthSystemRules 「계정 삭제」 규칙 6). 따라서 진단 로그 표의 T6 은 이번 브랜치 대상이 아니다. *(2026-12-26: 4절은 따로 진행해 시험까지 마쳤다 — 4절 「시험 결과」.)*
- 1 · 2절의 서명 설정은 헥시즈 클라우드가 상대 경로(`../keys/…`) 지정을 검토 중이다. 새 키 지문이 Play 등록 업로드 키(`9C:19:…:D6:5A`)와 같은지는 아직 확인 전이다.

## 🔁 계획 변경 2 (2026-12-22 08:4x KST — 두 브랜치 합침)

사용자 「추천대로 합쳐」(2026-12-22 08:42 KST): `claude/release-prep-1222` 를 main 에 먼저 병합하고, 이 브랜치에 새 main 을 합쳤다. 겹친 파일 2개는 이렇게 합쳤다.

- `FirebaseAuthService.Google.cs`: 이 브랜치의 단계별 제한 시간(120초/20초, D4) + release-prep 의 콜백 예외 처리(`Reason=CallbackException`). 호출 자체가 던지는 예외도 실패로 끝낸다.
- `NetworkGameEndController.cs`: 이 브랜치의 3초 재시도 → 무승부(D2) + release-prep 의 운영 로그 키 `MatchForcedJudgmentGridUnavailable`(무승부로 끝낼 때 한 번). 그 키의 설명(`ILogSink.cs`)도 새 동작에 맞게 고쳤다.
- 서명 · 버전코드 2001 은 main(release-prep)의 설정을 그대로 쓴다 — 키 경로는 빈 값이라 빌드 PC Inspector 에서 지정한다. 1 · 2 · 6절은 이 브랜치 범위가 아니다.
- D3(늦게 도착한 확인 실패)은 사용자도 추천안(세지 않음)으로 정했다 — 코드 변경 없음.

---

## ⚠️ 기존 로직 제거 · 비활성화 (WORKFLOW [4] 규칙 — 최상단 기재)

| 위치 | 하는 일 | 제거해도 안전한 근거 | 방식 |
|---|---|---|---|
| `MatchRecordService.FlushPendingAsync` 끝의 `if (changed) SaveQueue(queue);` | 대기열을 반복 끝에 한 번 저장 | 같은 일을 항목마다 하는 새 저장(4절)이 대신한다. 끝 저장이 남으면 새 결과를 지우는 문제(Research 4절 추가 발견)가 그대로 남는다 | 주석 처리 |
| `NetworkGameEndController.JudgeForced` 첫 줄 `_forcedJudged = true;` 와 반환값을 버리는 `TryGetTileCounts(...)` 호출 | 타일을 못 읽어도 판정 | 읽기 성공을 확인한 뒤에만 판정하는 새 순서(7-A)가 대신한다 | 주석 처리 후 새 줄 |
| `FirebaseAuthService.RequestGoogleServerAuthCodeAsync` 의 `return tcs.Task;` | 콜백을 끝없이 기다림 | 시간 제한을 둔 대기(7-C)가 같은 결과를 돌려주고, 제한을 넘기면 「취소」와 같은 빈 값을 돌려준다 | 주석 처리 후 새 줄 |

`.gitignore` · 추적 해제(6절)는 파일을 지우지 않는다(작업 폴더에는 남음, git 추적만 멈춤).

---

## 정해 주셔야 할 것 (추천안으로 구현하고, 바꾸시면 고친다)

| # | 질문 | 추천 | 다른 안 |
|---|---|---|---|
| D1 | 계정 삭제 순서 | **실계정(Google · 이메일): Firebase 계정 먼저 → 성공하면 Cloud Save 데이터 → UGS 계정.** 게스트: Cloud Save → UGS 계정 → Firebase(실패해도 진행). 이유: Firebase가 「최근 로그인 필요」로 거부하는 일이 흔한데, 실계정은 먼저 시도해야 그때 아무것도 지워지지 않은 채 「다시 로그인 후 삭제」로 깨끗하게 다시 할 수 있다. 게스트는 다시 로그인할 수 없으므로 데이터부터 지운다(게스트 Firebase 익명 계정에는 개인 데이터가 없다) | 모든 계정을 데이터 먼저 지우기 — 실계정이 재로그인하면 새 UGS 계정이 생겨 닉네임 만들기부터 다시 해야 삭제 버튼에 닿는다 |
| D2 | 12분 판정 때 타일을 못 읽으면 | **3초 동안 매 프레임 다시 읽고, 그래도 못 읽으면 무승부**(전적 미반영) | 남은 기준(성 체력 → 골드 → 킬)으로 판정 — 지금처럼 타일이 많은 쪽이 질 수 있다 |
| D3 | 신호가 돌아온 뒤 도착한 인터넷 확인 실패 | **지금대로 기록만 하고 이어받지 않는다.** 이유: 그 확인은 신호가 돌아온 뒤에 끝나 어느 순간 실패했는지 알 수 없고, 넣으면 진짜로 다시 붙은 사람이 다음 짧은 끊김에서 이탈자로 판정될 수 있다. 지금 코드 머리말(21행)도 이 동작을 적어 둔 설계다 | 5초 안에 다시 끊기면 실패로 이어받는다 — 끊겼다 붙기 악용은 더 막지만 오판 위험이 생긴다 |
| D4 | Google 로그인 대기 시간 | **계정 선택 단계 120초, 인증 코드 단계 20초.** 넘기면 「로그인 취소」와 같은 안내 | 더 짧게(60초/15초) — 계정 고르는 사람이 느리면 끊긴다 |
| D5 | 발견 5(분석 라이브러리) | **이번 브랜치에서는 코드를 바꾸지 않는다.** 아래 5절의 두 안 중 고르시면 따로 한다 | — |

---

## 1. 서명 키 (발견 1) — 규칙 근거: 출시 설정(게임 규칙 아님, GameSystemRules 해당 없음)

- `ProjectSettings/ProjectSettings.asset`
  - `AndroidKeystoreName: '{inproject}: hexiege-release.keystore'` → `AndroidKeystoreName: D:/Projects/Hexiege/keys/hexiege-upload.keystore`
  - `AndroidKeyaliasName: hexiege` → `hexiege-upload`
- 프로젝트 밖 키는 Unity가 절대 경로로 저장한다. 표기는 Unity가 실제로 쓰는 형식과 다를 수 있어 확인 순서 1에서 Player Settings 화면으로 확인한다.
- 키가 다른 경로에 있는 PC는 Player Settings에서 다시 지정해야 한다(그 PC의 ProjectSettings 변경은 커밋하지 않는다).

## 2. 버전코드 (발견 2) — 근거: [2026-12-20 Plan](../../2026-12-20/02_23_login-cleanup-version-compat/Plan.md) 빌드 번호 규칙

- `AndroidBundleVersionCode: 1` → `2001`. `bundleVersion: 0.1.0` 은 그대로 둔다(규칙 대상 아님, 바꾸려면 말씀).

## 3. 앱 안 계정 삭제 (발견 3) — 근거: AuthSystemRules 로그아웃 규칙(306행~)과 같은 위치 · 같은 세션 처리, [SettingsUI](../../../GameSystemRules/GameSystemRules_SettingsUI.md) 「인게임 프로필에서는 계정 조작을 제공하지 않는다」(로비에만 둔다), [UI 규칙](../../../GameSystemRules/GameSystemRules_UI.md) 로딩 L-3·L-4

화면 흐름(로비 설정 탭):
1. 「로그아웃」 아래에 같은 모양의 「계정 삭제」 버튼이 보인다.
2. 누르면 확인 창: 「계정을 삭제하면 닉네임과 전적이 모두 지워지고 되돌릴 수 없어요. 삭제할까요?」 [삭제] [취소].
3. [삭제] → 로딩 「계정 삭제 중...」 → 성공하면 로그인 화면으로 간다.
4. Firebase가 「최근 로그인 필요」로 거부하면(실계정): 아무것도 지우지 않고 「보안을 위해 다시 로그인한 뒤 계정 삭제를 한 번 더 눌러 주세요.」 알림 → 로그아웃 → 로그인 화면.
5. 중간에 실패하면 무엇이 남았는지에 맞는 문구를 보이고 화면에 머문다(다시 누르면 남은 단계부터 이어서 지운다).

파일별 변경:
- `Application/Interfaces/IUgsAuthenticationService.cs` — `Task DeleteAccountAsync()` 추가.
- `Infrastructure/Auth/UgsAuthenticationService.cs` — `AuthenticationService.Instance.DeleteAccountAsync()` 전달(시그니처 컴파일 확인 필요).
- `Application/Interfaces/IPlayerProfileService.cs` — `Task DeleteAllPlayerDataAsync()` 추가.
- `Infrastructure/Cloud/PlayerProfileService.cs` — 키 8개를 `CloudSaveService.Instance.Data.Player.DeleteAsync(key)` 로 하나씩 지운다(시그니처 컴파일 확인 필요). 없는 키 삭제가 오류인지 모르므로 키별로 「없음」 오류는 성공으로 본다 — 판정 방법은 컴파일 때 SDK 예외 형식 확인 후 정한다(못 가리면 실패로 보고 다시 시도하게 한다).
- `Application/UseCases/AccountDeletionUseCase.cs` (새 파일) — D1 순서로 실행하고 결과(`Deleted` / `NeedsRelogin` / `Failed` + 단계)를 돌려준다. 끝에 UGS 세션 정리(`SignOutCurrentSession(clearCredentials: true)`)와 Firebase 로그아웃.
- `Infrastructure/Cloud/MatchRecordService.cs` — `ForgetOwnerAsync(ownerId)` 추가: 이 계정 OwnerId 의 대기 항목과 진행 중 표시를 지운다(FlushGate 안에서).
- `Presentation/UI/Views/Lobby/Profile/ProfileView.cs` — `_deleteAccountButton`(선택 연결) 추가. 비어 있으면 `_logoutButton` 을 같은 부모에 복제해 바로 아래에 두고 글자를 「계정 삭제」로 바꾼다(씬 파일 편집 없음 — 로그아웃 버튼은 세로 정렬 그룹 안이라 자동 배치된다). 클릭 처리 · 확인 창 · 로딩 · 결과 문구.
- `Assets/_Project/Docs/AuthSystemRules.md` — 「계정 삭제」 절 신설(위치 · 확인 창 · 지우는 데이터 · 순서 · 재로그인 · 실패 처리).

## 4. 전적 중복 기록 (발견 4) — 근거: [Network 규칙 4](../../../GameSystemRules/GameSystemRules_Network.md) 멱등 · 재기록

- `MatchRecordService.FlushPendingAsync`: 항목 하나를 반영할 때마다 **저장된 대기열을 다시 읽어 그 경기만 빼고 바로 저장**한다(`RemoveStoredRecord(matchId)` 새 메서드). 반복 끝의 한 번 저장은 주석 처리.
  - 강제 종료돼도 반영됐는데 남는 항목은 많아야 1건이고, 그 1건은 서버의 마지막 기록 식별자와 같아 건너뛴다 → 두 번 세지 않는다.
  - 다시 읽고 바로 저장하므로(사이에 기다림 없음) 반영 중 새로 들어온 결과를 지우지 않는다(추가 발견 해결).
- 서버 데이터 형식은 바꾸지 않는다.

### 시험 결과 (2026-12-26 KST)

**Note10 개발 빌드와 에디터로 시험해 PASS.** 보통 경기 한 판과, 전적을 올리는 도중 앱을 강제 종료하는 경우(1회) 모두 중복과 누락이 없었다. 자세한 결과와 확인하지 않은 것은 [Testcase](Testcase.md)의 MULTI-2 · MULTI-4에 있다.

- **코드 상태:** 브랜치 `claude/matchrecord-keystore-cleanup`의 커밋 `161c979e` 내용을 main `2a40192d` 위 작업 폴더에 손으로 얹었다(`MatchRecordService.cs` 하나, +30/-1). **main 반영 2026-12-26.** main에 있던 계정 변경 시 중단 검사와 `OwnerIdForNewRecord`는 그대로 두었다.
- 같은 브랜치의 `7337d67e`(6절의 옛 키 · 빌드 산출물 추적 해제)는 가져오지 않았다.

**남은 일**
1. 임시 로그 `[MUSE-1222] MatchRecordFlushSaved`와 주석 처리한 옛 저장 줄 정리 — 아직 남아 있다.
2. `LobbyLoginGate.cs`의 `FlushRecordsIfOwed` 주석(「올리는 중 새 기록이 덮여 사라질 수 있다」는 설명)이 이 수정으로 맞지 않게 됐다. 고치지 않았다.
3. **별도 의심 문제(코드로만 확인, 재현 안 함, 미수정):** Client에서 15초 이탈 판정이 나오기 전에 NGO 연결이 먼저 내려가면 `NetworkGameEndController.OnNetworkDespawn`이 전적 구독을 먼저 해제한다. 그러면 이긴 경기가 전적에서 빠지거나 다음 실행 때 패배로 기록될 수 있다.
   - **이어 적음 — 2026-12-26 재현·수정 완료:** 실제로 일어나는 문제였고, 고친 뒤 시험을 통과했다(main 반영 2026-12-26). [이긴 경기 전적 누락 Plan 8절](../../2026-12-26/13_31_won-match-record-loss/Plan.md#8-결과-2026-12-26-kst)

## 5. 선언 불일치 (발견 5) — 코드 변경 없음, 선택지만

- **A안(추천: 빠름) 그대로 두고 선언을 맞춘다.** firebase-analytics 가 들어 있다는 전제로 Play 데이터 안전 양식 · 개인정보처리방침을 고친다. AD_ID 포함 여부는 빌드된 앱의 병합 매니페스트로 확인해 양식의 「광고 ID」 항목을 맞춘다.
- **B안 빼기.** Gradle 템플릿에서 firebase-analytics 를 제외하고 매니페스트에서 AD_ID 를 제거한다. Firebase Auth 가 analytics 없이 동작하는지 실기 확인이 필요하고, EDM4U 가 다시 넣지 않게 설정해야 한다.
- Unity 쪽: Unity Analytics 는 이미 꺼져 있다. 엔진 진단(`m_EngineDiagnosticsEnabled`) · `submitAnalytics` 를 끌지는 Unity 문서 확인 뒤 정한다.

## 6. 옛 키 · 빌드 산출물 추적 (발견 6) — 근거: 2026-12-15 사용자 결정(출시 전 정리)

- `.gitignore` 에 추가: `*.keystore`, `*.jks`, `*_BackUpThisFolder_ButDontShipItWithYourGame/`, `*_BurstDebugInformation_DoNotShip/`.
- 추적 해제(`git rm --cached`, 파일은 남김): `hexiege-release.keystore`, `Build_BackUpThisFolder_ButDontShipItWithYourGame/`(717), `Hexiege_BurstDebugInformation_DoNotShip/`(1).
- ⚠️ 이 커밋을 다른 PC가 받으면 그 PC 작업 폴더에서 위 파일들이 지워진다. **옛 키를 보관하려면 병합 전에 각 PC에서 `hexiege-release.keystore` 를 다른 곳에 복사**해 두셔야 한다.
- git 기록에서 옛 키를 지우는 기록 재작성은 하지 않는다(사용자 결정 사항).

## 7. 기타 (발견 7)

- **7-A (D2)** — 근거: [Network 규칙 3](../../../GameSystemRules/GameSystemRules_Network.md) 12분 강제 판정 「타일 수 → …」. `JudgeForced` 는 타일을 읽은 뒤에만 판정한다. 실패하면 `_forcedReadFailSinceSec` 에 첫 실패 시각을 적고 다음 프레임에 다시 부른다. 3초가 지나도 실패면 무승부(`MatchEndCause.Draw`, 승자 Neutral). 재경기 초기화(445~447행)에 새 필드 초기화 추가.
- **7-B (D3)** — 추천안이면 코드 변경 없음. 다른 안을 고르시면 `InGameLinkProbeSchedule.Complete` 에 이어받기 추가.
- **7-C (D4)** — `RequestGoogleServerAuthCodeAsync` 를 단계별 시간 제한으로 감싼다. 제한을 넘기면 운영 Warn(`GooglePlayGamesAuthFailed`, `Stage=Timeout`) 후 빈 값(=취소와 같은 안내). 늦게 온 콜백은 무시하고, 계정 선택이 늦게 성공해도 인증 코드 요청을 하지 않는다.
- **7-D** — 사용자 작업(다른 PC의 google-services 사본을 저장소 최신 파일로 교체).

---

## 테스트 항목 ↔ 진단 로그 (WORKFLOW [4] 규칙)

로그 이름 앞에 `[MUSE-1222]` 를 붙여 한 번에 찾게 한다. 존속 제안: 계정 삭제 단계 로그 = 개발(되돌릴 수 없는 조작이라 남김), 나머지 = 임시(사용자 테스트 통과 뒤 삭제).

| 테스트 항목 | 로그 이름 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| T1 서명 키 · 버전코드 | (로그 없음 — 빌드 설정) | — | Player Settings 화면, Play Console 표시 2001 |
| T2 계정 삭제(게스트) | `AccountDelete` | 단계마다 | `Stage=CloudSave/Ugs/Firebase, Result=Ok` 후 `Result=Deleted` |
| T3 계정 삭제(실계정, 방금 로그인) | `AccountDelete` | 단계마다 | `Stage=Firebase, Result=Ok` → `CloudSave Ok` → `Ugs Ok` → `Deleted` |
| T4 계정 삭제(실계정, 오래된 로그인) | `AccountDelete` | Firebase 거부 | `Stage=Firebase, Result=NeedsRelogin`, 다른 Stage 로그 없음 |
| T5 삭제 뒤 같은 Google 계정 로그인 | (기존 로그인 로그) | 로그인 | 닉네임 만들기 화면이 나옴(새 계정) |
| T6 전적 대기열 항목별 저장 | `MatchRecordFlushSaved` | 항목 반영 직후 | `MatchId=..., Remaining=n` 이 항목마다 한 줄 |
| T7 12분 판정 타일 읽기 실패 | `ForcedJudgeReadFail` | 실패 · 재시도 · 3초 초과 | `Retry=true` … `GiveUp=true, Winner=Neutral` (정상 경기에선 안 나옴) |
| T8 Google 로그인 시간 제한 | `GpgsTimeout` | 제한 초과 | `Stage=SignIn/ServerAuthCode, LimitSec=120/20` (정상 로그인에선 안 나옴) |

T7 · T8 은 실패 상황을 일부러 만들기 어렵다 — 정상 경기 · 정상 로그인에서 **로그가 나오지 않는 것**과 코드 읽기로 판정한다.

---

## 사용자 작업 (저장소 밖)

1. 이미 만든 `upload.aab` 의 버전코드 확인. **1이면 Play 가 받지 않는다**(2026-06-27 에 1을 이미 올림) → 2001로 다시 빌드. 새 키 SHA-1 이 Play 에 등록된 업로드 키(`9C:19:FB:…:D6:5A`)와 같은지 확인 — 다르면 업로드 키 재설정 승인 전까지 올릴 수 없다.
2. 다시 빌드할 때 키 비밀번호 입력, 다른 PC는 키 경로 다시 지정.
3. Play Console: 계정 삭제 요청 웹 링크 입력(앱 안 삭제와 별도로 필요), 데이터 안전 양식 갱신.
4. 발견 5 A안/B안 선택, 개인정보처리방침 수정.
5. 병합 전 각 PC에서 `hexiege-release.keystore` 백업, 원하시면 git 기록 재작성 결정.
6. desktop-nq8ir46 의 google-services 사본 교체.

## 확인 순서 (브랜치를 받은 뒤)

1. Unity 열기 → 컴파일 오류 0 확인(특히 `DeleteAccountAsync` · `Data.Player.DeleteAsync` 시그니처).
2. Player Settings → Publishing Settings: 키 경로 · 별칭 `hexiege-upload` · Bundle Version Code 2001.
3. 로비 설정 탭에 「계정 삭제」 버튼이 로그아웃 아래 같은 모양으로 보이는지.
4. 테스트 계정으로 T2 → T3 → T4 순서(실제 계정은 쓰지 말 것 — 되돌릴 수 없음).
5. MPPM 멀티 한 판 → 전적 1 증가 · T6 로그 확인.
6. Google 로그인 정상 동작(T8 로그 없음).
