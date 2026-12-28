// ============================================================================
// NetworkLinkState.cs
// 인게임 「상대와의 연결 상태」를 전역으로 알려 주는 정적 홀더 (2026-11-26 신설).
//
// [이 파일이 왜 있나 — 초급 개발자용 설명]
//   경기 중 상대 신호가 끊기면(지연) 화면에 반투명 덮개를 띄우고 게임 조작을 막아야 한다.
//   그런데 「지금 지연 중인가」를 아는 것은 Infrastructure 의 감시기(InGameLinkWatch)이고,
//   그 사실을 알아야 하는 쪽은 Presentation(덮개 UI · 결과 화면)과 Bootstrap(입력 차단)이다.
//   서로 직접 참조하면 레이어 방향이 꼬이므로, 이미 같은 목적으로 쓰이는 NetworkContext 처럼
//   Application 레이어에 「현재 상태를 적어 두는 칸」을 하나 두고 모두가 그 칸을 읽는다.
//
//   ✅ 감시기만 이 칸을 쓴다(Set 계열 메서드). 나머지는 읽기만 한다.
//   ✅ 상태가 바뀌면 GameEvents.OnNetworkLinkStateChanged 로도 알린다(덮개 UI 가 구독).
//
// [결과 사유(MatchEndCause)를 왜 여기 두는가]
//   연결 판정으로 경기가 끝나면 결과 화면이 「승리 + 상대방이 떠났습니다」 또는
//   「(승패 없이) 연결이 끊겼습니다」를 골라 보여 줘야 한다. 결과 화면은 GameEvents.OnGameEnd
//   하나를 받아 화면을 그리므로, 그 이벤트가 발행되기 **직전에** 사유를 이 칸에 적어 두면
//   결과 화면이 이벤트를 받는 순간 한 번에 올바른 화면을 그릴 수 있다.
//   (사유를 별도 이벤트로 나중에 보내면 「패배!」가 잠깐 보였다가 바뀌는 깜빡임이 생기고,
//    진단 로그 ResultShown 도 사유 없이 한 줄, 사유와 함께 또 한 줄로 갈라진다.)
//
// [2026-11-26 2차 수정 — 「문제가 생긴 쪽만 막고 피해 쪽은 막지 않는다」 (사양 ②)]
//   1차는 「지연 · 판정 중이면 무조건 반투명 덮개 + 조작 차단」이었다. 그런데 그러면 Client 가 일부러 자기 네트워크를
//   끊었을 때, 게임이 그대로 진행되는 Host 쪽 조작까지 최대 15초 막혀 버린다(악용 우려 — 사용자 지적 (다)).
//   그래서 2차부터는 「무엇을 보여 주나 · 조작을 막나」를 **차단 방식(BlockMode)** 으로 따로 정한다.
//     Overlay : 기존 반투명 덮개 「네트워크 지연」 + 조작 차단(설정 버튼만 가능) — 내 쪽 문제 · Client 가 Host 를 잃음 · 복구 중
//     Banner  : 화면 상단 알림 띠 「상대 연결 지연」만 — 조작을 막지 않는다(입력이 띠를 통과한다) — Host 이고 상대 쪽 문제 · RTT 만 느림
//     None    : 평소 화면
//   방식을 정하는 규칙은 순수 C# 정책 InGameLinkBlockPolicy 가 갖고, 감시기가 그 결과를 여기에 적는다.
//   🔴 BlocksPlayerCommands(조작 차단 — 월드 입력 · 12개 조작 입구가 읽는다)는 이제 「Overlay 일 때만」 true 다.
//
// [2026-12-07 3차 추가분 — 사용자 결정 「② 규칙으로 대응」]
//   Host 가 자기 네트워크를 끊어 Client 만 손 못 쓰게 한 채 자동 전투로 성을 부숴 이기는 악용을 막는다.
//   「Host 자기 문제 구간」(덮개 SelfProbeFailed · ProbeTimeout 이 걸린 끊김 구간) 동안 Host 기기에서 성이 무너지면
//   정상 승패 대신 Host 패배(MatchEndCause.SelfFaultCastleVoided)로 끝낸다. 구간 판단은 감시기가 하고,
//   경기 결과를 내기 전에 감시기에 맡기는 창구(SetMatchResultGate · SubmitMatchResult)가 이 파일에 있다([2026-12-27] 종전 성 파괴 전용 창구를 넓혔다).
//   [2026-12-07 3차 추가분 2 — 대칭 규칙] 「끊긴 쪽이 끊겨 있는 동안 성이 무너지면 누구 성이든 끊긴 쪽 패배」.
//   Host 기기 기준 Client 쪽 문제 구간(PeerSide) 중 성 파괴는 Client 패배 = Host 승리(MatchEndCause.PeerFaultCastle)다.
//
// task: Assets/_Project/Docs/_Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md 3절 1·4단계 (+ 같은 Plan 「2차 수정」 절)
// Application 레이어 — 순수 C# + UniRx(GameEvents). Unity.Netcode 참조 없음.
// ============================================================================

