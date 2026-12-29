// ============================================================================
// PlayerPrefsLoginFlagStore.cs
// 로그인 표시(ILoginFlagStore)를 Unity PlayerPrefs 에 저장하는 구현.
// (2026-12-23 신설 — Play 게임즈 전용 로그인. Task: _Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [초급자용 설명]
//   PlayerPrefs 는 폰에 작은 값을 저장하는 Unity 기능이다. 앱을 지우면 함께 사라지므로
//   앱을 다시 설치한 폰은 「새 설치」로 취급된다.
//   참/거짓을 저장하는 기능이 없어 1/0 정수로 저장한다.
//   🔴 PlayerId · 토큰 · 인증 코드는 저장하지 않는다.
// ============================================================================

using UnityEngine;
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>PlayerPrefs 기반 로그인 표시 저장소. 자체 상태가 없어 여러 개 만들어도 같은 값을 본다.</summary>
    public sealed class PlayerPrefsLoginFlagStore : ILoginFlagStore
    {
        private const string HasLoggedInOnceKey = "Hexiege.Login.HasLoggedInOnce.v1";
        private const string AccountDeletedPendingKey = "Hexiege.Login.AccountDeletedPending.v1";

        /// <summary>이 폰에서 한 번이라도 로그인에 성공했으면 true.</summary>
        public bool HasLoggedInOnce
        {
            get => Read(HasLoggedInOnceKey);
            set => Write(HasLoggedInOnceKey, value);
        }

        /// <summary>계정을 삭제한 뒤 아직 「새로 시작하기」를 누르지 않았으면 true.</summary>
        public bool AccountDeletedPending
        {
            get => Read(AccountDeletedPendingKey);
            set => Write(AccountDeletedPendingKey, value);
        }

        private static bool Read(string key) => PlayerPrefs.GetInt(key, 0) == 1;

        private static void Write(string key, bool value)
        {
            // 값이 같으면 저장하지 않는다(불필요한 디스크 쓰기 방지).
            if (Read(key) == value) return;

            if (value) PlayerPrefs.SetInt(key, 1);
            else PlayerPrefs.DeleteKey(key);

            // 앱이 강제로 꺼져도 남도록 바로 저장한다.
            PlayerPrefs.Save();
        }
    }
}
