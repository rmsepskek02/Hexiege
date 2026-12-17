// ============================================================================
// LocalPlayerTeam.cs
// 현재 로컬 플레이어의 팀 정보를 전역으로 접근하기 위한 정적 홀더.
//
// 역할:
//   - NetworkGameFlow에서 팀이 결정되면 여기에 저장
//   - 게임 내 어느 시스템이든 LocalPlayerTeam.Current로 로컬 팀 조회 가능
//   - 싱글플레이 기본값은 Blue 팀
//
// 사용 예시:
//   // 팀 설정 (NetworkGameFlow에서 호출)
//   LocalPlayerTeam.Set(TeamId.Red);
//
//   // 팀 조회 (UI, 입력 처리 등에서)
//   if (LocalPlayerTeam.Current == TeamId.Blue) { ... }
//
// Infrastructure 레이어 — 네트워크 팀 정보 전역 접근점.
// ============================================================================

using Hexiege.Domain;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 현재 로컬 플레이어의 팀을 전역에서 접근 가능하게 하는 정적 홀더.
    /// NetworkGameFlow에서 팀을 결정하면 Set()을 호출해 갱신.
    /// 싱글플레이 기본값: Blue 팀.
    /// </summary>
    public static class LocalPlayerTeam
    {
        // ====================================================================
        // 상태
        // ====================================================================

        /// <summary>현재 로컬 플레이어의 팀. 기본값은 Blue(싱글플레이 호환).</summary>
        public static TeamId Current { get; private set; } = TeamId.Blue;

        /// <summary>NetworkGameFlow가 실제로 팀을 할당했는지 여부. 타임아웃 감지용.</summary>
        public static bool IsAssigned { get; private set; } = false;

        // ====================================================================
        // API
        // ====================================================================

        /// <summary>
        /// 로컬 플레이어 팀을 설정.
        /// NetworkGameFlow.WaitForTeamAndSendReady()에서 호출.
        /// </summary>
        /// <param name="team">할당된 팀.</param>
        public static void Set(TeamId team)
        {
            Current = team;
            IsAssigned = true;
        }

        /// <summary>반대 팀을 돌려준다(Blue ↔ Red).</summary>
        /// <param name="team">기준 팀.</param>
        /// <returns>반대 팀.</returns>
        public static TeamId OpponentOf(TeamId team) => team == TeamId.Blue ? TeamId.Red : TeamId.Blue;

        /// <summary>
        /// [2026-12-17 판정 1단계 1-2] Host 기기에서 ClientId 의 배정 팀을 조회한다.
        /// <para>
        /// [초급자용] 종전에는 여러 곳에서 「ClientId 0 = Blue, 그 외 = Red」로 가정했다. 지금 배정
        /// (NetworkGameFlow 가 Host=Blue 로 <see cref="Set"/> 한다)에서는 맞지만, 진영 배정이 바뀌면
        /// 포기 판정과 소유권 검증이 한꺼번에 뒤집힌다. 그래서 Host 본인의 배정 팀(<see cref="Current"/>)을
        /// 기준으로 삼는다 — 발신자가 Host 본인이면 그 팀, 아니면 반대 팀이다.
        /// 🔴 Host 기기에서만 부른다. Client 기기의 <see cref="Current"/> 는 Client 본인 팀이라 기준이 반대가 된다.
        /// </para>
        /// </summary>
        /// <param name="clientId">팀을 조회할 발신자 ClientId.</param>
        /// <param name="hostClientId">Host 본인의 ClientId(NetworkManager.LocalClientId).</param>
        /// <returns>발신자의 배정 팀.</returns>
        public static TeamId TeamOfClientOnHost(ulong clientId, ulong hostClientId)
            => clientId == hostClientId ? Current : OpponentOf(Current);

        /// <summary>
        /// 팀을 기본값(Blue)으로 초기화.
        /// 씬 전환이나 연결 해제 시 호출.
        /// </summary>
        public static void Reset()
        {
            Current = TeamId.Blue;
            IsAssigned = false;
        }
    }
}
