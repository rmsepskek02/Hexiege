// ============================================================================
// VersionMismatchInfo.cs
// 「버전이 달라 경기에 못 들어갔다」 한 건의 정보 — 화면이 어느 팝업을 띄울지 고를 때 쓴다 (2026-12-20 신설).
//
// [초급 개발자용 설명]
//   경기 버전 비교 자체(GameProtocolVersion · Lobby 기록 · NGO 연결 승인)는 이미 main 에 있다
//   (LobbyManager.cs 의 GameProtocolVersion, NetworkGameManager 의 ApproveConnectionByProtocolVersion — 판정 1단계 1-5).
//   이 파일은 그 비교 결과를 화면까지 전하는 그릇만 더한다. 그래야 화면이
//     · 내 게임이 옛 버전  → 「업데이트」 팝업(스토어 열기)
//     · 상대 게임이 옛 버전 → 「상대방과 게임 버전이 달라…」 알림
//     · 누가 옛 버전인지 모름(연결 승인에서 거절당함) → 기존 안내 문구 그대로
//   를 고를 수 있다. 역할(Host/Client)이 아니라 「누가 옛 버전인가」로만 갈린다(GameSystemRules_Network 최상위 원칙).
//
// Task: Assets/_Project/Docs/_Tasks/2026-12-20/02_23_login-cleanup-version-compat/Plan.md 12절
// ============================================================================

namespace Hexiege.Infrastructure
{
    /// <summary>상대 버전과 내 버전의 관계.</summary>
    public enum VersionMismatchRelation
    {
        /// <summary>상대가 높다 — 내 게임이 옛 버전이다(업데이트 팝업).</summary>
        PeerNewer,

        /// <summary>상대가 낮다 — 상대 게임이 옛 버전이다(버전 기록이 없는 옛 앱 포함).</summary>
        PeerOlder,

        /// <summary>누가 옛 버전인지 모른다(Host 의 연결 승인에서 거절당한 경우).</summary>
        Unknown
    }

    /// <summary>
    /// 버전 불일치 한 건의 정보.
    /// </summary>
    public readonly struct VersionMismatchInfo
    {
        /// <summary>진단 로그 메시지 머리(검색어). Plan 7절.</summary>
        public const string DiagTag = "[VERSION-CHECK]";

        /// <summary>진단 로그 판(版) 번호.</summary>
        public const int DiagRev = 1;

        /// <summary>상대 버전. 모르면 null.</summary>
        public readonly int? PeerVersion;

        /// <summary>관계.</summary>
        public readonly VersionMismatchRelation Relation;

        /// <summary>어느 자리에서 알아챘는지(로그용 — CustomJoin / RandomClient / ApprovalRejected).</summary>
        public readonly string Path;

        public VersionMismatchInfo(int? peerVersion, VersionMismatchRelation relation, string path)
        {
            PeerVersion = peerVersion;
            Relation = relation;
            Path = path;
        }

        /// <summary>
        /// Lobby 에 적힌 Host 버전으로 관계를 정한다. 버전 기록이 없으면(null) 이 기능 이전의 옛 앱이므로 「상대가 낮다」.
        /// </summary>
        public static VersionMismatchInfo FromHostVersion(int? hostVersion, string path)
        {
            var relation = hostVersion.HasValue && hostVersion.Value > GameProtocolVersion.Current
                ? VersionMismatchRelation.PeerNewer
                : VersionMismatchRelation.PeerOlder;
            return new VersionMismatchInfo(hostVersion, relation, path);
        }

        /// <summary>진단 로그용 key=value 조각.</summary>
        public string ToLogData() =>
            $"DiagRev={DiagRev}, Path={Path ?? "-"}, Local={GameProtocolVersion.Current}, " +
            $"Peer={(PeerVersion.HasValue ? PeerVersion.Value.ToString() : "-")}, Relation={Relation}";
    }
}
