// ============================================================================
// LoginSessionState.cs
// 앱이 켜져 있는 동안만 유지되는 로그인 상태(정적 홀더).
// (2026-12-23 신설 — Play 게임즈 전용 로그인. Task: _Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [초급자용 설명 — 왜 정적(static)인가]
//   로그인 씬 → 로비 씬 → 게임 씬으로 넘어가면 씬 안의 오브젝트는 모두 사라진다.
//   「로비를 제한된 상태로 열어야 하는가」 같은 값은 씬이 바뀌어도 남아야 하므로 정적 클래스에 둔다.
//   로비를 떠난 뒤에 로그인이 끝나더라도 값은 여기에 정상으로 적히고, 다음에 로비가 열릴 때 그 값을 읽는다.
//
//   앱을 끄면 사라진다. 껐다 켜도 남아야 하는 값은 ILoginFlagStore 에 둔다.
// ============================================================================

using System;

namespace Hexiege.Application
{
    /// <summary>로비에서 어떤 메뉴까지 쓸 수 있는가.</summary>
    public enum LobbyAccess
    {
        /// <summary>모두 쓸 수 있다. 기본값 — 에디터에서 로비 씬을 바로 실행해도 전과 같이 동작하게 하기 위해서다.</summary>
        Full,

        /// <summary>인터넷이 없어 AI 대전과 설정만 쓸 수 있다.</summary>
        Offline,

        /// <summary>로그인하지 못해 AI 대전과 설정만 쓸 수 있다.</summary>
        LoginFailed
    }

    /// <summary>이번 실행 동안의 로그인 상태. Unity 메인 스레드에서만 읽고 쓴다.</summary>
    public static class LoginSessionState
    {
        /// <summary>
        /// 이번 실행에서 로그인한 계정의 PlayerId. 로그인 전이거나 세션을 정리했으면 빈 문자열.
        /// 계정 삭제 직전에 「지금 계정이 로그인한 그 계정인가」를 비교하고, 전적의 주인을 정할 때 쓴다.
        /// 🔴 로그에는 GameLog.HashId 로만 남기고, 폰에 저장하지 않는다.
        /// </summary>
        public static string LoginPlayerId { get; private set; } = string.Empty;

        /// <summary>로비 메뉴 상태.</summary>
        public static LobbyAccess Access { get; private set; } = LobbyAccess.Full;

        /// <summary>로그인은 됐지만 닉네임이 없어 첫 닉네임 화면을 거쳐야 하면 true.</summary>
        public static bool NicknamePending { get; set; }

        /// <summary>로비 메뉴 상태가 실제로 바뀌었을 때 알린다. 구독한 쪽은 사라질 때 반드시 구독을 푼다.</summary>
        public static event Action<LobbyAccess> AccessChanged;

        /// <summary>로그인이 끝까지 성공했을 때의 값을 한 번에 적는다(셋 중 일부만 바뀐 상태를 만들지 않는다).</summary>
        /// <param name="playerId">로그인한 PlayerId.</param>
        /// <param name="nicknamePending">닉네임이 아직 없으면 true.</param>
        public static void SetLoggedIn(string playerId, bool nicknamePending)
        {
            LoginPlayerId = playerId ?? string.Empty;
            NicknamePending = nicknamePending;
            SetAccess(LobbyAccess.Full);
        }

        /// <summary>로그인한 계정 정보를 비운다(새 로그인 시도 전 · 계정 삭제 뒤). 메뉴 상태는 바꾸지 않는다.</summary>
        public static void ClearLogin()
        {
            LoginPlayerId = string.Empty;
            NicknamePending = false;
        }

        /// <summary>로비 메뉴 상태를 바꾸고, 값이 달라졌을 때만 알린다.</summary>
        /// <param name="access">새 상태.</param>
        public static void SetAccess(LobbyAccess access)
        {
            if (Access == access) return;
            Access = access;
            try
            {
                AccessChanged?.Invoke(access);
            }
            catch (Exception e)
            {
                // 화면 쪽 오류가 로그인 자체를 실패로 만들지 않게 여기서 막는다(상태 값은 이미 바뀌었다).
                GameLog.Dev.Error("Auth", nameof(LoginSessionState), "로비 상태 알림 처리 중 예외", e,
                                  $"Access={access}");
            }
        }

        /// <summary>
        /// 플레이를 시작할 때 값을 기본값으로 되돌린다.
        /// 에디터의 「도메인 리로드 끄기」 설정에서는 정적 값이 지난 플레이의 값으로 남기 때문에 필요하다.
        /// </summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LoginPlayerId = string.Empty;
            Access = LobbyAccess.Full;
            NicknamePending = false;
            AccessChanged = null;
        }
    }
}
