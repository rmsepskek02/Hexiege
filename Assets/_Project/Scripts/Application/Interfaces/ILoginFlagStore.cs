// ============================================================================
// ILoginFlagStore.cs
// 로그인과 관련해 「폰에 남겨 두는 표시」 두 개를 읽고 쓰는 계약.
// (2026-12-23 신설 — Play 게임즈 전용 로그인. Task: _Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [초급자용 설명]
//   앱을 껐다 켜도 기억해야 하는 값이 두 개 있다.
//     - HasLoggedInOnce       : 이 폰에서 한 번이라도 로그인에 성공했는가(인터넷이 없을 때 AI 대전을 열어 줄지 정한다)
//     - AccountDeletedPending : 계정을 지운 뒤 아직 「새로 시작하기」를 누르지 않았는가(누르기 전에는 자동 로그인하지 않는다)
//   🔴 계정 식별자(PlayerId)는 여기 저장하지 않는다. 필요한 것은 「예/아니오」뿐이다.
//   실제 저장은 Infrastructure 의 PlayerPrefsLoginFlagStore 가 한다.
// ============================================================================

namespace Hexiege.Application
{
    /// <summary>폰에 남기는 로그인 표시 저장소. 값을 바꾸면 바로 저장된다.</summary>
    public interface ILoginFlagStore
    {
        /// <summary>이 폰에서 한 번이라도 로그인에 성공했으면 true.</summary>
        bool HasLoggedInOnce { get; set; }

        /// <summary>계정을 삭제한 뒤 아직 「새로 시작하기」를 누르지 않았으면 true.</summary>
        bool AccountDeletedPending { get; set; }
    }
}
