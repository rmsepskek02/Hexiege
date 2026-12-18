# Plan — 코드만으로 할 수 있는 남은 작업 세 가지

## 이 문서는 무엇인가

남은 작업 가운데 씬·에셋 작업 없이 코드만으로 끝나는 세 가지를 한 번에 처리한다. 화면 순서대로 적는다.

1. **닉네임 화면 — 저장 실패 문구:** 닉네임을 저장하거나 건너뛰다가 **인터넷 문제로** 실패하면 「인터넷 연결을 확인하고 다시 시도하세요.」를 보여 준다. 인터넷이 아닌 원인이면 지금 문구를 그대로 쓴다.
2. **로비 프로필 탭 · 게임 중 설정의 프로필 창 — 프로필을 못 읽었을 때:** Google·이메일 계정인데 프로필(닉네임·전적)을 읽지 못하면, 지금은 닉네임 자리에 「게스트」, 전적에 0이 나온다. 게스트 계정과 같게 닉네임은 「닉네임 확인 불가」, 숫자 칸은 모두 「-」로 보여 준다.
3. **경기 중 — 버섯 폭격병 폭탄 궤적:** 지금은 출발점에서 대상까지 일직선으로 날아간다. 위로 솟았다가 떨어지는 **포물선**으로 날게 한다. 착탄 시각·착탄 지점·피해는 바뀌지 않는다(화면 표현만 바뀐다).

근거로 읽은 코드와 규칙은 각 절에 적었다. 이 문서는 사용자 결정 「전부 추천대로」(2026-12-18)에 따라 Research.md 없이 Plan.md만 쓴다.

> **기존 로직 제거 — 없음.** 세 작업 모두 기존 줄을 지우지 않는다. 바꾸는 줄(문구 대입 · 조회 호출 · 위치 계산)은 WORKFLOW [4] 「기존 로직 제거 규칙」에 따라 옛 줄을 주석으로 남기고 새 줄을 더한다. 주석으로 남긴 옛 줄은 사용자 테스트 통과 뒤, 문서/메모리 업데이트 전에 지운다.

