// ============================================================================
// InGameLinkWatch.cs
// 인게임 연결 감시기 — 경기 중 「상대가 아직 있는가」를 Host·Client 가 각자 같은 방식으로 지켜본다
// (2026-11-26 신설 — task: _Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md 3절 3단계).
//
// [무엇을 하나 — 초급 개발자용 설명]
//   1) 1초마다 상대에게 「나 여기 있다」 신호를 보낸다(실제 RPC 는 NetworkGameEndController 가 보낸다 —
//      RPC 는 NetworkBehaviour 에서만 보낼 수 있기 때문이다).
//   2) 상대 신호를 받으면 그 시각과 왕복 시간(RTT)을 상태기계(InGameLinkMonitor)에 넣는다.
//   3) 상태기계가 「지연」이라고 하면 덮개를 띄우게 하고(NetworkLinkState → 덮개 UI) 조작을 막는다.
//   4) 상태기계가 「판정 중」이라고 하면(침묵 15초 · 끊김 통보) 내 인터넷이 되는지 확인한다.
//        되면 → 상대가 나간 것 → 내 승리 / 안 되면(확인 못 함 포함) → 내가 끊긴 것 → 내 이탈.
//   5) 내 앱이 13초 이상 멈췄다가 돌아오면 → 스스로 패배 처리(상대 쪽은 이미 판정했을 것이므로).
//
// [왜 NetworkBehaviour 가 아니라 일반 MonoBehaviour 인가 — 이 구조의 핵심]
//   연결이 끊기면 NGO 가 NetworkBehaviour 들을 **디스폰**한다. 감시기가 NetworkBehaviour 안에 있으면
//   바로 그 순간(판정이 가장 필요한 순간) 같이 멈춰 버린다(결과 화면 감시가 그렇게 돼 있다 — Research 2-4).
//   그래서 측정 task 의 관찰자(InGameDisconnectObserver)처럼 **NetworkObject 가 아닌 빈 GameObject** 에 붙여
//   Game 씬이 내려갈 때까지 살게 한다.
//
// [🔴 릴리스 빌드에서도 동작한다]
//   관찰자와 달리 이 파일 전체를 #if 로 감싸지 않았다. 판정 기능은 실제 플레이어 기기에서 돌아야 하기 때문이다.
//   진단 로그(GameLog.Dev)만 [Conditional] 로 릴리스에서 사라진다(LogRules §1.7).
//
// [🔴 역할(Host/Client)로 갈리는 것은 「배달 수단」뿐]
//   판정 코드는 양쪽이 똑같다. RPC 방향(Host=ClientRpc, Client=ServerRpc)과 「Host 는 Client 의 첫 신호를 받은 뒤부터
//   보낸다」(아래 TrySendHeartbeat 주석)만 다르다 — 최상위 원칙 · 규칙 2 확정 D.
//
// [로그 빈도 — LogRules §1.14 금지 8] 신호 송수신마다 남기지 않는다. 상태가 바뀔 때만 1줄.
//
// [2026-11-26 2차 수정 — 사용자 확정 사양 ①~⑥ (Plan 「2차 수정」 절)]
//   ① 인터넷 확인 반복: 끊김 구간 동안 「진입 직후 · 일정 간격 · 판정 시점」에 확인한다(InGameLinkProbeSchedule).
//      한 번이라도 실패하면 판정은 「내 이탈(SelfLeft)」 — 판정 시점에 성공해도 마찬가지. 모두 성공이면 OpponentLeft.
//      (1차: 판정 시점 1회만 — 와이파이를 껐다 켠 기기가 판정 시점에 인터넷이 돌아와 「양쪽 승리」가 났다.)
//   ② 조작 차단 기준: 「문제가 생긴 쪽만 막고 피해 쪽은 막지 않는다」 — InGameLinkBlockPolicy 가 덮개(Overlay)/알림 띠(Banner)를 고른다.
//   ③ 표시 시점: 신호 0.5초 · 무응답 1.0초 · 신호가 오면 즉시 해제(InGameLinkMonitor).
//   ④ 조작 처리 확인 진단: CommandSent(보낸 쪽) ↔ CommandApplied(Host 처리) — 「조작 도장」(CommandStamp)으로 Seq · 보낸 시각을 잇는다.
//   ⑥ 진단 로그 DiagRev=3 — LinkProbeStart/Result(Seq · Kind · AnyFailed), LinkBlockMode, LinkGapEpisode, LinkDelaySummary,
//      LinkDelayEnter/Exit 의 깜빡임 관찰 키(DelayNo · SinceLastExitMs · SignalGapMs · ShownMs · ExitBy), CommandSent/CommandApplied.
//
// [2026-12-07 3차 추가분 — 사용자 결정 「② 규칙으로 대응」 (게임 시계 재설계는 보류 · 별도 task)]
//   「Host 자기 문제 구간」= Host 기기의 끊김 구간에서 차단 이유가 SelfProbeFailed 또는 ProbeTimeout(덮개)이 된 순간부터
//   그 끊김 구간이 끝날 때까지(신호 복귀로 지연 해제 · 판정 결론 · 경기 결과 확정). [추가분 2에서 바뀜] 중간에 이유가 PeerSide 로 내려가면(상대 쪽 문제 확인) 구간을 닫는다(EndBy=PeerSideConfirmed).
//   이 구간 중 Host 기기에서 어느 쪽 성이든 무너지면(GameEndUseCase → NetworkLinkState.SubmitMatchResult → 이 감시기)
//   정상 승패를 내지 않고 Host 패배(MatchEndCause.SelfFaultCastleVoided — 끊긴 쪽 결과 화면)로 결론을 낸다.
//   Client 는 신호가 끊겨 있으므로 기존 15초 판정에서 OpponentLeft(승리)로 수렴한다(Client 코드 변경 없음).
//   진단 로그 DiagRev=5: SelfFaultEpisode(Op=Begin/End) · CastleDestroyedDuringSelfFault · DeferredShutdown.
//
// [2026-12-07 3차 추가분 2 — 사용자 결정 「추천안대로」: 규칙을 대칭으로]
//   「끊긴 쪽(자기 인터넷 확인이 실패한 쪽)이 끊겨 있는 동안 성이 무너지면, 누구 성이든 끊긴 쪽 패배」.
//   ① Host 자기 문제 구간: 확인이 성공해 PeerSide(상대 쪽 문제)가 확인되면 닫는다(EndBy=PeerSideConfirmed).
//      (위 「PeerSide 로 내려가도 이어진다」는 추가분 1의 사양을 이것으로 바꿨다 — ProbeTimeout 뒤 늦은 성공이면 닫힌다.)
//   ② Client 쪽 문제 구간(Host 기기 기준) 신설: 끊김 구간에서 Host 차단 이유가 PeerSide 인 동안 Host 기기에서 성이 무너지면
//      어느 쪽 성이든 Client 패배 = Host 승리(MatchEndCause.PeerFaultCastle — 결과 화면은 「승리 / 상대방이 떠났습니다」).
//      Client 기기는 끊겨 있어 자기 확인이 실패했으므로 기존 판정에서 SelfLeft(패배)로 수렴한다(Client 코드 변경 없음).
//   RTT 띠(RTT 만 느림)는 끊김 구간이 아니라 두 구간 모두 대상이 아니다. PendingProbe 창(첫 확인 결과 전)도 대상이 아니다.
//   진단 로그 DiagRev=6: PeerFaultEpisode(Op=Begin/End) · CastleDestroyedDuringPeerFault 추가, SelfFaultEpisode End 에 EndBy=PeerSideConfirmed 추가.
//
// [2026-12-07 QA 수정 — qa-tester 정적 분석 BUG-1 · BUG-2, 사용자 승인 「추천대로 진행해」]
//   BUG-1(양쪽 승리): 앱을 2~13초 백그라운드로 내렸다 돌아온 기기는 그 정지를 이번 끊김 구간의 「내 쪽 문제」로 기록한다
//          (InGameLinkProbeSchedule.MarkSelfPause — 효과는 인터넷 확인 실패와 같다: 이 구간이 판정까지 가면 SelfLeft).
//          신호가 정상으로 돌아와 구간이 끝나면 기록은 지워지고 경기는 계속된다. 역할 무관(Host · Client 같은 코드).
//   BUG-2(지터로 승패 뒤집힘): 성 파괴 규칙 구간(자기 문제 · Client 쪽 문제 모두)은 상대 신호 무응답이
//          FaultCastleRuleMinSilenceSec(3.0초) 이상일 때부터 연다. 그 전의 성 파괴는 정상 승패. 화면 표시 · 조작 차단 · 판정 규칙은 그대로다.
//          단, 앱 정지 복귀 기록이 있는 구간의 자기 문제 구간은 이 조건 없이 연다(이미 2초 이상 멈춘 「확정된 내 쪽 문제」라 지터가 아니다).
//   진단 로그 DiagRev=7: SelfFaultFromPause 추가, SelfFaultEpisode/PeerFaultEpisode Begin 에 MinSilenceSec · SelfPause 키,
//          LinkVerdict · CastleDestroyedDuring* 에 SelfPause 키, LinkWatchStart 에 FaultCastleRuleMinSilenceSec 키를 더했다.
//
// [2026-12-17 판정 1단계 1-1 — Host 복구 중 성 파괴 구멍 수정]
//   종전에는 Host 가 2~13초 멈췄다 돌아온 「연결 복구 중」(Recovering) 동안 차단 이유가 Recovering 으로 고정돼,
//   앱 정지 기록이 있어도 자기 문제 구간이 열리지 않았다. 그 사이 성이 무너지면 정상 승패가 났다(끊긴 쪽 패배 규칙 미적용).
//   이제는 차단 이유(화면 표시)와 별개로, 정지 시간 + 복귀 후 경과가 FaultCastleRuleMinSilenceSec(3.0초) 이상이면
//   복구 중에도 자기 문제 구간을 연다. 정지+복귀 경과가 3.0초 미만인 성 파괴는 종전대로 정상 승패다(1~3초 창 유지).
//   Client 쪽 대칭은 종전 그대로다 — Client 정지 중에는 Host 쪽 무응답이 3.0초를 넘는 순간 Client 쪽 문제 구간이 열린다.
//   진단 로그 DiagRev=8: SelfFaultEpisode Begin 의 Reason 에 Recovering 이 나올 수 있다(복구 중 열린 구간).
//
// [2026-12-27 결과 확인 관문]
//   방장이 내는 모든 결과(성 파괴 · 10분 · 서든데스 · 12분 · 연결 있는 포기)를 이 감시기가 잠깐 붙잡는다.
//     상대의 새 신호가 오면 → 원래 결과를 발표한다(EndBy=Signal).
//     3.0초 구간이 열리면 → 끊긴 쪽 패배(EndBy=SelfFault | PeerFault). 구간이 이미 열려 있으면 붙잡지 않고 바로 그렇게 끝낸다.
//     이탈 판정이나 앱 정지 판정이 먼저 나오면 → 그 판정(EndBy=Verdict).
//   진단 로그 DiagRev=10: ResultHoldBegin · ResultHoldEnd.
//
// Infrastructure 레이어 — Unity.Netcode 사용 허용.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UniRx;
using Hexiege.Domain;
using Hexiege.Application; // GameLog · GameEvents · NetworkLinkState · InGameLinkMonitor. ⚠️ 수식 없는 Application 은 Hexiege.Application 이다.

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 인게임 연결 감시기. 경기마다 Game 씬에 하나 만들어지고 씬과 함께 사라진다.
    /// Host·Client 양쪽에서 같은 코드로 신호 송수신 · 지연 판단 · 이탈 판정을 한다.
    /// </summary>
    public sealed class InGameLinkWatch : MonoBehaviour
    {
        // ====================================================================
        // 상수
        // ====================================================================

        /// <summary>로그 카테고리 System.</summary>
        private const string LogSystem = "Network";

        /// <summary>LinkWatchStart 줄에 실제 전송 계층 끊김 시간을 남기기 위해 읽는 직렬화 필드 이름(읽기 전용).</summary>
        private const string DisconnectTimeoutField = "m_DisconnectTimeoutMS";

        /// <summary>
        /// [2026-12-07 QA 수정 BUG-2] 성 파괴 규칙 구간(Host 자기 문제 구간 · Client 쪽 문제 구간)을 열기 위한 최소 무응답 시간(초).
        /// <para>
        /// [왜 필요한가 — 초급자용] 지연 표시는 상대 신호가 1.0초(DelayEnterSilenceSec)만 끊겨도 시작된다. 신호는 0.5초 간격이라
        /// 모바일 · Relay 에서 1초 남짓 끊기는 「지터(잠깐 흔들림)」는 드물지 않다. 그런데 그 순간 Host 인터넷 확인이 성공하면
        /// 곧바로 「Client 쪽 문제 구간」이 열려, 마침 그때 무너진 성이 정상 승패를 뒤집을 수 있었다(qa-tester BUG-2 —
        /// 예: Host 성이 무너져 Client 가 이겨야 하는데 Host 승리).
        /// 그래서 성 파괴를 「끊긴 쪽 패배」로 바꾸는 규칙은 무응답이 이 시간 이상 이어진 「진짜 끊김」에만 적용한다.
        /// 이 시간 전의 성 파괴는 정상 승패다. 3.0초 = 지연 진입(1.0초) + Host 의 「확인 결과 기다리는 최대 시간」
        /// (PendingProbeBannerMaxSec 2.0초) — 확인 결과가 정상 범위 안에 나오고도 끊김이 이어졌다는 뜻이다.
        /// </para>
        /// 덮개 · 띠 표시, 조작 차단, 15초 판정 규칙에는 쓰지 않는다(성 파괴 규칙 구간의 시작 시점에만 쓴다).
        /// 임시값 — 실기 후 조정.
        /// </summary>
        private const double FaultCastleRuleMinSilenceSec = 3.0;

        // ====================================================================
        // 정적 — 현재 살아 있는 감시기 1개
        // ====================================================================

        /// <summary>현재 경기의 감시기. 씬이 내려가 파괴되면 Unity null 비교로 null 이 된다.</summary>
        private static InGameLinkWatch s_current;

        // ====================================================================
        // 인스턴스 상태
        // ====================================================================

        private NetworkManager _networkManager;          // 구독한 NetworkManager(해제할 때 같은 대상에서 빼기 위해 보관)
        private bool _isServer;                          // 이 기기가 Host 인가(배달 수단 선택에만 쓴다)
        private NetworkGameEndController _endController; // 신호 RPC · 로컬 결론을 맡기는 컨트롤러(같은 Game 씬)
        private InGameLinkMonitor _monitor;              // 상태기계(순수 C#)
        private bool _subscribed;                        // NGO 콜백 구독 중인가
        private IDisposable _gameEndSubscription;        // 「결과가 정해졌다」 구독

        private double _nextHeartbeatAt;                 // 다음 신호 송신 시각(realtime 초)
        private double _lastPeerSentAt = -1d;            // 상대가 보낸 마지막 신호의 「상대 시계」 송신 시각(-1 = 없음)
        private double _lastPeerReceivedAt;              // 그 신호를 내가 받은 시각(내 realtime 초)

        private double _lastAliveMonotonicSec;           // [2026-12-17 1-4] 마지막으로 살아 있던(Update 를 돈) 단조 시계 시각(초). 앱 정지 측정용

        private InternetReachabilityProbe _probe;        // 인터넷 도달 확인기(판정 때만 쓰므로 그때 만든다)
        private Task<InternetReachabilityResult> _probeTask; // 진행 중인 도달 확인(null = 없음)
        private double _probeStartedAt;                  // 도달 확인을 시작한 시각(realtime 초)
        private bool _concluded;                         // 이 감시기가 이미 결론을 냈는가(경기당 1회)
        private bool _matchEndLogged;                    // LinkWatchStop Reason=MatchEnd 를 남겼는가

        private bool _overlayMissingWarned;              // 「덮개가 씬에 없다」 경고를 남겼는가(경기당 1회)
        private bool _updateErrorLogged;                 // 매 프레임 틱 예외를 이미 남겼는가(경기당 1회)

        // ── 조작 차단(2차 방어) 집계 ─────────────────────────────────────
        private string _lastBlockedCommand;              // 이번 지연 동안 마지막으로 막은 명령 이름
        private int _blockedCommandCount;                // 이번 지연 동안 막은 명령 수

        // ── [2026-11-26 2차] 인터넷 확인 반복(사양 ①) · 차단 방식(사양 ②) ─────────
        private InGameLinkProbeSchedule _probeSchedule;  // 끊김 구간 동안의 확인 일정 · 결과 집계(순수 C#)
        private string _lastJudgeProbeText = DisconnectDiag.None; // 판정 시점 확인 결과 글자(LinkVerdict Probe= 값 — 1차 키 유지)
        private InGameLinkBlockMode _blockMode;          // 지금 감시기가 정한 차단 방식(바뀔 때만 LinkBlockMode 로그)
        private InGameLinkBlockReason _blockReason;      // 그 이유
        private bool _bannerMissingWarned;               // 「알림 띠가 씬에 없다」 경고를 남겼는가(경기당 1회)

        // ── [2026-11-26 2차] 깜빡임 관찰 집계(LinkDelaySummary — 감시 끝에 1줄) ─────
        private int _shortDelayCount;                    // ShortDelaySec(1.0초)보다 짧게 떴다 사라진 지연 수
        private double _totalDelaySec;                   // 지연 표시 시간 합(초)
        private double _maxDelaySec;                     // 가장 길었던 지연 표시(초)
        private int _bannerShownCount;                   // 차단 방식이 None/Overlay → Banner 로 바뀐 횟수
        private int _overlayShownCount;                  // 차단 방식이 None/Banner → Overlay 로 바뀐 횟수

        // ── [2026-12-07 3차 추가분] Host 자기 문제 구간 · 그 구간 중 성 파괴 ─────────────
        private bool _selfFaultActive;                   // [Host] 지금 「자기 문제 구간」인가(구간이 끝날 때까지 켜진 채 유지)
        private double _selfFaultStartedAt;              // 그 구간이 시작된 시각(realtime 초)
        private InGameLinkBlockReason _selfFaultFirstReason; // 구간을 시작시킨 이유(SelfProbeFailed | ProbeTimeout)
        private int _selfFaultCount;                     // 이번 경기에서 자기 문제 구간이 시작된 횟수(로그 SelfFaultNo)
        private bool _selfFaultCastleHandled;            // 이번 구간에서 성 파괴를 맡아 결론을 냈는가(End 로그용)
        private double _selfPauseResumedAt = double.NaN; // [2026-12-17 1-1] 마지막 앱 정지에서 돌아온 시각(realtime 초). 정지 시간 + 복귀 후 경과로 3.0초 규칙을 잰다
        // ── [2026-12-07 3차 추가분 2] Client 쪽 문제 구간(Host 기기 기준 — PeerSide 가 확인된 끊김 구간) ─────────────
        private bool _peerFaultActive;                   // [Host] 지금 「Client 쪽 문제 구간」인가
        private double _peerFaultStartedAt;              // 그 구간이 시작된 시각(realtime 초)
        private int _peerFaultCount;                     // 이번 경기에서 Client 쪽 문제 구간이 시작된 횟수(로그 PeerFaultNo)
        private bool _peerFaultCastleHandled;            // 이번 구간에서 성 파괴를 맡아 결론을 냈는가(End 로그용)
        private bool _shutdownPending;                   // 성 파괴 결론 뒤 「감시기 다음 Update 에서 연결 종료」가 남아 있는가

        // ── [2026-12-27] 결과 확인 관문 — 붙잡아 둔 결과(많아야 하나) ─────────────
        private Action _heldPublish;                     // 발표할 때 할 일. null = 붙잡은 결과 없음
        private MatchResultSource _heldSource;           // 붙잡은 결과의 종류
        private TeamId _heldWinner;                      // 붙잡은 결과의 승자(무승부면 Neutral)
        private double _heldSince;                       // 붙잡은 시각(realtime 초)
        private int _heldIgnoredCount;                   // 붙잡은 동안 또 나와서 무시한 결과 수

        // ── [2026-11-26 2차] 조작 처리 확인 진단(사양 ④) ────────────────────────
        private int _commandSentSeq;                     // 이 기기가 보낸 조작 번호(경기마다 1부터)
        private readonly Dictionary<ulong, Queue<CommandStamp>> _commandStamps
            = new Dictionary<ulong, Queue<CommandStamp>>(); // [Host] 보낸 쪽별 「아직 처리 안 된 조작 도장」
        private readonly Dictionary<ulong, int> _commandRecvSeq
            = new Dictionary<ulong, int>();              // [Host] 보낸 쪽별 처리한 조작 수(순서 대조용 RecvSeq)

        /// <summary>도장을 보관하는 최대 수(보낸 쪽마다). 짝 없는 도장이 쌓여 메모리가 늘지 않게 하는 상한.</summary>
        private const int MaxPendingStamps = 32;

        /// <summary>
        /// [2026-11-26 2차] 「조작 도장」 — 보낸 쪽이 조작 RPC 바로 앞에 따로 보내는 (번호, 보낸 시각).
        /// 조작 RPC 12개의 인자를 바꾸지 않고(에디터 자체 검증 도구가 그 RPC 들을 지금 인자 그대로 직접 부른다)
        /// Host 가 「몇 번째 조작이 몇 ms 뒤에 처리됐나」를 알 수 있게 한다.
        /// </summary>
        private readonly struct CommandStamp
        {
            public readonly int Seq;          // 보낸 쪽 조작 번호
            public readonly long SentUtcMs;   // 보낸 쪽 기기 시계(UtcMs)
            public readonly bool Local;       // Host 자신의 조작인가(같은 시계 — 지연은 사실상 0)

            public CommandStamp(int seq, long sentUtcMs, bool local)
            {
                Seq = seq;
                SentUtcMs = sentUtcMs;
                Local = local;
            }
        }

        // ====================================================================
        // 진입점 — NetworkCombatController.OnNetworkSpawn 에서 1회 (🔴 #if 밖 — 릴리스에서도)
        // ====================================================================

        /// <summary>
        /// 경기 시작 — 감시기를 만들거나(없으면) 재사용하고 감시를 시작한다.
        /// 예외를 밖으로 던지지 않는다 — 부른 쪽(NetworkCombatController.OnNetworkSpawn)의 나머지 초기화를 지키기 위함.
        /// </summary>
        /// <param name="networkManager">실행 중인 NetworkManager.</param>
        /// <param name="isServer">이 기기가 서버(Host)인가.</param>
        /// <param name="scene">감시기를 둘 씬(부른 쪽 오브젝트의 씬 — Game 씬이 내려갈 때 같이 사라지게).</param>
        public static void BeginMatch(NetworkManager networkManager, bool isServer, Scene scene)
        {
            try
            {
                if (networkManager == null) return;

                InGameLinkWatch watch = s_current;
                if (watch != null && watch.gameObject.scene != scene)
                {
                    // 🔴 지난 경기의 감시기가 **다른(곧 내려갈) 씬**에 아직 남아 있다(재경기 씬 재로드 순서 — 미확인).
                    //    그것을 재사용하면 그 씬이 내려갈 때 새 경기 감시기까지 함께 사라진다. 그래서 옛 것은 감시만
                    //    끝내 두고(파괴는 씬이 한다) 새 씬에 새로 만든다. 옛 것의 OnDestroy 는 s_current 가 자기가 아니므로
                    //    전역 상태를 건드리지 않는다.
                    watch.StopWatching("NextMatchStarted");
                    watch = null;
                    s_current = null;
                }

                if (watch == null)
                {
                    // NetworkObject 가 아닌 빈 GameObject — NGO 스폰/디스폰과 무관하게 씬 수명만 따른다.
                    var go = new GameObject(nameof(InGameLinkWatch));
                    if (scene.IsValid() && scene.isLoaded && go.scene != scene)
                        SceneManager.MoveGameObjectToScene(go, scene);
                    watch = go.AddComponent<InGameLinkWatch>();
                    s_current = watch;
                }
                else
                {
                    // 같은 씬에서 다음 경기가 시작됐다(현재 구조에서는 재경기가 씬을 다시 불러오므로 드물다).
                    watch.StopWatching("NextMatchStarted");
                }

                watch.StartWatching(networkManager, isServer);
            }
            catch (Exception e)
            {
                SafeWarn("감시기 시작 실패 — 이번 경기는 연결 판정 없이 진행된다",
                         "LinkWatchError", "Stage=Begin, Exception=" + e.GetType().Name);
            }
        }

        /// <summary>
        /// [NetworkGameEndController 의 신호 RPC 수신부가 부른다] 상대 「나 여기 있다」 신호가 도착했다.
        /// </summary>
        /// <param name="peerSentAt">상대가 보낸 시각(상대 기기 시계 — 비교하지 않고 되돌려 주기만 한다).</param>
        /// <param name="echoOfMySentAt">상대가 마지막으로 받은 「내」 신호의 송신 시각(내 시계). 없으면 음수.</param>
        /// <param name="echoHoldSec">상대가 그 내 신호를 받은 뒤 이 신호를 보내기까지 쥐고 있던 시간(초).</param>
        public static void ReceivePresenceHeartbeat(double peerSentAt, double echoOfMySentAt, double echoHoldSec)
        {
            InGameLinkWatch watch = s_current;
            if (watch == null) return;
            watch.OnHeartbeatReceived(peerSentAt, echoOfMySentAt, echoHoldSec);
        }

        /// <summary>
        /// [조작 입구 12곳이 맨 앞에서 부른다 — 2차 방어, Plan 3절 7단계]
        /// 지금 지연·판정 중이면 true 를 돌려준다 → 부른 쪽은 요청을 보내지 않고 끝낸다(U-5 「반영하지 않고 재전송하지 않음」).
        /// 같은 지연 동안 같은 명령이 연속으로 막히면 첫 1줄만 남기고 나머지는 세기만 한다(해제 때 합계 1줄).
        /// </summary>
        /// <param name="command">막힌 명령 이름(예: RequestBuild).</param>
        /// <returns>막았으면 true.</returns>
        public static bool TryBlockPlayerCommand(string command)
        {
            if (!NetworkLinkState.BlocksPlayerCommands) return false;
            InGameLinkWatch watch = s_current;
            if (watch != null) watch.NoteBlockedCommand(command);
            return true;
        }

        /// <summary>
        /// [2026-11-26 2차 — 사양 ④] [조작 입구 12곳이 「차단 검사를 통과한 뒤 · RPC 를 보내기 직전」에 부른다]
        /// 조작 하나를 보낸다고 기록한다(CommandSent). Client 면 Host 에 「조작 도장」(번호 · 보낸 시각)을 먼저 보내고,
        /// Host 면 자기 조작 도장을 바로 보관한다 — Host 가 처리할 때(CommandApplied) 같은 번호로 짝을 맞춘다.
        /// 감시기가 없으면(싱글 · 에디터 검증 도구) 아무것도 하지 않는다. 예외를 밖으로 던지지 않는다.
        /// </summary>
        /// <param name="owner">조작을 보내는 컨트롤러 이름(같은 조작 이름이 두 컨트롤러에 있어 구분용 — 예: RequestToggleAuto).</param>
        /// <param name="command">조작 이름(예: RequestBuild — CommandBlocked 와 같은 이름).</param>
        public static void NoteCommandSent(string owner, string command)
        {
            InGameLinkWatch watch = s_current;
            if (watch == null) return;
            watch.OnCommandSent(owner, command);
        }

        /// <summary>
        /// [2026-11-26 2차 — 사양 ④] [Host 의 조작 ServerRpc 12곳이 맨 앞에서 부른다] 조작 요청을 처리하기 시작한다고 기록한다
        /// (CommandApplied — 「요청이 Host 에 도착해 처리 코드에 들어왔다」. 검증 통과 · 거부 결과는 각 RPC 의 기존 로그가 남긴다).
        /// 감시기가 없거나 Host 가 아니면 아무것도 하지 않는다. 예외를 밖으로 던지지 않는다.
        /// </summary>
        /// <param name="owner">컨트롤러 이름.</param>
        /// <param name="command">조작 이름(보낸 쪽 CommandSent 와 같은 이름).</param>
        /// <param name="senderClientId">보낸 기기의 NGO ClientId(Host 자신이면 0).</param>
        public static void NoteCommandApplied(string owner, string command, ulong senderClientId)
        {
            InGameLinkWatch watch = s_current;
            if (watch == null) return;
            watch.OnCommandApplied(owner, command, senderClientId);
        }

        /// <summary>
        /// [2026-11-26 2차 — 사양 ④] [NetworkGameEndController.CommandStampServerRpc 가 부른다] Client 의 조작 도장이 Host 에 도착했다.
        /// </summary>
        /// <param name="senderClientId">보낸 Client 의 NGO ClientId.</param>
        /// <param name="seq">보낸 쪽 조작 번호.</param>
        /// <param name="sentUtcMs">보낸 쪽 기기 시계(UtcMs).</param>
        public static void ReceiveCommandStamp(ulong senderClientId, int seq, long sentUtcMs)
        {
            InGameLinkWatch watch = s_current;
            if (watch == null) return;
            watch.StoreCommandStamp(senderClientId, new CommandStamp(seq, sentUtcMs, false));
        }

        // ====================================================================
        // 감시 시작 / 끝
        // ====================================================================

        /// <summary>구독을 걸고 상태기계를 새로 만든 뒤 LinkWatchStart 를 남긴다.</summary>
        private void StartWatching(NetworkManager networkManager, bool isServer)
        {
            Unsubscribe();

            _networkManager = networkManager;
            _isServer = isServer;
            _endController = FindFirstObjectByType<NetworkGameEndController>();
            double now = Now();
            _monitor = new InGameLinkMonitor(now);
            _nextHeartbeatAt = now;      // 첫 틱에서 곧바로 한 번 보낸다
            _lastPeerSentAt = -1d;
            _lastPeerReceivedAt = 0d;
            _lastAliveMonotonicSec = DisconnectDiag.MonotonicSecNow();
            _probeTask = null;
            _concluded = false;
            _matchEndLogged = false;
            _overlayMissingWarned = false;
            _updateErrorLogged = false;
            _lastBlockedCommand = null;
            _blockedCommandCount = 0;

            // [2026-11-26 2차] 확인 일정 · 차단 방식 · 깜빡임 집계 · 조작 진단을 새 경기 기준으로 비운다.
            _probeSchedule = new InGameLinkProbeSchedule();
            _lastJudgeProbeText = DisconnectDiag.None;
            _blockMode = InGameLinkBlockMode.None;
            _blockReason = InGameLinkBlockReason.None;
            _bannerMissingWarned = false;
            _shortDelayCount = 0;
            _totalDelaySec = 0d;
            _maxDelaySec = 0d;
            _bannerShownCount = 0;
            _overlayShownCount = 0;
            _commandSentSeq = 0;
            _commandStamps.Clear();
            _commandRecvSeq.Clear();

            // [2026-12-07 3차 추가분] 자기 문제 구간 상태를 새 경기 기준으로 비운다.
            //   _shutdownPending 은 일부러 비우지 않는다 — 지난 경기에서 남은 연결 종료가 있다면(같은 프레임에 새 경기가
            //   시작되는 일은 구조상 없지만) 그것은 지난 결론의 일부라서 그대로 하는 것이 맞다.
            _selfFaultActive = false;
            _selfFaultStartedAt = 0d;
            _selfFaultFirstReason = InGameLinkBlockReason.None;
            _selfFaultCount = 0;
            _selfFaultCastleHandled = false;
            _selfPauseResumedAt = double.NaN; // [2026-12-17 1-1]
            // [2026-12-07 3차 추가분 2] Client 쪽 문제 구간도 새 경기 기준으로 비운다.
            _peerFaultActive = false;
            _peerFaultStartedAt = 0d;
            _peerFaultCount = 0;
            _peerFaultCastleHandled = false;
            _heldPublish = null; // [2026-12-27] 결과 확인 관문
            _heldIgnoredCount = 0;

            NetworkLinkState.BeginMatch();

            // [2026-12-27] 「결과를 발표하기 전에 나한테 먼저 맡겨」 — 결과를 내는 모든 자리가 이 창구에 맡긴다.
            //   정적 함수를 넣고, 그 함수가 지금 살아 있는 감시기(s_current)에게 넘긴다(감시기가 바뀌어도 다시 넣을 필요가 없다).
            NetworkLinkState.SetMatchResultGate(HandleMatchResult);

            // 「결과가 정해졌다」 — 어떤 경로든(성 파괴 · 포기 · 이 감시기의 결론) 한 번 오면 감시를 끝낸다.
            //   🔴 블록 본문 람다: 안에 Dev 로그가 이어질 수 있으므로 식 본문으로 쓰지 않는다(LogRules §1.7).
            _gameEndSubscription?.Dispose();
            _gameEndSubscription = GameEvents.OnGameEnd.Subscribe(_ => { OnMatchResultDecided(); });

            _subscribed = true;
            networkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            networkManager.OnTransportFailure += HandleTransportFailure;

            if (_endController == null)
            {
                // [개발] Warn — 씬 배치 누락(설정 오류, LogRules 1.3 원칙 3 단서). 신호를 보낼 수단이 없으므로
                //   상대 쪽에서는 이 기기가 「신호 없음」으로 보이고, 이 기기는 끊김 통보로만 판정한다.
                SafeWarn("NetworkGameEndController 를 찾지 못했다 — 신호를 보낼 수 없다", "LinkWatchError",
                         "Stage=FindController");
            }

            // LinkWatchStart — 감시 시작(Plan 5절). 값은 상태기계 상수를 그대로 싣는다(숫자를 베껴 쓰지 않는다).
            //   DisconnectTimeoutMs : 실제 전송 계층 끊김 시간(안전망 60초 — U-12). 리플렉션 읽기, 못 읽으면 "-".
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkWatchStart",
                DisconnectDiag.Keys("LinkWatchStart",
                    "HeartbeatSec=" + Sec(InGameLinkMonitor.HeartbeatIntervalSec)
                    + ", DelaySilenceSec=" + Sec(InGameLinkMonitor.DelayEnterSilenceSec)
                    + ", JudgeSec=" + Sec(InGameLinkMonitor.JudgeSilenceSec)
                    + ", SelfPauseSec=" + Sec(InGameLinkMonitor.SelfPauseDefeatSec)
                    // [2026-11-26 2차 — DiagRev=3] 새 값: 확인 간격 · 최소 쉼 · 앱 정지 감지 기준 · RTT 진입 기준
                    + ", ProbeIntervalSec=" + Sec(InGameLinkProbeSchedule.ProbeIntervalSec)
                    + ", ProbeMinGapSec=" + Sec(InGameLinkProbeSchedule.ProbeMinGapSec)
                    // [2026-12-17 1-3 — DiagRev=8] 실패 기록을 지우기 위한 정상 신호 유지 시간(정상 값 5.0).
                    + ", ProbeFailureRecordHoldSec=" + Sec(InGameLinkProbeSchedule.ProbeFailureRecordHoldSec)
                    // [2026-11-26 2차 보완] Host 「확인 결과 없음」 띠 최대 시간(이 뒤 Overlay / ProbeTimeout)
                    + ", PendingProbeBannerMaxSec=" + Sec(InGameLinkBlockPolicy.PendingProbeBannerMaxSec)
                    + ", FreezeDetectSec=" + Sec(InGameLinkMonitor.FreezeDetectSec)
                    + ", DelayRttMs=" + Ms(InGameLinkMonitor.DelayEnterRttMs)
                    + ", DelayRttHoldSec=" + Sec(InGameLinkMonitor.DelayEnterRttHoldSec)
                    + ", IsServer=" + (isServer ? "True" : "False")
                    + ", DisconnectTimeoutMs=" + ReadDisconnectTimeoutText(networkManager)
                    // [2026-12-07 3차 추가분 — DiagRev=5] 이 빌드에 「Host 자기 문제 구간 중 성 파괴 = Host 패배」 규칙이 들어 있다는 표시.
                    + ", SelfFaultCastleRule=Voided"
                    // [2026-12-07 3차 추가분 2 — DiagRev=6] Client 쪽 문제 구간 중 성 파괴 = Client 패배(Host 승리) 규칙이 들어 있다는 표시.
                    + ", PeerFaultCastleRule=PeerLoses"
                    // [2026-12-07 QA 수정 BUG-2 — DiagRev=7] 성 파괴 규칙 구간을 여는 최소 무응답 시간(정상 값 3.0).
                    + ", FaultCastleRuleMinSilenceSec=" + Sec(FaultCastleRuleMinSilenceSec)
                    // [2026-12-07 QA 수정 BUG-1 — DiagRev=7] 앱 정지 복귀를 「내 쪽 문제」로 기록하는 규칙이 들어 있다는 표시.
                    + ", SelfPauseRule=SelfCause"
                    // [2026-12-17 1-4 — DiagRev=8] 판정 시계 기준(ElapsedRealtime | RealtimeSinceStartup).
                    + ", ClockBasis=" + DisconnectDiag.MonotonicClockBasis));
        }

        /// <summary>구독을 풀고 상태를 정리한다. LinkWatchStop 을 남긴다.</summary>
        /// <param name="reason">정리 계기(SceneUnload / NextMatchStarted / AbortedBeforeStart).</param>
        private void StopWatching(string reason)
        {
            ReleaseHeldOnStop(reason); // [2026-12-27] 붙잡은 결과를 남긴 채 감시를 끝내지 않는다.
            try
            {
                if (_monitor != null)
                {
                    // [2026-12-07 3차 추가분] 자기 문제 구간이 열린 채 감시가 끝나면(씬 내려감 등) 그 구간도 닫는다.
                    EndSelfFaultEpisode("StopWatching", Now());
                    EndPeerFaultEpisode("StopWatching", Now()); // [2026-12-07 3차 추가분 2]
                    GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkWatchStop",
                        DisconnectDiag.Keys("LinkWatchStop", "Reason=" + reason
                            + ", Phase=" + _monitor.Phase + ", Concluded=" + (_concluded ? "True" : "False")));
                    LogDelaySummary(reason);
                }
            }
            catch (Exception)
            {
                // 로그 실패는 정리를 막지 않는다.
            }
            _gameEndSubscription?.Dispose();
            _gameEndSubscription = null;
            Unsubscribe();
            _monitor = null;
            _probeTask = null;
        }

        /// <summary>
        /// [2026-12-23] 최초 경기가 시작되기 전에 상대가 나가 로비로 돌아간다 — 판정하지 않고 감시만 끝낸다.
        ///
        /// [초급자용 설명] 이 감시기는 경기 시작보다 조금 이른 「Game 씬 스폰」 때부터 돈다. 그대로 두면 로비로 돌아가려고
        /// 연결을 내리는 것을 「경기 중 끊김」으로 보고 결과(무효 등)를 내려 할 수 있다. 시작하지 않은 경기에는 낼 결과가 없다.
        /// 🔴 경기가 시작된 뒤에는 부르지 말 것 — 이탈 판정이 사라진다(부르는 곳은 NetworkGameManager 한 곳).
        /// </summary>
        public static void StopBeforeMatchStart()
        {
            InGameLinkWatch watch = s_current;
            if (watch == null || watch._monitor == null) return;
            watch.StopWatching("AbortedBeforeStart");
            // 「판정 중」 덮개가 떠 있었다면 함께 내린다.
            NetworkLinkState.SetLinkState(InGameLinkPhase.Ended, false, InGameLinkBlockMode.None, InGameLinkBlockReason.None);
        }

        /// <summary>NGO 콜백 구독 해제. 예외를 밖으로 던지지 않는다.</summary>
        private void Unsubscribe()
        {
            try
            {
                if (_subscribed && _networkManager != null)
                {
                    _networkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
                    _networkManager.OnTransportFailure -= HandleTransportFailure;
                }
            }
            catch (Exception)
            {
                // NetworkManager 가 이미 파괴되는 중이면 해제가 실패할 수 있다. 구독자도 함께 사라지므로 무시한다.
            }
            _subscribed = false;
        }

        // ====================================================================
        // Unity 메시지
        // ====================================================================

        /// <summary>
        /// 매 프레임: ① 앱 정지 검사(🔴 침묵 검사보다 먼저 — Plan 2-5) ② NGO 정지 검사
        /// ③ 상태기계 틱 ④ 판정 중이면 도달 확인 결과 확인 ⑤ 1초마다 신호 송신.
        /// [2026-11-26 2차] ④는 「상태와 무관하게 인터넷 확인 처리(PumpProbes)」로 바뀌었고, ⑤는 0.5초마다다.
        /// 예외를 밖으로 던지지 않는다.
        /// </summary>
        private void Update()
        {
            try
            {
                double nowMonotonic = DisconnectDiag.MonotonicSecNow();
                // ① 앱 정지 검사 — 「내가 얼마나 멈췄나」를 「상대가 얼마나 조용했나」보다 먼저 본다.
                //    멈춘 쪽이 돌아온 프레임에 상대를 침묵으로 오판하지 않게 하기 위함이다(Research 5-9).
                //    OnApplicationPause(false) 가 Update 보다 먼저 오든 나중에 오든(순서 미확인 — Research 8절)
                //    「마지막으로 살아 있던 단조 시계 시각」 하나로 재므로 한 번만 처리된다.
                CheckFreeze(nowMonotonic, "FrameGap");
                _lastAliveMonotonicSec = nowMonotonic;

                // [2026-12-07 3차 추가분] 성 파괴 결론(SelfFaultCastleVoided · 추가분 2의 PeerFaultCastle)이 미뤄 둔 연결 종료를 여기서 한다.
                //   🔴 아래 「Ended 면 return」보다 앞이어야 한다 — 결론을 내면 감시 상태가 곧바로 Ended 가 되기 때문이다.
                if (_shutdownPending)
                {
                    RunDeferredShutdown();
                }

                if (_monitor == null || _monitor.Phase == InGameLinkPhase.Ended) return;
                double now = Now();

                // [2026-11-26 2차] 1차는 판정 중에만 도달 확인을 봤다.
                //   2차는 인터넷 확인이 「지연 진입 직후 · 일정 간격 · 판정 시점」에 모두 일어나므로(사양 ①),
                //   확인 처리(④ PumpProbes)를 상태와 무관하게 매 프레임 돌린다.
                if (_monitor.Phase != InGameLinkPhase.Judging)
                {
                    // ② NGO 가 이미 내려가 있으면(내 전송 실패 · 상대가 연결을 내림 등) 곧바로 판정 중.
                    //    끊김 콜백이 먼저 오면 그쪽에서 이미 판정 중이 된다 — 어느 쪽이 먼저든 한 번만 들어간다.
                    if (_networkManager == null || !_networkManager.IsListening)
                    {
                        Apply(_monitor.OnDisconnectNotice(now, InGameLinkJudgeTrigger.NetworkStopped), now);
                    }
                    else
                    {
                        // ③ 시간 경과 검사(침묵 · 느림 · 해제).
                        Apply(_monitor.Tick(now), now);
                    }
                }

                // ④ [2026-11-26 2차] 인터넷 확인 — 끝난 결과 받기 · 다음 확인 시작 · 판정 시점 결과가 나왔으면 결론.
                if (_monitor != null && _monitor.Phase != InGameLinkPhase.Ended)
                {
                    PumpProbes(now);
                }

                // [2026-11-26 2차 보완] 판정 중에는 위 ③(Apply → SyncAndPublish)이 돌지 않는다. 그래서 「시간이 지나서」 바뀌는
                //   차단 방식(Host 「확인 결과 없음」 띠 2.0초 → 덮개 ProbeTimeout)이 판정 중에도 제때 반영되도록 여기서 한 번 더 맞춘다.
                //   (지연 중에는 ③에서 이미 매 프레임 불린다. 바뀐 것이 없으면 SetLinkState 가 곧바로 돌아가 비용은 작다.)
                if (_monitor != null && _monitor.Phase == InGameLinkPhase.Judging)
                {
                    SyncAndPublish(now);
                }

                // ⑤ 신호 송신(판정 중에도 보낸다 — 판정은 뒤집지 않지만, 상대가 아직 듣고 있다면 상대 쪽 오판을 줄인다).
                if (_monitor != null && _monitor.Phase != InGameLinkPhase.Ended && now >= _nextHeartbeatAt)
                {
                    _nextHeartbeatAt = now + InGameLinkMonitor.HeartbeatIntervalSec;
                    TrySendHeartbeat(now);
                }
            }
            catch (Exception e)
            {
                // [2026-12-27] 감시가 고장 나면 붙잡은 결과를 풀어 줄 사건이 오지 않을 수 있다. 경기가 끝나지 않는 것을 막으려고 바로 발표한다.
                PublishHeldResultSafely("WatchStopped");
                // 같은 예외가 매 프레임 반복되면 로그가 넘치므로 경기당 첫 1번만 남긴다(LogRules 1.14 금지 8).
                if (_updateErrorLogged) return;
                _updateErrorLogged = true;
                SafeWarn("감시 틱 처리 실패(경기당 1줄)", "LinkWatchError", "Stage=Update, Exception=" + e.GetType().Name);
            }
        }

        /// <summary>
        /// 앱이 내려가거나(true) 돌아왔다(false). 돌아왔을 때 정지 시간을 재서 스스로 패배 / 「연결 복구 중」을 정한다.
        /// 🔴 [2026-12-17 1-4] 정지 시간은 단조 시계(MonotonicSecNow) 차로 잰다. 종전 기기 벽시계(UtcNow) 차는
        ///    경기 중 시계 변경으로 오판할 수 있었다. Android 단조 시계(elapsedRealtime)는 백그라운드·깊은 잠 동안에도 흐른다.
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            try
            {
                double nowMonotonic = DisconnectDiag.MonotonicSecNow();
                if (paused)
                {
                    // 내려가는 순간을 「마지막으로 살아 있던 시각」으로 적는다 — 돌아왔을 때 이 값과의 차가 정지 시간이다.
                    _lastAliveMonotonicSec = nowMonotonic;
                    return;
                }
                CheckFreeze(nowMonotonic, "AppPause");
                _lastAliveMonotonicSec = nowMonotonic;
            }
            catch (Exception e)
            {
                SafeWarn("앱 일시정지 처리 실패", "LinkWatchError", "Stage=AppPause, Exception=" + e.GetType().Name);
            }
        }

        /// <summary>Game 씬이 내려갈 때 — 감시를 끝내고 전역 상태를 싱글플레이 기본값으로 되돌린다.</summary>
        private void OnDestroy()
        {
            StopWatching("SceneUnload");
            // [2026-12-07 3차 추가분] 다음 Update 를 맞지 못하고 씬이 내려가는 경우에도 미뤄 둔 연결 종료는 반드시 한다.
            if (_shutdownPending)
            {
                RunDeferredShutdown();
            }
            if (s_current == this)
            {
                s_current = null;
                NetworkLinkState.EndMatch();
                // [2026-12-27] 결과 확인 관문을 비운다 — 싱글플레이 · 로비에서는 결과가 붙잡히지 않고 바로 나가게.
                NetworkLinkState.SetMatchResultGate(null);
            }
        }

        // ====================================================================
        // 신호
        // ====================================================================

        /// <summary>
        /// 내 신호를 보낸다. 실제 RPC 는 NetworkGameEndController 가 보낸다(스폰돼 있지 않으면 아무것도 안 한다).
        ///
        /// 🔴 [Host 만의 예외 — 배달 시작 시점] Host 는 Client 의 첫 신호를 받은 **뒤부터** 보낸다.
        ///    Host 의 씬 오브젝트는 Client 가 아직 씬을 불러오는 중일 때 먼저 스폰된다. 그때 보낸 ClientRpc 는
        ///    Client 쪽에 받을 오브젝트가 없어 보류·폐기 경고가 쌓일 수 있다(NGO 의 보류 메시지 동작 — 패키지 소스가 없어 미확인).
        ///    Client 의 첫 신호(ServerRpc)는 Client 가 스폰을 마친 뒤에만 나가므로, 그것을 받은 뒤부터 보내면 안전하다.
        ///    판정 코드는 양쪽이 같고, 이것은 「배달을 언제부터 하나」의 차이일 뿐이다.
        /// </summary>
        private void TrySendHeartbeat(double now)
        {
            if (_isServer && !_monitor.HasFirstSignal) return;

            NetworkGameEndController controller = ResolveController();
            if (controller == null) return;

            // 되돌림 값: 상대가 보낸 마지막 신호의 송신 시각(상대 시계)과, 내가 그것을 받은 뒤 쥐고 있던 시간.
            //   상대는 이 값으로 「자기가 보낸 시각 → 지금」에서 쥐고 있던 시간을 빼 RTT 를 잰다.
            //   두 기기의 시계를 서로 비교하지 않으므로 시계가 달라도 된다.
            double echo = _lastPeerSentAt;
            double hold = _lastPeerSentAt >= 0d ? Math.Max(0d, now - _lastPeerReceivedAt) : 0d;
            controller.SendPresenceHeartbeat(now, echo, hold);
        }

        /// <summary>상대 신호 도착 — RTT 를 계산해 상태기계에 넣는다.</summary>
        private void OnHeartbeatReceived(double peerSentAt, double echoOfMySentAt, double echoHoldSec)
        {
            try
            {
                if (_monitor == null) return;
                double now = Now();
                _lastPeerSentAt = peerSentAt;
                _lastPeerReceivedAt = now;

                double rttMs = double.NaN;
                if (echoOfMySentAt >= 0d && echoOfMySentAt <= now)
                {
                    // RTT = (지금 - 내가 보낸 시각) - 상대가 쥐고 있던 시간. 음수가 나오면(프레임 경계 오차) 0 으로.
                    rttMs = Math.Max(0d, (now - echoOfMySentAt - Math.Max(0d, echoHoldSec)) * 1000d);
                }

                Apply(_monitor.OnSignal(now, rttMs), now);

                // [2026-12-27 결과 확인 관문] 상대의 새 신호가 왔다 = 상대가 살아 있고 결과를 받을 수 있다 → 붙잡은 결과를 발표한다.
                //   위 Apply 가 「끊긴 쪽 패배」로 이미 끝냈으면 붙잡은 결과가 없어 아무 일도 하지 않는다.
                //   판정 중에는 풀지 않는다 — 시작된 이탈 판정은 뒤집지 않는다.
                //   앱이 멈췄다 막 돌아온 프레임에도 풀지 않는다 — 멈춘 동안 쌓인 신호가 앱 정지 검사(CheckFreeze)보다 먼저 올 수 있다.
                //   이때는 검사가 끝난 뒤 오는 다음 신호가 푼다.
                if (_heldPublish != null && _monitor != null
                    && _monitor.Phase != InGameLinkPhase.Judging && _monitor.Phase != InGameLinkPhase.Ended
                    && DisconnectDiag.MonotonicSecNow() - _lastAliveMonotonicSec < InGameLinkMonitor.FreezeDetectSec)
                {
                    PublishHeldResultSafely("Signal");
                }
            }
            catch (Exception e)
            {
                SafeWarn("신호 수신 처리 실패", "LinkWatchError", "Stage=Receive, Exception=" + e.GetType().Name);
            }
        }

        // ====================================================================
        // NGO 콜백 — 경기 중 끊김 통보 → 곧바로 판정 중 (Plan 2-2)
        // ====================================================================

        /// <summary>
        /// NGO 가 「연결이 끊겼다」고 알렸다. Host: 상대 Client 끊김 / Client: 서버와의 연결 끊김.
        /// 이 감시기가 스스로 결론을 내고 연결을 내린 뒤에 오는 콜백은 무시된다(이미 종료 상태).
        /// </summary>
        private void HandleClientDisconnected(ulong clientId)
        {
            try
            {
                if (_monitor == null) return;
                Apply(_monitor.OnDisconnectNotice(Now(), InGameLinkJudgeTrigger.DisconnectCallback), Now());
            }
            catch (Exception e)
            {
                SafeWarn("끊김 콜백 처리 실패", "LinkWatchError", "Stage=DisconnectCallback, Exception=" + e.GetType().Name);
            }
        }

        /// <summary>전송 계층이 실패를 알렸다 → 곧바로 판정 중.</summary>
        private void HandleTransportFailure()
        {
            try
            {
                if (_monitor == null) return;
                Apply(_monitor.OnDisconnectNotice(Now(), InGameLinkJudgeTrigger.TransportFailure), Now());
            }
            catch (Exception e)
            {
                SafeWarn("전송 실패 콜백 처리 실패", "LinkWatchError", "Stage=TransportFailure, Exception=" + e.GetType().Name);
            }
        }

        // ====================================================================
        // 상태 변화 반영 — 로그 · 전역 상태 · 판정 시작
        // ====================================================================

        /// <summary>상태기계가 알려 준 변화마다 로그를 남기고 전역 상태(NetworkLinkState)를 맞춘다.</summary>
        private void Apply(InGameLinkChange change, double now)
        {
            if (_monitor == null) return;

            if ((change & InGameLinkChange.FirstSignal) != 0)
            {
                // LinkFirstSignal — 상대 첫 신호(T-1).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkFirstSignal",
                    DisconnectDiag.Keys("LinkFirstSignal", "SinceStartSec=" + Sec(_monitor.SinceStartSeconds(now))));
            }

            if ((change & InGameLinkChange.WaitingLong) != 0)
            {
                // LinkWaitingLong — 첫 신호 없이 15초. 판정하지 않는다(경기 시작 직후 오판 방지 — Plan 11절 3번 보고).
                GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkWaitingLong",
                    DisconnectDiag.Keys("LinkWaitingLong", "SinceStartSec=" + Sec(_monitor.SinceStartSeconds(now))));
            }

            if ((change & InGameLinkChange.DelayEntered) != 0)
            {
                ResetBlockedCommands();
                if (_monitor.DelayTrigger == InGameLinkDelayTrigger.Resume)
                {
                    // 「연결 복구 중」 진입 로그(LinkRecovering)는 CheckFreeze 가 정지 시간과 함께 남긴다.
                }
                else
                {
                    // LinkDelayEnter — 지연 진입(T-3). SilenceSec 은 마지막 상대 신호 후 경과, RttMs 는 최근 RTT.
                    //   [2026-11-26 2차 — 깜빡임 관찰] DelayNo(이번 경기 몇 번째 지연) · SinceLastExitMs(직전 해제 후 몇 ms 만에
                    //   다시 떴나 — 짧으면 깜빡임, 첫 지연이면 "-")를 덧붙였다. 1차 키(Trigger · SilenceSec · RttMs)는 그대로다.
                    GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkDelayEnter",
                        DisconnectDiag.Keys("LinkDelayEnter",
                            "Trigger=" + _monitor.DelayTrigger
                            + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                            + ", RttMs=" + Ms(_monitor.LatestRttMs)
                            + ", DelayNo=" + _monitor.DelayCount.ToString(CultureInfo.InvariantCulture)
                            + ", SinceLastExitMs=" + MsFromSec(_monitor.SinceLastExitAtEnterSeconds)));
                }
                WarnIfOverlayMissing();
            }

            if ((change & InGameLinkChange.DelayTriggerChanged) != 0)
            {
                // [2026-11-26 2차] LinkDelayEnter(계기 변경) — RTT 지연 중에 신호마저 1.0초 끊겼다 → 끊김 구간 시작(인터넷 확인 시작).
                //   같은 지연 표시가 이어지는 중이므로 DelayNo 는 늘지 않는다. From=Rtt 로 구분한다.
                GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkDelayEnter",
                    DisconnectDiag.Keys("LinkDelayEnter",
                        "Trigger=" + _monitor.DelayTrigger + ", From=Rtt"
                        + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                        + ", RttMs=" + Ms(_monitor.LatestRttMs)
                        + ", DelayNo=" + _monitor.DelayCount.ToString(CultureInfo.InvariantCulture)));
            }

            if ((change & InGameLinkChange.DelayExited) != 0)
            {
                // LinkDelayExit — 지연 해제(T-4). ShownSec 은 덮개가 떠 있던 시간.
                //   [2026-11-26 2차 — 즉시 해제 확인] ShownMs(표시 시간 ms) · SignalGapMs(해제를 부른 신호와 그 직전 신호의 간격 —
                //   「끊겼던 시간」과 거의 같으면 신호가 오자마자 풀렸다는 뜻) · ExitBy(Signal | RttRecovered | ResumeHold) · DelayNo ·
                //   Mode(해제 직전 차단 방식)를 덧붙였다. 1차 키(ShownSec · RttMs · BlockedCommands)는 그대로다.
                double shown = _monitor.LastShownSeconds;
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkDelayExit",
                    DisconnectDiag.Keys("LinkDelayExit",
                        "ShownSec=" + Sec(shown)
                        + ", RttMs=" + Ms(_monitor.LatestRttMs)
                        + ", BlockedCommands=" + _blockedCommandCount.ToString(CultureInfo.InvariantCulture)
                        + ", ShownMs=" + MsFromSec(shown)
                        + ", SignalGapMs=" + (_monitor.LastExitBy == "Signal" ? MsFromSec(_monitor.LastSignalGapSeconds) : DisconnectDiag.None)
                        + ", ExitBy=" + _monitor.LastExitBy
                        + ", DelayNo=" + _monitor.DelayCount.ToString(CultureInfo.InvariantCulture)
                        + ", Mode=" + _blockMode));
                NoteDelayShown(shown);
                ResetBlockedCommands();
            }

            if ((change & InGameLinkChange.JudgeStarted) != 0)
            {
                // LinkJudgeStart — 판정 중 진입(T-5). SilenceSec 은 첫 신호 전이면 "-".
                GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkJudgeStart",
                    DisconnectDiag.Keys("LinkJudgeStart",
                        "Trigger=" + _monitor.JudgeTrigger
                        + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                        + ", HasFirstSignal=" + (_monitor.HasFirstSignal ? "True" : "False")));
                WarnIfOverlayMissing();
                // [2026-11-26 2차] 확인 시작은 PumpProbes 가 맡는다(판정 시점 확인 Kind=Judge — 다른 확인이 돌고 있으면 끝난 뒤 순차로).
            }

            // [2026-11-26 2차] 상태 반영을 SyncAndPublish 로 옮겼다 — 끊김 구간 시작/끝 · 차단 방식(덮개/띠)까지 함께 정한다.
            //   신호 수신 · 끊김 콜백처럼 Update 밖에서 불려도 곧바로 반영돼, 신호가 돌아오면 그 순간 화면이 풀린다(사양 ③).
            SyncAndPublish(now);
        }

        // ====================================================================
        // 앱 정지 — 스스로 패배 / 「연결 복구 중」 (Plan 2-5, U-6)
        // ====================================================================

        /// <summary>
        /// 마지막으로 살아 있던 단조 시계 시각과 지금의 차로 「앱이 멈춰 있었나」를 본다.
        /// 13초 이상 → 스스로 패배. 2초 이상 13초 미만 → 「연결 복구 중」.
        /// </summary>
        /// <param name="nowMonotonic">지금 단조 시계 시각(초).</param>
        /// <param name="source">어디서 알아챘나(AppPause / FrameGap) — 로그용.</param>
        private void CheckFreeze(double nowMonotonic, string source)
        {
            if (_monitor == null || _concluded || double.IsNaN(_lastAliveMonotonicSec)) return;
            if (_monitor.Phase == InGameLinkPhase.Ended) return;

            double pausedSec = nowMonotonic - _lastAliveMonotonicSec;
            if (pausedSec < InGameLinkMonitor.FreezeDetectSec) return;

            // 🔴 상대 첫 신호를 받기 전(대기 상태)에는 정지를 판정하지 않는다.
            //   대기 상태에서는 상대도 침묵으로 판정하지 않으므로(InGameLinkMonitor.Evaluate 의 Waiting 분기)
            //   여기서 스스로 패배하면 오히려 두 기기의 결론이 어긋난다. 게다가 이 구간은 씬 로딩 직후라
            //   긴 프레임 멈춤이 정지로 잘못 잡힐 수 있다. 진단용으로 정지 사실만 한 줄 남긴다.
            if (!_monitor.HasFirstSignal)
            {
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkFreezeIgnored",
                    DisconnectDiag.Keys("LinkFreezeIgnored", "PausedForSec=" + Sec(pausedSec) + ", Source=" + source
                        + ", Reason=NoFirstSignal"));
                return;
            }

            if (pausedSec >= InGameLinkMonitor.SelfPauseDefeatSec)
            {
                // SelfPauseDefeat — 돌아온 기기 스스로 패배(T-6). 상대 쪽은 15초 판정으로 이미 승리했을 것이다.
                GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " SelfPauseDefeat",
                    DisconnectDiag.Keys("SelfPauseDefeat",
                        "PausedForSec=" + Sec(pausedSec) + ", Source=" + source + ", Phase=" + _monitor.Phase));
                Conclude(selfLeft: true, MatchEndCause.SelfPauseDefeat, "-", Now());
                return;
            }

            InGameLinkChange change = _monitor.OnResumedShort(Now());
            if (_monitor.IsRecovering)
            {
                // LinkRecovering — 「연결 복구 중」 표시(T-4 · T-14).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkRecovering",
                    DisconnectDiag.Keys("LinkRecovering", "PausedForSec=" + Sec(pausedSec) + ", Source=" + source));
            }
            Apply(change, Now());

            // [2026-12-07 QA 수정 BUG-1] 앱 정지(2초 이상 13초 미만) 자체를 이번 끊김 구간의 「내 쪽 문제」로 적는다.
            //   🔴 위 Apply → SyncAndPublish 가 끊김 구간을 먼저 열었다(「연결 복구 중」(Resume) · 판정 중은 모두 끊김 구간이다).
            //   이미 판정 중이라 OnResumedShort 가 아무것도 바꾸지 않은 경우(같은 프레임에 끊김 통보가 먼저 처리됨)에도 그 구간에 적는다.
            MarkSelfPause(pausedSec, source);
        }

        /// <summary>
        /// [2026-12-07 QA 수정 BUG-1] 앱 정지 복귀를 지금 끊김 구간에 「내 쪽 문제」로 기록하고(SelfFaultFromPause 1줄),
        /// 차단 방식 · 성 파괴 규칙 구간을 곧바로 다시 맞춘다. 구간이 없거나 이미 결론이 났으면 아무것도 하지 않는다.
        /// <para>
        /// [초급자용] 앱이 멈춰 있던 동안에는 인터넷 확인을 할 수 없었다. 그 사이 상대 기기는 「이 기기 쪽 문제」로 결론을 냈을 수 있다
        /// (예: Host 가 Client 쪽 문제 구간 중 성 파괴로 Host 승리 · 연결 종료). 돌아온 기기가 그 뒤 「내 인터넷 됨 → 내 승리」로
        /// 판정하면 양쪽 모두 승리가 되므로, 멈춘 사실을 확인 실패와 같은 「내 쪽 문제」 기록으로 남긴다.
        /// 신호가 정상으로 돌아와 구간이 끝나면 이 기록은 지워진다(경기 계속).
        /// </para>
        /// </summary>
        /// <param name="pausedSec">앱이 멈춰 있던 시간(초).</param>
        /// <param name="source">어디서 알아챘나(AppPause / FrameGap) — 로그용.</param>
        private void MarkSelfPause(double pausedSec, string source)
        {
            if (_monitor == null || _probeSchedule == null || _concluded) return;
            if (_monitor.Phase == InGameLinkPhase.Ended) return;
            if (!_probeSchedule.EpisodeActive) return; // 구간이 없으면 적을 곳이 없다(구조상 Resume · 판정 중이면 늘 열려 있다)

            // [2026-12-17 1-1] 돌아온 시각을 적어 둔다 — 성 파괴 규칙(3.0초)은 「정지 시간 + 돌아온 뒤 신호가
            //   정상으로 돌아오지 않은 시간」으로 잰다(UpdateFaultEpisodes 의 SelfPauseCastleRuleMet).
            _selfPauseResumedAt = Now();
            bool newlyMarked = _probeSchedule.MarkSelfPause(pausedSec);
            if (newlyMarked)
            {
                // SelfFaultFromPause — 앱 정지 복귀를 이 구간의 「내 쪽 문제」로 기록(DiagRev=7).
                //   정상 값(Client 앱 5초 백그라운드): PausedForSec=5.0, Phase=Delayed, Trigger=Resume, EpisodeNo=이번 구간 번호.
                //   이 구간이 판정까지 가면 LinkVerdict Verdict=SelfLeft SelfPause=True 가 나와야 한다.
                //   신호가 돌아와 지연이 풀리면 LinkGapEpisode Op=End 와 함께 기록은 사라진다(경기 계속 — 로그 추가 없음).
                GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " SelfFaultFromPause",
                    DisconnectDiag.Keys("SelfFaultFromPause",
                        "PausedForSec=" + Sec(pausedSec)
                        + ", Source=" + source
                        + ", EpisodeNo=" + _probeSchedule.EpisodeNo.ToString(CultureInfo.InvariantCulture)
                        + ", Phase=" + _monitor.Phase
                        + ", Trigger=" + _monitor.DelayTrigger
                        + ", AnyFailed=" + (_probeSchedule.AnyFailed ? "True" : "False")
                        + ", IsServer=" + (_isServer ? "True" : "False")));
            }

            // 기록이 판정 중 차단 이유(SelfProbeFailed)와 Host 자기 문제 구간에 곧바로 반영되게 한 번 더 맞춘다.
            //   [2026-12-17 1-1] 「연결 복구 중」 동안 화면 이유(Recovering)는 그대로지만, 정지+복귀 경과가
            //   3.0초 이상이면 자기 문제 구간은 이 호출에서 곧바로 열린다(종전에는 열리지 않는 구멍이었다).
            SyncAndPublish(Now());
        }

        // ====================================================================
        // 판정 — 인터넷 도달 확인 → 결론 (Plan 2-3)
        // ====================================================================

        // --------------------------------------------------------------------
        // [2026-11-26 2차 — 사양 ①] 1차의 「판정 시점 1회 확인」 두 메서드(StartProbe / PollProbe)는 없앴다
        //   (주석으로 남겨 두었던 옛 메서드는 2026-12-08 사용자 지시로 최종 삭제).
        //   이유: 1차 실기 (가) — 와이파이를 껐다 켠 기기가 판정 시점에만 확인해 「내 인터넷 됨 → 내 승리」로 판정,
        //   상대도 승리로 판정해 양쪽 모두 승리가 났다. 2차는 끊김 동안 여러 번 확인하고 한 번이라도 실패하면 내 이탈로 본다.
        //   대신하는 코드: 아래 PumpProbes / StartProbeTask / HandleProbeCompleted (+ 순수 C# InGameLinkProbeSchedule).
        // --------------------------------------------------------------------

        // ====================================================================
        // [2026-11-26 2차 — 사양 ①] 인터넷 확인 반복 — 끊김 구간 동안 「진입 직후 · 간격 · 판정 시점」
        // ====================================================================

        /// <summary>
        /// 매 프레임: ① 돌고 있는 확인이 끝났으면 결과를 센다 ② 다음 확인을 시작할 때면 시작한다(동시에 하나만)
        /// ③ 판정 중이고 판정 시점 확인 결과가 나왔으면 결론을 낸다.
        /// 🔴 결론: 이번 끊김 구간에서 확인이 한 번이라도 실패했으면 「내 이탈」, 모두 성공이면 「상대 이탈(내 승리)」.
        /// </summary>
        private void PumpProbes(double now)
        {
            if (_monitor == null || _probeSchedule == null) return;

            // ① 끝난 확인 받기
            if (_probeTask != null && _probeTask.IsCompleted)
            {
                HandleProbeCompleted(now);
                SyncAndPublish(now); // 결과로 차단 방식이 바뀔 수 있다(예: Host 알림 띠 → 실패 → 덮개)
            }

            if (_monitor == null || _monitor.Phase == InGameLinkPhase.Ended) return;
            bool judging = _monitor.Phase == InGameLinkPhase.Judging;

            // ② 다음 확인 시작
            if (_probeTask == null && _probeSchedule.ShouldStart(now, judging))
            {
                StartProbeTask(now, judging);
            }

            // ③ 결론 — 판정 시점 확인 결과가 나온 뒤에만(판정 시점 결과를 기다리는 구조 유지)
            if (judging && _probeSchedule.VerdictReady && !_concluded)
            {
                // [2026-12-07 QA 수정 BUG-1] 종전에는 인터넷 확인 실패(AnyFailed)만 봤다.
                //   앱 정지 복귀 기록(SelfPauseMarked)도 「내 쪽 문제」로 센다 — 정지 동안 상대가 이미 결론을 냈을 수 있다.
                bool selfLeft = _probeSchedule.SelfCauseRecorded;

                // [2026-12-17 판정 3단계 3-3] 증거 부족이면 승리로 확정하지 않는다(결정 4번).
                //   상대 신호를 한 번도 받지 못한 채 끊김 통보만으로 여기까지 왔거나
                //   도달 확인 이력이 모자라면 무효 경기로 끝낸다(전적 미반영).
                //   내 이탈(selfLeft) 쪽은 증거 요건과 무관하게 종전대로 패배 확정이다 —
                //   자기 쪽 문제 기록 자체가 그 결론의 증거이기 때문이다.
                bool evidenceOk = MatchRecordPolicy.HasOpponentLeftEvidence(
                    _monitor.HasFirstSignal, _probeSchedule.CompletedCount,
                    _probeSchedule.FailedCount, _probeSchedule.JudgeProbeCompleted,
                    _probeSchedule.SelfCauseRecorded);
                if (!selfLeft && !evidenceOk)
                {
                    Conclude(selfLeft: false, MatchEndCause.Invalid, _lastJudgeProbeText, now,
                        invalid: true);
                    return;
                }
                Conclude(selfLeft: selfLeft,
                         selfLeft ? MatchEndCause.SelfDisconnected : MatchEndCause.OpponentLeft,
                         _lastJudgeProbeText, now);
            }
        }

        /// <summary>확인 하나를 시작한다(최대 10초 — 확인기 내부 한도). 시작조차 못 하면 「실패」로 끝난 확인으로 다룬다.</summary>
        private void StartProbeTask(double now, bool judging)
        {
            int seq = _probeSchedule.Start(now, judging);
            _probeStartedAt = now;
            try
            {
                if (_probe == null) _probe = new InternetReachabilityProbe();
                _probeTask = _probe.CheckAsync();
            }
            catch (Exception e)
            {
                // 확인기를 시작조차 못 했다 → 「확인 실패」와 같게 다룬다(U-3 · Plan 2-3 4번 — 1차와 같은 처리).
                SafeWarn("도달 확인 시작 실패 — 확인 실패로 본다", "LinkWatchError", "Stage=ProbeStart, Exception=" + e.GetType().Name);
                _probeTask = Task.FromResult(InternetReachabilityResult.Unreachable);
            }

            // LinkProbeStart — 확인 시작(DiagRev=3). Seq 는 이번 끊김 구간 안 번호, Kind 는 Entry | Periodic | Judge.
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkProbeStart",
                DisconnectDiag.Keys("LinkProbeStart",
                    "Seq=" + seq.ToString(CultureInfo.InvariantCulture)
                    + ", Kind=" + _probeSchedule.InFlightKind
                    + ", EpisodeNo=" + _probeSchedule.EpisodeNo.ToString(CultureInfo.InvariantCulture)
                    + ", Phase=" + _monitor.Phase
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))));
        }

        /// <summary>끝난 확인의 결과를 일정표에 넣고 LinkProbeResult 를 남긴다.</summary>
        private void HandleProbeCompleted(double now)
        {
            string probeText;
            bool reachable;
            if (_probeTask.IsFaulted || _probeTask.IsCanceled)
            {
                probeText = "Faulted";   // Plan 2-3 4번 — 예외는 도달 불가와 같게
                reachable = false;
            }
            else
            {
                InternetReachabilityResult result = _probeTask.Result;
                probeText = result.ToString(); // Reachable / Unreachable / Skipped
                reachable = result == InternetReachabilityResult.Reachable; // Skipped 는 도달 불가(U-13)
            }
            _probeTask = null;

            InGameLinkProbeOutcome outcome = _probeSchedule.Complete(now, reachable);
            if (!outcome.Stale && outcome.Kind == InGameLinkProbeKind.Judge) _lastJudgeProbeText = probeText;

            // LinkProbeResult — 확인 끝(T-5). ProbeMs 는 확인에 걸린 시간(1차 키 유지).
            //   [2026-11-26 2차 — DiagRev=3] Seq · Kind · AnyFailed(이번 구간 한 번이라도 실패) · Completed · Failed ·
            //   Stale(이미 끝난 지난 구간의 확인 — 판정에 세지 않음) · EpisodeNo · Phase · SilenceSec 을 덧붙였다.
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkProbeResult",
                DisconnectDiag.Keys("LinkProbeResult",
                    "Probe=" + probeText + ", ProbeMs=" + Ms(outcome.DurationSec * 1000d)
                    + ", Seq=" + outcome.Seq.ToString(CultureInfo.InvariantCulture)
                    + ", Kind=" + outcome.Kind
                    + ", AnyFailed=" + (_probeSchedule.AnyFailed ? "True" : "False")
                    + ", Completed=" + _probeSchedule.CompletedCount.ToString(CultureInfo.InvariantCulture)
                    + ", Failed=" + _probeSchedule.FailedCount.ToString(CultureInfo.InvariantCulture)
                    + ", Stale=" + (outcome.Stale ? "True" : "False")
                    + ", EpisodeNo=" + outcome.EpisodeNo.ToString(CultureInfo.InvariantCulture)
                    + ", Phase=" + _monitor.Phase
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))));
        }

        // ====================================================================
        // [2026-11-26 2차 — 사양 ②] 끊김 구간 · 차단 방식 반영
        // ====================================================================

        /// <summary>
        /// 상태기계 상태로 ① 끊김 구간을 시작/끝내고 ② 차단 방식(덮개/알림 띠/없음)을 정해 ③ NetworkLinkState 에 적는다.
        /// 끊김 구간 = 무응답 지연(Silence) · 「연결 복구 중」(Resume) · 판정 중. RTT 만 느린 지연은 끊김이 아니다(신호는 온다).
        /// </summary>
        private void SyncAndPublish(double now)
        {
            if (_monitor == null) return;
            InGameLinkPhase phase = _monitor.Phase;
            if (phase == InGameLinkPhase.Ended) return; // 결과가 정해진 뒤는 OnMatchResultDecided 가 맡는다

            bool delayed = phase == InGameLinkPhase.Delayed;
            bool gap = phase == InGameLinkPhase.Judging
                || (delayed && (_monitor.DelayTrigger == InGameLinkDelayTrigger.Silence
                                || _monitor.DelayTrigger == InGameLinkDelayTrigger.Resume));

            if (_probeSchedule != null)
            {
                if (gap && !_probeSchedule.EpisodeActive)
                {
                    // [2026-12-17 1-3] 마지막 신호 시각을 함께 넘겨 정상 신호 유지 시간(5.0초)을 정확히 잰다.
                    _probeSchedule.BeginEpisode(now, _monitor.LastSignalAt);
                    LogGapEpisode("Begin", now);
                }
                else if (!gap && _probeSchedule.EpisodeActive && phase != InGameLinkPhase.Judging)
                {
                    // 판정 중에는 끝내지 않는다(판정은 뒤집지 않는다). 여기 오는 것은 지연이 풀렸을 때뿐이다.
                    // [2026-12-07 3차 추가분] 끊김 구간이 끝나면(신호 복귀) Host 자기 문제 구간도 함께 끝난다 — 이후 성 파괴는 정상 승패.
                    EndSelfFaultEpisode("Recovered", now);
                    EndPeerFaultEpisode("Recovered", now); // [2026-12-07 3차 추가분 2] Client 쪽 문제 구간도 함께 끝난다.
                    LogGapEpisode("End", now);
                    _probeSchedule.EndEpisode(now); // [2026-12-17 1-3] 실패 기록은 5초 유지 확인 전까지 남긴다
                }
            }

            // [2026-12-07 QA 수정 BUG-1] 종전에는 인터넷 확인 실패(AnyFailed)만 봤다.
            //   앱 정지 복귀 기록도 확인 실패와 같은 효과(차단 이유 SelfProbeFailed — 「연결 복구 중」 동안은 Recovering 이 앞선다).
            bool anyFailed = _probeSchedule != null && _probeSchedule.EpisodeActive && _probeSchedule.SelfCauseRecorded;
            int completed = _probeSchedule != null && _probeSchedule.EpisodeActive ? _probeSchedule.CompletedCount : 0;
            // [2026-11-26 2차 보완] Host 가 「확인 결과 없음」 띠를 2.0초 넘게 보이지 않도록(ProbeTimeout — 악용 방지) 구간 경과 시간을 함께 넘긴다.
            double episodeElapsed = EpisodeElapsedSec(now);
            InGameLinkBlockMode mode = InGameLinkBlockPolicy.Decide(_isServer, phase, _monitor.DelayTrigger,
                _monitor.IsRecovering, anyFailed, completed, episodeElapsed, out InGameLinkBlockReason reason);

            // [2026-12-07 3차 추가분] 이유가 「내 쪽 문제(SelfProbeFailed · ProbeTimeout)」가 되는 순간 Host 자기 문제 구간을 연다.
            // [2026-12-07 3차 추가분 2] 이유가 PeerSide 가 되면 반대로 자기 문제 구간을 닫고 Client 쪽 문제 구간을 연다(대칭 규칙).
            UpdateFaultEpisodes(reason, now);

            // [2026-12-07 3차 — DiagRev=4] Host 의 「확인 결과 기다리는 중」은 이제 Mode=None, Reason=PendingProbe 다(띠 없음).
            //   방식(None)은 평소와 같아도 이유가 바뀌므로 아래 조건(reason != _blockReason)으로 LinkBlockMode 1줄이 남는다 —
            //   테스트에서 「확인 전 표시 없음」을 이 줄(Mode=None Reason=PendingProbe)로 확인한다.
            //   결과가 나오면 다음 LinkBlockMode 줄의 PrevReason=PendingProbe · EpisodeSec 이 「표시 없이 기다린 시간」이다.
            if (mode != _blockMode || reason != _blockReason)
            {
                LogBlockMode(mode, reason, now);
                if (mode == InGameLinkBlockMode.Banner && _blockMode != InGameLinkBlockMode.Banner)
                {
                    _bannerShownCount++;
                    WarnIfBannerMissing();
                }
                if (mode == InGameLinkBlockMode.Overlay && _blockMode != InGameLinkBlockMode.Overlay) _overlayShownCount++;
                _blockMode = mode;
                _blockReason = reason;
            }

            NetworkLinkState.SetLinkState(phase, _monitor.IsRecovering, mode, reason);

            // [2026-12-27 결과 확인 관문] 붙잡아 둔 결과가 있는데 끊긴 쪽이 정해졌다(3.0초 구간이 열렸다) → 「끊긴 쪽 패배」로 끝낸다.
            //   상태 반영이 모두 끝난 맨 뒤에서 한다 — 결론을 내면 감시 상태가 곧바로 Ended 로 바뀌기 때문이다.
            if (_heldPublish != null && (_selfFaultActive || _peerFaultActive))
            {
                MatchResultSource source = _heldSource;
                TeamId winner = _heldWinner;
                TakeHeldResult(_selfFaultActive ? "SelfFault" : "PeerFault");
                ConcludeByFaultEpisode(source, winner);
            }
        }

        /// <summary>
        /// [2026-11-26 2차 보완] 이번 끊김 구간이 시작된 뒤 지난 시간(초). 끊김 구간이 아니면 0.
        /// InGameLinkBlockPolicy 의 ProbeTimeout 규칙(Host 「확인 결과 없음」 띠는 2.0초까지)에 넘긴다.
        /// </summary>
        private double EpisodeElapsedSec(double now)
        {
            if (_probeSchedule == null || !_probeSchedule.EpisodeActive) return 0d;
            double elapsed = now - _probeSchedule.EpisodeStartedAt;
            return elapsed > 0d ? elapsed : 0d;
        }

        /// <summary>LinkBlockMode — 차단 방식이 바뀔 때 1줄(DiagRev=3). Mode=Overlay|Banner|None, Reason=… .</summary>
        private void LogBlockMode(InGameLinkBlockMode mode, InGameLinkBlockReason reason, double now)
        {
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkBlockMode",
                DisconnectDiag.Keys("LinkBlockMode",
                    "Mode=" + mode + ", Reason=" + reason
                    + ", PrevMode=" + _blockMode + ", PrevReason=" + _blockReason
                    + ", Phase=" + _monitor.Phase + ", Trigger=" + _monitor.DelayTrigger
                    + ", BlocksInput=" + (mode == InGameLinkBlockMode.Overlay ? "True" : "False")
                    + ", ProbeCompleted=" + (_probeSchedule != null ? _probeSchedule.CompletedCount : 0).ToString(CultureInfo.InvariantCulture)
                    + ", AnyFailed=" + (_probeSchedule != null && _probeSchedule.AnyFailed ? "True" : "False")
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                    // [2026-11-26 2차 보완] EpisodeSec = 이번 끊김 구간 시작 뒤 경과(초, 구간 밖이면 0.000).
                    //   Reason=ProbeTimeout 줄은 EpisodeSec 2.0~2.1 · ProbeCompleted=0 이어야 정상.
                    + ", EpisodeSec=" + Sec(EpisodeElapsedSec(now))));
        }

        /// <summary>LinkGapEpisode — 끊김 구간 시작/끝 1줄(DiagRev=3). 끝날 때 그 구간의 확인 집계를 함께 남긴다.</summary>
        private void LogGapEpisode(string op, double now)
        {
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkGapEpisode",
                DisconnectDiag.Keys("LinkGapEpisode",
                    "Op=" + op
                    + ", EpisodeNo=" + _probeSchedule.EpisodeNo.ToString(CultureInfo.InvariantCulture)
                    + ", Phase=" + _monitor.Phase + ", Trigger=" + _monitor.DelayTrigger
                    + ", ProbeStarted=" + _probeSchedule.StartedCount.ToString(CultureInfo.InvariantCulture)
                    + ", ProbeCompleted=" + _probeSchedule.CompletedCount.ToString(CultureInfo.InvariantCulture)
                    + ", AnyFailed=" + (_probeSchedule.AnyFailed ? "True" : "False")
                    + ", ProbeInFlight=" + (_probeSchedule.InFlight ? "True" : "False")
                    // [2026-12-17 1-3 — DiagRev=8] Begin 줄에서 지난 구간 실패 기록을 이어받았는지(0 이면 새로 센다).
                    + ", CarriedFailed=" + _probeSchedule.CarriedFailedCount.ToString(CultureInfo.InvariantCulture)
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))));
        }

        // ====================================================================
        // [2026-12-07 3차 추가분 — 사용자 결정 「② 규칙으로 대응」] Host 자기 문제 구간 · 그 구간 중 성 파괴
        //
        // [초급자용 설명]
        //   P2P 에서 게임을 돌리는 것은 Host 다. Host 가 자기 와이파이를 끄면 Client 화면은 멈추지만 Host 기기 안에서는
        //   유닛이 계속 자동으로 싸운다. 그 사이 성이 무너지면 Host 는 정상 승리, Client 는 15초 뒤 「상대 이탈 승리」로
        //   양쪽 모두 이기는 결과가 났다. 그래서 「Host 가 자기 쪽 문제라고 확인된 구간」 동안 Host 기기에서 성이 무너지면
        //   그 성 파괴를 승패로 인정하지 않고 Host 패배(끊긴 쪽 결과)로 끝낸다. Client 쪽 결과(15초 판정 승리)와 맞아떨어진다.
        //
        //   구간 시작 = Host 이고, 끊김 구간 안에서 차단 이유가 SelfProbeFailed(내 인터넷 확인 실패) 또는
        //              ProbeTimeout(2초 안에 확인 결과 없음)이 된 순간. (둘 다 Host 에 덮개가 뜨는 이유다.)
        //   구간 끝   = 끊김 구간이 끝남(신호 복귀 — Recovered) · 판정 결론(Verdict / CastleVerdict) · 다른 경로의 결과(MatchEnd) · 감시 끝.
        //   [2026-12-07 3차 추가분 2] 구간 안에서 이유가 PeerSide(띠)로 내려가면(확인 성공 — 상대 쪽 문제 확인) 이 구간을 닫고
        //   Client 쪽 문제 구간을 연다(EndBy=PeerSideConfirmed). 추가분 1의 「PeerSide 로 내려가도 끝나지 않는다」를 사용자 결정으로 바꿨다 —
        //   그대로 두면 Host 확인만 늦었고 실제로는 Client 가 끊긴 경우 성 파괴로 양쪽 모두 패배가 날 수 있었다.
        //
        //   [2026-12-07 3차 추가분 2] Client 쪽 문제 구간(Host 기기 기준):
        //     시작 = Host 이고, 끊김 구간 안에서 차단 이유가 PeerSide(내 확인 성공 — 상대 쪽 문제)가 된 순간.
        //     끝   = 끊김 구간 끝(Recovered) · 판정 결론(Verdict / CastleVerdict) · 다른 경로의 결과(MatchEnd) · 감시 끝 ·
        //            이후 확인이 실패해 이유가 SelfProbeFailed 로 바뀜(SelfFaultDetected — 곧바로 자기 문제 구간이 열린다).
        //     이 구간에 Host 기기에서 성이 무너지면 어느 쪽 성이든 Client 패배 = Host 승리(PeerFaultCastle).
        //   🔴 Client 기기에서는 구간을 열지 않는다(Client 쪽 성 파괴 처리는 원래 Host 가 하므로 Client 동작은 바꾸지 않는다).
        //
        //   [2026-12-07 QA 수정 BUG-2] 위 두 「시작」에는 조건이 하나 더 붙었다 — 상대 신호 무응답이 FaultCastleRuleMinSilenceSec(3.0초)
        //   이상이어야 연다(1초 남짓의 지터로 정상 승패가 뒤집히지 않게). 이유가 먼저 바뀌어도 3.0초까지는 구간이 없으므로 그 사이 성 파괴는 정상 승패다.
        //   [2026-12-17 1-1] 앱 정지 복귀 기록이 있는 자기 문제 구간은 차단 이유가 Recovering 이어도 연다. 단, 여는 기준은
        //   「정지 시간 + 복귀 후 경과」가 3.0초 이상일 때다 — 정지가 2~3초인 동안의 성 파괴는 1~3초 창 규칙대로 정상 승패를 유지한다.
        //   (종전 BUG-1 예외 문구 「기다리지 않고 연다」는 실제로는 Recovering 이유 때문에 구간이 열리지 않아 동작하지 않았다.)
        // ====================================================================

        /// <summary>
        /// [2026-12-07 3차 추가분 2] 이번에 정해진 차단 이유로 두 구간(자기 문제 · Client 쪽 문제)을 맞춘다. 두 구간은 동시에 열리지 않는다.
        /// <list type="bullet">
        ///   <item>[2026-12-17 1-1] 앱 정지 기록이 있고 정지+복귀 경과가 3.0초 이상 → 차단 이유와 무관하게
        ///         Client 쪽 문제 구간을 닫고 자기 문제 구간을 연다(복구 중 Recovering 이어도 연다).</item>
        ///   <item>SelfProbeFailed · ProbeTimeout → Client 쪽 문제 구간을 닫고(SelfFaultDetected) 자기 문제 구간을 연다.</item>
        ///   <item>PeerSide → 자기 문제 구간을 닫고(PeerSideConfirmed) Client 쪽 문제 구간을 연다.</item>
        ///   <item>그 밖(PendingProbe · Rtt · Recovering · None 등) → 바꾸지 않는다(구간의 끝은 끊김 구간 끝 · 결론이 정한다).</item>
        /// </list>
        /// </summary>
        /// <param name="reason">이번에 정해진 차단 이유.</param>
        /// <param name="now">현재 시각(초).</param>
        private void UpdateFaultEpisodes(InGameLinkBlockReason reason, double now)
        {
            if (!_isServer || _concluded) return;
            if (_probeSchedule == null || !_probeSchedule.EpisodeActive) return;

            // [2026-12-17 1-1] 앱 정지 복귀 구간은 차단 이유보다 먼저 본다.
            //   [초급자용] Host 가 멈췄다 돌아오면 화면 이유는 「연결 복구 중」(Recovering)으로 고정된다. 종전 코드는
            //   이유가 SelfProbeFailed · ProbeTimeout 일 때만 자기 문제 구간을 열어서, 복구 중 성이 무너지면
            //   끊긴 쪽(Host) 패배 규칙이 적용되지 않았다. 정지 시간 자체가 이미 「끊겨 있던 시간」이므로,
            //   정지+복귀 경과가 3.0초 이상이면 이유와 무관하게 구간을 연다. 3.0초 미만이면 열지 않는다(정상 승패 유지).
            if (SelfPauseCastleRuleMet(now))
            {
                EndPeerFaultEpisode("SelfFaultDetected", now);
                BeginSelfFaultEpisodeIfNeeded(
                    reason == InGameLinkBlockReason.SelfProbeFailed || reason == InGameLinkBlockReason.ProbeTimeout
                        ? reason
                        : InGameLinkBlockReason.Recovering,
                    now);
                return;
            }

            // [2026-12-07 QA 수정 BUG-2] 구간을 「여는」 것은 무응답이 FaultCastleRuleMinSilenceSec(3.0초) 이상일 때부터다.
            //   「닫는」 것(반대쪽 구간 정리)은 조건 없이 곧바로 한다 — 이유가 바뀌었는데 옛 구간이 남아 있으면 안 되기 때문이다.
            //   조건이 아직 안 됐으면 다음 프레임의 SyncAndPublish 가 다시 본다(지연 · 판정 중에는 매 프레임 불린다).
            if (reason == InGameLinkBlockReason.SelfProbeFailed || reason == InGameLinkBlockReason.ProbeTimeout)
            {
                EndPeerFaultEpisode("SelfFaultDetected", now);
                if (CanOpenFaultCastleEpisode(now, allowSelfPause: true))
                {
                    BeginSelfFaultEpisodeIfNeeded(reason, now);
                }
            }
            else if (reason == InGameLinkBlockReason.PeerSide)
            {
                EndSelfFaultEpisode("PeerSideConfirmed", now);
                if (CanOpenFaultCastleEpisode(now, allowSelfPause: false))
                {
                    BeginPeerFaultEpisodeIfNeeded(now);
                }
            }
        }

        /// <summary>
        /// [2026-12-07 QA 수정 BUG-2] 성 파괴 규칙 구간을 지금 열어도 되는가 — 상대 신호 무응답이 FaultCastleRuleMinSilenceSec(3.0초) 이상이면 true.
        /// <para>
        /// [앱 정지 복귀 — BUG-1 기록과의 관계] <paramref name="allowSelfPause"/> 가 true(자기 문제 구간)이고
        /// 정지+복귀 경과가 3.0초 이상이면 true. 이유: 돌아온 순간 「연결 복구 중」이 무응답 기준점을 지금으로 되돌리므로
        /// (InGameLinkMonitor.OnResumedShort) 무응답 시간으로는 정지를 잴 수 없다. 대신 정지 시간 자체를 끊김 시간으로 센다.
        /// [2026-12-17 1-1] 종전에는 정지 기록만 있으면 무조건 true 였으나, 정지 2~3초 구간의 성 파괴까지 뒤집으면
        /// 1~3초 창 정상 승패 규칙과 어긋나므로 3.0초 기준을 정지 시간에도 똑같이 적용한다.
        /// Client 쪽 문제 구간(PeerSide)에는 이 예외가 없다 — 앱 정지 기록이 있으면 차단 이유가 PeerSide 가 될 수도 없다(SelfProbeFailed 가 앞선다).
        /// </para>
        /// </summary>
        /// <param name="now">현재 시각(초).</param>
        /// <param name="allowSelfPause">앱 정지 복귀 기록으로 열어도 되는가(자기 문제 구간만 true).</param>
        /// <returns>열어도 되면 true.</returns>
        private bool CanOpenFaultCastleEpisode(double now, bool allowSelfPause)
        {
            if (allowSelfPause && SelfPauseCastleRuleMet(now)) return true;
            if (_monitor == null) return false;
            double silence = _monitor.SilenceSeconds(now); // 첫 신호 전이면 NaN → 아래 비교가 false(열지 않는다)
            return silence >= FaultCastleRuleMinSilenceSec;
        }

        /// <summary>
        /// [2026-12-17 1-1] 앱 정지 기록으로 자기 문제 구간을 열어도 되는가 —
        /// 「정지 시간(SelfPauseSec) + 돌아온 뒤 경과」가 FaultCastleRuleMinSilenceSec(3.0초) 이상인가.
        /// <para>
        /// [초급자용] 상대 기기 입장에서는 Host 가 멈춰 있던 시간도 신호가 끊긴 시간이다. Client 가 멈추면
        /// Host 쪽 무응답이 3.0초를 넘는 순간 Client 쪽 문제 구간이 열리는 것과 같은 기준을 Host 정지에도 적용한다.
        /// 같은 끊김 구간에서 정지가 여러 번이면 SelfPauseSec 은 가장 긴 정지 하나만 남으므로, 합산이 실제보다
        /// 짧게 나올 수 있다(구간이 늦게 열리는 쪽 — 정상 승패를 뒤집는 방향으로는 틀리지 않는다).
        /// </para>
        /// </summary>
        /// <param name="now">현재 시각(초).</param>
        /// <returns>열어도 되면 true.</returns>
        private bool SelfPauseCastleRuleMet(double now)
        {
            if (_probeSchedule == null || !_probeSchedule.EpisodeActive || !_probeSchedule.SelfPauseMarked) return false;
            double sinceResume = double.IsNaN(_selfPauseResumedAt) ? 0d : Math.Max(0d, now - _selfPauseResumedAt);
            return _probeSchedule.SelfPauseSec + sinceResume >= FaultCastleRuleMinSilenceSec;
        }

        /// <summary>
        /// [2026-12-07 3차 추가분 2] Host 이고 PeerSide(상대 쪽 문제)가 확인되면 Client 쪽 문제 구간을 연다(이미 열려 있으면 아무것도 안 한다).
        /// </summary>
        /// <param name="now">현재 시각(초).</param>
        private void BeginPeerFaultEpisodeIfNeeded(double now)
        {
            if (!_isServer || _peerFaultActive || _concluded) return;
            if (_probeSchedule == null || !_probeSchedule.EpisodeActive) return;

            _peerFaultActive = true;
            _peerFaultStartedAt = now;
            _peerFaultCastleHandled = false;
            _peerFaultCount++;

            // PeerFaultEpisode Op=Begin — Client 쪽 문제 구간 시작(DiagRev=6). 이 줄 이후 성이 무너지면 Client 패배(Host 승리)로 처리된다.
            //   정상 값(Client 와이파이 끔): Reason=PeerSide, AnyFailed=False, ProbeCompleted=1, EpisodeSec 0.1~1.0 근처(첫 확인 성공 시각).
            //   [2026-12-07 QA 수정 BUG-2] 위 EpisodeSec 값은 수정 전 기준이다. 이제는 무응답 3.0초에 열리므로 SilenceSec≈3.0, EpisodeSec≈2.0 이 정상.
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " PeerFaultEpisode",
                DisconnectDiag.Keys("PeerFaultEpisode",
                    "Op=Begin"
                    + ", Reason=" + InGameLinkBlockReason.PeerSide
                    + ", PeerFaultNo=" + _peerFaultCount.ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeNo=" + _probeSchedule.EpisodeNo.ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeSec=" + Sec(EpisodeElapsedSec(now))
                    + ", Phase=" + _monitor.Phase
                    + ", ProbeCompleted=" + _probeSchedule.CompletedCount.ToString(CultureInfo.InvariantCulture)
                    + ", AnyFailed=" + (_probeSchedule.AnyFailed ? "True" : "False")
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                    // [2026-12-07 QA 수정 BUG-2 — DiagRev=7] 구간을 연 최소 무응답 기준. 정상: SilenceSec >= MinSilenceSec(3.0).
                    //   (그래서 EpisodeSec 은 이제 보통 2.0 근처다 — 지연 진입 1.0초 + 2.0초.)
                    + ", MinSilenceSec=" + Sec(FaultCastleRuleMinSilenceSec)));
        }

        /// <summary>
        /// [2026-12-07 3차 추가분 2] Client 쪽 문제 구간을 닫는다(열려 있지 않으면 아무것도 안 한다).
        /// </summary>
        /// <param name="endBy">닫힌 계기(Recovered | SelfFaultDetected | Verdict | CastleVerdict | MatchEnd | StopWatching).</param>
        /// <param name="now">현재 시각(초).</param>
        private void EndPeerFaultEpisode(string endBy, double now)
        {
            if (!_peerFaultActive) return;
            _peerFaultActive = false;
            try
            {
                // PeerFaultEpisode Op=End — 구간 끝(DiagRev=6). CastleDestroyed=True 면 이 구간에서 성 파괴를 Client 패배로 처리했다.
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " PeerFaultEpisode",
                    DisconnectDiag.Keys("PeerFaultEpisode",
                        "Op=End"
                        + ", EndBy=" + endBy
                        + ", Reason=" + _blockReason
                        + ", PeerFaultNo=" + _peerFaultCount.ToString(CultureInfo.InvariantCulture)
                        + ", DurationSec=" + Sec(now - _peerFaultStartedAt)
                        + ", CastleDestroyed=" + (_peerFaultCastleHandled ? "True" : "False")
                        + ", EpisodeNo=" + (_probeSchedule != null ? _probeSchedule.EpisodeNo : 0).ToString(CultureInfo.InvariantCulture)
                        + ", Phase=" + (_monitor != null ? _monitor.Phase.ToString() : DisconnectDiag.None)));
            }
            catch (Exception)
            {
                // 로그 실패는 구간 닫기를 막지 않는다(깃발은 위에서 이미 내렸다).
            }
        }

        /// <summary>
        /// [2026-12-07 3차 추가분] 차단 이유가 「내 쪽 문제」가 되면 Host 자기 문제 구간을 연다(이미 열려 있으면 아무것도 안 한다).
        /// </summary>
        /// <param name="reason">이번에 정해진 차단 이유.</param>
        /// <param name="now">현재 시각(초).</param>
        private void BeginSelfFaultEpisodeIfNeeded(InGameLinkBlockReason reason, double now)
        {
            if (!_isServer || _selfFaultActive || _concluded) return;
            if (_probeSchedule == null || !_probeSchedule.EpisodeActive) return;
            // [2026-12-17 1-1] Recovering 은 앱 정지 복귀 구간에서 여는 경우다(UpdateFaultEpisodes 가 3.0초 기준을 이미 확인했다).
            if (reason != InGameLinkBlockReason.SelfProbeFailed
                && reason != InGameLinkBlockReason.ProbeTimeout
                && reason != InGameLinkBlockReason.Recovering) return;

            _selfFaultActive = true;
            _selfFaultStartedAt = now;
            _selfFaultFirstReason = reason;
            _selfFaultCastleHandled = false;
            _selfFaultCount++;

            // SelfFaultEpisode Op=Begin — Host 자기 문제 구간 시작(DiagRev=5). 이 줄 이후 성이 무너지면 Host 패배로 처리된다.
            //   정상 값(Host 와이파이 끔): Reason=SelfProbeFailed, EpisodeSec 0.0~0.1 근처(확인이 곧바로 실패하므로).
            //   [2026-12-07 QA 수정 BUG-2] 위 EpisodeSec 값은 수정 전 기준이다. 이제는 무응답 3.0초에 열리므로 SilenceSec≈3.0, EpisodeSec≈2.0,
            //   SelfPause=False 가 정상. [2026-12-17 1-1] 앱 정지 복귀 구간(SelfPause=True, Reason=Recovering 가능)은
            //   정지+복귀 경과 3.0초 이상일 때 열리며, 이때 SilenceSec 은 복귀 기준점 때문에 3.0 미만일 수 있다.
            GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " SelfFaultEpisode",
                DisconnectDiag.Keys("SelfFaultEpisode",
                    "Op=Begin"
                    + ", Reason=" + reason
                    + ", SelfFaultNo=" + _selfFaultCount.ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeNo=" + _probeSchedule.EpisodeNo.ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeSec=" + Sec(EpisodeElapsedSec(now))
                    + ", Phase=" + _monitor.Phase
                    + ", ProbeCompleted=" + _probeSchedule.CompletedCount.ToString(CultureInfo.InvariantCulture)
                    + ", AnyFailed=" + (_probeSchedule.AnyFailed ? "True" : "False")
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                    // [2026-12-07 QA 수정 — DiagRev=7] MinSilenceSec = 구간을 여는 최소 무응답 기준(3.0, BUG-2).
                    //   SelfPause=True 면 앱 정지 복귀 기록으로 연 구간이다(BUG-1 — 이때는 SilenceSec 이 3.0 미만일 수 있다).
                    + ", MinSilenceSec=" + Sec(FaultCastleRuleMinSilenceSec)
                    + ", SelfPause=" + (_probeSchedule.SelfPauseMarked ? "True" : "False")));
        }

        /// <summary>
        /// [2026-12-07 3차 추가분] Host 자기 문제 구간을 닫는다(열려 있지 않으면 아무것도 안 한다).
        /// </summary>
        /// <param name="endBy">닫힌 계기(Recovered | PeerSideConfirmed | Verdict | CastleVerdict | MatchEnd | StopWatching).</param>
        /// <param name="now">현재 시각(초).</param>
        private void EndSelfFaultEpisode(string endBy, double now)
        {
            if (!_selfFaultActive) return;
            _selfFaultActive = false;
            try
            {
                // SelfFaultEpisode Op=End — 구간 끝(DiagRev=5). CastleDestroyed=True 면 이 구간에서 성 파괴를 Host 패배로 처리했다.
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " SelfFaultEpisode",
                    DisconnectDiag.Keys("SelfFaultEpisode",
                        "Op=End"
                        + ", EndBy=" + endBy
                        + ", FirstReason=" + _selfFaultFirstReason
                        + ", Reason=" + _blockReason
                        + ", SelfFaultNo=" + _selfFaultCount.ToString(CultureInfo.InvariantCulture)
                        + ", DurationSec=" + Sec(now - _selfFaultStartedAt)
                        + ", CastleDestroyed=" + (_selfFaultCastleHandled ? "True" : "False")
                        + ", EpisodeNo=" + (_probeSchedule != null ? _probeSchedule.EpisodeNo : 0).ToString(CultureInfo.InvariantCulture)
                        + ", Phase=" + (_monitor != null ? _monitor.Phase.ToString() : DisconnectDiag.None)));
            }
            catch (Exception)
            {
                // 로그 실패는 구간 닫기를 막지 않는다(깃발은 위에서 이미 내렸다).
            }
        }

        // ====================================================================
        // [2026-12-27] 결과 확인 관문
        // ====================================================================

        /// <summary>
        /// [NetworkLinkState.SubmitMatchResult 가 부른다] 방장이 낸 결과를 지금 살아 있는 감시기에게 맡긴다.
        /// 감시기가 없으면 false(그 자리에서 바로 발표).
        /// </summary>
        private static bool HandleMatchResult(MatchResultSource source, TeamId winner, Action publish)
        {
            InGameLinkWatch watch = s_current;
            if (watch == null) return false;
            return watch.OnMatchResultSubmitted(source, winner, publish);
        }

        /// <summary>
        /// 결과를 바로 발표할지, 붙잡을지, 끊긴 쪽 패배로 끝낼지 정한다. 예외를 밖으로 던지지 않는다.
        /// </summary>
        /// <param name="source">결과 종류.</param>
        /// <param name="winner">승자(무승부면 Neutral).</param>
        /// <param name="publish">발표할 때 할 일.</param>
        /// <returns>맡았으면 true. false 면 부른 쪽이 바로 발표한다.</returns>
        private bool OnMatchResultSubmitted(MatchResultSource source, TeamId winner, Action publish)
        {
            try
            {
                // 감시가 끝났거나 참가자 기기면 풀어 줄 사건이 없다 → 맡지 않는다.
                if (_monitor == null || !_isServer || _concluded) return false;
                if (_monitor.Phase == InGameLinkPhase.Ended) return false;

                if (_heldPublish != null)
                {
                    // 결과는 한 번만 정한다. 먼저 나온 것을 지키고 뒤에 나온 것은 세기만 한다.
                    _heldIgnoredCount++;
                    return true;
                }

                // 끊긴 쪽이 이미 정해져 있으면 기다릴 것이 없다.
                if (_selfFaultActive || _peerFaultActive)
                {
                    ConcludeByFaultEpisode(source, winner);
                    return true;
                }

                // 상대의 첫 신호 전에는 침묵을 재지 않으므로 풀어 줄 사건이 없을 수 있다 → 바로 발표.
                if (!_monitor.HasFirstSignal) return false;

                double now = Now();
                _heldPublish = publish;
                _heldSource = source;
                _heldWinner = winner;
                _heldSince = now;
                _heldIgnoredCount = 0;
                NetworkLinkState.SetMatchResultHeld(true);

                // ResultHoldBegin — 결과를 붙잡았다(DiagRev=10). SilenceSec = 이 순간 상대 신호가 끊겨 있던 시간(평소 0.5 이하).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " ResultHoldBegin",
                    DisconnectDiag.Keys("ResultHoldBegin",
                        "Source=" + source + ", Winner=" + winner + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))));
                return true;
            }
            catch (Exception e)
            {
                SafeWarn("결과 확인 관문 처리 실패", "LinkWatchError", "Stage=ResultGate, Exception=" + e.GetType().Name);
                // 이미 결론을 냈거나 붙잡았으면 맡은 것이다. 아니면 부른 쪽이 바로 발표해 경기가 끝나게 한다.
                return _concluded || _heldPublish != null;
            }
        }

        /// <summary>
        /// 붙잡은 결과를 꺼내고 관문을 비운다(ResultHoldEnd 1줄). 붙잡은 것이 없으면 null.
        /// 🔴 발표나 결론보다 먼저 비운다 — 발표가 다시 이 감시기로 돌아와도 같은 결과를 두 번 다루지 않게 하기 위함이다.
        /// </summary>
        /// <param name="endBy">풀린 이유(Signal | SelfFault | PeerFault | Verdict | WatchStopped).</param>
        private Action TakeHeldResult(string endBy)
        {
            Action publish = _heldPublish;
            if (publish == null) return null;
            _heldPublish = null;
            NetworkLinkState.SetMatchResultHeld(false);
            try
            {
                // ResultHoldEnd — 붙잡은 결과를 풀었다(DiagRev=10). HeldMs = 붙잡은 시간, IgnoredCount = 그동안 무시한 결과 수.
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " ResultHoldEnd",
                    DisconnectDiag.Keys("ResultHoldEnd",
                        "EndBy=" + endBy + ", HeldMs=" + MsFromSec(Now() - _heldSince)
                        + ", IgnoredCount=" + _heldIgnoredCount.ToString(CultureInfo.InvariantCulture)));
            }
            catch (Exception)
            {
                // 로그 실패는 결과 처리를 막지 않는다.
            }
            return publish;
        }

        /// <summary>붙잡은 결과를 원래대로 발표한다. 붙잡은 것이 없으면 아무 일도 하지 않는다. 예외를 밖으로 던지지 않는다.</summary>
        /// <param name="endBy">풀린 이유.</param>
        private void PublishHeldResultSafely(string endBy)
        {
            Action publish = TakeHeldResult(endBy);
            if (publish == null) return;
            try
            {
                publish();
            }
            catch (Exception e)
            {
                SafeWarn("붙잡은 결과를 발표하다 구독자 예외", "LinkWatchError", "Stage=ResultPublish, Exception=" + e.GetType().Name);
            }
        }

        /// <summary>
        /// 감시가 끝날 때 붙잡은 결과를 처리한다. 씬이 내려가거나 시작 전에 접은 경기면 보여 줄 화면이 없으므로 버리고,
        /// 그 밖의 이유면 원래 결과를 발표한다. 어느 쪽이든 ResultHoldEnd(EndBy=WatchStopped)가 남는다.
        /// </summary>
        /// <param name="reason">감시가 끝난 이유(StopWatching 과 같은 글자).</param>
        private void ReleaseHeldOnStop(string reason)
        {
            if (reason == "SceneUnload" || reason == "NextMatchStarted" || reason == "AbortedBeforeStart")
                TakeHeldResult("WatchStopped");
            else
                PublishHeldResultSafely("WatchStopped");
        }

        /// <summary>
        /// 열려 있는 구간에 따라 「끊긴 쪽 패배」로 끝낸다.
        /// 자기 문제 구간이면 방장 패배(SelfFaultCastleVoided), 참가자 쪽 문제 구간이면 방장 승리(PeerFaultCastle)다.
        /// [2026-12-27] 종전에는 성 파괴만 여기로 왔다. 이제 시간 판정과 포기도 온다.
        /// </summary>
        /// <param name="source">원래 결과의 종류(로그용).</param>
        /// <param name="winner">원래 결과의 승자(로그용 — 결론에는 쓰지 않는다).</param>
        private void ConcludeByFaultEpisode(MatchResultSource source, TeamId winner)
        {
            if (_selfFaultActive) ConcludeSelfFaultResult(source, winner);
            else ConcludePeerFaultResult(source, winner);
        }

        /// <summary>로그용 — 무너진 성의 팀. 성 파괴가 아니면 "-".</summary>
        private static string DestroyedTeamText(MatchResultSource source, TeamId winner) =>
            source == MatchResultSource.Castle ? Opponent(winner).ToString() : DisconnectDiag.None;

        /// <summary>로그용 — 무너진 성이 내 성(Own)인가 상대 성(Opponent)인가. 성 파괴가 아니면 "-".</summary>
        private static string DestroyedSideText(MatchResultSource source, TeamId winner, TeamId myTeam) =>
            source != MatchResultSource.Castle ? DisconnectDiag.None : winner == myTeam ? "Opponent" : "Own";

        /// <summary>
        /// 방장 자기 문제 구간 중에 나온 결과 → 방장 패배(SelfFaultCastleVoided)로 끝낸다.
        /// 결과는 지금 바로, 연결 종료는 감시기의 다음 Update 에서 한다(성 파괴 이벤트 처리 도중일 수 있으므로).
        /// </summary>
        private void ConcludeSelfFaultResult(MatchResultSource source, TeamId winner)
        {
            double now = Now();
            _selfFaultCastleHandled = true;
            TeamId myTeam = LocalPlayerTeam.Current;

            // CastleDestroyedDuringSelfFault — Host 자기 문제 구간 중 나온 결과(DiagRev=5, 성 파괴 외의 결과는 DiagRev=10 부터). 이 줄 다음 순서가 정상:
            //   SelfFaultEpisode Op=End EndBy=CastleVerdict → LinkVerdict Verdict=SelfLeft Cause=SelfFaultCastleVoided
            //   → LocalConclusion → LinkWatchStop Reason=MatchEnd → ResultShown IsWin=False Cause=SelfFaultCastleVoided
            //   → (성 파괴 처리가 끝난 뒤 감시기의 다음 Update — 같은 프레임 뒤쪽 또는 다음 프레임) DeferredShutdown.
            //   DestroyedSide = Own(Host 자기 성) | Opponent(Client 성) — 어느 쪽이든 결론은 같다.
            GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " CastleDestroyedDuringSelfFault",
                DisconnectDiag.Keys("CastleDestroyedDuringSelfFault",
                    "DestroyedTeam=" + DestroyedTeamText(source, winner)
                    + ", LocalTeam=" + myTeam
                    + ", DestroyedSide=" + DestroyedSideText(source, winner, myTeam)
                    + ", Verdict=SelfLeft"
                    + ", Cause=" + MatchEndCause.SelfFaultCastleVoided
                    + ", FirstReason=" + _selfFaultFirstReason
                    + ", Reason=" + _blockReason
                    + ", SelfFaultSec=" + Sec(now - _selfFaultStartedAt)
                    + ", EpisodeNo=" + (_probeSchedule != null ? _probeSchedule.EpisodeNo : 0).ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeSec=" + Sec(EpisodeElapsedSec(now))
                    + ", Phase=" + _monitor.Phase
                    + ", AnyFailed=" + (_probeSchedule != null && _probeSchedule.AnyFailed ? "True" : "False")
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                    // [2026-12-07 QA 수정 BUG-1 — DiagRev=7] 앱 정지 복귀 기록이 있는 구간인가.
                    + ", SelfPause=" + (_probeSchedule != null && _probeSchedule.SelfPauseMarked ? "True" : "False")
                    // [2026-12-27 — DiagRev=10] 원래 결과의 종류와 승자(성 파괴가 아니면 Destroyed* 는 "-").
                    + ", Source=" + source + ", Winner=" + winner));

            // 결론: 내 이탈(Host 패배) — 결과(사유 기록 · OnGameEnd)는 지금 바로, 연결 종료는 감시기의 다음 Update(성 파괴 이벤트 처리 도중이므로 — 처리가 끝난 뒤에 한다).
            Conclude(selfLeft: true, MatchEndCause.SelfFaultCastleVoided, DisconnectDiag.None, now, deferShutdown: true);
        }

        /// <summary>
        /// [2026-12-07 3차 추가분 2] Client 쪽 문제 구간 중 나온 결과 → Client 패배 = Host 승리(PeerFaultCastle)로 결론 낸다.
        /// 원래 승자가 누구든 같다. 결과(사유 · OnGameEnd)는 지금 바로, 연결 종료는 감시기의 다음 Update 로 미룬다(자기 문제 쪽과 같은 이유).
        /// </summary>
        /// <param name="source">원래 결과의 종류(로그용).</param>
        /// <param name="winner">원래 결과의 승자(로그용).</param>
        private void ConcludePeerFaultResult(MatchResultSource source, TeamId winner)
        {
            double now = Now();
            _peerFaultCastleHandled = true;
            TeamId myTeam = LocalPlayerTeam.Current;

            // CastleDestroyedDuringPeerFault — Client 쪽 문제 구간 중 성 파괴(DiagRev=6). 이 줄 다음 순서가 정상:
            //   PeerFaultEpisode Op=End EndBy=CastleVerdict → LinkVerdict Verdict=OpponentLeft Cause=PeerFaultCastle
            //   → LocalConclusion → LinkWatchStop Reason=MatchEnd → ResultShown IsWin=True Cause=PeerFaultCastle → DeferredShutdown.
            GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " CastleDestroyedDuringPeerFault",
                DisconnectDiag.Keys("CastleDestroyedDuringPeerFault",
                    "DestroyedTeam=" + DestroyedTeamText(source, winner)
                    + ", LocalTeam=" + myTeam
                    + ", DestroyedSide=" + DestroyedSideText(source, winner, myTeam)
                    + ", Verdict=OpponentLeft"
                    + ", Cause=" + MatchEndCause.PeerFaultCastle
                    + ", Reason=" + _blockReason
                    + ", PeerFaultSec=" + Sec(now - _peerFaultStartedAt)
                    + ", EpisodeNo=" + (_probeSchedule != null ? _probeSchedule.EpisodeNo : 0).ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeSec=" + Sec(EpisodeElapsedSec(now))
                    + ", Phase=" + _monitor.Phase
                    + ", AnyFailed=" + (_probeSchedule != null && _probeSchedule.AnyFailed ? "True" : "False")
                    + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(now))
                    // [2026-12-07 QA 수정 BUG-2 — DiagRev=7] 정상: SilenceSec >= 3.0(구간이 그때부터 열리므로).
                    + ", MinSilenceSec=" + Sec(FaultCastleRuleMinSilenceSec)
                    // [2026-12-27 — DiagRev=10] 원래 결과의 종류와 승자.
                    + ", Source=" + source + ", Winner=" + winner));

            // 결론: 상대 이탈(Host 승리).
            Conclude(selfLeft: false, MatchEndCause.PeerFaultCastle, DisconnectDiag.None, now, deferShutdown: true);
        }

        /// <summary>
        /// [2026-12-07 3차 추가분] 성 파괴 결론이 미뤄 둔 연결 종료를 한다(경기당 한 번). 예외를 밖으로 던지지 않는다.
        /// </summary>
        private void RunDeferredShutdown()
        {
            _shutdownPending = false;
            NetworkGameManager ngm = null;
            try
            {
                ngm = FindFirstObjectByType<NetworkGameManager>();
                // DeferredShutdown — 성 파괴 결론 뒤 감시기 Update 에서 한 연결 종료(DiagRev=5, 6 에서 Cause=PeerFaultCastle 도 가능). Found=False 면 연결을 내리지 못했다(경고가 한 줄 더 남는다).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " DeferredShutdown",
                    DisconnectDiag.Keys("DeferredShutdown",
                        "Cause=" + NetworkLinkState.MatchEndCause + ", Found=" + (ngm != null ? "True" : "False")));
            }
            catch (Exception)
            {
                // 로그 실패는 연결 종료를 막지 않는다.
            }
            NetworkGameEndController.ShutdownForLocalConclusion(ngm);
        }

        /// <summary>
        /// 결론을 낸다 — 내 승리(상대 이탈) 또는 내 이탈. 이미 결과가 정해졌으면 아무것도 하지 않는다(U-10).
        /// 🔴 판정은 뒤집지 않는다 — 경기당 한 번만 여기를 통과한다.
        /// </summary>
        /// <param name="selfLeft">true = 내 이탈(상대 승리), false = 상대 이탈(내 승리).</param>
        /// <param name="cause">결과 화면 사유.</param>
        /// <param name="probeText">도달 확인 결과 글자(로그용). 확인하지 않았으면 "-".</param>
        /// <param name="now">현재 시각(초).</param>
        /// <param name="invalid">[3-3] 증거 부족 무효 결론인가. true 면 승자 없이(Neutral) 끝낸다.</param>
        /// <param name="deferShutdown">
        /// [2026-12-07 3차 추가분] true 면 연결 종료를 이 감시기의 다음 Update 로 미룬다(Unity 의 스크립트 Update 순서에 따라 같은 프레임 뒤쪽 또는 다음 프레임) — 성 파괴 이벤트 처리 도중에 결론을 낼 때만 쓴다
        /// (NetworkGameEndController.PublishLocalConclusion 의 같은 인자 설명 참조). 기본값 false — 종전 경로는 그대로다.
        /// </param>
        private void Conclude(bool selfLeft, MatchEndCause cause, string probeText, double now,
            bool deferShutdown = false, bool invalid = false)
        {
            if (_concluded) return;
            _concluded = true;

            // [2026-12-27] 이탈 판정 · 앱 정지 판정이 먼저 나왔다 → 붙잡은 결과는 버리고 이 판정으로 끝낸다.
            TakeHeldResult("Verdict");

            // [2026-12-07 3차 추가분] 판정 결론이 나면 Host 자기 문제 구간도 끝난다(성 파괴로 낸 결론이면 EndBy=CastleVerdict).
            EndSelfFaultEpisode(cause == MatchEndCause.SelfFaultCastleVoided ? "CastleVerdict" : "Verdict", now);
            // [2026-12-07 3차 추가분 2] Client 쪽 문제 구간도 같이 닫는다(성 파괴로 낸 결론이면 EndBy=CastleVerdict).
            EndPeerFaultEpisode(cause == MatchEndCause.PeerFaultCastle ? "CastleVerdict" : "Verdict", now);

            if (NetworkLinkState.IsMatchResultDecided)
            {
                // LinkVerdictSkipped — 이미 다른 경로(성 파괴 · 포기)로 결과가 났다(T-9).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkVerdictSkipped",
                    DisconnectDiag.Keys("LinkVerdictSkipped",
                        "Existing=" + NetworkLinkState.MatchEndCause + ", WouldBe=" + cause));
                return;
            }

            // LinkVerdict — 결론(T-5 · T-6). SinceLastSignalSec 은 판정 순간의 마지막 상대 신호 후 경과.
            // [3-3] 증거 부족 무효는 Verdict=Invalid 로 가른다.
            GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkVerdict",
                DisconnectDiag.Keys("LinkVerdict",
                    "Verdict=" + (invalid ? "Invalid" : selfLeft ? "SelfLeft" : "OpponentLeft")
                    + ", Cause=" + cause
                    + ", Probe=" + probeText
                    + ", SinceLastSignalSec=" + Sec(_monitor != null ? _monitor.SilenceSeconds(now) : double.NaN)
                    // [2026-11-26 2차 — DiagRev=3] 결론의 근거: 이번 끊김 구간 확인 집계(사양 ① — 한 번이라도 실패면 SelfLeft).
                    //   Probe= 는 판정 시점(Judge) 확인 결과다(1차와 같은 뜻 · 같은 키). 스스로 패배 경로는 "-".
                    + ", AnyFailed=" + (_probeSchedule != null && _probeSchedule.AnyFailed ? "True" : "False")
                    + ", ProbeCompleted=" + (_probeSchedule != null ? _probeSchedule.CompletedCount : 0).ToString(CultureInfo.InvariantCulture)
                    + ", ProbeFailed=" + (_probeSchedule != null ? _probeSchedule.FailedCount : 0).ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeNo=" + (_probeSchedule != null ? _probeSchedule.EpisodeNo : 0).ToString(CultureInfo.InvariantCulture)
                    + ", Mode=" + _blockMode
                    // [2026-12-07 QA 수정 BUG-1 — DiagRev=7] 이 구간에 앱 정지 복귀 기록이 있는가 · 그 정지 시간(초, 없으면 0.0).
                    //   Verdict=SelfLeft 인데 AnyFailed=False 면 SelfPause=True 여야 한다(확인은 성공했지만 앱 정지로 내 이탈).
                    + ", SelfPause=" + (_probeSchedule != null && _probeSchedule.EpisodeActive && _probeSchedule.SelfPauseMarked ? "True" : "False")
                    + ", SelfPauseSec=" + Sec(_probeSchedule != null && _probeSchedule.EpisodeActive ? _probeSchedule.SelfPauseSec : 0d)));

            TeamId myTeam = LocalPlayerTeam.Current;
            // [3-3] 무효는 승자가 없다(Neutral) — 결과 화면·전적 모두 승패로 세지 않는다.
            TeamId winner = invalid ? TeamId.Neutral : selfLeft ? Opponent(myTeam) : myTeam;

            NetworkGameEndController controller = ResolveController();
            if (controller != null)
            {
                // [2026-12-07 3차 추가분] 결과를 실제로 냈을 때만(true) 미뤄 둔 연결 종료를 예약한다 — 이미 다른 결과가 있었으면 연결은 그쪽 흐름이 맡는다.
                bool published = controller.ConcludeMatchLocally(winner, cause, deferShutdown);
                if (published && deferShutdown) _shutdownPending = true;
            }
            else
            {
                // 컨트롤러가 이미 파괴됐다(연결 종료 때 씬 오브젝트가 지워지는 경우 — NGO 동작 미확인).
                //   같은 순서(사유 → 결과 발행 → 연결 종료)를 정적 경로로 그대로 밟는다.
                SafeWarn("NetworkGameEndController 없음 — 정적 경로로 결론을 낸다", "LinkWatchError", "Stage=Conclude");
                // [2026-12-07 3차 추가분] 연결 종료 미루기 인자(deferShutdown)를 함께 넘긴다.
                NetworkGameEndController.PublishLocalConclusion(winner, cause,
                    FindFirstObjectByType<NetworkGameManager>(), deferShutdown);
                if (deferShutdown) _shutdownPending = true;
            }
        }

        /// <summary>
        /// 「결과가 정해졌다」(어떤 경로든 OnGameEnd) — 감시를 끝내고 덮개를 내린다.
        /// </summary>
        private void OnMatchResultDecided()
        {
            try
            {
                NetworkLinkState.MarkMatchResultDecided();
                // [2026-12-27] 붙잡은 결과가 남은 채 다른 길(연결 없는 포기 등)로 결과가 났으면 버린다 — 두 번 발표하지 않는다.
                TakeHeldResult("Verdict");
                if (_monitor == null) return;
                // [2026-12-07 3차 추가분] 다른 경로(정상 성 파괴 · 포기)로 결과가 정해져도 자기 문제 구간은 닫는다(이미 닫혔으면 아무 일 없음).
                EndSelfFaultEpisode("MatchEnd", Now());
                EndPeerFaultEpisode("MatchEnd", Now()); // [2026-12-07 3차 추가분 2]
                _monitor.MarkEnded();
                if (!_matchEndLogged)
                {
                    _matchEndLogged = true;
                    // LinkWatchStop Reason=MatchEnd — 신호 송신·판정을 멈췄다(씬이 내려갈 때 Reason=SceneUnload 가 한 줄 더 남는다).
                    GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkWatchStop",
                        DisconnectDiag.Keys("LinkWatchStop", "Reason=MatchEnd, Concluded=" + (_concluded ? "True" : "False")
                            + ", Cause=" + NetworkLinkState.MatchEndCause));
                }
                // [2026-11-26 2차] 차단 방식까지 함께 내린다(종전에는 상태만 Ended 로 내렸다).
                _blockMode = InGameLinkBlockMode.None;
                _blockReason = InGameLinkBlockReason.None;
                NetworkLinkState.SetLinkState(InGameLinkPhase.Ended, false, InGameLinkBlockMode.None, InGameLinkBlockReason.None);
            }
            catch (Exception e)
            {
                SafeWarn("경기 종료 반영 실패", "LinkWatchError", "Stage=MatchEnd, Exception=" + e.GetType().Name);
            }
        }

        // ====================================================================
        // 조작 차단 집계
        // ====================================================================

        /// <summary>막힌 명령을 센다. 같은 지연 안에서 명령이 바뀔 때만 1줄 남긴다.</summary>
        private void NoteBlockedCommand(string command)
        {
            try
            {
                _blockedCommandCount++;
                if (command == _lastBlockedCommand) return;
                _lastBlockedCommand = command;
                // CommandBlocked — 지연·판정 중 조작 요청을 보내지 않았다(T-10, 2차 방어).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " CommandBlocked",
                    DisconnectDiag.Keys("CommandBlocked",
                        "Command=" + command + ", State=" + NetworkLinkState.Phase
                        + ", BlockedSoFar=" + _blockedCommandCount.ToString(CultureInfo.InvariantCulture)));
            }
            catch (Exception)
            {
                // 집계 실패는 차단 자체에 영향이 없다.
            }
        }

        /// <summary>지연 한 번이 시작·끝날 때 집계를 비운다.</summary>
        private void ResetBlockedCommands()
        {
            _lastBlockedCommand = null;
            _blockedCommandCount = 0;
        }

        /// <summary>덮개 UI 가 씬에 없으면 경기당 한 번 경고한다(런타임은 덮개 없이도 조작 차단·판정을 그대로 한다).</summary>
        private void WarnIfOverlayMissing()
        {
            if (_overlayMissingWarned || NetworkLinkState.HasLagOverlay) return;
            _overlayMissingWarned = true;
            // [개발] Warn — 씬 배치 누락(에디터 1회성 메뉴 미실행). 설정 오류라 개발 로그(LogRules 1.3 원칙 3 단서).
            SafeWarn("지연 덮개(NetworkLagOverlayUI)가 씬에 없다 — 화면 표시 없이 조작 차단·판정만 한다",
                     "LagOverlayMissing", "Menu=Hexiege/Setup/Network Lag Overlay - Place In Game Scene");
        }

        /// <summary>
        /// [2026-11-26 2차] 알림 띠 UI 가 씬에 없으면 경기당 한 번 경고한다. 띠가 없어도 게임은 예외 없이 돈다 —
        /// 띠는 조작을 막지 않으므로 「화면에 안내가 안 보인다」 외의 차이는 없다(사양 ⑤).
        /// </summary>
        private void WarnIfBannerMissing()
        {
            if (_bannerMissingWarned || NetworkLinkState.HasLagBanner) return;
            _bannerMissingWarned = true;
            SafeWarn("알림 띠(NetworkLagBannerUI)가 씬에 없다 — 안내 표시 없이 진행한다(조작은 막지 않는다)",
                     "LagBannerMissing", "Menu=Hexiege/Setup/Network Lag Banner - Place In Game Scene");
        }

        // ====================================================================
        // [2026-11-26 2차] 깜빡임 관찰 집계 — 감시가 끝날 때 LinkDelaySummary 1줄
        // ====================================================================

        /// <summary>지연 한 번이 끝났다 — 표시 시간을 집계한다.</summary>
        private void NoteDelayShown(double shownSec)
        {
            if (double.IsNaN(shownSec) || shownSec < 0d) return;
            _totalDelaySec += shownSec;
            if (shownSec > _maxDelaySec) _maxDelaySec = shownSec;
            if (shownSec < InGameLinkMonitor.ShortDelaySec) _shortDelayCount++;
        }

        /// <summary>
        /// LinkDelaySummary — 이번 경기 지연 표시 요약(깜빡임 관찰용). ShortDelayCount 가 많으면 짧게 떴다 사라지기를 반복했다는 뜻.
        /// </summary>
        private void LogDelaySummary(string reason)
        {
            if (_monitor == null) return;
            GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " LinkDelaySummary",
                DisconnectDiag.Keys("LinkDelaySummary",
                    "Reason=" + reason
                    + ", DelayCount=" + _monitor.DelayCount.ToString(CultureInfo.InvariantCulture)
                    + ", ShortDelayCount=" + _shortDelayCount.ToString(CultureInfo.InvariantCulture)
                    + ", ShortDelaySec=" + Sec(InGameLinkMonitor.ShortDelaySec)
                    + ", TotalDelaySec=" + Sec(_totalDelaySec)
                    + ", MaxDelaySec=" + Sec(_maxDelaySec)
                    + ", BannerCount=" + _bannerShownCount.ToString(CultureInfo.InvariantCulture)
                    + ", OverlayCount=" + _overlayShownCount.ToString(CultureInfo.InvariantCulture)
                    + ", ProbeStartedTotal=" + (_probeSchedule != null ? _probeSchedule.TotalStarted : 0).ToString(CultureInfo.InvariantCulture)
                    + ", ProbeFailedTotal=" + (_probeSchedule != null ? _probeSchedule.TotalFailed : 0).ToString(CultureInfo.InvariantCulture)
                    + ", EpisodeCount=" + (_probeSchedule != null ? _probeSchedule.EpisodeNo : 0).ToString(CultureInfo.InvariantCulture)
                    + ", CommandSentCount=" + _commandSentSeq.ToString(CultureInfo.InvariantCulture)));
        }

        // ====================================================================
        // [2026-11-26 2차 — 사양 ④] 조작 처리 확인 진단 — CommandSent ↔ CommandApplied
        //
        // [초급자용 설명]
        //   「끊기기 직전에 보낸 조작이 늦게라도 Host 에서 처리되는가」를 보려면, 보낸 쪽 기록과 Host 의 처리 기록을
        //   같은 번호(Seq)로 이어야 한다. 조작 RPC 12개에 번호 인자를 붙이면 RPC 모양이 바뀌고, 에디터 자체 검증 도구
        //   (RunUnitActionSelfValidation.VerificationRuntime.cs)가 그 RPC 들을 지금 인자 그대로 직접 불러 컴파일이 깨진다.
        //   그래서 조작 RPC 바로 앞에 「조작 도장」 RPC 하나(번호 · 보낸 시각)를 따로 보낸다.
        //   Host 는 도장을 보낸 쪽별 줄(큐)에 넣어 두고, 조작이 처리될 때 가장 오래된 도장을 꺼내 짝을 맞춘다.
        //   ⚠️ 도장 RPC(NetworkGameEndController)와 조작 RPC(각 컨트롤러)는 서로 다른 오브젝트의 RPC 라서
        //      「보낸 순서대로 도착한다」는 것은 NGO 내부 동작에 기대는 가정이다(미확인). 그래서 Host 쪽 처리 순번 RecvSeq 를
        //      함께 남긴다 — 정상이면 Seq 와 RecvSeq 가 같다. 다르면 순서가 바뀌었거나 도장이 빠진 것이다.
        //   ⚠️ DelayMs 는 「Host 시계 − 보낸 쪽 시계」라 두 기기 시계 차가 섞인다(Clock=CrossDevice). 자동 시간 설정 기기면
        //      보통 수십~수백 ms 안이다. Host 자신의 조작은 같은 시계(Clock=Local)다.
        // ====================================================================

        /// <summary>조작 하나를 보낸다 — CommandSent 를 남기고 도장을 보낸다(또는 Host 면 보관한다).</summary>
        private void OnCommandSent(string owner, string command)
        {
            try
            {
                if (_monitor == null) return;
                int seq = ++_commandSentSeq;
                long sentUtc = DisconnectDiag.UtcMsNow();

                // CommandSent — 보낸 쪽 기록(사양 ④). 현재 Phase · 차단 방식도 함께(지연 중 보낸 조작인지 보기 위함).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " CommandSent",
                    DisconnectDiag.Keys("CommandSent",
                        "Owner=" + owner + ", Command=" + command
                        + ", Seq=" + seq.ToString(CultureInfo.InvariantCulture)
                        + ", SentUtcMs=" + sentUtc.ToString(CultureInfo.InvariantCulture)
                        + ", Phase=" + _monitor.Phase + ", Mode=" + _blockMode
                        + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(Now()))));

                if (_isServer)
                {
                    ulong localId = _networkManager != null ? _networkManager.LocalClientId : 0UL;
                    StoreCommandStamp(localId, new CommandStamp(seq, sentUtc, true));
                }
                else
                {
                    NetworkGameEndController controller = ResolveController();
                    if (controller != null) controller.SendCommandStamp(seq, sentUtc);
                }
            }
            catch (Exception)
            {
                // 진단 실패는 조작 자체에 영향이 없다(조작 RPC 는 부른 쪽이 이어서 보낸다).
            }
        }

        /// <summary>[Host] 도장을 보낸 쪽별 줄에 넣는다(상한을 넘으면 가장 오래된 것을 버린다).</summary>
        private void StoreCommandStamp(ulong senderClientId, CommandStamp stamp)
        {
            try
            {
                if (!_commandStamps.TryGetValue(senderClientId, out Queue<CommandStamp> queue))
                {
                    queue = new Queue<CommandStamp>();
                    _commandStamps[senderClientId] = queue;
                }
                if (queue.Count >= MaxPendingStamps) queue.Dequeue();
                queue.Enqueue(stamp);
            }
            catch (Exception)
            {
                // 진단 실패는 무시한다.
            }
        }

        /// <summary>[Host] 조작 요청이 처리 코드에 들어왔다 — 도장과 짝을 맞춰 CommandApplied 를 남긴다.</summary>
        private void OnCommandApplied(string owner, string command, ulong senderClientId)
        {
            try
            {
                if (_monitor == null || !_isServer) return;

                _commandRecvSeq.TryGetValue(senderClientId, out int recvSeq);
                recvSeq++;
                _commandRecvSeq[senderClientId] = recvSeq;

                string seqText = DisconnectDiag.None;
                string delayText = DisconnectDiag.None;
                string clockText = DisconnectDiag.None;
                if (_commandStamps.TryGetValue(senderClientId, out Queue<CommandStamp> queue) && queue.Count > 0)
                {
                    CommandStamp stamp = queue.Dequeue();
                    seqText = stamp.Seq.ToString(CultureInfo.InvariantCulture);
                    delayText = (DisconnectDiag.UtcMsNow() - stamp.SentUtcMs).ToString(CultureInfo.InvariantCulture);
                    clockText = stamp.Local ? "Local" : "CrossDevice";
                }

                // CommandApplied — Host 처리 기록(사양 ④). Seq=- 면 짝 도장이 없었다(도장 유실 · 순서 바뀜 — 미확인 가정 위반).
                GameLog.Dev.Info(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " CommandApplied",
                    DisconnectDiag.Keys("CommandApplied",
                        "Owner=" + owner + ", Command=" + command
                        + ", FromClientId=" + senderClientId.ToString(CultureInfo.InvariantCulture)
                        + ", Seq=" + seqText
                        + ", RecvSeq=" + recvSeq.ToString(CultureInfo.InvariantCulture)
                        + ", DelayMs=" + delayText + ", Clock=" + clockText
                        + ", Phase=" + _monitor.Phase + ", Mode=" + _blockMode
                        + ", SilenceSec=" + Sec(_monitor.SilenceSeconds(Now()))));
            }
            catch (Exception)
            {
                // 진단 실패는 조작 처리에 영향이 없다.
            }
        }

        // ====================================================================
        // 보조
        // ====================================================================

        /// <summary>신호 RPC · 결론을 맡길 컨트롤러. 파괴됐으면(Unity null) 한 번 다시 찾는다.</summary>
        private NetworkGameEndController ResolveController()
        {
            if (_endController == null)
                _endController = FindFirstObjectByType<NetworkGameEndController>();
            return _endController;
        }

        /// <summary>
        /// [2026-12-17 1-4] 판정 공용 단조 시계(초). 마지막 신호 · 구간 시작/종료 · 앱 정지 측정이 모두 이 기준을 쓴다.
        /// 기기 벽시계(UtcMs)는 조작 도장(CommandStamp) 같은 진단 증거에만 남는다.
        /// </summary>
        private static double Now() => DisconnectDiag.MonotonicSecNow();

        /// <summary>상대 팀(Blue ↔ Red).</summary>
        private static TeamId Opponent(TeamId team) => team == TeamId.Blue ? TeamId.Red : TeamId.Blue;

        /// <summary>초 값을 소수 1자리로(NaN 이면 "-").</summary>
        private static string Sec(double seconds)
            => double.IsNaN(seconds) ? DisconnectDiag.None : seconds.ToString("F1", CultureInfo.InvariantCulture);

        /// <summary>ms 값을 정수로(NaN 이면 "-").</summary>
        private static string Ms(double ms)
            => double.IsNaN(ms) ? DisconnectDiag.None : ((long)Math.Round(ms)).ToString(CultureInfo.InvariantCulture);

        /// <summary>[2026-11-26 2차] 초 값을 정수 ms 로(NaN 이면 "-").</summary>
        private static string MsFromSec(double seconds)
            => double.IsNaN(seconds) ? DisconnectDiag.None : Ms(seconds * 1000d);

        /// <summary>실행 중 UnityTransport 의 끊김 시간 직렬화 값을 읽는다(읽기 전용). 못 읽으면 "-".</summary>
        private static string ReadDisconnectTimeoutText(NetworkManager networkManager)
        {
            try
            {
                var transport = networkManager.NetworkConfig != null
                    ? networkManager.NetworkConfig.NetworkTransport as UnityTransport : null;
                if (transport == null) return DisconnectDiag.None;
                FieldInfo field = typeof(UnityTransport).GetField(
                    DisconnectTimeoutField, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object value = field?.GetValue(transport);
                return value != null ? Convert.ToString(value, CultureInfo.InvariantCulture) : DisconnectDiag.None;
            }
            catch (Exception)
            {
                return DisconnectDiag.None;
            }
        }

        /// <summary>감시기 자신의 실패를 남긴다. 이 기록마저 실패해도 밖으로 예외를 내보내지 않는다.</summary>
        private static void SafeWarn(string message, string eventName, string extra)
        {
            try
            {
                GameLog.Dev.Warn(LogSystem, nameof(InGameLinkWatch), DisconnectDiag.MessagePrefix + " " + message,
                                 DisconnectDiag.Keys(eventName, extra));
            }
            catch (Exception)
            {
                // 더 할 수 있는 것이 없다 — 게임 흐름을 지키는 것이 우선이다.
            }
        }

        /// <summary>
        /// 에디터 「도메인 리로드 없이 플레이」 대비 — 플레이 시작 때 정적 값을 비운다.
        /// 🔴 #if 밖이다(릴리스에서도 정적 값이 깨끗하게 시작해야 판정이 맞다).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_current = null;
            NetworkLinkState.ResetForNewRuntime();
            NetworkContextResetDeferral.ResetForNewRuntime();
        }
    }

    // ========================================================================
    // NetworkContext.Reset 미루기 — Plan X-2 (「혼자 진행 모드」 입구 막기)
    // ========================================================================

    /// <summary>
    /// [Plan X-2] 경기 중 예상 밖 디스폰(연결이 갑자기 내려감)일 때 NetworkContext.Reset 을
    /// Game 씬이 내려갈 때까지 미룬다.
    ///
    /// <para>
    /// [초급자용 설명] 왜 미루는가 — NetworkContext 의 「멀티 경기 중」 표시가 꺼지면 게임 곳곳(200곳 넘는 분기)이
    /// 싱글플레이처럼 동작하기 시작한다(Research 2-1 「혼자 진행 모드」). 연결이 끊긴 순간 그 표시가 꺼지면
    /// Client 기기가 혼자 게임을 진행해 버린다. 그래서 끊긴 뒤에도 씬이 남아 있는 동안은 표시를 켜 둔 채로
    /// 판정 → 결과 화면 → 로비로 가게 하고, 씬이 내려갈 때 반드시 끈다(다음 경기·싱글에 남지 않게).
    /// </para>
    /// </summary>
    internal static class NetworkContextResetDeferral
    {
        private static bool s_pending;        // 미뤄 둔 Reset 이 있는가
        private static int s_sceneHandle;     // 그 Reset 을 실행할 씬(이 씬이 내려가면 실행)

        /// <summary>미뤄 둔 Reset 이 있는가.</summary>
        public static bool IsPending => s_pending;

        /// <summary>
        /// Reset 을 미룬다. 씬이 유효하지 않으면 미룰 기준이 없으므로 곧바로 실행한다.
        /// </summary>
        /// <param name="scene">기다릴 씬(NetworkCombatController 가 있는 Game 씬).</param>
        /// <param name="className">로그 Class 이름(부른 쪽).</param>
        public static void Defer(Scene scene, string className)
        {
            if (s_pending) return;
            if (!scene.IsValid())
            {
                Execute("InvalidScene", className);
                return;
            }
            s_pending = true;
            s_sceneHandle = scene.handle;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            // SoloModeBlocked — 경기 중 예상 밖 디스폰에서 Reset 을 미뤘다(T-8).
            GameLog.Dev.Warn("Network", className, DisconnectDiag.MessagePrefix + " SoloModeBlocked",
                DisconnectDiag.Keys("SoloModeBlocked", "Deferred=True"));
        }

        /// <summary>
        /// 같은 경기 컨트롤러가 다시 스폰됐다(NetworkContext.Set 이 다시 불린다) — 미뤄 둔 Reset 을 취소한다.
        /// </summary>
        /// <param name="className">로그 Class 이름(부른 쪽).</param>
        public static void CancelForRespawn(string className)
        {
            if (!s_pending) return;
            s_pending = false;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            GameLog.Dev.Info("Network", className, DisconnectDiag.MessagePrefix + " NetworkContextReset",
                DisconnectDiag.Keys("NetworkContextReset", "At=CancelledByRespawn"));
        }

        /// <summary>씬이 내려갔다 — 기다리던 씬이면 미뤄 둔 Reset 을 실행한다.</summary>
        private static void OnSceneUnloaded(Scene scene)
        {
            if (!s_pending)
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                return;
            }
            if (scene.handle != s_sceneHandle) return;
            Execute("SceneUnload", nameof(NetworkContextResetDeferral));
        }

        /// <summary>미뤄 둔 Reset 을 실행한다(원래 NetworkCombatController.OnNetworkDespawn 이 하던 그 한 줄).</summary>
        private static void Execute(string at, string className)
        {
            s_pending = false;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            NetworkContext.Reset();
            // NetworkContextReset — 미뤘던 Reset 실행(T-8).
            GameLog.Dev.Info("Network", className, DisconnectDiag.MessagePrefix + " NetworkContextReset",
                DisconnectDiag.Keys("NetworkContextReset", "At=" + at));
        }

        /// <summary>플레이 시작 때 정적 값을 비운다(InGameLinkWatch.ResetStatics 가 부른다).</summary>
        public static void ResetForNewRuntime()
        {
            s_pending = false;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }
    }
}
