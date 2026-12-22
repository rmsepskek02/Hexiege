// ============================================================================
// ProfileView.cs
// 로비 씬 Profile 탭. 계정 정보·닉네임·전적·내 랭킹 표시 + 계정 연동 + 로그아웃 UI.
//
// 역할:
//   - 현재 계정 상태(익명 / Google / 이메일) 에 따라 다른 UI 표시
//   - 익명 상태: 계정 연동(Google / 이메일) 버튼 + 로그아웃 버튼
//   - 실계정 상태: 표시 이름 / 이메일 + 로그아웃 버튼 (연동 버튼 숨김)
//   - 닉네임#코드 표시 + 닉네임 변경 모달 열기(실계정 전용)
//   - 전적(총 게임 수 / 승 / 패 / 승률 / 마지막 접속)과 내 랭킹 표시 + 수동 새로고침
//   - 연동 성공 시 UI 자동 갱신
//   - 로그아웃 시 Firebase + UGS 세션 종료 후 Login 씬으로 이동
//
// [2026-12-23 변경 — Play 게임즈 전용 로그인. 지금 동작은 이 문단이 기준이다]
//   - 계정은 Play 게임즈 하나뿐이다. 로그인 여부와 계정 주인은 Firebase 대신 UGS 세션과 PlayerId 로 확인한다.
//   - 로그아웃 버튼과 연동 버튼은 화면에서 숨긴다(코드는 비활성화해 남긴다). 계정 삭제 버튼은 그대로 보인다.
//   - 로그인하지 못한 로비에서는 이 탭이 잠겨 있다(LobbyLoginGate). 풀린 뒤 탭을 열면 그때 정보를 읽는다.
//   Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md
//
// AuthSystemRules.md 규칙:
//   - 익명 계정에만 연동 버튼 표시.
//   - 연동 충돌(이미 다른 계정에 연결) 시 안내 팝업 표시 후 익명 상태 유지.
//   - 로그아웃 후 Login 씬 이동.
//
// 의존성 처리:
//   Lobby 씬에는 의존성을 조립해 주는 조합 루트가 아예 없다 — 그것은 Game 씬에만 있다.
//   (타입 이름은 일부러 적지 않는다. 「조합 루트를 Presentation 에서 참조하지 않는가」를
//    세는 검사가 이 설명 주석까지 함께 세게 되기 때문이다.)
//   그래서 주입해 줄 주체가 없고, 본 View 가 자체적으로 FirebaseAuthService 와
//   프로필·랭킹 UseCase 를 생성해 쓴다(RankingView 도 같은 방식이다).
//   Login 씬에서 이미 초기화가 끝난 상태이므로 InitializeAsync() 는 Firebase 의존성 체크만
//   수행하고 즉시 반환한다.
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Hexiege.Application;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 프로필 탭 View. 계정 연동 + 로그아웃.
    /// </summary>
    public class ProfileView : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("계정 정보 표시")]
        [Tooltip("계정 정보(이름/이메일 또는 '익명 사용자') 텍스트.")]
        [SerializeField] private TextMeshProUGUI _accountInfoText;

        [Tooltip("런타임에 생성하는 계정 정보/안내 본문용 Maplestory Light SDF.")]
        [SerializeField] private TMP_FontAsset _bodyFont;

        [Tooltip("확장 프로필 배경. 기존 어두운 패널의 테두리를 Sliced로 유지한다.")]
        [SerializeField] private Sprite _panelSprite;

        [Header("닉네임/코드")]
        [Tooltip("닉네임#코드 표시 텍스트(예: 전사#4729).")]
        [SerializeField] private TextMeshProUGUI _nicknameText;

        [Tooltip("닉네임 변경 버튼. 실계정에서만 표시(익명 계정은 숨김).")]
        [SerializeField] private Button _changeNicknameButton;

        [Header("전적")]
        [Tooltip("총 게임 수 텍스트.")]
        [SerializeField] private TextMeshProUGUI _totalGamesText;

        [Tooltip("승리 횟수 텍스트.")]
        [SerializeField] private TextMeshProUGUI _winsText;

        [Tooltip("패배 횟수 텍스트.")]
        [SerializeField] private TextMeshProUGUI _lossesText;

        [Tooltip("승률 텍스트(총게임수 0이면 '-').")]
        [SerializeField] private TextMeshProUGUI _winRateText;

        [Tooltip("마지막 접속 종료 날짜/시각 텍스트(예: 2026-06-29 15:30).")]
        [SerializeField] private TextMeshProUGUI _lastSessionText;

        [Tooltip("전적/내 랭킹을 수동으로 다시 불러오는 새로고침 버튼(확정 결정 2).")]
        [SerializeField] private Button _refreshButton;

        [Header("닉네임 변경 모달")]
        [Tooltip("닉네임 변경 모달 팝업(확정 결정 3). 같은 Lobby 씬에 배치되며, 본 View 가 참조로 보유한다.")]
        [SerializeField] private NicknameChangePopup _nicknameChangePopup;

        [Header("내 랭킹")]
        [Tooltip("내 순위 텍스트('N위' 또는 '순위 없음').")]
        [SerializeField] private TextMeshProUGUI _myRankText;

        [Header("연동 버튼 (익명 계정 전용)")]
        [Tooltip("익명 계정 전용 영역 — Google/이메일 연동 버튼을 묶은 부모 GameObject.")]
        [SerializeField] private GameObject _anonymousSection;

        [Tooltip("Google 로 연동 버튼.")]
        [SerializeField] private Button _linkGoogleButton;

        [Tooltip("이메일로 연동 버튼.")]
        [SerializeField] private Button _linkEmailButton;

        [Header("이메일 연동 입력 (선택)")]
        [Tooltip("이메일 연동 시 새 이메일 입력 필드. 비워두면 _linkEmailButton 은 단순히 안내만 표시.")]
        [SerializeField] private TMP_InputField _linkEmailInput;

        [Tooltip("이메일 연동 시 비밀번호 입력 필드.")]
        [SerializeField] private TMP_InputField _linkPasswordInput;

        [Header("공통 버튼")]
        [Tooltip("로그아웃 버튼.")]
        [SerializeField] private Button _logoutButton;

        [Tooltip("[2026-12-22] 계정 삭제 버튼(선택). 비워 두면 실행 중에 로그아웃 버튼을 복제해 바로 아래에 만든다.")]
        [SerializeField] private Button _deleteAccountButton;

        [Header("상태 표시")]
        [Tooltip("연동/로그아웃 결과 메시지.")]
        [SerializeField] private TextMeshProUGUI _statusText;

        [Header("씬 전환")]
        [Tooltip("로그아웃 후 이동할 씬 이름.")]
        [SerializeField] private string _loginSceneName = "Login";

        // ====================================================================
        // 런타임 의존성
        // ====================================================================

        // [2026-12-23 비활성화] Firebase 계정 확인 · 로그아웃 · 계정 연동.
        // private FirebaseAuthService _authService;
        // private LoginUseCase _loginUseCase;
        // private AccountLinkUseCase _accountLinkUseCase;

        // 지금 로그인한 UGS 계정을 확인하는 창구. 상태를 갖지 않고 부를 때마다 SDK 값을 읽는다.
        private readonly UgsAuthenticationService _ugsService = new UgsAuthenticationService();

        // Start 의 준비가 끝났는가. 끝나기 전에 OnEnable · 탭 열기가 먼저 불릴 수 있다.
        private bool _ready;

        // [2026-12-22 뮤즈 발견 3] 앱 안 계정 삭제. 중간 실패 뒤 다시 누르면 남은 단계부터 이어서 지우도록
        //   화면에 머무는 동안 같은 객체를 쓴다(AccountDeletionUseCase 머리말 참조).
        private AccountDeletionUseCase _accountDeletionUseCase;

        // 프로필(닉네임/전적) 조회 UseCase. 구현체는 Infrastructure(UGS Cloud Save) —
        //   Presentation 은 Infrastructure 보다 바깥 레이어이므로 참조/생성 허용.
        private PlayerProfileUseCase _profileUseCase;

        // 내 순위 조회 UseCase. 구현체는 Infrastructure(UGS Leaderboards).
        private RankingUseCase _rankingUseCase;

        // 닉네임 변경 버튼의 표시/숨김을 CanvasGroup 으로 처리하기 위한 캐시(공통 UI 규칙 5).
        private CanvasGroup _changeNicknameButtonGroup;

        // 익명 전용 영역(_anonymousSection)에 부착된 CanvasGroup 캐시.
        // 공통 UI 규칙 Rule 5: SetActive 대신 CanvasGroup으로 표시/숨김 처리.
        // _anonymousSection은 다른 UI(계정 정보 텍스트/로그아웃 버튼 등)와 같은 부모
        // LayoutGroup 안에 배치되는 경우가 많아, SetActive로 숨기면 다른 요소가 위로
        // 밀려올라가는 레이아웃 흔들림이 생긴다. CanvasGroup.alpha=0으로 공간 유지.
        private CanvasGroup _anonymousSectionGroup;
        private GameObject _profileContentPanel;
        private bool _runtimeLayoutPolished;

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        /// <summary>
        /// 조회 · 삭제에 쓸 UseCase 를 만들고 버튼을 연결한 뒤 화면을 한 번 갱신한다.
        /// [2026-12-23] Firebase 초기화를 기다리던 단계를 뺐다(async 가 아니게 됐다).
        /// </summary>
        private void Start()
        {
            EnsureRuntimeLayoutPolished();

            // 익명 영역의 CanvasGroup을 확보(없으면 추가).
            // Inspector에서 연결한 _anonymousSection이 null이면 그룹도 null로 유지.
            if (_anonymousSection != null)
            {
                if (!_anonymousSection.TryGetComponent(out _anonymousSectionGroup))
                    _anonymousSectionGroup = _anonymousSection.AddComponent<CanvasGroup>();
            }

            // [2026-12-23 비활성화]
            // _authService = new FirebaseAuthService();
            // bool ready = await _authService.InitializeAsync();
            // if (!ready)
            // {
            //     SetStatus("인증 서비스 초기화에 실패했습니다.");
            //     return;
            // }
            //
            // _loginUseCase = new LoginUseCase(_authService, new UgsAuthenticationService());
            // _accountLinkUseCase = new AccountLinkUseCase(_authService);

            // 프로필/랭킹 UseCase 생성(구현체는 Infrastructure — Presentation 에서 생성 허용).
            IPlayerProfileService profileService = new PlayerProfileService();
            _profileUseCase = new PlayerProfileUseCase(profileService);
            _accountDeletionUseCase = new AccountDeletionUseCase(
                _ugsService, profileService, new PlayerPrefsLoginFlagStore());

            ILeaderboardService leaderboardService = new LeaderboardService();
            _rankingUseCase = new RankingUseCase(leaderboardService);

            // 닉네임 변경 버튼의 CanvasGroup 확보(없으면 추가) — 표시/숨김에 사용.
            if (_changeNicknameButton != null &&
                !_changeNicknameButton.TryGetComponent(out _changeNicknameButtonGroup))
            {
                _changeNicknameButtonGroup = _changeNicknameButton.gameObject.AddComponent<CanvasGroup>();
            }

            // 버튼 리스너 등록
            // [2026-12-23 비활성화] 연동 · 로그아웃 버튼은 숨겼다.
            // if (_linkGoogleButton != null) _linkGoogleButton.onClick.AddListener(OnLinkGoogleClicked);
            // if (_linkEmailButton != null) _linkEmailButton.onClick.AddListener(OnLinkEmailClicked);
            // if (_logoutButton != null) _logoutButton.onClick.AddListener(OnLogoutClicked);
            if (_deleteAccountButton != null) _deleteAccountButton.onClick.AddListener(OnDeleteAccountClicked);
            if (_changeNicknameButton != null) _changeNicknameButton.onClick.AddListener(OnChangeNicknameClicked);
            if (_refreshButton != null) _refreshButton.onClick.AddListener(OnRefreshClicked);

            // 닉네임 변경 모달 초기화 — 이미 생성해 둔 _profileUseCase 를 그대로 주입한다.
            //   (Presentation 은 Infrastructure 바깥 레이어이므로 UseCase 공유에 문제없다.)
            //   변경 성공 시 콜백으로 프로필 화면을 다시 갱신한다(확정 결정 3).
            if (_nicknameChangePopup != null)
                _nicknameChangePopup.Initialize(_profileUseCase, () => { _ = RefreshProfileDataAsync(); });

            _ready = true;

            // 최초 UI 갱신(계정 상태 + Cloud Save 프로필/랭킹)
            RefreshUI();
            _ = RefreshProfileDataAsync();
        }

        private void OnDestroy()
        {
            if (_linkGoogleButton != null) _linkGoogleButton.onClick.RemoveAllListeners();
            if (_linkEmailButton != null) _linkEmailButton.onClick.RemoveAllListeners();
            if (_logoutButton != null) _logoutButton.onClick.RemoveAllListeners();
            if (_deleteAccountButton != null) _deleteAccountButton.onClick.RemoveAllListeners();
            if (_changeNicknameButton != null) _changeNicknameButton.onClick.RemoveAllListeners();
            if (_refreshButton != null) _refreshButton.onClick.RemoveAllListeners();
        }

        /// <summary>
        /// 이 오브젝트가 활성화될 때 UI 를 갱신한다.
        /// ⚠️ 탭 전환으로는 호출되지 않는다 — 로비 탭은 CanvasGroup 의 alpha 만 바꿔 전환하므로
        ///    패널 GameObject 는 계속 활성 상태이고, 이 콜백은 씬 진입 시 1회만 발화한다.
        ///    Profile 탭으로 돌아올 때의 갱신은 아래 OnProfileTabShown 이 맡는다.
        /// </summary>
        private void OnEnable()
        {
            EnsureRuntimeLayoutPolished();

            // Start 의 준비가 끝나기 전에 OnEnable 이 먼저 호출될 수 있으므로 확인한다.
            if (_ready)
            {
                RefreshUI();
                _ = RefreshProfileDataAsync();
            }
        }

        /// <summary>
        /// LobbyRootView가 Profile 탭을 표시할 때 호출한다.
        /// 탭 전환 시점에도 런타임 레이아웃 보정이 반드시 적용되도록 한다.
        /// </summary>
        public void OnProfileTabShown()
        {
            EnsureRuntimeLayoutPolished();
            if (_ready)
            {
                RefreshUI();
                _ = RefreshProfileDataAsync();
            }
        }

        // ====================================================================
        // UI 갱신
        // ====================================================================

        /// <summary>
        /// 현재 계정 상태에 따라 정보 텍스트와 연동 버튼 표시 여부를 갱신한다.
        /// </summary>
        private void RefreshUI()
        {
            ClearStatus();

            // 연동 영역은 항상 숨긴다(Play 게임즈 계정 하나뿐이라 연동할 것이 없다).
            SetAnonymousSectionVisible(false);

            bool signedIn = CurrentOwnerId() != null;
            SetChangeNicknameVisible(signedIn);
            if (_accountInfoText != null)
                _accountInfoText.text = signedIn ? AccountDisplayText() : "로그인 정보가 없습니다.";

            // [2026-12-23 비활성화] Firebase 계정 종류(익명 · Google · 이메일)에 따른 표시.
            // if (_authService == null || !_authService.IsLoggedIn)
            // {
            //     if (_accountInfoText != null)
            //         _accountInfoText.text = "로그인 정보가 없습니다.";
            //     SetAnonymousSectionVisible(false);
            //     // 로그인 정보가 없으면 닉네임 변경 버튼도 숨긴다.
            //     SetChangeNicknameVisible(false);
            //     return;
            // }
            //
            // if (_authService.IsAnonymous)
            // {
            //     if (_accountInfoText != null)
            //     {
            //         _accountInfoText.text =
            //             "현재 익명으로 로그인 중입니다.\n" +
            //             "계정을 연동하면 기기 변경 시에도 데이터를 유지할 수 있습니다.";
            //     }
            //     SetAnonymousSectionVisible(true);
            //     // 익명 계정에는 닉네임 변경 버튼을 표시하지 않는다.
            //     // (닉네임은 Cloud Save 에 저장되는데 익명 계정은 기기를 벗어나면 복구되지 않는다.
            //     //  이 판단을 적어 둔 규칙 문서 조항은 없고 근거는 이 코드가 유일하다.)
            //     SetChangeNicknameVisible(false);
            // }
            // else
            // {
            //     // 실계정 → 닉네임 변경 버튼 표시.
            //     SetChangeNicknameVisible(true);
            //     // 실계정(Google 또는 이메일).
            //     //   Google 로그인은 DisplayName 이 채워지고, 이메일 로그인은 Email 만 채워지는 경향.
            //     string label = !string.IsNullOrWhiteSpace(_authService.DisplayName)
            //         ? _authService.DisplayName
            //         : _authService.Email;
            //
            //     if (_accountInfoText != null)
            //         _accountInfoText.text = string.IsNullOrWhiteSpace(label) ? "로그인됨" : label;
            //
            //     SetAnonymousSectionVisible(false);
            // }
        }

        /// <summary>Play 게임즈 이름을 얻지 못했을 때(에디터 · 인증 전 등) 계정 이름 칸에 대신 보여 줄 글자.</summary>
        private const string AccountLabel = "Play 게임즈 계정";

        /// <summary>
        /// 로그인했을 때 계정 이름 칸에 보여 줄 글자. Play 게임즈 이름이 있으면 그 이름이다
        /// (사용자 결정 2026-12-23, 인게임 프로필과 같다). 화면을 갱신할 때마다 새로 읽고 저장하지 않는다.
        /// </summary>
        private static string AccountDisplayText()
        {
            string playGamesName = PlayGamesService.GetSignedInDisplayName();
            return playGamesName.Length > 0 ? playGamesName : AccountLabel;
        }

        /// <summary>
        /// 지금 로그인한 UGS PlayerId. 초기화 전이거나 로그인하지 않았으면 null.
        /// 초기화 전에 SDK 를 건드리면 예외가 나므로 초기화 여부를 먼저 본다.
        /// </summary>
        private string CurrentOwnerId()
        {
            if (!_ugsService.IsInitialized || !_ugsService.IsSignedIn) return null;
            string playerId = _ugsService.PlayerId;
            return string.IsNullOrEmpty(playerId) ? null : playerId;
        }

        // ====================================================================
        // 닉네임 / 전적 / 내 랭킹 (Cloud Save + Leaderboard)
        // ====================================================================

        /// <summary>
        /// Cloud Save 프로필(닉네임/전적)과 Leaderboard 내 순위를 로드해 각 텍스트에 바인딩한다.
        /// 탭을 열 때(OnProfileTabShown)와 새로고침 버튼을 누를 때 호출되어 최신 데이터를 반영한다.
        /// </summary>
        private async System.Threading.Tasks.Task RefreshProfileDataAsync()
        {
            if (_profileUseCase == null)
                return;

            // [2026-12-23 비활성화] 게스트 · 실계정을 Firebase 로 나누던 조회.
            // bool guest = _authService != null && _authService.IsAnonymous;
            // PlayerProfileData profile;
            // if (guest)
            // {
            //     string firebaseOwner = _authService.FirebaseUID;
            //     if (Unity.Services.Core.UnityServices.State != Unity.Services.Core.ServicesInitializationState.Initialized ||
            //         !Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn)
            //     {
            //         if (_nicknameText != null) _nicknameText.text = "닉네임 확인 불가";
            //         return;
            //     }
            //     string ugsOwner = Unity.Services.Authentication.AuthenticationService.Instance.PlayerId;
            //     try
            //     {
            //         profile = await _profileUseCase.LoadProfileAsync(true);
            //     }
            //     catch (System.Exception)
            //     {
            //         // 원인은 Cloud Save 계층이 기록한다. 조회 실패를 실제 미설정과 구분해 표시한다.
            //         if (IsGuestProfileOwnerCurrent(firebaseOwner, ugsOwner) && _nicknameText != null)
            //             _nicknameText.text = "닉네임 확인 불가";
            //         return;
            //     }
            //     if (!IsGuestProfileOwnerCurrent(firebaseOwner, ugsOwner)) return;
            // }
            // // [2026-12-18 코드만으로 할 수 있는 남은 작업 — Plan 3-2 · 사용자 결정 D-3 「전부 추천대로」]
            // //   종전: 실계정은 느슨한 조회(실패하면 빈 프로필)를 써서, 읽기 실패 때 「게스트」와 전적 0이 보였다.
            // //   이제: 게스트처럼 엄격 조회를 써서 실패를 구분하고, 「닉네임 확인 불가」와 「-」를 보여 준다.
            // //   옛 줄은 사용자 테스트 통과 뒤 지운다(WORKFLOW [4] 기존 로직 제거 규칙).
            // // else profile = await _profileUseCase.LoadProfileAsync();
            // else
            // {
            //     // 응답이 오기 전에 로그아웃 · 계정 전환이 일어났는지 확인하려고 요청 시점의 계정을 기억한다.
            //     string realOwner = _authService != null ? _authService.FirebaseUID : null;
            //     try
            //     {
            //         profile = await _profileUseCase.LoadProfileAsync(true);
            //     }
            //     catch (System.Exception)
            //     {
            //         // 원인은 Cloud Save 계층(PlayerProfileService)이 운영 로그로 이미 남겼다 — 여기서는 화면만 바꾼다.
            //         if (IsRealProfileOwnerCurrent(realOwner))
            //             ShowProfileReadFailed();
            //         return;
            //     }
            // }

            // 응답이 오기 전에 계정이 바뀌면 남의 정보를 보여주지 않도록, 요청 시점의 PlayerId 를 기억한다.
            string owner = CurrentOwnerId();
            if (owner == null)
            {
                if (_nicknameText != null) _nicknameText.text = "닉네임 확인 불가";
                return;
            }

            PlayerProfileData profile;
            try
            {
                // true = 엄격 조회. 「읽지 못함」과 「값이 없음」을 구분한다.
                profile = await _profileUseCase.LoadProfileAsync(true);
            }
            catch (System.Exception)
            {
                // 원인은 PlayerProfileService 가 운영 로그로 이미 남겼다 — 여기서는 화면만 바꾼다.
                if (IsProfileOwnerCurrent(owner)) ShowProfileReadFailed();
                return;
            }
            if (!IsProfileOwnerCurrent(owner)) return;
            if (profile == null)
                return;

            // 저장된 닉네임#코드를 표시한다. 닉네임이 없으면 「사용자」로 표시한다
            // (종전 「게스트」 — 게스트 로그인이 없어져 바꿨다. 사용자 결정 2026-12-23).
            // [이전] profile.HasNickname ? profile.DisplayName : (guest ? "닉네임 확인 불가" : "게스트")
            if (_nicknameText != null)
                _nicknameText.text = profile.HasNickname ? profile.DisplayName : "사용자";

            // 전적.
            if (_totalGamesText != null) _totalGamesText.text = profile.TotalGames.ToString();
            if (_winsText != null) _winsText.text = profile.Wins.ToString();
            if (_lossesText != null) _lossesText.text = profile.Losses.ToString();

            // 승률: 총게임수 0이면 '-' 로 표시한다(0으로 나눌 수 없으므로).
            if (_winRateText != null)
                _winRateText.text = profile.TotalGames > 0 ? $"{profile.WinRate:F1}%" : "-";

            // 마지막 접속 종료 날짜/시각.
            if (_lastSessionText != null)
                _lastSessionText.text = FormatLastSession(profile.LastSessionEndAt);

            // 내 랭킹.
            await RefreshMyRankAsync(profile.TotalGames, owner);
        }

        // [2026-12-23 비활성화] Firebase 계정으로 확인하던 것.
        // /// <summary>
        // /// 요청을 보낸 실계정(Google · 이메일)이 지금도 그대로 로그인돼 있는지 확인한다.
        // /// 응답이 늦게 와서 다른 계정의 화면에 실패 표시를 덮어쓰는 일을 막는다.
        // /// [2026-12-18 — Plan 3-2]
        // /// </summary>
        // private bool IsRealProfileOwnerCurrent(string firebaseOwner)
        // {
        //     return this != null && _authService != null && _authService.IsLoggedIn && !_authService.IsAnonymous &&
        //         !string.IsNullOrEmpty(firebaseOwner) && _authService.FirebaseUID == firebaseOwner;
        // }

        /// <summary>
        /// 요청을 보낸 계정이 지금도 그대로 로그인돼 있는가. 화면이 사라졌으면 false.
        /// 늦게 온 응답이 다른 계정의 화면을 덮어쓰는 일을 막는다.
        /// </summary>
        /// <param name="owner">요청 시점의 PlayerId.</param>
        private bool IsProfileOwnerCurrent(string owner) => this != null && owner != null && CurrentOwnerId() == owner;

        /// <summary>
        /// 프로필을 읽지 못했을 때의 표시 — 닉네임 「닉네임 확인 불가」, 숫자 칸과 랭킹은 모두 「-」.
        /// 0을 보여 주면 「한 판도 안 했다」로 읽히므로, 모르는 값은 「-」로 둔다.
        /// [2026-12-18 코드만으로 할 수 있는 남은 작업 — Plan 3-2 · 사용자 결정 D-3]
        /// [진단] Plan 5절 T3 — 테스트 뒤 존속 여부를 사용자가 정한다.
        /// </summary>
        private void ShowProfileReadFailed()
        {
            if (_nicknameText != null) _nicknameText.text = "닉네임 확인 불가";
            if (_totalGamesText != null) _totalGamesText.text = "-";
            if (_winsText != null) _winsText.text = "-";
            if (_lossesText != null) _lossesText.text = "-";
            if (_winRateText != null) _winRateText.text = "-";
            if (_lastSessionText != null) _lastSessionText.text = "-";
            if (_myRankText != null) _myRankText.text = "-";
            GameLog.Dev.Info("UI", nameof(ProfileView), "[PROFILE-VIEW] ReadFailed",
                             "Diag=code-only-followups, DiagRev=1, View=Lobby, Account=Real");
        }

        // [2026-12-23 비활성화]
        // private bool IsGuestProfileOwnerCurrent(string firebaseOwner, string ugsOwner)
        // {
        //     return this != null && _authService != null && _authService.IsLoggedIn && _authService.IsAnonymous &&
        //         _authService.FirebaseUID == firebaseOwner &&
        //         Unity.Services.Core.UnityServices.State == Unity.Services.Core.ServicesInitializationState.Initialized &&
        //         Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn &&
        //         Unity.Services.Authentication.AuthenticationService.Instance.PlayerId == ugsOwner;
        // }

        /// <summary>
        /// 내 순위를 조회해 텍스트에 바인딩한다.
        ///   총게임수 20 미만: "랭킹: 순위 없음 (20판 이상 필요)"
        ///   20 이상 & 순위 있음: "랭킹: N위"
        ///   20 이상 & 순위 없음: "랭킹: 순위 없음"
        /// (문턱값은 랭킹 UseCase 의 최소 게임 수 상수가 단일 소스다.)
        /// </summary>
        private async System.Threading.Tasks.Task RefreshMyRankAsync(int totalGames, string owner)
        {
            if (_myRankText == null)
                return;

            if (totalGames < RankingUseCase.MinGamesForRank)
            {
                _myRankText.text = $"랭킹: 순위 없음 ({RankingUseCase.MinGamesForRank}판 이상 필요)";
                return;
            }

            int rank = _rankingUseCase != null ? await _rankingUseCase.GetMyRankAsync() : -1;
            if (!IsProfileOwnerCurrent(owner)) return; // 기다리는 사이 화면이나 계정이 바뀌었다
            _myRankText.text = rank > 0 ? $"랭킹: {rank}위" : "랭킹: 순위 없음";
        }

        /// <summary>
        /// ISO 문자열을 "yyyy-MM-dd HH:mm" 로 변환한다. 파싱 실패/빈 값이면 "-".
        /// </summary>
        private static string FormatLastSession(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso))
                return "-";

            if (System.DateTime.TryParse(iso, out System.DateTime dt))
                return dt.ToString("yyyy-MM-dd HH:mm");

            return "-";
        }

        /// <summary>
        /// 닉네임 변경 버튼 클릭 → 닉네임 변경 모달을 연다(확정 결정 3).
        /// 무료 사용 여부(hasUsedFreeNicknameChange)와 현재 닉네임을 먼저 조회해 모달에 전달하면,
        /// 모달이 무료(입력) UI 와 유료(안내) UI 중 무엇을 보여줄지 결정한다.
        /// </summary>
        private async void OnChangeNicknameClicked()
        {
            if (_profileUseCase == null)
                return;

            PlayerProfileData profile = await _profileUseCase.LoadProfileAsync();
            if (this == null) return; // 기다리는 사이 로비를 떠났다
            bool usedFree = profile != null && profile.HasUsedFreeNicknameChange;
            string currentNickname = profile != null && profile.HasNickname ? profile.Nickname : string.Empty;

            if (_nicknameChangePopup != null)
            {
                _nicknameChangePopup.Show(usedFree, currentNickname);
            }
            else
            {
                // 모달이 연결되지 않은 예외적 상황(씬 미배선 등) — 안내만 표시.
                SetStatus("닉네임 변경 창을 열 수 없습니다. (설정 필요)");
            }

            // === [구 로직 — 비활성화] 모달 없이 상태 텍스트로만 안내하던 방식 ===
            //   확정 결정 3 에 따라 실제 입력/검증/저장이 가능한 모달로 대체되었다.
            //   실기 통과 후 아래 주석 블록은 최종 삭제 예정(WORKFLOW 기존 로직 제거 규칙).
            // SetStatus(usedFree
            //     ? "닉네임 변경은 인앱 결제로 가능합니다. (준비 중)"
            //     : "최초 1회 닉네임 변경은 무료입니다. (준비 중)");
        }

        /// <summary>
        /// 새로고침 버튼 클릭 → 전적/내 랭킹을 다시 불러온다(확정 결정 2).
        /// 기존 RefreshProfileDataAsync() 를 재사용하며, 갱신 동안 전역 로딩 인디케이터를 표시한다.
        /// (UIManager 가 null 일 수 있는 상황 대비 ?. null-safe 패턴 — 규칙 L-4.)
        /// </summary>
        private async void OnRefreshClicked()
        {
            UIManager.Instance?.ShowLoading(true, "갱신 중...");
            try
            {
                await RefreshProfileDataAsync();
            }
            finally
            {
                UIManager.Instance?.ShowLoading(false);
            }
        }

        /// <summary>
        /// 닉네임 변경 버튼 표시/숨김(CanvasGroup 기반, 공통 UI 규칙 5).
        /// </summary>
        private void SetChangeNicknameVisible(bool visible)
        {
            if (_changeNicknameButtonGroup == null)
                return;

            _changeNicknameButtonGroup.alpha = visible ? 1f : 0f;
            _changeNicknameButtonGroup.blocksRaycasts = visible;
            _changeNicknameButtonGroup.interactable = visible;
        }

        // [2026-12-23 비활성화] Google · 이메일 연동과 로그아웃. 사용자 테스트 통과 뒤 지운다(WORKFLOW [4]).
        // // ====================================================================
        // // Google 연동
        // // ====================================================================
        //
        // /// <summary>
        // /// Google 연동 버튼 클릭 → AccountLinkUseCase.LinkWithGoogleAsync().
        // /// </summary>
        // private async void OnLinkGoogleClicked()
        // {
        //     ClearStatus();
        //     SetInteractable(false);
        //
        //     try
        //     {
        //         LinkResult result = await _accountLinkUseCase.LinkWithGoogleAsync();
        //
        //         switch (result)
        //         {
        //             case LinkResult.Success:
        //                 SetStatus("Google 계정 연동에 성공했습니다.");
        //                 RefreshUI();
        //                 return;
        //
        //             case LinkResult.AlreadyLinkedElsewhere:
        //                 ShowAlert("이미 다른 계정에 연동된 정보입니다.");
        //                 return;
        //
        //             case LinkResult.Failed:
        //                 var err = _accountLinkUseCase.LastError;
        //                 SetStatus(err != null ? err.Message : "연동에 실패했습니다.");
        //                 return;
        //         }
        //     }
        //     finally
        //     {
        //         SetInteractable(true);
        //     }
        // }
        //
        // // ====================================================================
        // // 이메일 연동
        // // ====================================================================
        //
        // /// <summary>
        // /// 이메일 연동 버튼 클릭 → 이메일/비밀번호 입력 검증 후 AccountLinkUseCase.LinkWithEmailAsync().
        // /// </summary>
        // private async void OnLinkEmailClicked()
        // {
        //     ClearStatus();
        //
        //     string email = _linkEmailInput != null ? _linkEmailInput.text.Trim() : string.Empty;
        //     string password = _linkPasswordInput != null ? _linkPasswordInput.text : string.Empty;
        //
        //     if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        //     {
        //         SetStatus("이메일과 비밀번호를 모두 입력하세요.");
        //         return;
        //     }
        //     if (password.Length < 6)
        //     {
        //         SetStatus("비밀번호는 6자 이상이어야 합니다.");
        //         return;
        //     }
        //
        //     SetInteractable(false);
        //
        //     try
        //     {
        //         LinkResult result = await _accountLinkUseCase.LinkWithEmailAsync(email, password);
        //
        //         switch (result)
        //         {
        //             case LinkResult.Success:
        //                 SetStatus("이메일 계정 연동에 성공했습니다. 인증 메일을 확인하세요.");
        //                 RefreshUI();
        //                 return;
        //
        //             case LinkResult.AlreadyLinkedElsewhere:
        //                 ShowAlert("이미 사용 중인 이메일입니다.");
        //                 return;
        //
        //             case LinkResult.Failed:
        //                 var err = _accountLinkUseCase.LastError;
        //                 SetStatus(err != null ? err.Message : "연동에 실패했습니다.");
        //                 return;
        //         }
        //     }
        //     finally
        //     {
        //         SetInteractable(true);
        //     }
        // }
        //
        // // ====================================================================
        // // 로그아웃
        // // ====================================================================
        //
        // /// <summary>
        // /// 로그아웃 버튼 클릭 → Firebase + UGS 세션 종료 후 Login 씬 이동.
        // /// 익명 계정 로그아웃은 복구 불가하므로 일반적으로 연동 권유가 필요하지만,
        // /// AuthSystemRules.md 규칙 3 에 따라 강제하지는 않는다 — 본 View 는 즉시 진행.
        // /// </summary>
        // private async void OnLogoutClicked()
        // {
        //     SetInteractable(false);
        //
        //     // 로그아웃은 Firebase/UGS 세션 종료(비동기)가 진행되는 동안 사용자가 멈춘 화면을
        //     // 보지 않도록, 세션 종료 시작 시점부터 전역 로딩 인디케이터를 띄운다.
        //     // (비동기 대기가 있어 SceneLoader.Load 보다 먼저 로딩을 표시해야 한다.)
        //     // 로딩을 끄는 책임은 목적지 씬(Login)의 LoginBootstrapper가 담당한다(UI 규칙 L-3).
        //     // UIManager가 null일 수 있는 상황(씬 직접 진입 등)을 대비해 ?. 로 안전 처리한다(규칙 L-4).
        //     UIManager.Instance?.ShowLoading(true, "로그아웃 중...");
        //
        //     try
        //     {
        //         await _loginUseCase.SignOutAsync();
        //         // SceneLoader.Load 가 내부에서 ShowLoading(true)를 다시 호출하므로 메시지가 갱신된다.
        //         SceneLoader.Load(_loginSceneName, "로그아웃 중...");
        //     }
        //     catch (System.Exception e)
        //     {
        //         // [운영] ⚠️ 잠정 판정 — Warn + 운영. 키는 기존 FirebaseAuthOperationFailed 재사용.
        //         //
        //         //   ⭐ 이 자리는 앞의 닉네임 계열과 달리 "중복"이 아니다. 실제 호출 경로를 따라가 확인했다 —
        //         //      LoginUseCase.SignOutAsync 는 UGS SignOut 실패만 자체 catch 로 운영 기록하고
        //         //      (LogEvent.UgsSignOutFailed), 그 뒤의 _authService.SignOutAsync() 는 try 로 감싸지
        //         //      않는다. FirebaseAuthService.SignOutAsync 도 catch 가 없어 예외가 그대로 올라온다.
        //         //      즉 Firebase 로그아웃 실패의 예외 객체를 손에 쥐는 계층은 이 catch 가 유일하다
        //         //      → LogRules 1.3 ② 의 "최종 처리 지점"이 여기다.
        //         //
        //         //   축 A: 예외로 씬 전환이 일어나지 않아 사용자는 프로필 화면에 남고, 버튼이 다시 활성화되어
        //         //         재시도할 수 있다 → 대체 경로로 계속 진행 → Warn.
        //         //   축 B ①: Firebase/Play 서비스 상태에 좌우돼 에디터에서 재현되지 않는 부류다 → 예.
        //         //   축 B ②: 화면에는 고정 문구("로그아웃 중 오류가 발생했습니다")만 뜨고 원인은 어디에도
        //         //           남지 않는다 → 예. 둘 다 "예" 이므로 운영(1.2 축 B).
        //         //           (1.3 「2↔3 단서」: UI 로 알렸더라도 원인이 이 로그에만 있으면 개발로 내리지 않는다.)
        //         //
        //         //   키를 신설하지 않은 근거: FirebaseAuthOperationFailed 는 이미 Operation= 값으로
        //         //   작업 종류를 가르도록 설계된 키다(FirebaseAuthService.ConvertException 이 같은 방식으로 쓴다).
        //         //   집계가 섞이지 않고 조치도 같은 부류(Firebase/회선 상태 확인)라 신설 조건 두 개를
        //         //   모두 충족하지 못한다 → 재사용.
        //         GameLog.Ops.Warn(LogEvent.FirebaseAuthOperationFailed, "UI", nameof(ProfileView),
        //                          "로그아웃 처리 실패 — 세션이 남은 채 프로필 화면에 머문다", e,
        //                          "Operation=SignOut");
        //         SetStatus("로그아웃 중 오류가 발생했습니다.");
        //         SetInteractable(true);
        //         // 예외로 씬 전환이 일어나지 않으므로 여기서 로딩을 직접 끈다(UI 규칙 L-3 예외 경로).
        //         UIManager.Instance?.ShowLoading(false);
        //     }
        // }

        // ====================================================================
        // 계정 삭제 (2026-12-22 뮤즈 발견 3 — Play 정책: 앱 안 계정 삭제)
        // ====================================================================

        /// <summary>계정 삭제 버튼 라벨.</summary>
        private const string DeleteAccountLabel = "계정 삭제";

        /// <summary>
        /// 계정 삭제 버튼을 확보한다. Inspector 에 연결돼 있으면 그대로 쓰고,
        /// 비어 있으면 로그아웃 버튼을 같은 부모에 복제해 만든다(씬 파일을 고치지 않는 런타임 보정 —
        /// 이 View 의 다른 런타임 배치와 같은 방식). 모양·크기는 로그아웃과 같고 글자만 다르다.
        /// </summary>
        private void EnsureDeleteAccountButton()
        {
            if (_deleteAccountButton != null || _logoutButton == null)
                return;

            GameObject clone = Instantiate(_logoutButton.gameObject, _logoutButton.transform.parent);
            clone.name = "DeleteAccountButton";
            _deleteAccountButton = clone.GetComponent<Button>();

            // 복제본은 Inspector 에서 연결한 클릭 이벤트(persistent)까지 따라오므로 비운다.
            //   (지금 로그아웃 버튼의 persistent 이벤트는 비어 있지만, 나중에 생겨도 섞이지 않게 한다.)
            _deleteAccountButton.onClick = new Button.ButtonClickedEvent();

            TextMeshProUGUI label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = DeleteAccountLabel;
        }

        /// <summary>
        /// 계정 삭제 버튼 클릭 → 확인 창 → 삭제 → 결과에 따라 로그인 화면 이동 / 재로그인 안내 / 실패 안내.
        /// 규칙: AuthSystemRules.md 「계정 삭제」.
        /// </summary>
        private void OnDeleteAccountClicked()
        {
            if (_accountDeletionUseCase == null)
                return;

            const string message =
                "계정을 삭제하면 닉네임과 전적이 모두 지워지며 되돌릴 수 없습니다.\n계정을 삭제하시겠습니까?";

            if (UIManager.Instance == null)
            {
                // 확인 창 없이 지우면 안 된다(되돌릴 수 없는 조작) — 안내만 하고 멈춘다.
                SetStatus("확인 창을 열 수 없어 계정을 삭제하지 않았습니다.");
                return;
            }

            UIManager.Instance.ShowConfirm(
                message,
                onConfirm: () => { _ = DeleteAccountAsync(); },
                onCancel: null,
                confirmLabel: "삭제",
                cancelLabel: "취소");
        }

        private async Task DeleteAccountAsync()
        {
            SetInteractable(false);
            ClearStatus();
            UIManager.Instance?.ShowLoading(true, "계정 삭제 중...");

            AccountDeletionResult result;
            try
            {
                result = await _accountDeletionUseCase.DeleteAccountAsync();
            }
            catch (System.Exception e)
            {
                // UseCase 는 예외를 던지지 않도록 만들었지만, 만약을 위해 화면이 멈추지 않게 막는다.
                GameLog.Ops.Warn(LogEvent.FirebaseAuthOperationFailed, "UI", nameof(ProfileView),
                                 "계정 삭제 처리 중 예기치 않은 예외 — 화면에 머문다", e,
                                 "Operation=DeleteAccount, Stage=Unexpected");
                result = AccountDeletionResult.Failed;
            }
            if (this == null) return; // 기다리는 사이 로비를 떠났다 — 삭제 결과는 UseCase 가 폰에 이미 적었다

            switch (result)
            {
                case AccountDeletionResult.Deleted:
                    // 세션은 UseCase 가 이미 정리했다. 로딩을 끄는 책임은 Login 씬(UI 규칙 L-3).
                    SceneLoader.Load(_loginSceneName, "계정을 삭제했습니다.");
                    return;

                // [2026-12-23 비활성화] Firebase 의 「최근 로그인 필요」 안내. 이 결과는 더 이상 나오지 않는다.
                // case AccountDeletionResult.NeedsRelogin:
                //     UIManager.Instance?.ShowLoading(false);
                //     ShowAlertThen("보안을 위해 다시 로그인한 뒤 계정 삭제 버튼을 한 번 더 눌러 주세요.\n아직 아무것도 삭제되지 않았습니다.",
                //                   () => SceneLoader.Load(_loginSceneName, "로그인 화면으로 이동 중..."));
                //     return;

                default:
                    UIManager.Instance?.ShowLoading(false);
                    ReportDeletionFailure();
                    SetInteractable(true);
                    return;
            }
        }

        /// <summary>실패 단계에 맞는 문구를 보여 주고 운영 로그를 남긴다.</summary>
        private void ReportDeletionFailure()
        {
            AccountDeletionStage stage = _accountDeletionUseCase.FailedStage;
            System.Exception error = _accountDeletionUseCase.LastError;

            // [운영] Warn — 사용자는 화면에 남아 다시 누를 수 있다(대체 경로로 계속). 원인은 이 로그에만 남는다.
            //   키는 로그아웃 실패와 같은 FirebaseAuthOperationFailed 를 Operation= 값으로 가른다(키 신설 조건 미충족).
            string data = $"Operation=DeleteAccount, Stage={stage}";
            if (error != null)
                GameLog.Ops.Warn(LogEvent.FirebaseAuthOperationFailed, "UI", nameof(ProfileView),
                                 "계정 삭제 실패 — 화면에 머문다", error, data);
            else
                GameLog.Ops.Warn(LogEvent.FirebaseAuthOperationFailed, "UI", nameof(ProfileView),
                                 "계정 삭제 실패 — 화면에 머문다", data);

            string text;
            if (stage == AccountDeletionStage.Precheck)
                text = "로그인 상태를 확인하지 못해 계정을 삭제하지 못했습니다.\n앱을 다시 시작한 뒤 시도해 주세요.";
            // [2026-12-23 비활성화] Firebase 단계는 없어졌다.
            // else if (stage == AccountDeletionStage.Firebase)
            //     text = "계정 삭제 중 오류가 발생했습니다. 아직 아무것도 삭제되지 않았습니다.\n인터넷 연결을 확인한 뒤 다시 시도해 주세요.";
            else
                // Cloud Save · UGS 단계 — 일부가 이미 지워졌을 수 있다. 같은 화면에서 다시 누르면 남은 단계만 지운다.
                text = "계정 삭제가 끝나지 않았습니다.\n앱을 끄지 말고 계정 삭제 버튼을 한 번 더 눌러 주세요.";

            ShowAlert(text);
            SetStatus(text);
        }

        // [2026-12-23 비활성화] 다시 로그인 안내에서만 쓰던 도우미.
        // /// <summary>
        // /// 알림 팝업을 띄우고 「확인」을 누르면 next 를 실행한다. UIManager 가 없으면 바로 실행한다.
        // /// </summary>
        // private void ShowAlertThen(string message, System.Action next)
        // {
        //     if (UIManager.Instance == null)
        //     {
        //         next?.Invoke();
        //         return;
        //     }
        //
        //     UIManager.Instance.ShowConfirm(
        //         message: message,
        //         onConfirm: next,
        //         onCancel: null,
        //         confirmLabel: "확인",
        //         cancelLabel: string.Empty);
        // }

        // ====================================================================
        // UI 헬퍼
        // ====================================================================

        private void SetInteractable(bool on)
        {
            if (_linkGoogleButton != null) _linkGoogleButton.interactable = on;
            if (_linkEmailButton != null) _linkEmailButton.interactable = on;
            if (_logoutButton != null) _logoutButton.interactable = on;
            if (_deleteAccountButton != null) _deleteAccountButton.interactable = on;
        }

        private void SetStatus(string text)
        {
            if (_statusText != null) _statusText.text = text ?? string.Empty;
        }

        private void ClearStatus() => SetStatus(string.Empty);

        /// <summary>
        /// 알림 팝업 표시. UIManager가 없으면 statusText 로 대체.
        /// </summary>
        private void ShowAlert(string message)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowConfirm(
                    message: message,
                    onConfirm: null,
                    onCancel: null,
                    confirmLabel: "확인",
                    cancelLabel: string.Empty);
            }
            else
            {
                // UIManager 미초기화 상태(씬 직접 진입 등) — statusText로 대체.
                SetStatus(message);
            }
        }

        /// <summary>
        /// 익명 전용 영역 표시/숨김 처리 (CanvasGroup 기반).
        /// 공통 UI 규칙 Rule 5: SetActive 대신 CanvasGroup으로 처리해
        /// LayoutGroup 안에서 공간이 사라지는 레이아웃 깨짐을 방지한다.
        /// 익명 영역이 보이지 않을 때도 공간이 유지되어, 주변 UI(로그아웃 버튼 등)가
        /// 위로 밀려올라오는 흔들림 없이 항상 같은 위치에 표시된다.
        /// </summary>
        /// <param name="visible">true=표시, false=숨김.</param>
        private void SetAnonymousSectionVisible(bool visible)
        {
            if (_anonymousSectionGroup == null)
                return;

            _anonymousSectionGroup.alpha = visible ? 1f : 0f;
            _anonymousSectionGroup.blocksRaycasts = visible;
            _anonymousSectionGroup.interactable = visible;
        }

        // ====================================================================
        // 런타임 UI 레이어 보정
        // ====================================================================

        /// <summary>
        /// 에디터 1회성 생성 UI가 기존 프로필 UI와 겹쳐 보이지 않도록,
        /// 런타임에 참조된 요소들을 하나의 패널 아래로 모은다.
        /// 씬 YAML 직접 수정 없이 직렬화 슬롯을 유지하는 안전한 보정 경로다.
        /// </summary>
        private void EnsureRuntimeLayoutPolished()
        {
            if (_runtimeLayoutPolished)
                return;

            PolishRuntimeLayout();
            _runtimeLayoutPolished = true;
        }

        private void PolishRuntimeLayout()
        {
            _profileContentPanel = FindOrCreateChild(transform, "ProfileContentPanel");
            _profileContentPanel.transform.SetAsLastSibling();

            RectTransform panelRt = _profileContentPanel.GetComponent<RectTransform>();
            // 이전 좁은 영역: (.055, .245)~(.945, .875). 외곽 탭 안에서 사용 가능한 영역을 넓힌다.
            SetAnchors(panelRt, new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.95f));

            Image panelImage = EnsureImage(_profileContentPanel);
            // 이전 반투명 단색(0.08, 0.07, 0.06, 0.62) 대신 직렬화된 기존 패널 이미지를 사용한다.
            panelImage.sprite = _panelSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = Color.white;
            panelImage.raycastTarget = true;

            CanvasGroup panelGroup = EnsureCanvasGroup(_profileContentPanel);
            SetGroupVisible(panelGroup, true);

            VerticalLayoutGroup layout = EnsureVerticalLayout(_profileContentPanel);
            layout.padding = new RectOffset(91, 91, 76, 76);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Transform statsContainer = FindStatsContainerFrom(_nicknameText != null ? _nicknameText.transform : null);
            if (statsContainer == null)
                statsContainer = FindDeep(transform, "ProfileStatsContainer");

            if (_accountInfoText == null)
                _accountInfoText = CreatePanelText("AccountInfoText", "로그인 정보 확인 중...");
            if (_statusText == null)
                _statusText = CreatePanelText("StatusText", string.Empty);

            MoveToPanel(_accountInfoText != null ? _accountInfoText.transform : null, 144f, 0f);

            if (statsContainer != null)
            {
                ConfigureStatsScroll(statsContainer);
                CanvasGroup statsGroup = EnsureCanvasGroup(statsContainer.gameObject);
                SetGroupVisible(statsGroup, true);

                VerticalLayoutGroup statsLayout = EnsureVerticalLayout(statsContainer.gameObject);
                statsLayout.spacing = 9f;
                statsLayout.padding = new RectOffset(0, 0, 0, 0);
                statsLayout.childControlWidth = true;
                statsLayout.childControlHeight = true;
                statsLayout.childForceExpandWidth = true;
                statsLayout.childForceExpandHeight = false;
                foreach (Transform row in statsContainer)
                {
                    float height = row.name == "NicknameRow" ? 168f :
                        (row.name == "LastSessionRow" || row.name == "MyRankRow" ? 104f :
                        (row.name == "StatsHeaderRow" ? 56f : 72f));
                    SetLayout(row.gameObject, height, 0f);
                    foreach (TextMeshProUGUI text in row.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        text.fontStyle &= ~(FontStyles.Bold | FontStyles.Italic);
                        StyleText(text, 36, text.alignment, Color.white);
                    }
                }
            }

            // [2026-12-23 비활성화] 연동 영역과 로그아웃 버튼은 패널로 옮기지 않고 숨긴다.
            //   옮긴 뒤 투명하게만 하면 세로 배치에 빈 자리가 남기 때문이다.
            // MoveToPanel(_anonymousSection != null ? _anonymousSection.transform : null, 92f, 0f);
            MoveToPanel(_statusText != null ? _statusText.transform : null, 64f, 0f);
            // MoveToPanel(_logoutButton != null ? _logoutButton.transform : null, 88f, 0f);
            // 계정 삭제 버튼은 로그아웃 버튼을 복제해 만들므로, 로그아웃을 숨기기 전에 먼저 만든다.
            EnsureDeleteAccountButton();
            MoveToPanel(_deleteAccountButton != null ? _deleteAccountButton.transform : null, 88f, 0f);
            HideWithoutLayout(_anonymousSection);
            HideWithoutLayout(_logoutButton != null ? _logoutButton.gameObject : null);

            // 이전 정보값25~31/안내24를 확대하되 실제 Light/Bold 역할은 그대로 유지한다.
            StyleText(_accountInfoText, 36, TextAlignmentOptions.Center, Color.white);
            if (_accountInfoText != null)
            {
                // 이 칸에는 사람이 지은 이름이 들어온다.
                //   richText = false : 이름 속 < > 를 글자 꾸밈 태그로 해석하지 않고 그대로 보여 준다.
                //   Ellipsis         : 긴 이름은 줄을 바꿔 보여 주고, 칸 높이까지 넘치면 끝을 「…」으로 줄인다.
                _accountInfoText.richText = false;
                _accountInfoText.overflowMode = TextOverflowModes.Ellipsis;
            }
            StyleText(_nicknameText, 42, TextAlignmentOptions.Center, Color.white);
            StyleText(_totalGamesText, 36, TextAlignmentOptions.Right, Color.white);
            StyleText(_winsText, 36, TextAlignmentOptions.Right, Color.white);
            StyleText(_lossesText, 36, TextAlignmentOptions.Right, Color.white);
            StyleText(_winRateText, 36, TextAlignmentOptions.Right, Color.white);
            StyleText(_lastSessionText, 36, TextAlignmentOptions.Right, Color.white);
            StyleText(_myRankText, 36, TextAlignmentOptions.Right, Color.white);
            StyleText(_statusText, 32, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.62f, 1f));

            StyleButton(_changeNicknameButton, 36);
            StyleButton(_refreshButton, 36);
            StyleButton(_logoutButton, 36);
            StyleButton(_deleteAccountButton, 36);
            foreach (Button button in new[] { _changeNicknameButton, _refreshButton })
            {
                if (button == null) continue;
                if (!button.TryGetComponent(out LayoutElement size)) size = button.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 216f;
                size.flexibleWidth = 0f;
            }

            HideDuplicateStatsContainers(transform, statsContainer);
            HideNamed(transform, "BackButton");
            HideSiblingsExceptProfilePanel();

        }

        private TextMeshProUGUI CreatePanelText(string objectName, string defaultText)
        {
            if (_profileContentPanel == null)
                return null;

            GameObject go = FindOrCreateChild(_profileContentPanel.transform, objectName);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (text == null)
                text = go.AddComponent<TextMeshProUGUI>();

            // 기본 TMP 폰트에 한글을 먼저 넣으면 glyph 경고가 발생하므로 본문 에셋을 먼저 지정한다.
            if (_bodyFont != null) text.font = _bodyFont;
            text.fontStyle &= ~FontStyles.Bold;
            text.text = defaultText;
            text.raycastTarget = false;
            return text;
        }

        // 정보 본문만 스크롤하고 계정 안내와 로그아웃은 패널 안에 고정한다.
        private void ConfigureStatsScroll(Transform stats)
        {
            GameObject scrollGo = FindOrCreateChild(_profileContentPanel.transform, "ProfileScroll");
            SetLayout(scrollGo, 0f, 1f);
            ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
            if (scroll == null) scroll = scrollGo.AddComponent<ScrollRect>();
            GameObject viewport = FindOrCreateChild(scrollGo.transform, "Viewport");
            SetAnchors((RectTransform)viewport.transform, Vector2.zero, Vector2.one);
            Image surface = EnsureImage(viewport);
            surface.color = Color.clear;
            surface.raycastTarget = true;
            if (!viewport.TryGetComponent(out RectMask2D _)) viewport.AddComponent<RectMask2D>();
            stats.SetParent(viewport.transform, false);
            RectTransform content = (RectTransform)stats;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            SetLayout(stats.gameObject, -1f, 0f);
            if (!stats.TryGetComponent(out ContentSizeFitter fitter)) fitter = stats.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = (RectTransform)viewport.transform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        /// <summary>
        /// 원래 자리에 둔 채 숨긴다. 배치 계산에서도 빼서(ignoreLayout) 빈 자리가 남지 않게 한다.
        /// </summary>
        private static void HideWithoutLayout(GameObject target)
        {
            if (target == null) return;
            if (!target.TryGetComponent(out LayoutElement layout)) layout = target.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            SetGroupVisible(EnsureCanvasGroup(target), false);
        }

        private void MoveToPanel(Transform target, float preferredHeight, float flexibleHeight)
        {
            if (target == null || _profileContentPanel == null || target == _profileContentPanel.transform)
                return;

            target.SetParent(_profileContentPanel.transform, false);
            target.SetAsLastSibling(); // 같은 부모로 다시 배치해도 계정→본문→상태→로그아웃 순서를 확정한다.
            SetLayout(target.gameObject, preferredHeight, flexibleHeight);
            SetGroupVisible(EnsureCanvasGroup(target.gameObject), true);
        }

        private static Transform FindStatsContainerFrom(Transform source)
        {
            Transform t = source;
            while (t != null)
            {
                if (t.name == "ProfileStatsContainer")
                    return t;
                t = t.parent;
            }
            return null;
        }

        private static void HideDuplicateStatsContainers(Transform root, Transform keep)
        {
            if (root == null)
                return;

            foreach (Transform child in root)
            {
                if (child.name == "ProfileStatsContainer" && child != keep)
                {
                    child.name = "ProfileStatsContainer_HiddenDuplicate";
                    SetGroupVisible(EnsureCanvasGroup(child.gameObject), false);
                }

                HideDuplicateStatsContainers(child, keep);
            }
        }

        private static void HideNamed(Transform root, string objectName)
        {
            Transform t = FindDeep(root, objectName);
            if (t != null)
                SetGroupVisible(EnsureCanvasGroup(t.gameObject), false);
        }

        private void HideSiblingsExceptProfilePanel()
        {
            if (_profileContentPanel == null)
                return;

            foreach (Transform child in transform)
            {
                if (child == _profileContentPanel.transform)
                    continue;
                if (_nicknameChangePopup != null && child == _nicknameChangePopup.transform)
                    continue;

                SetGroupVisible(EnsureCanvasGroup(child.gameObject), false);
            }
        }

        private static Transform FindDeep(Transform root, string objectName)
        {
            if (root == null)
                return null;
            if (root.name == objectName)
                return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, objectName);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static GameObject FindOrCreateChild(Transform parent, string objectName)
        {
            Transform existing = parent.Find(objectName);
            if (existing != null)
                return existing.gameObject;

            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image EnsureImage(GameObject go)
        {
            if (!go.TryGetComponent(out Image image))
                image = go.AddComponent<Image>();
            return image;
        }

        private static CanvasGroup EnsureCanvasGroup(GameObject go)
        {
            if (!go.TryGetComponent(out CanvasGroup group))
                group = go.AddComponent<CanvasGroup>();
            return group;
        }

        private static VerticalLayoutGroup EnsureVerticalLayout(GameObject go)
        {
            if (!go.TryGetComponent(out VerticalLayoutGroup layout))
                layout = go.AddComponent<VerticalLayoutGroup>();
            return layout;
        }

        private static void SetGroupVisible(CanvasGroup group, bool visible)
        {
            if (group == null)
                return;
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        private static void SetLayout(GameObject go, float preferredHeight, float flexibleHeight)
        {
            if (go == null)
                return;
            if (!go.TryGetComponent(out LayoutElement layout))
                layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = preferredHeight;
            layout.flexibleHeight = flexibleHeight;
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            if (rt == null)
                return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StyleText(TextMeshProUGUI text, int fontSize, TextAlignmentOptions alignment, Color color)
        {
            if (text == null)
                return;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
        }

        private static void StyleButton(Button button, int fontSize)
        {
            if (button == null)
                return;

            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                StyleText(label, fontSize, TextAlignmentOptions.Center, Color.black);
        }
    }
}
