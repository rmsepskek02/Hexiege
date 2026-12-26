// ============================================================================
// MatchRecordService.cs
// 확정된 멀티플레이 경기 결과를 내 전적(Cloud Save wins/losses)에 기록한다.
// (2026-12-17 판정 3단계 3-1 신설)
//
// [흐름 — 초급자용 설명]
//   1. 경기가 시작될 때 NetworkGameEndController(OnNetworkSpawn)가 이 서비스의
//      「결론 대기」(OpenConclusionWatch)를 연다. 그 뒤로는 이 서비스가 직접
//      OnGameEnd 를 듣고 있다가, 결과가 나오면 RecordConclusion 을 부른다.
//      호스트 판정 수신·로컬 결론·오프라인 포기·자진 패배가 모두 OnGameEnd
//      하나로 모이므로 기록 지점도 여기 하나다.
//   2. 결과를 먼저 로컬 대기열(PlayerPrefs)에 적고 즉시 저장을 시도한다.
//      대기열에 먼저 적는 이유: 기록 도중 앱이 종료되거나 회선이 끊겨도
//      결과가 사라지지 않게 하기 위함이다.
//   3. 저장이 성공하면 대기열에서 지운다. 실패하면 남겨 두고, 다음 접속
//      (로그인 후 로비 진입 — LoginBootstrapper.GoToNextScene) 때 다시 시도한다.
//      [2026-12-23] 제한된 로비에서 다시 로그인됐을 때(LobbyLoginGate)도 다시 시도한다.
//   4. 같은 경기 식별자는 대기열·Cloud Save 양쪽에서 한 번만 센다(멱등).
//      이미 기록된 결과는 바꾸지 않는다.
//
// [결론 대기 — 2026-12-26 신설]
//   왜 네트워크 객체가 아니라 여기서 듣는가: 상대가 나가 연결이 끊기면 게임은 먼저
//   내 인터넷을 확인하고 그다음 「내 승리」를 정한다. 그 짧은 사이에 네트워크 객체가
//   먼저 디스폰된다. 예전에는 그 객체가 결과를 들었기 때문에, 뒤이어 나온 승리를
//   듣지 못해 전적에서 빠지거나 다음 실행 때 패배로 적혔다.
//   정적 서비스는 디스폰과 관계없이 남아 있으므로 늦게 나온 결과도 들을 수 있다.
//   대신 끝나는 때를 직접 정해야 한다. 아래 셋 중 먼저 온 것에서 닫는다.
//     - 첫 경기 결과를 받았다(대기를 닫고 전적에 기록한다).
//     - 결과 없이 그 경기의 Game 씬이 내려갔다(기록하지 않는다).
//     - 새 경기의 대기가 열렸다(이전 것은 기록하지 않는다).
//   Task: Assets/_Project/Docs/_Tasks/2026-12-26/13_31_won-match-record-loss/Plan.md
//
// [범위]
//   - 멀티플레이 전용. 결론 대기는 멀티플레이에서만 스폰되는 컨트롤러가 열고,
//     Game 씬이 내려가면 닫히므로 다음에 한 싱글플레이 결과는 들어오지 않는다
//     (MatchRecordPolicy 머리말 참조).
//   - Leaderboards 점수 제출은 하지 않는다(조회 전용 유지 — 계획 범위 밖).
//   - 화면 표시는 하지 않는다. 기록 성공/실패를 결과 화면에 알리지 않는다.
//
// [진행 중 경기 표시 — 2026-12-17 판정 3단계 3-2]
//   경기 시작(OnGameStarted) 때 진행 중 표시를 로컬에 적고, 정상 확정 때 지운다.
//   다음 실행·다음 접속 때 표시가 남아 있으면 강제 종료 등으로 결론 없이 끝난
//   경기로 보고 패배를 전적에 기록한다. 화면 표시는 하지 않는다(결정 5번).
//   앱 정지 13초 이상 자진 패배도 확정 경로(RecordConclusion)를 그대로 탄다.
//   앱 데이터 삭제·개조로 표시를 지우면 회피할 수 있는 한계는 수용한다(설계 §5).
//
// [한계 — 서버 없음]
//   전적은 클라이언트가 직접 기록하므로 개조 시 위조할 수 있다(설계 §5 수용 한계).
//
// Infrastructure 레이어 — PlayerPrefs·UGS 인증 상태·Cloud Save 연동 담당.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UniRx;
using Hexiege.Application;
using Hexiege.Domain;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 전적 기록 대기열과 Cloud Save 반영을 맡는 정적 서비스.
    /// 기록 지점은 <see cref="RecordConclusion"/> 하나이고, 그것을 부르는 자리도
    /// 결론 대기(<see cref="OpenConclusionWatch"/>로 연 OnGameEnd 구독) 하나다.
    /// </summary>
    public static class MatchRecordService
    {
        /// <summary>기록 대기열을 담는 PlayerPrefs 키(값 형식은 MatchRecordPolicy.EncodeQueue).</summary>
        private const string PendingPrefsKey = "Hexiege.MatchRecord.Pending.v1";

        /// <summary>[3-2] 진행 중 경기 표시를 담는 PlayerPrefs 키(값 형식은 MatchRecordPolicy.EncodeInProgress).</summary>
        private const string InProgressPrefsKey = "Hexiege.MatchRecord.InProgress.v1";

        /// <summary>[3-2] 이번 실행에서 진행 중인 경기 식별자. 지난 실행 표시와 구분한다.</summary>
        private static string _activeMatchId;

        /// <summary>대기열 반영을 한 번에 하나씩만 돌리기 위한 잠금(결론 시점·접속 시점 동시 실행 방지).</summary>
        private static readonly SemaphoreSlim FlushGate = new SemaphoreSlim(1, 1);

        /// <summary>Cloud Save 전적 쓰기 담당(닉네임과 같은 서비스 재사용).</summary>
        private static readonly PlayerProfileService ProfileService = new PlayerProfileService();

        // ====================================================================
        // 결론 대기 (2026-12-26) — 한 번에 하나만 열린다. 까닭은 파일 머리말 참조.
        // ====================================================================

        /// <summary>결론을 기다리는 경기 식별자. null 이면 열린 결론 대기가 없다.</summary>
        private static string s_watchMatchId;

        /// <summary>
        /// 결론 대기를 열 때 받은 Game 씬의 handle. handle 은 불러온 씬마다 다른 번호다.
        /// 재경기는 이름이 같은 Game 씬을 다시 불러오므로 이름으로는 옛 씬과 새 씬을 가릴 수 없다.
        /// </summary>
        private static int s_watchSceneHandle;

        /// <summary>결론 대기의 OnGameEnd 구독(닫을 때 해제한다).</summary>
        private static IDisposable s_watchSubscription;

        /// <summary>
        /// 이번 경기의 결론 대기를 연다. 첫 OnGameEnd 를 받으면 전적에 기록하고 닫으며,
        /// 결과 없이 <paramref name="scene"/> 이 내려가면 기록하지 않고 닫는다.
        /// 이전 경기의 대기가 남아 있으면 기록하지 않고 닫은 뒤 새로 연다.
        /// 예외를 밖으로 던지지 않는다 — 전적 준비 실패가 경기 시작을 막으면 안 된다.
        /// </summary>
        /// <param name="matchId">이번 경기 식별자(멱등 키).</param>
        /// <param name="scene">이번 경기의 Game 씬. 이 씬이 내려가면 대기를 끝낸다.</param>
        public static void OpenConclusionWatch(string matchId, Scene scene)
        {
            try
            {
                CloseConclusionWatch();

                // 식별자가 없으면 중복을 가릴 수 없고, 씬이 유효하지 않으면 닫을 때를 알 수 없어
                // 싱글플레이 결과까지 들을 위험이 있다. 둘 다 정상 흐름에서는 생기지 않는다.
                if (string.IsNullOrEmpty(matchId) || !scene.IsValid())
                {
                    GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                        "결론 대기를 열 수 없다 — 이 경기는 전적에 기록되지 않는다",
                        $"MatchId={matchId}, SceneValid={scene.IsValid()}");
                    return;
                }

                s_watchMatchId = matchId;
                s_watchSceneHandle = scene.handle;
                s_watchSubscription = GameEvents.OnGameEnd.Subscribe(OnGameEndForWatch);
                // 먼저 빼고 더하는 이유: 혹시 남아 있던 연결이 있어도 두 번 불리지 않게 하기 위함이다.
                SceneManager.sceneUnloaded -= OnSceneUnloadedForWatch;
                SceneManager.sceneUnloaded += OnSceneUnloadedForWatch;
            }
            catch (Exception e)
            {
                GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                    "결론 대기 열기 실패 — 경기 흐름은 계속한다",
                    $"MatchId={matchId}, Exception={e.GetType().Name}");
            }
        }

        /// <summary>
        /// 첫 경기 결과를 받았다 — 대기를 닫고 전적에 기록한다.
        /// 이 메서드는 OnGameEnd 발행 도중에 불린다. 그래서 식별자를 지역 변수에 옮겨 담고
        /// 대기를 먼저 닫은 다음 기록한다. 기록하는 사이에 OnGameEnd 가 또 발행돼도
        /// 이미 닫혀 있어 두 번 기록하지 않는다.
        /// </summary>
        private static void OnGameEndForWatch(GameEndEvent e)
        {
            string matchId = s_watchMatchId;
            if (matchId == null) return; // 이미 닫혔다.
            try
            {
                CloseConclusionWatch();
                RecordConclusion(matchId, e.Winner, LocalPlayerTeam.Current, NetworkLinkState.MatchEndCause);
            }
            catch (Exception ex)
            {
                // 여기서 예외가 새면 같은 발행을 듣는 결과 화면·연결 종료가 멈출 수 있다.
                GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                    "결론 대기 처리 실패 — 결과 화면 흐름은 계속한다",
                    $"MatchId={matchId}, Exception={ex.GetType().Name}");
            }
        }

        /// <summary>
        /// 씬이 내려갔다 — 이번 경기의 Game 씬이면 기록하지 않고 대기를 닫는다.
        /// 다른 씬(로비, 재경기 전의 옛 Game 씬)이면 무시한다.
        /// </summary>
        private static void OnSceneUnloadedForWatch(Scene scene)
        {
            if (s_watchMatchId == null || scene.handle != s_watchSceneHandle) return;
            CloseConclusionWatch();
        }

        /// <summary>열려 있는 결론 대기를 닫는다(기록은 하지 않는다). 열린 것이 없으면 아무 일도 없다.</summary>
        private static void CloseConclusionWatch()
        {
            if (s_watchMatchId == null) return;
            ReleaseConclusionWatch();
        }

        /// <summary>결론 대기의 정적 상태를 비우고 이벤트 구독 둘을 모두 해제한다.</summary>
        private static void ReleaseConclusionWatch()
        {
            s_watchMatchId = null;
            s_watchSceneHandle = 0;
            s_watchSubscription?.Dispose();
            s_watchSubscription = null;
            SceneManager.sceneUnloaded -= OnSceneUnloadedForWatch;
        }

        /// <summary>
        /// 에디터 「도메인 리로드 없이 플레이」 대비 — 플레이 시작 때 결론 대기를 비운다.
        /// 그 설정에서는 정적 값과 구독이 다음 플레이까지 남아 지난 경기의 대기가 되살아난다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetConclusionWatchOnPlayStart() => ReleaseConclusionWatch();

        /// <summary>
        /// [기록 지점 — 한 곳] 확정된 경기 결과를 전적 기록 대기열에 넣고 저장을 시도한다.
        /// 부르는 곳은 결론 대기(<see cref="OnGameEndForWatch"/>) 하나다.
        /// 예외를 밖으로 던지지 않는다 — 기록 실패가 결과 화면·연결 종료를 막으면 안 된다.
        /// </summary>
        /// <param name="matchId">경기 식별자(경기 시작 때 만든 값, 멱등 키).</param>
        /// <param name="winner">확정된 승자 팀.</param>
        /// <param name="localTeam">내 팀(배정 정보 기준).</param>
        /// <param name="cause">종료 사유.</param>
        public static void RecordConclusion(string matchId, TeamId winner, TeamId localTeam, MatchEndCause cause)
        {
            try
            {
                // [3-2] 결과가 확정됐으므로 진행 중 표시는 결과 종류와 무관하게 지운다.
                //   무승부·무효도 정상 확정이라 강제 종료 패배로 바뀌면 안 된다.
                ClearInProgress(matchId);

                MatchRecordOutcome outcome = MatchRecordPolicy.DecideOutcome(winner, localTeam, cause);
                if (!MatchRecordPolicy.ShouldRecord(outcome))
                {
                    // 무승부 등 기록 대상이 아닌 결과는 대기열에 넣지 않는다.
                    GameLog.Dev.Info("Cloud", nameof(MatchRecordService),
                        "전적 기록 대상 아님 — wins/losses 를 건드리지 않는다",
                        $"MatchId={matchId}, Outcome={outcome}, Cause={cause}");
                    return;
                }

                List<PendingMatchRecord> queue = LoadQueue();
                bool added = MatchRecordPolicy.TryEnqueue(queue,
                    new PendingMatchRecord(matchId, outcome, OwnerIdForNewRecord()));
                if (added)
                {
                    SaveQueue(queue);
                    GameLog.Dev.Info("Cloud", nameof(MatchRecordService),
                        "전적 기록 대기열에 넣었다 — Cloud Save 반영을 시도한다",
                        $"MatchId={matchId}, Outcome={outcome}, Cause={cause}, Pending={queue.Count}");
                }
                else
                {
                    // 같은 경기가 이미 대기열에 있다 — 먼저 적힌 결과를 바꾸지 않는다.
                    GameLog.Dev.Info("Cloud", nameof(MatchRecordService),
                        "같은 경기가 이미 전적 대기열에 있다 — 중복 기록하지 않는다",
                        $"MatchId={matchId}, Outcome={outcome}, Cause={cause}");
                }
                FlushPendingInBackground();
            }
            catch (Exception e)
            {
                // 기록 준비 자체가 실패해도 경기 흐름은 계속된다. 대기열에 못 넣은
                // 결과는 복구할 수 없으므로 개발 로그로만 남긴다(화면 표시 없음).
                GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                    "전적 기록 준비 실패 — 결과 화면 흐름은 계속한다",
                    $"MatchId={matchId}, Exception={e.GetType().Name}");
            }
        }

        /// <summary>
        /// [3-2] 경기가 시작됐다 — 진행 중 표시를 로컬에 적는다.
        /// 지난 경기 표시가 남아 있으면(결론 없이 끝난 경기) 먼저 패배 대기 기록으로
        /// 바꿔 둔 뒤 새 표시로 덮는다. 예외를 밖으로 던지지 않는다.
        /// </summary>
        /// <param name="matchId">이번 경기 식별자.</param>
        public static void BeginMatch(string matchId)
        {
            try
            {
                if (string.IsNullOrEmpty(matchId)) return;
                RecoverStaleInProgress();
                _activeMatchId = matchId;
                PlayerPrefs.SetString(InProgressPrefsKey,
                    MatchRecordPolicy.EncodeInProgress(new InProgressMatch(matchId, OwnerIdForNewRecord())));
                // 강제 종료에도 표시가 남아야 하므로 즉시 저장한다.
                PlayerPrefs.Save();
                GameLog.Dev.Info("Cloud", nameof(MatchRecordService),
                    "진행 중 경기 표시를 적었다",
                    $"MatchId={matchId}");
            }
            catch (Exception e)
            {
                GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                    "진행 중 경기 표시 실패 — 경기 흐름은 계속한다",
                    $"MatchId={matchId}, Exception={e.GetType().Name}");
            }
        }

        /// <summary>
        /// [3-2] 남아 있는 진행 중 표시가 있으면 패배 기록으로 바꾸고 반영을 시도한다.
        /// 다음 접속(로그인 후 로비 진입) 때 부른다. 화면 표시는 하지 않는다.
        /// 지금 진행 중인 경기의 표시는 건드리지 않는다.
        /// </summary>
        public static void RecoverStaleInProgressInBackground()
        {
            try
            {
                RecoverStaleInProgress();
            }
            catch (Exception e)
            {
                GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                    "진행 중 표시 복구 실패 — 표시는 그대로 둔다",
                    $"Exception={e.GetType().Name}");
            }
            FlushPendingInBackground();
        }

        /// <summary>남은 진행 중 표시를 패배 대기 기록으로 바꾼다(표시는 지운다).</summary>
        private static void RecoverStaleInProgress()
        {
            string encoded = PlayerPrefs.GetString(InProgressPrefsKey, string.Empty);
            if (!MatchRecordPolicy.TryDecodeInProgress(encoded, out InProgressMatch marker)) return;
            if (!MatchRecordPolicy.TryConvertStaleInProgress(marker, _activeMatchId,
                    out PendingMatchRecord lossRecord))
                return;

            List<PendingMatchRecord> queue = LoadQueue();
            bool added = MatchRecordPolicy.TryEnqueue(queue, lossRecord);
            if (added) SaveQueue(queue);
            PlayerPrefs.DeleteKey(InProgressPrefsKey);
            PlayerPrefs.Save();
            GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                "결론 없이 끝난 경기 표시가 남아 있어 패배로 기록한다(화면 표시 없음)",
                $"MatchId={marker.MatchId}, Enqueued={added}");
        }

        /// <summary>이 경기의 진행 중 표시를 지운다(다른 경기 표시는 건드리지 않는다).</summary>
        private static void ClearInProgress(string matchId)
        {
            if (string.Equals(_activeMatchId, matchId, StringComparison.Ordinal))
                _activeMatchId = null;
            string encoded = PlayerPrefs.GetString(InProgressPrefsKey, string.Empty);
            if (!MatchRecordPolicy.TryDecodeInProgress(encoded, out InProgressMatch marker)) return;
            if (!string.Equals(marker.MatchId, matchId, StringComparison.Ordinal)) return;
            PlayerPrefs.DeleteKey(InProgressPrefsKey);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 대기열에 남은 기록을 Cloud Save 에 반영한다(다음 접속 때 재기록 포함).
        /// 로그인 상태가 아니면 아무것도 하지 않고 대기열을 그대로 둔다.
        /// 다른 계정의 기록은 건드리지 않는다. 실패한 기록부터 뒤는 남겨 두고 멈춘다
        /// (순서를 지켜 Cloud Save 의 마지막 기록 식별자 멱등이 깨지지 않게 한다).
        /// </summary>
        public static async Task FlushPendingAsync()
        {
            await FlushGate.WaitAsync();
            try
            {
                string ownerId = CurrentOwnerId();
                if (string.IsNullOrEmpty(ownerId)) return;

                List<PendingMatchRecord> queue = LoadQueue();
                bool changed = false;
                int index = 0;
                while (index < queue.Count)
                {
                    PendingMatchRecord record = queue[index];
                    if (!MatchRecordPolicy.CanRecordForOwner(record, ownerId))
                    {
                        index++;
                        continue;
                    }
                    // [2026-12-23 계정 섞임 방지] 앞 기록을 올리는 동안 로그인 계정이 바뀌었으면 멈춘다.
                    //   남은 기록은 대기열에 그대로 있어 그 계정으로 다시 로그인했을 때 올라간다.
                    if (!string.Equals(CurrentOwnerId(), ownerId, StringComparison.Ordinal)) break;
                    try
                    {
                        bool applied = await ProfileService.RecordMatchResultAsync(
                            record.MatchId, record.Outcome == MatchRecordOutcome.Win);
                        queue.RemoveAt(index);
                        changed = true;
                        // [2026-12-22 뮤즈 발견 4] 반영한 항목은 그 자리에서 바로 저장된 대기열에서도 뺀다.
                        //   예전에는 반복이 끝난 뒤 한 번만 저장해서, 2건 이상 반영한 뒤 저장 전에 앱이 꺼지면
                        //   다음 접속 때 모두 다시 세어졌다(서버의 중복 확인 값이 마지막 1건뿐이라서).
                        //   이제 꺼져도 "반영했는데 대기열에 남은 항목"은 많아야 1건이고, 그 1건은 서버의
                        //   마지막 기록 식별자와 같아 건너뛴다 → 두 번 세지 않는다.
                        //   Task: Assets/_Project/Docs/_Tasks/2026-12-22/00_19_muse-findings-fixes/Plan.md 4절.
                        int remaining = RemoveStoredRecord(record.MatchId);
                        GameLog.Dev.Info("Cloud", nameof(MatchRecordService),
                            applied ? "전적 기록 완료" : "이미 기록된 경기 — 중복 반영 없이 대기열에서 지운다",
                            $"MatchId={record.MatchId}, Outcome={record.Outcome}, Pending={queue.Count}");
                        // 진단 로그(임시 — 사용자 테스트 통과 뒤 삭제). Plan 「테스트 항목 ↔ 진단 로그」 T6.
                        GameLog.Dev.Info("Cloud", nameof(MatchRecordService), "[MUSE-1222] MatchRecordFlushSaved",
                            $"MatchId={record.MatchId}, Remaining={remaining}");
                    }
                    catch (Exception)
                    {
                        // 실패 원인은 PlayerProfileService 가 운영 로그로 남겼다.
                        // 여기서는 대기열에 남겨 다음 접속 때 다시 시도한다는 것만 남긴다.
                        GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                            "전적 기록 실패 — 대기열에 남겨 다음 접속 때 다시 시도한다",
                            $"MatchId={record.MatchId}, Outcome={record.Outcome}, Pending={queue.Count}");
                        break;
                    }
                }
                // [2026-12-22 이전] 반복이 끝난 뒤 한 번만 저장했다. 항목마다 RemoveStoredRecord 로 저장하므로
                //   비활성화한다. 이 줄이 남으면 반영 중에 새로 들어온 결과(RecordConclusion)를 옛 목록으로 덮어
                //   지워 버린다(Research 4절 추가 발견). 사용자 테스트 통과 뒤 지운다(WORKFLOW [4]).
                // if (changed) SaveQueue(queue);
                _ = changed;
            }
            catch (Exception e)
            {
                GameLog.Dev.Warn("Cloud", nameof(MatchRecordService),
                    "전적 대기열 반영 실패 — 대기열은 그대로 둔다",
                    $"Exception={e.GetType().Name}");
            }
            finally
            {
                FlushGate.Release();
            }
        }

        /// <summary>대기열 반영을 기다리지 않고 시작한다(결과 화면 흐름을 막지 않기 위함).</summary>
        public static void FlushPendingInBackground()
        {
            _ = FlushPendingAsync();
        }

        /// <summary>지금 로그인한 UGS 계정 식별자. 미초기화·미로그인이면 빈 문자열.</summary>
        private static string CurrentOwnerId()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) return string.Empty;
                var auth = AuthenticationService.Instance;
                if (auth == null || !auth.IsSignedIn) return string.Empty;
                return auth.PlayerId ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 새로 적는 기록의 주인. 지금 로그인한 계정을 쓰고, 경기 중 세션이 끊겨 알 수 없으면
        /// 이번 실행에서 로그인했던 계정(LoginSessionState.LoginPlayerId)을 쓴다.
        /// 둘 다 없으면 빈 문자열 — 그런 기록은 어느 계정에도 올라가지 않는다(MatchRecordPolicy.CanRecordForOwner).
        /// 🔴 올릴 때(FlushPendingAsync)는 이 값을 쓰지 않는다. 올리기는 실제로 로그인한 계정에만 한다.
        /// [2026-12-23 Play 게임즈 전용 로그인]
        /// </summary>
        private static string OwnerIdForNewRecord()
        {
            string current = CurrentOwnerId();
            return string.IsNullOrEmpty(current) ? LoginSessionState.LoginPlayerId : current;
        }

        /// <summary>
        /// [2026-12-22] 저장된 대기열을 다시 읽어 이 경기 항목만 빼고 바로 저장한다.
        /// 메모리에 들고 있던 목록이 아니라 "지금 저장된 목록"을 고치므로, 반영을 기다리는 사이
        /// 새로 들어온 결과가 있어도 지워지지 않는다(읽기와 저장 사이에 기다림이 없어 끼어들 틈이 없다).
        /// </summary>
        /// <param name="matchId">반영을 마친 경기 식별자.</param>
        /// <returns>저장 뒤 대기열에 남은 항목 수(로그용).</returns>
        private static int RemoveStoredRecord(string matchId)
        {
            List<PendingMatchRecord> stored = LoadQueue();
            int removed = stored.RemoveAll(r => string.Equals(r.MatchId, matchId, StringComparison.Ordinal));
            if (removed > 0) SaveQueue(stored);
            return stored.Count;
        }

        private static List<PendingMatchRecord> LoadQueue()
            => MatchRecordPolicy.DecodeQueue(PlayerPrefs.GetString(PendingPrefsKey, string.Empty));

        private static void SaveQueue(List<PendingMatchRecord> queue)
        {
            string encoded = MatchRecordPolicy.EncodeQueue(queue);
            if (encoded.Length == 0) PlayerPrefs.DeleteKey(PendingPrefsKey);
            else PlayerPrefs.SetString(PendingPrefsKey, encoded);
            // 강제 종료에도 대기열이 남아야 하므로 즉시 저장한다.
            PlayerPrefs.Save();
        }
    }
}