namespace Hexiege.Application
{
    /// <summary>
    /// 인게임 연결 감시 상태(Plan 2-2). Host·Client 가 같은 값을 같은 뜻으로 쓴다.
    /// </summary>
    public enum InGameLinkPhase
    {
        /// <summary>감시 중이 아님(싱글플레이 · 로비 · 감시기 생성 전).</summary>
        Inactive = 0,

        /// <summary>경기 시작 ~ 상대 신호 첫 수신 전. 침묵을 재지 않는다(경기 시작 직후 오판 방지).</summary>
        Waiting = 1,

        /// <summary>상대 신호를 정상적으로 받고 있다.</summary>
        Normal = 2,

        /// <summary>지연 — 덮개 표시 + 조작 차단. 게임은 뒤에서 계속 진행된다.</summary>
        Delayed = 3,

        /// <summary>판정 중 — 인터넷 도달 확인을 기다리는 중. 덮개 유지 + 조작 차단.</summary>
        Judging = 4,

        /// <summary>경기 결과가 정해졌다(정상 종료 · 포기 · 연결 판정). 더 이상 감시하지 않는다.</summary>
        Ended = 5
    }

    /// <summary>
    /// [2026-11-26 2차] 연결 지연 중 화면을 어떻게 막는가(사양 ②). 감시기가 InGameLinkBlockPolicy 로 정한다.
    /// </summary>
    public enum InGameLinkBlockMode
    {
        /// <summary>막지 않는다 · 아무것도 띄우지 않는다(평소 화면).</summary>
        None = 0,

        /// <summary>화면 상단 알림 띠만 띄운다 — 조작을 막지 않는다(입력이 띠를 통과한다).</summary>
        Banner = 1,

        /// <summary>반투명 덮개 + 가운데 문구 + 조작 차단(설정 버튼만 가능) — 1차의 지연 화면 그대로.</summary>
        Overlay = 2
    }

    /// <summary>
    /// [2026-11-26 2차] 차단 방식을 고른 이유(진단 로그 LinkBlockMode 의 Reason 값).
    /// </summary>
    public enum InGameLinkBlockReason
    {
        /// <summary>막을 이유가 없다(평소).</summary>
        None = 0,

        /// <summary>이번 끊김 동안 내 인터넷 확인이 한 번이라도 실패했다 — 내 쪽 문제 → 덮개.</summary>
        SelfProbeFailed = 1,

        /// <summary>내가 Host 이고 내 인터넷 확인이 모두 성공했다 — 상대 쪽 문제 → 알림 띠(내 게임은 계속 진행된다).</summary>
        PeerSide = 2,

        /// <summary>내가 Client 이고 Host 신호가 끊겼다 — 양쪽 게임이 멈춘다 → 덮개(악용 대상 아님 — 사용자 결정).</summary>
        HostLost = 3,

        /// <summary>
        /// 내가 Host 이고 아직 첫 인터넷 확인 결과가 없다 → 알림 띠로 시작(실패하면 덮개로 바뀐다).
        /// [2026-11-26 2차 보완] 끊김 구간 시작 뒤 2.0초까지만 — 그 뒤에도 결과가 없으면 <see cref="ProbeTimeout"/>.
        /// [2026-12-07 3차] 이 이유일 때 차단 방식은 Banner 가 아니라 None 이다(띠도 덮개도 없음, 조작도 막지 않음) —
        /// 확인 전에 「상대 연결 지연」을 띄우면 Host 자기 쪽 문제일 때 틀린 안내가 깜빡이기 때문이다.
        /// </summary>
        PendingProbe = 4,