> **현재 상태 (2026-12-18): 구현 완료 — 미검증(Unity 컴파일 · 실기 테스트 필요).** 사용자 승인 「구현하고 올려」(2026-12-18). 구현 기록은 [9절](#9-구현-기록-2026-12-18). 클라우드 작업 환경에는 Unity가 없어 **컴파일 · 실행 · 실기 확인을 하지 못했다.** *(2026-12-18 갱신 — 직전 「작성 — 사용자 구현 승인 대기」)*

**표기:** `[사용자 결정]` = 사용자 원문이 있는 결정 · `[제안]` = 이 문서의 제안 · **추정** = 근거 없는 추론 · **확인 필요** = 코드로 확인할 수 없어 실기·Unity로 확인할 것. 경로 머리 `Scripts/` = `Assets/_Project/Scripts/`.

---

## 0. 근거로 읽은 규칙

[GameSystemRules](../../../GameSystemRules.md) 인덱스를 읽고 아래 원본을 열었다.

| 규칙 | 원문 요지 | 이 Plan에서 |
|---|---|---|
| [AuthSystemRules](../../../AuthSystemRules.md) 「오류 처리」 규칙 1 | 인터넷 문제로 실패하면 「네트워크 설정을 확인하고 다시 시도하세요」 안내. UGS 단계의 인터넷 원인 판정은 `IUgsAuthenticationService.IsNetworkFailure()` | 1번 작업이 같은 판정 기준(UGS `RequestFailedException` 의 `TransportError` · `Timeout`)을 쓴다. 닉네임 저장 실패 문구를 정한 규칙은 없다 — 테스트 뒤 이 규칙 옆에 한 줄 더하는 것을 제안한다(6절) |
| AuthSystemRules 「익명 로그인」 · 「인증 대기 취소와 재진입」 | 게스트 닉네임은 엄격 조회로 읽기 실패와 실제 미설정을 구분한다 | 2번 작업이 실계정 표시에도 같은 엄격 조회를 쓴다 |
| [GameSystemRules_SettingsUI](../../../GameSystemRules/GameSystemRules_SettingsUI.md) 규칙 6 | 인게임 프로필은 로비 프로필의 닉네임·전적·최근 접속·내 순위를 읽어 보여 주는 표시 전용 요약 | 2번 작업 — 두 화면을 같은 표시로 맞춘다. 읽기 실패 시 표시를 정한 규칙은 없다(6절) |
| [GameSystemRules_UnitCombatSynchronization](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md) 「NET-DELIVERY-PROJECTILE」 | 서버가 발사·착탄 시각과 착탄 위치를 관리한다. 로컬 투사체는 서버 궤적의 **표현**이며 로컬 충돌로 피해를 만들지 않는다 | 3번 작업 — 화면 위치에 높이만 더한다. 진행도(서버 시각 기준) · 끝점 · 착탄 시각 · 피해는 그대로 |
| 같은 문서 「NET-AUTH-001. 서버 행동 권위」 | 클라이언트는 서버 행동을 재생·보간하지만 결과를 새로 판정하지 않는다 | 3번 작업은 판정을 건드리지 않는다 |
| WORKFLOW [4] 「테스트 항목 진단 로그 규칙」 · [LogRules](../../../LogRules.md) 1.2 · 1.4 · 1.14 | 테스트 항목마다 로그 판정 수단, `key=value`, 상태 변화 시점에만 | 5절 |

---

## 1. 결정 `[사용자 결정]`

| # | 내용 | 원문 · 날짜 |
|---|---|---|
| D-1 | Plan을 먼저 쓰고 보여 준 뒤 승인받아 구현한다 | 「전부 추천대로」(2026-12-18) |
| D-2 | 닉네임 저장 실패 — 인터넷 원인이면 「인터넷 연결을 확인하고 다시 시도하세요.」, 그 외는 지금 문구 유지(추천안 A) | 같음 |
| D-3 | 실계정 프로필 읽기 실패 — 게스트처럼 닉네임 「닉네임 확인 불가」, 숫자 칸 「-」(추천안 A) | 같음 |
| D-4 | 버섯 폭격병만 포물선. 유닛 이펙트 설정에 「포물선 최고 높이」 칸을 만들고 시작값 0.9, Inspector에서 조절 | 같음 |

---

## 2. 작업 1 — 닉네임 저장 실패 문구

### 2-1. 지금 코드

- `Scripts/Presentation/UI/Views/Login/NicknameSetupView.cs`
  - 직접 입력(`OnConfirmClicked`)의 catch: 「닉네임 저장 중 오류가 발생했습니다. 다시 시도하세요.」
  - 건너뛰기(`OnSkipClicked`)의 catch: 「닉네임 생성 중 오류가 발생했습니다. 다시 시도하세요.」
- 두 catch가 받는 예외는 `Scripts/Infrastructure/Cloud/PlayerProfileService.cs` `SaveNicknameAsync` 의 catch가 운영 로그(`CloudSaveOperationFailed`)를 남기고 그대로 다시 던진 **Cloud Save SDK 예외**다.
- 인터넷 원인 판정은 지금 `Scripts/Infrastructure/Auth/UgsAuthenticationService.cs` `IsNetworkFailure` 한 곳에만 있다(안쪽 예외까지 따라가며 `RequestFailedException` 이고 오류 코드가 `TransportError` · `Timeout` 인지 본다).
- 이 화면이 언제 이 글자를 보이나: 2026-12-17 작업(`11_17_login-offline-notice` Plan 3-4 · 13절) 뒤로는 로그인 중 인터넷이 끊기면 닉네임 화면까지 오지 않는다. 그래서 **닉네임 화면에 있는 동안** 인터넷이 끊기거나 서버 저장이 실패할 때만 보인다.

### 2-2. 바꾸는 것 `[제안]`

| 파일 | 변경 |
|---|---|
| `Scripts/Infrastructure/UgsRequestFailure.cs` (새 파일) | 정적 판정 함수 `IsNetwork(Exception)` — `UgsAuthenticationService.IsNetworkFailure` 의 판정 줄을 그대로 옮긴다. 판정 기준을 한 곳에 두어 로그인과 닉네임 저장이 같은 기준을 쓰게 한다 |
| `Scripts/Infrastructure/Auth/UgsAuthenticationService.cs` | `IsNetworkFailure` 본문을 새 함수 호출로 바꾼다(옛 본문은 주석으로 남긴다). 공개 동작은 같다 |
| `Scripts/Application/Interfaces/IPlayerProfileService.cs` | `bool IsNetworkFailure(Exception error)` 추가 — Application이 SDK 예외 형식을 직접 참조하지 않게(AuthSystemRules 「레이어별 구성」과 같은 방식) |
| `Scripts/Infrastructure/Cloud/PlayerProfileService.cs` | 위 메서드 구현 — 새 판정 함수 호출 |
| `Scripts/Application/UseCases/PlayerProfileUseCase.cs` | `bool IsNetworkFailure(Exception error)` 추가 — 서비스에 그대로 넘긴다. 판정이 예외를 내면 `false`(지금 문구로 둔다) |
| `Scripts/Presentation/UI/Views/Login/NicknameSetupView.cs` | 두 catch에서 `_profileUseCase.IsNetworkFailure(e)` 가 참이면 「인터넷 연결을 확인하고 다시 시도하세요.」, 거짓이면 지금 문구. 옛 대입 줄은 주석으로 남긴다. 진단 로그 1줄(5절) |

- 판정을 Application 인터페이스 두 곳(`IUgsAuthenticationService` · `IPlayerProfileService`)에 두는 이유: 닉네임 화면은 `PlayerProfileUseCase` 만 받는다(`Initialize`). 인증 서비스를 새로 넘기려면 `LoginBootstrapper` 의 주입 코드도 바꿔야 해서 변경이 더 커진다.
- **확인 필요:** Cloud Save SDK 예외가 `RequestFailedException` 을 물려받는지, 인터넷을 끊었을 때 `TransportError` · `Timeout` 코드가 오는지는 저장소에 SDK 소스가 없어 확인하지 못했다(로그인 판정도 같은 상태 — 2026-12-17 Plan W-1). 아니면 인터넷 원인이어도 지금 문구가 나온다(지금보다 나빠지지는 않는다). T1 진단 로그의 `Cause` 값으로 확인한다.

---

## 3. 작업 2 — 실계정 프로필 읽기 실패 표시

### 3-1. 지금 코드

| 화면 | 파일 | 실계정 조회 | 읽기 실패 시 |
|---|---|---|---|
| 로비 프로필 탭 | `Scripts/Presentation/UI/Views/Lobby/Profile/ProfileView.cs` `RefreshProfileDataAsync` | `LoadProfileAsync()` (실패하면 빈 프로필을 돌려준다 — `PlayerProfileService.LoadProfileAsync(false)`) | 닉네임 「게스트」 · 판수/승/패 0 · 승률 「-」 · 마지막 접속 「-」 · 랭킹 「랭킹: 순위 없음 (20판 이상 필요)」 |
| 게임 중 설정의 프로필 창 | `Scripts/Presentation/UI/InGameProfileSummaryView.cs` (Game 씬) | 같음 | 닉네임 「게스트」 · 판수/승/패 0 · 승률 「-」 · 마지막 접속 「-」 · 순위 「순위 없음 (20판 이상 필요)」 |

- 게스트는 이미 엄격 조회 `LoadProfileAsync(true)` 를 쓰고, 실패하면 「닉네임 확인 불가」를 보여 준다.

### 3-2. 바꾸는 것 `[제안]`

| 파일 | 변경 |
|---|---|
| `ProfileView.cs` | 실계정도 `LoadProfileAsync(true)` 로 읽는다(옛 호출 줄은 주석). 실패하면 닉네임 「닉네임 확인 불가」, 판수·승·패·승률·마지막 접속·랭킹 칸을 모두 「-」로 두고 끝낸다. 응답이 오기 전에 계정이 바뀌었으면 표시하지 않는다(게스트 경로의 소유자 확인과 같은 방식) |
| `InGameProfileSummaryView.cs` | 실계정도 `LoadProfileAsync(true)`. 실패하면 닉네임 칸 「닉네임 확인 불가」, 나머지 칸은 이미 넣어 둔 「-」 그대로 |

- 바꾸지 않는 것: 실계정이 **제대로 읽혔는데 닉네임만 비어 있을 때** 나오는 「게스트」는 그대로 둔다(정상 흐름에서는 닉네임 없이 로비에 오지 않는다 — AuthSystemRules 「인증 대기 취소와 재진입」). 이번 범위는 읽기 실패만이다.
- 로비 프로필 탭은 새로고침 버튼으로 다시 읽을 수 있다(지금 코드 그대로).
- 읽기 실패의 원인 기록은 `PlayerProfileService` 의 운영 로그 `CloudSaveOperationFailed` 가 이미 맡는다. 화면은 결과만 진단 로그로 남긴다(LogRules 1.3 — 같은 사건을 두 계층에서 중복 기록하지 않는다).

---

## 4. 작업 3 — 버섯 폭격병 포물선 궤적

### 4-1. 지금 코드

- 버섯 폭격병은 서버 권위 투사체다(`Scripts/Infrastructure/Config/ProjectileConfig.cs` 투사체 유닛 목록).
- 화면 위치는 `Scripts/Presentation/Effects/ProjectilePresentationPresenter.cs` `Advance` 가 매 프레임 정한다: `Tracer.DriveTo(Vector3.Lerp(출발점, 끝점, 진행도))`. 진행도는 서버 발사·착탄 시각 기준이다. 연막탄 회피 투사체도 같은 식으로 고정 끝점까지 직선이다.
- `TracerProjectile.DriveTo` 는 움직인 방향으로 투사체 앞을 돌린다 — 포물선이면 올라갈 때 위를, 떨어질 때 아래를 향한다.
- **ROADMAP 「VFX 후속 ②」 (a)가 가리키는 `TracerProjectile.cs` `Update` 의 `Lerp` 는 서버 투사체 이행(2026-10-27 단계 E) 뒤 버섯 폭격병이 쓰지 않는 길이다.** 테스트 뒤 ROADMAP 문구를 고친다(6절).

### 4-2. 바꾸는 것 `[제안]`

| 파일 | 변경 |
|---|---|
| `Scripts/Presentation/Effects/UnitEffectConfig.cs` | `UnitEffectEntry` 에 `float tracerArcHeight` 칸(Tooltip 포함) 추가. 기본 0 = 지금처럼 직선. 조회 함수 `GetTracerArcHeight(UnitType)` 추가(행이 없거나 음수면 0) |
| `Assets/_Project/Resources/Config/UnitEffectConfig.asset` | MushroomBomber 행(`unitType: 26`)에 `tracerArcHeight: 0.9` 한 줄 추가. 다른 행은 칸이 없어 0으로 읽힌다 |
| `Scripts/Presentation/Effects/EffectManager.cs` | `GetServerProjectileArcHeight(UnitType)` — 설정 조회 전달 |
| `ProjectilePresentationPresenter.cs` | `Visual` 에 높이 칸을 두고 `Begin` 에서 한 번 읽는다(유닛 공격자만, 타워는 0). `Advance` 의 두 `DriveTo` 줄(회피 · 일반)에 `ArcOffset(진행도, 높이)` = 위쪽으로 `4 × 높이 × 진행도 × (1 − 진행도)` 를 더한다. 옛 줄은 주석으로 남긴다 |

- 진행도 0(출발)과 1(착탄)에서 더하는 높이가 0이라, **출발점과 착탄 지점은 지금과 같다.** 진행도 0.5에서 가장 높다(직선보다 0.9 위).
- 높이 단위는 월드 미터다. 시작값 0.9는 타일 폭 약 0.866(`TracerProjectile.cs` `_speed` 툴팁)에 맞춘 값이며, 실기에서 보고 Inspector의 UnitEffectConfig → MushroomBomber 행에서 조절한다 `[사용자 결정 D-4]`.
- 바꾸지 않는 것: 서버 판정 · 착탄 시각 · 착탄 이펙트 위치 · 피해 숫자 시점. 착탄 순간 투사체가 꺼지면서 꼬리 입자도 함께 사라지는 점(2026-10-09 Plan 5절 4번)은 이번 범위 밖이다.
- 다른 유닛 · 타워: 칸이 0이라 계산 결과가 지금과 같다.

---

## 5. 테스트 항목 ↔ 진단 로그 `[제안]`

모두 `GameLog.Dev`(존속 `개발` 제안 — 테스트 뒤 사용자가 정한다). 공통 필드 `Diag=code-only-followups, DiagRev=1`. 상태가 바뀌는 순간에만 남긴다(LogRules 1.14 금지 8).

| 테스트 항목 | 로그 이름 · 이벤트 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| T1 닉네임 화면에서 인터넷을 끊고 저장 · 건너뛰기 → 「인터넷 연결을 확인하고 다시 시도하세요.」 | 카테고리 `UI`, `[NICKNAME-SAVE] Failed` | 저장 실패를 화면에 알린 순간 | `Path=Manual|Auto, Cause=Network` |
| T2 (회귀) 인터넷 정상 저장 → 다음 화면 | `[NICKNAME-SAVE]` 줄 없음 | — | 종전과 같은 화면 이동 |
| T3 로비에서 인터넷을 끊고 프로필 탭 새로고침 → 「닉네임 확인 불가」 · 숫자 「-」 | 카테고리 `UI`, `[PROFILE-VIEW] ReadFailed` (+ 기존 운영 `CloudSaveOperationFailed` Operation=LoadProfile) | 실패 표시를 넣은 순간 | `View=Lobby, Account=Real` |
| T4 경기 중 인터넷을 끊고 설정 → 프로필 → 「닉네임 확인 불가」 | 같은 줄 | 같음 | `View=InGame, Account=Real` |
| T5 (회귀) 인터넷 정상일 때 두 프로필 화면이 종전과 같다 | `[PROFILE-VIEW]` 줄 없음 | — | 닉네임 · 전적이 보인다 |
| T6 버섯 폭격병 폭탄이 포물선으로 날아간다 | 기존 `[PROJECTILE-VIEW] stage=begin` 표본 줄 끝에 `arcHeight=` 한 칸 추가 | 투사체를 꺼낸 순간(맵당 처음 24발) | `type=26` 줄에 `arcHeight=0.90` |
| T7 (회귀) 다른 투사체 유닛 · 인간 대포 타워는 직선 그대로 | 같은 줄 | 같음 | `type=26` 이 아닌 줄은 `arcHeight=0.00` |
| T8 (회귀) 착탄 시각 · 피해 숫자 시점이 종전과 같다 | 기존 `[PROJECTILE-END] side=view` | 경기 종료 | 종전과 같은 판정(`tracerMissing 0` 등) |

- **로그로 판정할 수 없는 것:** 포물선 모양이 보기 좋은지, 높이 0.9가 적당한지는 눈으로 본다. 글자가 화면 칸에 잘 들어가는지도 눈으로 본다.
- T1은 닉네임 화면까지 가야 하므로 **처음 로그인하는 계정**(새 이메일 계정 등)이 필요하다. 닉네임 화면이 뜬 뒤 비행기 모드를 켜고 저장을 누른다.
- T3 · T4의 실패 표시가 실제로 뜨는지는 인터넷을 끊었을 때 Cloud Save 조회가 예외를 내는지에 달렸다 — **확인 필요**(SDK 동작). 기존 운영 로그 `CloudSaveOperationFailed` 가 함께 찍히면 조회가 실패한 것이다.
- `[PROJECTILE-VIEW]` 표본 줄에 칸 하나를 끝에 덧붙이는 방식은 연막탄 작업(`evaded=`)과 같다. 다른 칸은 바꾸지 않는다.

---

## 6. 테스트 뒤 문서 반영 (WORKFLOW [7] 확인 후)

- AuthSystemRules 「오류 처리」 — 닉네임 저장이 인터넷 원인으로 실패하면 「인터넷 연결을 확인하고 다시 시도하세요.」 한 줄 추가 `[제안]`
- GameSystemRules_SettingsUI 규칙 6 근처 또는 로비 프로필 절 — 프로필 읽기 실패 시 「닉네임 확인 불가」 · 「-」 한 줄 추가 `[제안]`
- ROADMAP 「VFX 후속 ②」 (a) — 포물선 완료 표시, 낡은 `TracerProjectile.cs` 161행 참조 정정
- VFXSFXList MushroomBomber 트레이서 행 — 포물선 비행 한 줄
- PROJECT_STATUS · WORK_HISTORY 한 줄씩
- 진단 로그 존속 결정(5절)

---

## 7. 위험 요소

| # | 위험 | 대응 |
|---|---|---|
| W-1 | Cloud Save 예외가 인터넷 판정에 걸리지 않을 수 있다(2-2 확인 필요) | 그래도 지금 문구가 나와 지금보다 나빠지지 않는다. T1 `Cause` 값으로 확인하고, `Other` 로 나오면 운영 로그의 예외 형식으로 판정을 고친다 |
| W-2 | 엄격 조회는 값이 손상돼도 실패로 본다(`PlayerProfileService` — 닉네임 값 null/파싱 오류). 그런 계정은 이제 로비에서 「게스트」 대신 「닉네임 확인 불가」로 보인다 | 의도한 동작(읽기 실패와 실제 미설정 구분 — AuthSystemRules). 진단 로그로 드러난다 |
| W-3 | `.asset` 파일을 Unity 밖에서 한 줄 고친다 | YAML 한 줄 추가뿐이며, 칸 이름이 코드와 다르면 Unity가 값을 버리고 0(직선)으로 읽는다 — T6 `arcHeight` 값으로 확인. 사용자가 Unity에서 Inspector 값을 확인한다 |
| W-4 | 포물선으로 투사체 방향이 위아래로 기운다(`DriveTo` 회전) | 버섯 트레이서는 파티클이라 큰 차이가 없을 것으로 보인다(**추정** — 실기 확인). 어색하면 테스트 뒤 사용자가 정한다 |
| W-5 | 다른 세션이 같은 날 main에 커밋하고 있다(밸런스 작업) | 이번 변경 파일은 밸런스 작업 파일과 겹치지 않는 것으로 보인다. 푸시 전에 최신 main을 받아 겹침을 확인한다 |
| W-6 | Unity 컴파일을 하지 못한다 | 구현 보고와 문서에 「미검증(컴파일 · 실기 필요)」으로 적는다 |

---

## 8. 진행 순서

1. 사용자 승인
2. 작업 1 → 2 → 3 구현(CLAUDE 규칙 3의 game-programmer 역할 — 클라우드 작업 환경에 해당 에이전트가 없어 이 세션이 그 정의대로 수행)
3. 정적 검토 · `python Tools/check_docs.py`
4. 사용자 지시가 있으면 main에 커밋 · 푸시
5. 사용자 Unity 컴파일 · 실기 테스트(5절) → WORKFLOW [7] 확인 → 6절 문서 반영

---

## 9. 구현 기록 (2026-12-18)

사용자 승인: 「구현하고 올려」(2026-12-18). game-programmer 역할은 클라우드 작업 환경에 해당 에이전트가 없어 이 세션이 그 정의대로 수행했다. **Unity 컴파일 · 실기 테스트는 하지 못했다 — 모두 미검증.**

| 작업 | 파일 | 한 일 |
|---|---|---|
| 1 | `Scripts/Infrastructure/UgsRequestFailure.cs` (+ `.meta`, 새 파일) | `IsNetwork(Exception)` — 로그인 판정 줄을 그대로 옮김 |
| 1 | `Scripts/Infrastructure/Auth/UgsAuthenticationService.cs` | `IsNetworkFailure` → 새 함수 호출. 옛 본문은 주석으로 남김 |
| 1 | `Scripts/Application/Interfaces/IPlayerProfileService.cs` · `Scripts/Infrastructure/Cloud/PlayerProfileService.cs` | `IsNetworkFailure(Exception)` 추가 · 구현(새 함수 호출) |
| 1 | `Scripts/Application/UseCases/PlayerProfileUseCase.cs` | `IsNetworkFailure(Exception)` — 판정이 예외를 내면 `false` |
| 1 | `Scripts/Presentation/UI/Views/Login/NicknameSetupView.cs` | 두 catch의 문구를 `SaveFailureMessage(e, Manual/Auto, 종전 문구)` 로 고름. 옛 대입 줄은 주석. `[NICKNAME-SAVE] Failed` 진단 로그 |
| 2 | `Scripts/Presentation/UI/Views/Lobby/Profile/ProfileView.cs` | 실계정 엄격 조회. 실패 + 요청 계정 그대로이면 `ShowProfileReadFailed()` — 닉네임 「닉네임 확인 불가」, 판수 · 승 · 패 · 승률 · 마지막 접속 · 랭킹 「-」, `[PROFILE-VIEW] ReadFailed View=Lobby` 진단 로그. 옛 조회 줄은 주석 |
| 2 | `Scripts/Presentation/UI/InGameProfileSummaryView.cs` | 실계정 엄격 조회. 실패 + 계정 그대로이면 닉네임 칸 「닉네임 확인 불가」(나머지는 처음 넣은 「-」), `[PROFILE-VIEW] ReadFailed View=InGame` 진단 로그. 옛 줄은 주석 |
| 3 | `Scripts/Presentation/Effects/UnitEffectConfig.cs` | `UnitEffectEntry.tracerArcHeight`(Tooltip · `[Min(0)]`) · `GetTracerArcHeight(UnitType)` |
| 3 | `Resources/Config/UnitEffectConfig.asset` | MushroomBomber 행(`unitType: 26`)에 `tracerArcHeight: 0.9` |
| 3 | `Scripts/Presentation/Effects/EffectManager.cs` | `GetServerProjectileArcHeight(UnitType)` |
| 3 | `Scripts/Presentation/Effects/ProjectilePresentationPresenter.cs` | `Visual.ArcHeight`(Begin에서 유닛 공격자만 읽음 · 재사용 때 0으로), `ArcOffset` 함수, `Advance` 의 두 `DriveTo` 줄에 높이를 더함(옛 줄 주석), `[PROJECTILE-VIEW] stage=begin` 표본 줄 끝에 `arcHeight=` 칸(옛 줄 주석) |

- 정적 확인: 회귀 스위트의 문자열 검사(`RunUnitActionSelfValidation.SmokeBomb` E-T12 — `if (visual.Evaded)` · `visual.LastEndpoint = MissEndpoint(launch);` 활성 줄 각 1개)는 그대로 맞는다. 다른 검사가 바꾼 줄을 문자열로 확인하는 곳은 찾지 못했다(`Assets/Editor` 검색).
- 사용자 확인 순서: Unity 컴파일 → UnitEffectConfig Inspector의 MushroomBomber 행에 「Tracer Arc Height 0.9」가 보이는지 → 5절 T1 ~ T8.
