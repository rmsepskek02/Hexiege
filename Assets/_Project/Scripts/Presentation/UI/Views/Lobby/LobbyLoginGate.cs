// ============================================================================
// LobbyLoginGate.cs
// 로비의 「로그인 문지기」 — 로그인하지 못한 채 들어온 로비에서 온라인 메뉴를 잠그고, 로그인되면 푼다.
// (2026-12-23 신설 — Play 게임즈 전용 로그인. Task: _Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [무엇을 하나 — 초급자용 설명]
//   로비에 들어오는 경우는 셋이다(LoginSessionState.Access).
//     - Full        : 로그인됨. 모두 쓸 수 있다.
//     - Offline     : 인터넷이 없음. AI 대전과 설정만 쓸 수 있다.
//     - LoginFailed : 로그인하지 못함. AI 대전과 설정만 쓸 수 있다.
//   잠긴 메뉴(커스텀 · 랜덤 · 상점 · 프로필 · 랭킹)는 흐리게 보이지만 누를 수는 있다. 누르면 이유를 알려 준다.
//   흐리게 그리는 일은 각 View(BattleMainView · TabBarView)가 Restricted 를 구독해서 하고,
//   누름을 막고 안내하는 일은 BlockIfRestricted() 가 한다.
//
// [인터넷이 돌아왔을 때]
//   Offline 이면 로비에 있는 동안 연결을 살피다가, 돌아오면 화면을 띄우지 않고(Silent) 로그인한다.
//   성공하면 메뉴가 저절로 풀린다. 떠 있는 안내 창은 자동으로 닫지 않는다(공통 UI 규칙 9 — 자기 버튼으로만 닫힌다).
//
// [로비를 떠나면]
//   이 컴포넌트가 파괴되어 살피기가 멈춘다. 이미 시작한 로그인은 끝까지 진행되고 결과는 LoginSessionState 에
//   적히므로, 다음에 로비가 열릴 때 그 값으로 시작한다(AI 대전 중에는 아무 영향이 없다).
//
// LobbyRootView 가 실행 중에 붙인다. 씬에 미리 배치하지 않는다.
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using UniRx;
using UnityEngine;
using UnityEngine.UI;
using Hexiege.Application;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    /// <summary>제한된 로비의 메뉴 잠금 · 안내 · 자동 복구 담당.</summary>
    public sealed class LobbyLoginGate : MonoBehaviour
    {
        private const string OfflineMessage = "인터넷에 연결되면 할 수 있어요";
        private const string LoginFailedMessage = "로그인하면 할 수 있어요";

        /// <summary>인터넷 연결을 살피는 간격(초).</summary>
        private const float ReachabilityCheckSec = 1f;

        /// <summary>연결은 됐는데 서버 로그인이 실패했을 때 다시 시도하기까지의 간격(초). 마지막 값에서 더 늘지 않는다.</summary>
        private static readonly float[] RetryDelaysSec = { 5f, 10f, 20f, 30f };

        /// <summary>잠긴 버튼의 투명도.</summary>
        private const float LockedAlpha = 0.4f;

        private readonly ReactiveProperty<bool> _restricted = new ReactiveProperty<bool>(false);

        /// <summary>온라인 메뉴가 잠겨 있는가. 구독하면 지금 값부터 바로 받는다.</summary>
        public IReadOnlyReactiveProperty<bool> Restricted => _restricted;

        /// <summary>닉네임 때문에 로그인 씬으로 이동을 시작했는가(로비가 로딩 표시를 끄지 않게 하는 데 쓴다).</summary>
        public bool IsLeavingToLogin { get; private set; }

        private NetworkGameManager _networkGameManager;
        private PlayGamesLoginUseCase _login;
        private bool _initialized;
        private bool _loginBusy;              // 이 로비에서 시작한 로그인이 진행 중인가
        private bool _nicknameJumpPending;    // 로딩 표시가 사라지면 로그인 씬으로 이동해야 하는가
        private float _nextCheckAt;
        private int _retryIndex;

        /// <summary>
        /// 제한된 로비를 거친 뒤 아직 전적 올리기를 부르지 않았는가.
        /// 로비를 떠나면 이 컴포넌트는 사라지므로, 다음 로비가 알 수 있게 static 으로 둔다.
        /// </summary>
        private static bool s_flushOwed;

        // ====================================================================
        // 초기화 / 정리
        // ====================================================================

        /// <summary>
        /// 로비가 시작될 때 LobbyRootView 가 한 번 부른다.
        /// 로그인된 상태면 네트워크를 초기화하고, 제한된 상태면 초기화하지 않고 잠근다.
        /// </summary>
        /// <param name="networkGameManager">로그인됐을 때 초기화할 네트워크 관리자.</param>
        public void Initialize(NetworkGameManager networkGameManager)
        {
            if (_initialized) return;
            _initialized = true;
            _networkGameManager = networkGameManager;
            _login = PlayGamesService.CreateLoginUseCase();
            LoginSessionState.AccessChanged += OnAccessChanged;

            if (LoginSessionState.Access != LobbyAccess.Full)
            {
                _restricted.Value = true;
                s_flushOwed = true;
                return;
            }
            // 로비를 떠나 있는 사이 로그인은 됐지만 닉네임이 없는 경우 — 첫 닉네임 화면을 거쳐야 한다.
            if (LoginSessionState.NicknamePending)
            {
                GoToLoginForNickname();
                return;
            }
            StartOnlineServices();
            // 제한된 로비에서 시작한 로그인이 AI 대전 중에 끝났으면 OnAccessChanged 를 받을 로비가 없었다.
            // 그때 못 부른 전적 올리기를 여기서 한 번 부른다.
            FlushRecordsIfOwed();
        }

        /// <summary>
        /// 제한이 풀린 뒤 전적 올리기를 한 번만 부른다. 제한된 적이 없으면 아무것도 하지 않는다.
        ///
        /// [로비에 들어올 때마다 부르지 않는 이유]
        ///   MatchRecordService 의 올리기는 대기열을 읽고 → 서버 응답을 기다린 뒤 → 읽어 둔 목록으로 덮어쓴다.
        ///   기다리는 사이 새 기록이 대기열에 들어오면(경기 결론, 또는 다음 경기 시작 때의 강제 종료 패배 기록)
        ///   덮어쓰면서 그 기록이 사라질 수 있다. 원래 있던 문제이고 여기서 고치지 않는다(설계 J4).
        ///   매번 부르면 못 올린 전적이 있는 동안 경기 직전마다 그 틈이 새로 생기므로, 꼭 필요한 한 번으로 좁힌다.
        /// </summary>
        private static void FlushRecordsIfOwed()
        {
            if (!s_flushOwed) return;
            s_flushOwed = false;
            // 이 계정의 기록만 올라간다(MatchRecordPolicy.CanRecordForOwner).
            MatchRecordService.FlushPendingInBackground();
        }

        /// <summary>에디터에서 도메인 리로드 없이 다시 재생해도 지난 재생의 값이 남지 않게 한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_flushOwed = false;

        private void OnDestroy()
        {
            LoginSessionState.AccessChanged -= OnAccessChanged;
            _restricted.Dispose();
        }

        // ====================================================================
        // 메뉴 잠금
        // ====================================================================

        /// <summary>
        /// 잠긴 메뉴를 눌렀을 때 부른다. 잠겨 있으면 이유를 안내하고 true(이동하지 말 것)를 돌려준다.
        /// </summary>
        public bool BlockIfRestricted()
        {
            if (IsLeavingToLogin || _nicknameJumpPending) return true; // 곧 로그인 씬으로 넘어간다

            LobbyAccess access = LoginSessionState.Access;
            if (access == LobbyAccess.Full) return false;

            PlayGamesLoginUseCase.LogDiag("LockedMenu", $"Reason={access}", nameof(LobbyLoginGate));
            if (access == LobbyAccess.Offline) ShowNotice(OfflineMessage);
            else
                UIManager.Instance?.ShowConfirm(LoginFailedMessage, onConfirm: OnLoginPressed, onCancel: null,
                                                confirmLabel: "로그인", cancelLabel: "닫기");
            return true;
        }

        /// <summary>
        /// 버튼을 흐리게(또는 원래대로) 그린다. 누르면 이유를 알려 줘야 하므로 입력은 막지 않는다.
        /// </summary>
        /// <param name="button">대상 버튼.</param>
        /// <param name="locked">잠겨 있으면 true.</param>
        public static void SetLockedVisual(Button button, bool locked)
        {
            if (button == null) return;
            if (!button.TryGetComponent(out CanvasGroup group))
            {
                if (!locked) return; // 잠근 적이 없으면 붙일 필요가 없다
                group = button.gameObject.AddComponent<CanvasGroup>();
            }
            group.alpha = locked ? LockedAlpha : 1f;
        }

        private static void ShowNotice(string message) =>
            UIManager.Instance?.ShowAlert(title: "알림", message: message, onClick: null, buttonLabel: "확인");

        // ====================================================================
        // 「로그인」 버튼
        // ====================================================================

        /// <summary>안내 창의 「로그인」. 필요하면 Play 게임즈 로그인 화면을 띄운다.</summary>
        private async void OnLoginPressed()
        {
            // 창이 떠 있는 사이 이미 풀렸거나, 로그인이 진행 중이면 할 일이 없다.
            if (this == null || _loginBusy || LoginSessionState.Access == LobbyAccess.Full) return;

            _loginBusy = true;
            UIManager.Instance?.ShowLoading(true, "로그인 중...");
            PlayGamesLoginResult result;
            try
            {
                result = await _login.LoginAsync(PlayGamesSignInMode.Interactive);
            }
            catch (System.Exception e)
            {
                // UseCase 는 예외를 던지지 않도록 만들었지만, 로딩 표시가 남지 않도록 한 번 더 막는다.
                GameLog.Dev.Error("Auth", nameof(LobbyLoginGate), "로비 로그인 중 예상하지 못한 예외", e);
                result = PlayGamesLoginResult.ServerUnavailable;
            }
            if (this == null) return; // 로비를 떠났다 — 로딩은 도착한 씬이 끈다
            _loginBusy = false;

            if (result == PlayGamesLoginResult.Success && _nicknameJumpPending)
            {
                GoToLoginForNickname(); // 로딩 표시를 켠 채 바로 이동한다
                return;
            }
            UIManager.Instance?.ShowLoading(false);

            switch (result)
            {
                case PlayGamesLoginResult.Success:
                    return; // 잠금 해제는 OnAccessChanged 가 이미 했다
                case PlayGamesLoginResult.Offline:
                    LoginSessionState.SetAccess(LobbyAccess.Offline); // 이제부터 자동 복구가 살핀다
                    PlayGamesLoginUseCase.LogDiag("OfflineLobby", "Entered=True, From=LobbyLogin", nameof(LobbyLoginGate));
                    ShowNotice(OfflineMessage);
                    return;
                default:
                    ShowNotice(PlayGamesLoginUseCase.FailureMessage(result));
                    return;
            }
        }

        // ====================================================================
        // 자동 복구
        // ====================================================================

        private void Update()
        {
            if (!_initialized || IsLeavingToLogin) return;

            // 닉네임 화면으로 보내야 할 때: 다른 로딩(예: AI 대전 시작)이 진행 중이면 끼어들지 않는다.
            //   그 로딩이 게임 씬으로 넘어가면 이 오브젝트가 사라지고, 다음 로비 시작 때 Initialize 가 처리한다.
            if (_nicknameJumpPending)
            {
                if (UIManager.Instance == null || !UIManager.Instance.IsLoadingVisible) GoToLoginForNickname();
                return;
            }

            if (_loginBusy || LoginSessionState.Access != LobbyAccess.Offline) return;
            if (Time.unscaledTime < _nextCheckAt) return;

            if (!PlayGamesService.IsInternetReachable())
            {
                _nextCheckAt = Time.unscaledTime + ReachabilityCheckSec;
                _retryIndex = 0; // 다시 연결되면 짧은 간격부터 시작한다
                return;
            }
            RecoverAsync();
        }

        /// <summary>인터넷이 돌아왔을 때의 조용한 로그인. 화면에는 아무것도 띄우지 않는다.</summary>
        private async void RecoverAsync()
        {
            _loginBusy = true;
            PlayGamesLoginResult result;
            try
            {
                result = await _login.LoginAsync(PlayGamesSignInMode.Silent);
            }
            catch (System.Exception e)
            {
                GameLog.Dev.Error("Auth", nameof(LobbyLoginGate), "자동 복구 로그인 중 예상하지 못한 예외", e);
                result = PlayGamesLoginResult.ServerUnavailable;
            }
            if (this == null) return; // 로비를 떠났다 — 결과는 LoginSessionState 에 이미 적혀 있다
            _loginBusy = false;

            switch (result)
            {
                case PlayGamesLoginResult.Success:
                    PlayGamesLoginUseCase.LogDiag("Reconnected", $"Retry={_retryIndex}", nameof(LobbyLoginGate));
                    return;
                case PlayGamesLoginResult.SignInRequired:
                    // 기다려도 저절로 되지 않으므로 「로그인」 버튼이 있는 안내로 바꾼다.
                    LoginSessionState.SetAccess(LobbyAccess.LoginFailed);
                    return;
                case PlayGamesLoginResult.Offline:
                    _nextCheckAt = Time.unscaledTime + ReachabilityCheckSec;
                    return;
                default:
                    _nextCheckAt = Time.unscaledTime + RetryDelaysSec[Mathf.Min(_retryIndex, RetryDelaysSec.Length - 1)];
                    _retryIndex++;
                    return;
            }
        }

        // ====================================================================
        // 상태 변화
        // ====================================================================

        private void OnAccessChanged(LobbyAccess access)
        {
            if (this == null) return;
            if (access != LobbyAccess.Full)
            {
                _restricted.Value = true;
                s_flushOwed = true;
                return;
            }
            if (LoginSessionState.NicknamePending)
            {
                _nicknameJumpPending = true; // 실제 이동은 Update 또는 OnLoginPressed 가 한다
                return;
            }
            _restricted.Value = false;
            StartOnlineServices();
            FlushRecordsIfOwed(); // 로그인하지 못한 동안 못 올린 전적을 올린다
        }

        /// <summary>멀티플레이용 네트워크 초기화. 이미 로그인한 세션을 그대로 쓰며, 여러 번 불러도 안전하다.</summary>
        private void StartOnlineServices()
        {
            if (_networkGameManager != null) _ = _networkGameManager.InitializeAsync();
        }

        private void GoToLoginForNickname()
        {
            if (IsLeavingToLogin) return;
            IsLeavingToLogin = true;
            _nicknameJumpPending = false;
            // 닉네임을 정하고 로비로 갈 때 LoginBootstrapper.GoToNextScene 이 전적 올리기를 부르므로 여기서 또 부르지 않는다.
            s_flushOwed = false;
            PlayGamesLoginUseCase.LogDiag("NextStep", "Step=LoginScene, From=Lobby", nameof(LobbyLoginGate));
            SceneLoader.Load(SceneLoader.Login);
        }
    }
}