        /// <summary>신호는 오지만 왕복 시간(RTT)만 느리다 → 알림 띠(지연이 크다는 이유로 조작을 막지 않는다).</summary>
        Rtt = 5,

        /// <summary>내 앱이 잠깐(13초 미만) 멈췄다가 돌아왔다 → 「연결 복구 중」 덮개(1차 그대로).</summary>
        Recovering = 6,

        /// <summary>
        /// [2026-11-26 2차 보완 — 사용자 승인] 내가 Host 이고 끊김 구간 시작 뒤 2.0초(InGameLinkBlockPolicy.PendingProbeBannerMaxSec)가
        /// 지났는데 인터넷 확인 결과가 하나도 없다 → 덮개(조작 차단). 「상대 쪽 문제라는 확인 전에는 내 쪽 문제로 본다」 —
        /// 와이파이는 붙었는데 인터넷이 안 되면 확인 응답이 최대 10초까지 늦어, 그동안 Host 가 혼자 조작하는 악용을 막는다.
        /// 이후 확인이 성공으로 오면 <see cref="PeerSide"/>(띠)로 내려간다.
        /// </summary>
        ProbeTimeout = 7
    }

    /// <summary>
    /// 결과 화면이 고를 「경기가 끝난 사유」. 연결 판정 경로만 Normal 이 아닌 값을 쓴다.
    /// </summary>
    public enum MatchEndCause
    {
        /// <summary>성 파괴·포기(연결 있음) 등 연결 판정이 아닌 모든 종료.</summary>
        Normal = 0,

        /// <summary>상대 신호가 끊겼고 내 인터넷은 된다 → 상대 이탈 → 내 승리.</summary>
        OpponentLeft = 1,

        /// <summary>상대 신호가 끊겼고 내 인터넷 확인이 실패(또는 확인 불가)했다 → 내 이탈.</summary>
        SelfDisconnected = 2,

        /// <summary>앱이 13초 이상 멈췄다가 돌아왔다 → 스스로 패배 처리.</summary>
        SelfPauseDefeat = 3,

        /// <summary>연결이 없는 상태(지연 중 포함)에서 포기했다 → 그 기기에서 즉시 처리.</summary>
        OfflineForfeit = 4,

        /// <summary>
        /// [2026-12-07 3차 추가분 — 사용자 결정 「② 규칙으로 대응」] Host 자기 문제 구간(덮개 SelfProbeFailed · ProbeTimeout 이
        /// 한 번이라도 걸린 끊김 구간) 동안 Host 기기에서 성이 파괴됐다 → 그 성 파괴를 승패로 인정하지 않고 Host 패배(끊긴 쪽 결과)로 끝낸다.
        /// 결과 화면은 끊긴 쪽 화면(승패 글자 없음 · 「연결이 끊겼습니다」)이다 — GameEndUI 가 Normal · OpponentLeft 가 아닌 사유를
        /// 모두 끊긴 쪽으로 그리므로 화면 코드는 바꾸지 않았다. SelfDisconnected 를 다시 쓰지 않고 새 값으로 둔 이유:
        /// 진단 로그 ResultShown Cause= 만 보고도 「15초 판정으로 끊김」과 「성 파괴를 무효로 처리」를 가를 수 있게 하기 위함이다.
        /// </summary>
        /// <remarks>[2026-12-27] 이름은 「성」이지만 시간 판정 · 포기가 이 구간에 나온 경우에도 쓴다(옛 로그와 대조하려고 이름은 두었다).</remarks>
        SelfFaultCastleVoided = 5,

        /// <summary>
        /// [2026-12-07 3차 추가분 2 — 사용자 결정 「추천안대로」(대칭 규칙)] Host 기기 기준 「Client 쪽 문제 구간」
        /// (끊김 구간에서 Host 인터넷 확인이 성공해 상대 쪽 문제로 확인된 동안 — 차단 이유 PeerSide)에 Host 기기에서 성이 무너졌다
        /// → 어느 쪽 성이든 끊긴 쪽(Client) 패배 = Host 승리로 끝낸다. 결과 화면은 OpponentLeft 와 같은 「승리 / 상대방이 떠났습니다」다
        /// (GameEndUI 가 이 값을 OpponentLeft 와 같은 갈래로 그린다). OpponentLeft 를 다시 쓰지 않은 이유: 진단 로그 ResultShown Cause= 로
        /// 「15초 판정 승리」와 「Client 끊김 중 성 파괴 승리」를 가르기 위함이다.
        /// </summary>
        /// <remarks>[2026-12-27] 이름은 「성」이지만 시간 판정 · 포기가 이 구간에 나온 경우에도 쓴다(옛 로그와 대조하려고 이름은 두었다).</remarks>
        PeerFaultCastle = 6,

