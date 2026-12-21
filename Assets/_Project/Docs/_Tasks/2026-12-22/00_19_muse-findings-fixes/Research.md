# Research — 뮤즈 테스트 보고 발견 7건 조사 (2026-12-22)

## 무엇을 왜 하나 (쉬운 설명)

2026-12-21 뮤즈 테스트 보고([Testcase](../../2026-12-21/16_09_muse-test-report/Testcase.md)) 「발견한 문제」 7건을 하나씩 코드에서 확인했다.
이 문서는 **지금 코드가 실제로 어떻게 되어 있는지**와 **각 건을 누가 처리할 수 있는지**(저장소에서 고칠 수 있는 것 / 사용자만 할 수 있는 것)를 정리한다.
고치는 방법은 [Plan.md](Plan.md)에 있다.

- 기준: main `7c4b482`. 이 환경에는 Unity가 없어 컴파일·실행 확인은 못 했다.
- 사용자 요청(2026-12-22 00:09 KST): 「뮤즈 보고의 발견 7건에 대해서 작업을 진행할건데 너가 할수있는건 너가 진행하면 좋겠어」, 00:14 「진행해 주세요」(task 문서 작성 + 새 브랜치 커밋·푸시).

---

## 한눈에 보기

| # | 발견 | 코드 확인 결과 | 저장소에서 고칠 수 있나 | 사용자만 할 수 있는 것 |
|---|---|---|---|---|
| 1 | 서명 키가 옛 keystore | 사실 | ProjectSettings 경로·별칭 변경 | 비밀번호 입력, 다른 PC 키 위치 |
| 2 | 버전코드 1 | 사실 | 2001로 변경 | 이미 만든 AAB의 코드 확인 |
| 3 | 앱 안 계정 삭제 없음 | 사실 | 삭제 기능 추가 | Play Console 계정 삭제 웹 링크·데이터 안전 양식 |
| 4 | 전적 중복 기록 | 사실 + 결과 유실 경로 1건 추가 발견 | 대기열 저장 방식 수정 | 없음 |
| 5 | 선언 불일치 | 일부 사실(Unity Analytics는 꺼져 있음) | 선택에 따라 가능 | 선택, 데이터 안전 양식, 개인정보처리방침 |
| 6 | 옛 키·빌드 산출물 추적 | 사실 | 추적 해제 + .gitignore | git 기록에서 지우기(기록 재작성) |
| 7 | 기타 4건 | 3건 코드 사실, 1건은 PC 파일 | 코드 3건 | 다른 PC의 google-services 사본 교체 |

---

## 1. 서명 키 (발견 1)