        /// <summary>
        /// [2026-12-17 판정 2단계 2-4] 12분 강제 판정에서 타일·본기지 체력·골드·킬이
        /// 전부 동률이라 무승부로 끝났다(결정 8번). 승자는 TeamId.Neutral 로 발표되며,
        /// 결과 화면은 「무승부」를 보여 준다. 연결 판정이 아니므로 재경기·카운트다운은
        /// 정상 종료와 같게 동작하고, 전적에는 승패 어느 쪽으로도 넣지 않는다(3단계).
        /// </summary>
        Draw = 7,

        /// <summary>
        /// [2026-12-17 판정 3단계 3-3] 증거가 부족해 승패를 확정하지 않은 무효 경기(결정 4번).
        /// 상대 신호를 한 번도 받지 못한 채 끊김 통보만으로 판정 시점에 왔거나,
        /// 도달 확인 이력이 승리 확정에 모자란 경우다. 승자는 TeamId.Neutral 로
        /// 발표되고 결과 화면은 승패 글자 없이 무효를 알리며, 전적에는 반영하지 않는다.
        /// 로컬 결론 전용이라 상대 기기로 전파되지 않는다(프로토콜 변경 없음).
        /// </summary>
        Invalid = 8
    }

    /// <summary>
    /// [2026-12-27] 방장이 낸 경기 결과의 종류. 결과 확인 관문(NetworkLinkState.SubmitMatchResult)에 넘기고 진단 로그 Source= 로 남긴다.
    /// </summary>
    public enum MatchResultSource
    {
        /// <summary>성 파괴.</summary>
        Castle = 0,

        /// <summary>10분 체크포인트에서 타일 70% 이상.</summary>
        Checkpoint = 1,

        /// <summary>서든데스 중 타일 70% 달성.</summary>
        SuddenDeath = 2,

        /// <summary>12분 강제 판정(무승부 포함).</summary>
        Forced = 3,

        /// <summary>연결이 있는 상태의 포기.</summary>
        Forfeit = 4
    }

    /// <summary>
    /// 연결 상태가 바뀌었음을 알리는 이벤트 데이터(GameEvents.OnNetworkLinkStateChanged).
    /// </summary>
    public readonly struct NetworkLinkStateChangedEvent
    {
        /// <summary>새 감시 상태.</summary>
        public readonly InGameLinkPhase Phase;

        /// <summary>「연결 복구 중」 문구를 보여야 하는가(13초 미만으로 앱이 돌아온 직후).</summary>
        public readonly bool IsRecovering;

        /// <summary>[2026-11-26 2차] 차단 방식(BlockMode)까지 담는 이벤트 데이터를 만든다.</summary>
        /// <remarks>
        /// [2026-12-08 정리 — 사용자 승인 「추천대로」] 1차 호환용 2인자 생성자(차단 방식을 1차 규칙 「지연 · 판정 중 = 덮개」로
        /// 채우던 것)와 그 규칙 함수 LegacyBlockMode 를 지웠다. 부르는 곳이 하나도 없었고, 지금 차단 방식은 감시기가
        /// 3차 규칙(InGameLinkProbeSchedule)으로 직접 정해 이 생성자에 넘긴다 — 생성자는 이제 이것 하나뿐이다.
        /// </remarks>
        /// <param name="phase">새 감시 상태.</param>
        /// <param name="isRecovering">「연결 복구 중」 표시 여부.</param>
        /// <param name="blockMode">화면을 막는 방식(덮개 · 알림 띠 · 없음).</param>
        /// <param name="blockReason">그 방식을 고른 이유.</param>
        public NetworkLinkStateChangedEvent(InGameLinkPhase phase, bool isRecovering,
            InGameLinkBlockMode blockMode, InGameLinkBlockReason blockReason)
        {
            Phase = phase;
            IsRecovering = isRecovering;
            BlockMode = blockMode;
            BlockReason = blockReason;
        }

        /// <summary>[2026-11-26 2차] 화면을 막는 방식.</summary>
        public readonly InGameLinkBlockMode BlockMode;

        /// <summary>[2026-11-26 2차] 그 방식을 고른 이유.</summary>
        public readonly InGameLinkBlockReason BlockReason;
    }

    /// <summary>
    /// 인게임 연결 상태의 전역 읽기 창구. 쓰는 쪽은 감시기(Infrastructure InGameLinkWatch) 하나뿐이다.
    /// </summary>
    public static class NetworkLinkState
    {
        /// <summary>현재 감시 상태. 싱글플레이·로비에서는 Inactive.</summary>
        public static InGameLinkPhase Phase { get; private set; } = InGameLinkPhase.Inactive;

        /// <summary>「연결 복구 중」 문구를 보여야 하는가.</summary>
        public static bool IsRecovering { get; private set; }

        /// <summary>
        /// 지금이 멀티플레이 경기 씬인가. 감시기가 만들어질 때 켜지고 Game 씬이 내려갈 때 꺼진다.
        /// 🔴 NetworkContext.IsNetworkActive 와 다른 점: 연결이 끊겨 NGO 가 내려간 뒤에도
        ///    씬이 남아 있는 동안은 계속 true 다. 결과 화면이 「끊긴 뒤에도」 카운트다운·로비 정리를
        ///    멀티 방식으로 하려면 이 값이 필요하다(Plan 3절 9단계).
        /// </summary>
        public static bool IsMultiplayerMatch { get; private set; }

        /// <summary>
        /// 이번 경기 결과가 이미 정해졌는가(어떤 경로든 GameEvents.OnGameEnd 가 한 번 발행됐는가).
        /// 연결 판정이 정상 결과를 덮어쓰지 않게 하는 중복 깃발이다(Plan 2-2 「정상 경기 종료가 우선」, U-10).
        /// </summary>
        public static bool IsMatchResultDecided { get; private set; }

        // ====================================================================
        // [2026-12-23] 경기가 시작되기 전의 상대 이탈 — 씬을 건너는 두 값
        // [2026-12-27] 최초 경기뿐 아니라 재경기를 불러오는 동안에도 쓴다(이름의 FirstMatch 를 MatchStart 로 바꿨다).
        //
        // [초급자용 설명] 위 값들은 「경기 중」을 다루고, 아래 두 값은 「경기 씬으로 넘어가기 시작한 뒤 ~ 경기가
        //   실제로 시작되기 전」을 다룬다. 이 사이에 로비 화면은 사라지고 경기 화면은 아직 없어서, 두 씬이 함께 볼 수
        //   있는 정적 값이 필요하다. 쓰는 쪽은 NetworkGameManager 하나다.
        // ====================================================================

        /// <summary>
        /// 멀티 경기(최초 경기 · 재경기)로 넘어가기 시작했고 경기는 아직 시작되지 않았는가.
        /// 이 값이 켜져 있으면 연결이 이미 끊겨 있어도 Game 씬이 싱글플레이 맵을 불러오지 않는다(GameBootstrapper.Start).
        /// </summary>
        public static bool IsMatchStartPending { get; private set; }

        // 「경기 시작 전에 상대가 나가 로비로 돌려보냈다」 — 로비가 도착해서 안내를 한 번 띄우고 비운다.
        private static bool s_matchStartAbortNotice;

        /// <summary>경기 「시작 전」 구간을 켜거나 끈다(NetworkGameManager 전용).</summary>
        /// <param name="pending">켜면 true.</param>
        public static void SetMatchStartPending(bool pending)
        {
            IsMatchStartPending = pending;
        }

        /// <summary>로비에 도착하면 「경기를 열지 못했다」 안내를 띄우도록 예약한다(NetworkGameManager 전용).</summary>
        public static void RequestMatchStartAbortNotice()
        {
            s_matchStartAbortNotice = true;
        }

        /// <summary>예약된 안내가 있으면 true 를 돌려주고 예약을 비운다(로비 화면이 시작할 때 한 번 부른다).</summary>
        public static bool TakeMatchStartAbortNotice()
        {
            bool requested = s_matchStartAbortNotice;
            s_matchStartAbortNotice = false;
            return requested;
        }

        /// <summary>결과 화면이 고를 종료 사유. OnGameEnd 발행 직전에 정해진다.</summary>
        public static MatchEndCause MatchEndCause { get; private set; } = MatchEndCause.Normal;