- `ProjectSettings/ProjectSettings.asset:275` `AndroidKeystoreName: '{inproject}: hexiege-release.keystore'`, `:276` `AndroidKeyaliasName: hexiege`, `:288` `androidUseCustomKeystore: 1`.
- 옛 키 `hexiege-release.keystore` 는 저장소 루트에 있고 git 추적 중이다(발견 6).
- 뮤즈 보고: 2026-12-21 09:22에 만든 `upload.aab` 는 새 키(`hexiege-upload`)로 서명돼 있다. 저장소 설정과 다르므로 빌드한 PC에서 설정을 로컬로 바꿔 빌드한 것으로 보인다(보고 「Hexiege-main의 기존 로컬 수정(9파일)」). 그 9파일의 내용은 저장소에서 볼 수 없다.
- 키 파일이 프로젝트 밖(`D:\Projects\Hexiege\keys\`)에 있으면 Unity는 `{inproject}:` 없이 절대 경로로 적는다. 그래서 이 설정은 PC마다 키 위치가 같아야 맞는다. 정확한 표기(슬래시 방향)는 Unity에서 한 번 지정해 보는 것이 가장 확실하다.
- 비밀번호(`AndroidKeystorePass` 등)는 ProjectSettings 에 저장되지 않으므로 빌드할 때마다 사용자가 넣는다.

## 2. 버전코드 (발견 2)

- `ProjectSettings.asset:179` `AndroidBundleVersionCode: 1`, `:146` `bundleVersion: 0.1.0`.
- 규칙: 빌드 번호 = 통신 규약 번호 × 1000 + 출시 순번 → 프로토콜 2의 첫 출시 = 2001 ([2026-12-20 Plan](../../2026-12-20/02_23_login-cleanup-version-compat/Plan.md) 202행·237행).
- 코드 영향: `Infrastructure/PlayAppUpdate.cs:96-104` `ProtocolOfVersionCode(code) = code / 1000`, 스토어 쪽 값이 `GameProtocolVersion.Current(2)` 보다 크면 필수 업데이트. 스토어에 1이 올라가도 1/1000 = 0 이라 **필수 업데이트로 잘못 뜨지는 않는다.** 다음 출시(2001)와도 충돌하지 않는다(2001 > 1).
- 다만 규칙과 어긋나고, Play는 같은 버전코드를 두 번 받지 않으므로 예전에 1로 올린 빌드가 있으면 거부된다. 예전 업로드 여부는 저장소에서 알 수 없다.
- 이미 만든 `upload.aab` 의 버전코드는 이 환경에서 볼 수 없다. Play Console 출시 화면에 올리면 표시된다.
- **2026-12-22 01:09 KST 추가(다른 작업에서 Play Console 확인, 채널 세션 전달):** 지금까지 올라간 번들은 2026-06-27 versionCode 1 하나뿐이다 → **versionCode 1 은 이미 쓰여 다시 올릴 수 없다.** `upload.aab` 가 1이면 2001로 다시 빌드해야 한다.
- 같은 확인: Play 앱 서명 켜짐, 등록된 업로드 키 SHA-1 `9C:19:FB:A8:B7:FE:5E:84:2B:1A:CD:4F:51:58:DE:F5:3B:3F:D6:5A`, 진행 중인 업로드 키 재설정 없음. 새 키(`hexiege-upload`)의 SHA-1 이 이 값과 다르면 재설정 승인 전까지 Play 가 새 키 번들을 받지 않는다. 새 키 SHA-1 은 사용자가 확인 중이다.
  - 참고(저장소 기록): 2026-06-27 로그인 디버깅 기록은 옛 키 `hexiege-release.keystore` 로 서명한 APK 의 SHA-1 을 `18:E0:32:5F:…` 로 적었다([ImplementationVerificationHistory](../../../History/ImplementationVerificationHistory.md) 3029행). `Assets/google-services.json` 에는 `9c19fba8…` 와 `18e0325f…` 가 모두 들어 있다. 옛 키 파일은 PKCS12 라 비밀번호 없이는 이 환경에서 지문을 읽지 못했다.

## 3. 앱 안 계정 삭제 (발견 3)

- 지금 있는 삭제는 `LoginUseCase.DeleteCurrentUnverifiedEmailUserAsync`(`Application/UseCases/LoginUseCase.cs:374`) 하나다. 이메일 인증 전 가입만 취소하며 인증된 계정은 거부한다.
- `FirebaseAuthService.DeleteCurrentUserAsync`(`Infrastructure/Auth/FirebaseAuthService.cs:346`)는 Firebase 사용자만 지운다. UGS 쪽 삭제 래퍼는 없다(`IUgsAuthenticationService` 에 delete 없음).
- 계정과 묶인 서버 데이터: UGS Cloud Save Player Data 키 8개(`PlayerProfileService.cs:49-63` — nickname, nicknameCode, totalGames, wins, losses, lastSessionEndAt, hasUsedFreeNicknameChange, lastRecordedMatchId). Firestore·Realtime DB 없음. Leaderboards 는 읽기만 하고 점수를 넣지 않는다(`LeaderboardService.cs`). Cloud Code 는 패키지만 있고 쓰는 코드 없음.
- 계정과 묶인 로컬 데이터: PlayerPrefs `Hexiege.MatchRecord.Pending.v1`(항목마다 UGS PlayerId 가 OwnerId 로 붙음), `Hexiege.MatchRecord.InProgress.v1`, UGS SDK 가 저장한 세션.
- 계정 연결 구조: 게스트 = Firebase 익명 + UGS 익명 로그인, Google·이메일 = Firebase ID 토큰으로 UGS OIDC(`oidc-firebase`) 로그인(`LoginUseCase.BridgeToUGSAsync` :479~). Firebase 사용자만 지우면 UGS 플레이어와 Cloud Save 데이터는 남는다.
- 재인증: Firebase 는 오래전에 로그인한 사용자의 삭제를 `RequiresRecentLogin` 으로 거부할 수 있다. 변환은 이미 있다(`FirebaseAuthService.cs:442` → `AuthErrorReason.RequiresRecentLogin`, 안내 문구 :472 「보안을 위해 다시 로그인한 뒤 계정 삭제를 시도해 주세요.」). 재인증 메서드는 없다.
- 패키지: cloudsave 3.4.1, authentication 3.6.0(packages-lock). 패키지 소스가 저장소에 없어(Library 없음) `AuthenticationService.Instance.DeleteAccountAsync()` 와 `Data.Player.DeleteAsync(key)` 의 정확한 시그니처는 여기서 확인하지 못했다 → 컴파일로 확인 필요.
- UI 위치: 로그아웃 버튼은 `Lobby.unity` 의 `MainView/ButtonList`(세로 정렬 그룹, 간격 24) 안에 `ProfileButton` 다음으로 있다. `ProfileView._logoutButton` 이 이 버튼을 가리킨다. 로그아웃은 확인 창 없이 바로 진행한다(`ProfileView.cs:629`).
- 확인 창 패턴: `UIManager.ShowConfirm(message, onConfirm, onCancel, confirmLabel, cancelLabel)`(`UIManager.cs:248`). 가입 취소가 같은 모양이다(`EmailVerifyView.cs:240-262`).
- 규칙 문서: `AuthSystemRules.md` 에 로그아웃 규칙(306행~)은 있으나 계정 삭제 규칙은 없다. 로그아웃 규칙 2는 「계정 데이터를 삭제하지 않는다」.
- Play 정책상 앱 안 삭제 경로와 별도로 Play Console 에 계정 삭제 요청 웹 링크를 적어야 한다(이 항목은 저장소 밖, 사용자 작업).

## 4. 전적 중복 기록 (발견 4)

- 흐름: `MatchRecordService.RecordConclusion`(`Infrastructure/Cloud/MatchRecordService.cs:78`) → 대기열(PlayerPrefs) 저장 → `FlushPendingAsync`(:211) 가 항목마다 `PlayerProfileService.RecordMatchResultAsync` 로 Cloud Save 에 반영.
- 서버 쪽 중복 막기는 값 하나 `lastRecordedMatchId` 뿐이다(`PlayerProfileService.cs:227-274` — 같은 값이면 건너뜀, 아니면 +1 하고 네 키를 한 번에 저장).
- 문제: `FlushPendingAsync` 는 메모리에서만 항목을 빼다가 **반복이 끝난 뒤에 한 번** 저장한다(:250 `if (changed) SaveQueue(queue);`).
  - 대기열 [A, B] → A 반영(서버 last=A) → B 반영(서버 last=B) → 저장 전 강제 종료 → 다음 접속에 A: last(B)≠A 라 **다시 +1**, B: last(A)≠B 라 **다시 +1**. 두 건 모두 두 번 세어진다.
- 추가 발견(보고에 없음): `RecordConclusion`·`RecoverStaleInProgress` 는 `FlushGate` 없이 대기열을 읽고 쓴다. 반영이 네트워크를 기다리는 사이 새 결과 C 가 들어오면, 반영이 끝날 때 옛 목록을 저장하며 C 를 지운다 → **C 는 기록되지 않는다.**
- 규칙: [Network 규칙 4](../../../GameSystemRules/GameSystemRules_Network.md) 「경기 식별자로 같은 경기를 두 번 세지 않으며(멱등), 이미 기록된 결과는 바꾸지 않는다」, 「실패하거나 기록 중 앱이 종료되면 다음 접속 때 다시 기록한다」.

## 5. 선언 불일치 (발견 5)

- firebase-analytics: 포함돼 있다. `Assets/Plugins/Android/mainTemplate.gradle:11` `com.google.firebase:firebase-analytics:23.2.0 // Assets/Firebase/Editor/AuthDependencies.xml:18` — 프로젝트 코드가 넣은 것이 아니라 **Firebase Auth Unity SDK 의 의존성 파일이 함께 넣는다.** 코드에서 FirebaseAnalytics 를 부르는 곳은 없다.
- Unity Analytics: `ProjectSettings/UnityConnectSettings.asset` 의 `UnityAnalyticsSettings m_Enabled: 0` — **꺼져 있다**(보고의 「켜짐」은 이 파일 기준으로는 맞지 않음). 켜져 있는 것: UnityConnectSettings `m_Enabled: 1`, `InsightsSettings m_EngineDiagnosticsEnabled: 1`, ProjectSettings `submitAnalytics: 1`, 내장 모듈 `com.unity.modules.unityanalytics`. 각 값이 실제로 무엇을 보내는지는 Unity 문서 확인이 필요하다(웹 확인은 CLAUDE 규칙 9로 지시 필요).
- Crashlytics·광고 SDK·UGS Analytics 패키지: 없다.
- AD_ID: 저장소의 매니페스트(GPGS·FirebaseApp androidlib)에는 없고 `useCustomMainManifest: 0`. firebase-analytics 가 빌드 때 합쳐 넣는지는 **빌드된 앱의 병합 매니페스트**로만 확인된다.
- 개인정보처리방침·데이터 안전 선언 내용은 저장소에 없다(사용자가 Play Console·웹에 둔 것).

## 6. 옛 키·빌드 산출물 추적 (발견 6)

- 추적 중인 키: 루트 `hexiege-release.keystore`. `.gitignore` 에 keystore 규칙 없음.
- 빌드 산출물: `Build_BackUpThisFolder_ButDontShipItWithYourGame/` 717개 + `Hexiege_BurstDebugInformation_DoNotShip/` 1개 = 718개(보고 수치와 같음).
- `GeneratedAssets/`(444개)는 빌드 산출물 이름 규칙이 아니라 이번 범위에 넣지 않았다. 루트 `parse_popup_temp.py` 도 추적 중이나 보고 범위 밖이다.
- 추적만 해제해도 **이미 공개된 git 기록에는 키가 남는다.** 기록에서 지우는 것(기록 재작성)은 사용자 결정 사항이다.
- 주의: 추적 해제 커밋을 다른 PC가 받으면(pull) 그 PC 작업 폴더에서도 해당 파일이 지워진다. 옛 키를 보관하려면 받기 전에 다른 곳에 복사해 둬야 한다.

## 7. 기타 (발견 7)

- **7-A 12분 강제 판정이 타일 읽기 실패를 무시:** `Infrastructure/Network/NetworkGameEndController.cs:643` `JudgeForced()` 가 `TryGetTileCounts(...)`(:647) 의 반환값을 버린다. 실패하면 타일 0:0 동률로 넘어가 성 체력 → 골드 → 킬로 승패가 정해진다(타일이 많은 쪽이 질 수 있음). 10분 체크포인트(`JudgeCheckpoint` :563-572)는 실패를 확인해 서든데스로 넘긴다.
- **7-B 구간 종료 뒤 도착한 확인 실패 버림:** `Application/Services/InGameLinkProbeSchedule.cs:324` `Complete` 에서 구간이 끝난 뒤 도착한 결과(stale)는 실패여도 `TotalFailed` 만 늘리고 이어받기 기록에 넣지 않는다. 그래서 「신호가 돌아온 직후 실패가 도착 → 5초 안에 다시 끊김」이면 실패 기록이 빠진다. 규칙([Network](../../../GameSystemRules/GameSystemRules_Network.md) 48행): 「실패 기록은 정상 신호가 5초 연속 유지된 뒤에만 지우며, 그 전에 다시 끊기면 지난 기록을 이어받는다」.
- **7-C GPGS 콜백 시간 제한 없음:** `Infrastructure/Auth/FirebaseAuthService.Google.cs:70-111` 은 `ManuallyAuthenticate`·`RequestServerSideAccess` 콜백만 기다린다. 콜백이 안 오면 로그인 화면(`LoginSelectView.cs:104-110`)·프로필 Google 연동 버튼이 계속 로딩 상태로 멈춘다. 기존 시간 제한 패턴: `Task.WhenAny(task, Task.Delay(ms))`(`PlayAppUpdate.cs:119`, `InternetReachabilityProbe.cs:167`).
- **7-D 다른 PC(desktop-nq8ir46)의 google-services 사본이 낡음:** 저장소의 `Assets/google-services.json` 은 새 키 지문을 포함(뮤즈 정적 확인). 다른 PC의 로컬 파일 문제라 사용자 작업이다.