        /// <summary>
        /// 지연 덮개 UI 가 씬에 있는가. 덮개가 Awake 에서 직접 알린다.
        /// 감시기는 이 값이 false 면 「덮개 없이 조작만 막는다」는 경고를 한 번 남긴다.
        /// </summary>
        public static bool HasLagOverlay => s_lagOverlayCount > 0;

        /// <summary>
        /// 씬에 있는 덮개 수. bool 이 아니라 수로 세는 이유: 재경기로 같은 씬을 다시 불러올 때 새 덮개의 Awake 와
        /// 옛 덮개의 OnDestroy 중 무엇이 먼저 불리는지 코드로 확정할 수 없어서, 순서와 무관하게 맞게 하기 위함이다.
        /// </summary>
        private static int s_lagOverlayCount;

        /// <summary>
        /// 지금 플레이어 조작(건설·생산·연구·스킬 등) 요청을 서버로 보내면 안 되는가.
        /// 1차: 지연·판정 중일 때만 true(Plan 2-6 「지연 중 누른 조작은 반영하지 않고 재전송하지 않는다」 — U-5).
        /// 2차: 차단 방식이 Overlay(덮개)일 때만 true — 아래 remarks.
        /// </summary>
        /// <remarks>
        /// [2026-11-26 2차 — 사양 ②] 「Overlay(덮개) 방식일 때만」 막는다. Banner(알림 띠)는 막지 않는다 —
        /// 상대 쪽 문제로 지연이 보이는 Host 의 조작을 막으면 일부러 끊는 쪽이 상대 조작을 묶어 둘 수 있기 때문이다(악용 방지).
        /// (1차는 지연 · 판정 중이면 차단 방식과 무관하게 무조건 막았다.)
        /// </remarks>
        public static bool BlocksPlayerCommands =>
            IsMultiplayerMatch && BlockMode == InGameLinkBlockMode.Overlay;

        /// <summary>지연 덮개를 보여야 하는가. 결과가 정해졌으면 결과 화면이 우선이라 보이지 않는다.</summary>
        public static bool ShowsLagOverlay => BlocksPlayerCommands && !IsMatchResultDecided;

        /// <summary>
        /// [2026-11-26 2차] 화면 상단 알림 띠(조작을 막지 않음)를 보여야 하는가. 결과가 정해졌으면 보이지 않는다.
        /// </summary>
        public static bool ShowsLagBanner =>
            IsMultiplayerMatch && BlockMode == InGameLinkBlockMode.Banner && !IsMatchResultDecided;

        /// <summary>[2026-11-26 2차] 지금 화면을 막는 방식(덮개 · 알림 띠 · 없음). 감시기가 정한다.</summary>
        public static InGameLinkBlockMode BlockMode { get; private set; } = InGameLinkBlockMode.None;

        /// <summary>[2026-11-26 2차] 그 방식을 고른 이유(진단 · 문구 선택용).</summary>
        public static InGameLinkBlockReason BlockReason { get; private set; } = InGameLinkBlockReason.None;

        /// <summary>[2026-11-26 2차] 알림 띠 UI 가 씬에 있는가. 띠가 Awake 에서 직접 알린다(덮개와 같은 방식).</summary>
        public static bool HasLagBanner => s_lagBannerCount > 0;

        /// <summary>[2026-11-26 2차] 씬에 있는 알림 띠 수(덮개 수를 세는 이유와 같다 — 재경기 씬 재로드 순서 무관).</summary>
        private static int s_lagBannerCount;

        // ====================================================================
        // [2026-12-27] 결과 확인 관문 — 방장이 낸 결과를 발표하기 전에 감시기에 맡기는 창구
        //
        // [초급자용 설명] 왜 필요한가
        //   결과는 방장 기기가 정한다. 그런데 방장이 결과를 낸 순간 이미 연결이 끊겨 있으면 참가자는 그 결과를 받지 못하고,
        //   조금 뒤 자기 기기에서 다른 결론을 낸다(두 폰의 승패가 엇갈린다). 그래서 결과를 바로 발표하지 않고 잠깐 붙잡아,
        //   상대의 새 신호가 오면(연결이 살아 있으면) 그대로 발표하고, 끊긴 것으로 밝혀지면 「끊긴 쪽 패배」로 끝낸다.
        //
        // [초급자용 설명] 왜 「처리 함수를 등록하는 칸」이 Application 에 있나
        //   연결 상태를 아는 곳은 Infrastructure 의 감시기(InGameLinkWatch)다. Application 의 GameEndUseCase 는
        //   Infrastructure 를 직접 부를 수 없으므로(레이어 규칙), 감시기가 경기 시작 때 이 칸에 함수를 넣어 두고
        //   결과를 내는 쪽은 이 칸을 통해서만 맡긴다. 칸이 비어 있으면(싱글플레이 · 감시기 없음) 그 자리에서 바로 발표한다.
        // ====================================================================

        /// <summary>
        /// 결과를 먼저 맡아 볼 함수(감시기가 넣는다). 인자 = 결과 종류, 승자(무승부면 Neutral), 발표할 때 할 일.
        /// true = 감시기가 맡았다(나중에 발표하거나 끊긴 쪽 패배로 끝낸다). false = 맡지 않았다 → 바로 발표한다.
        /// </summary>
        private static System.Func<MatchResultSource, Hexiege.Domain.TeamId, System.Action, bool> s_matchResultGate;

        /// <summary>지금 붙잡아 둔 결과가 있는가. 켜져 있는 동안 시간 판정을 다시 하지 않는다. 쓰는 쪽은 감시기 하나다.</summary>
        public static bool IsMatchResultHeld { get; private set; }

        /// <summary>결과 확인 관문 함수를 넣는다(감시기 전용). null 을 넣으면 비운다.</summary>
        /// <param name="gate">결과를 먼저 맡아 볼 함수.</param>
        public static void SetMatchResultGate(
            System.Func<MatchResultSource, Hexiege.Domain.TeamId, System.Action, bool> gate)
        {
            s_matchResultGate = gate;
        }

        /// <summary>붙잡아 둔 결과가 있는지 적는다(감시기 전용).</summary>
        /// <param name="held">붙잡았으면 true, 풀었으면 false.</param>
        public static void SetMatchResultHeld(bool held)
        {
            IsMatchResultHeld = held;
        }

        /// <summary>
        /// [결과를 내는 모든 자리가 부른다] 결과를 관문에 맡긴다. 관문이 없거나 맡지 않으면 publish 를 그 자리에서 바로 실행한다.
        /// </summary>
        /// <param name="source">결과 종류(로그용).</param>
        /// <param name="winner">승자(무승부면 Neutral).</param>
        /// <param name="publish">실제로 발표할 때 할 일(사유 기록 · OnGameEnd 등). 많아야 한 번 실행된다.</param>
        public static void SubmitMatchResult(MatchResultSource source, Hexiege.Domain.TeamId winner, System.Action publish)
        {
            System.Func<MatchResultSource, Hexiege.Domain.TeamId, System.Action, bool> gate = s_matchResultGate;
            if (gate != null && gate(source, winner, publish)) return;
            publish();
        }

        // ====================================================================
        // 쓰기 — 감시기(InGameLinkWatch) 전용
        // ====================================================================

        /// <summary>
        /// 새 멀티플레이 경기 시작 — 지난 경기 값을 모두 지우고 Waiting 으로 시작한다.
        /// </summary>
        public static void BeginMatch()
        {
            IsMultiplayerMatch = true;
            IsMatchResultHeld = false; // [2026-12-27] 지난 경기에서 붙잡은 결과는 남기지 않는다
            IsMatchResultDecided = false;
            MatchEndCause = MatchEndCause.Normal;
            // [2026-11-26 2차] 차단 방식까지 함께 비운다(종전에는 상태만 Waiting 으로 바꿨다).
            SetLinkState(InGameLinkPhase.Waiting, false, InGameLinkBlockMode.None, InGameLinkBlockReason.None);
        }

        /// <summary>
        /// 경기 씬이 내려갔다 — 감시를 끝내고 싱글플레이 기본값으로 되돌린다.
        /// </summary>
        public static void EndMatch()
        {
            IsMultiplayerMatch = false;
            IsMatchResultHeld = false; // [2026-12-27]
            IsMatchResultDecided = false;
            MatchEndCause = MatchEndCause.Normal;
            // [2026-11-26 2차] 차단 방식까지 함께 비운다(종전에는 상태만 Inactive 로 바꿨다).
            SetLinkState(InGameLinkPhase.Inactive, false, InGameLinkBlockMode.None, InGameLinkBlockReason.None);
        }

        /// <summary>
        /// [2026-11-26 2차] 감시 상태와 차단 방식을 함께 바꾼다. 넷 중 하나라도 실제로 바뀌었을 때만
        /// GameEvents.OnNetworkLinkStateChanged 를 발행한다(덮개 · 알림 띠 UI 가 이 이벤트로 즉시 켜지고 꺼진다).
        /// </summary>
        /// <param name="phase">새 감시 상태.</param>
        /// <param name="isRecovering">「연결 복구 중」 문구 표시 여부.</param>
        /// <param name="blockMode">화면을 막는 방식.</param>
        /// <param name="blockReason">그 방식을 고른 이유.</param>
        /// <remarks>
        /// [2026-12-08 정리] 상태를 바꾸는 창구는 이제 이 메서드 하나다. 1차 호환 래퍼 SetPhase(상태 + 복구 표시만 받고
        /// 차단 방식은 1차 규칙으로 채우던 것)는 부르는 곳이 없어 지웠다(감시기 InGameLinkWatch 와 EndMatch 모두 이 메서드를 부른다).
        /// </remarks>
        public static void SetLinkState(InGameLinkPhase phase, bool isRecovering,
            InGameLinkBlockMode blockMode, InGameLinkBlockReason blockReason)
        {
            if (Phase == phase && IsRecovering == isRecovering && BlockMode == blockMode && BlockReason == blockReason) return;
            Phase = phase;
            IsRecovering = isRecovering;
            BlockMode = blockMode;
            BlockReason = blockReason;
            GameEvents.OnNetworkLinkStateChanged.OnNext(
                new NetworkLinkStateChangedEvent(phase, isRecovering, blockMode, blockReason));
        }

        /// <summary>
        /// 결과 종료 사유를 적는다. 🔴 반드시 GameEvents.OnGameEnd 발행 <b>직전</b>에 부른다.
        /// </summary>
        /// <param name="cause">종료 사유.</param>
        public static void SetMatchEndCause(MatchEndCause cause)
        {
            MatchEndCause = cause;
        }

        /// <summary>경기 결과가 정해졌다고 표시한다(어떤 경로의 OnGameEnd 든).</summary>
        public static void MarkMatchResultDecided()
        {
            IsMatchResultDecided = true;
        }

        /// <summary>지연 덮개 UI 가 씬에 생겼다/사라졌다를 알린다(덮개 UI 의 Awake/OnDestroy).</summary>
        /// <param name="present">덮개가 있으면 true.</param>
        public static void SetLagOverlayPresent(bool present)
        {
            s_lagOverlayCount += present ? 1 : -1;
            if (s_lagOverlayCount < 0) s_lagOverlayCount = 0;
        }

        /// <summary>[2026-11-26 2차] 알림 띠 UI 가 씬에 생겼다/사라졌다를 알린다(띠 UI 의 Awake/OnDestroy).</summary>
        /// <param name="present">띠가 있으면 true.</param>
        public static void SetLagBannerPresent(bool present)
        {
            s_lagBannerCount += present ? 1 : -1;
            if (s_lagBannerCount < 0) s_lagBannerCount = 0;
        }

        /// <summary>
        /// 에디터 「도메인 리로드 없이 플레이」 대비 — 플레이 시작 때 정적 값을 비운다.
        /// (Application 은 UnityEngine 속성을 쓰지 않으므로 Infrastructure 감시기 파일이 이 메서드를 부른다.)
        /// </summary>
        public static void ResetForNewRuntime()
        {
            IsMultiplayerMatch = false;
            IsMatchResultDecided = false;
            MatchEndCause = MatchEndCause.Normal;
            s_lagOverlayCount = 0;
            s_lagBannerCount = 0;                       // [2026-11-26 2차]
            s_matchResultGate = null;                   // [2026-12-27]
            IsMatchResultHeld = false;                  // [2026-12-27]
            Phase = InGameLinkPhase.Inactive;
            IsRecovering = false;
            BlockMode = InGameLinkBlockMode.None;       // [2026-11-26 2차]
            BlockReason = InGameLinkBlockReason.None;   // [2026-11-26 2차]
            IsMatchStartPending = false;           // [2026-12-23]
            s_matchStartAbortNotice = false;            // [2026-12-23]
        }
    }
}
