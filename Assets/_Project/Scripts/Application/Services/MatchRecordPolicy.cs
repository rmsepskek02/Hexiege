// ============================================================================
// MatchRecordPolicy.cs
// 전적 기록(승/패)의 순수 규칙. (2026-12-17 판정 3단계 3-1 신설)
//
// [초급자용 설명 — 왜 순수 로직으로 따로 두는가]
//   「이 결과가 내 전적에 승으로 들어가나, 패로 들어가나, 아예 안 들어가나」와
//   「기록이 실패해 로컬에 남겨 둔 대기열을 어떻게 읽고 쓰나」는 Unity 화면이나
//   Cloud Save 없이 값만으로 정해진다. 그래서 이 파일은 UnityEngine 을 참조하지
//   않는다. 실제 저장(PlayerPrefs 대기열, Cloud Save 쓰기)은 Infrastructure 의
//   MatchRecordService / PlayerProfileService 가 맡는다.
//
// [기록 범위 — 멀티플레이 전용]
//   전적(totalGames/wins/losses)은 멀티플레이 매치 수다
//   (PlayerProfileData.TotalGames 주석 「멀티플레이 매치 총 횟수」).
//   싱글플레이(AI 대전) 결과는 기록하지 않는다. 기록을 시작하는 자리
//   (NetworkGameEndController 스폰)가 멀티플레이에서만 생기므로 싱글은
//   이 정책까지 오지 않는다.
//
// [멱등 — 같은 경기 두 번 기록 금지]
//   경기마다 식별자(matchId)를 만들고, 대기열과 Cloud Save 양쪽에서
//   같은 식별자는 한 번만 센다. 이미 대기열에 있는 경기의 결과가 다시
//   들어오면 먼저 적힌 결과를 바꾸지 않는다(판정 불변).
//
// Application 레이어 — 순수 C#, Unity 의존 없음.
// ============================================================================

using System;
using System.Collections.Generic;
using Hexiege.Domain;

namespace Hexiege.Application
{
    /// <summary>
    /// 확정된 경기 결과가 내 전적에 어떻게 들어가는가.
    /// 승/패만 wins/losses 를 건드리고, 무승부·무효는 건드리지 않는다(결정 4·8번).
    /// </summary>
    public enum MatchRecordOutcome
    {
        /// <summary>내 승리 — wins +1.</summary>
        Win = 0,

        /// <summary>내 패배 — losses +1.</summary>
        Loss = 1,

        /// <summary>무승부(12분 전부 동률) — 전적 미반영.</summary>
        Draw = 2,

        /// <summary>무효(증거 부족 등) — 전적 미반영.</summary>
        Invalid = 3
    }

    /// <summary>
    /// Cloud Save 기록이 아직 끝나지 않아 로컬에 남겨 둔 경기 결과 1건.
    /// 기록에 성공하면 대기열에서 지우고, 실패하면 다음 접속 때 다시 시도한다.
    /// </summary>
    public readonly struct PendingMatchRecord
    {
        /// <summary>경기 식별자(멱등 키). 같은 값은 한 번만 기록한다.</summary>
        public readonly string MatchId;

        /// <summary>기록할 결과. 대기열에는 Win/Loss 만 들어간다.</summary>
        public readonly MatchRecordOutcome Outcome;

        /// <summary>
        /// 경기 당시 로그인 계정 식별자(UGS PlayerId). 다른 계정으로 로그인한
        /// 상태에서는 그 계정 전적에 넣지 않고 대기열에 남겨 둔다.
        /// 비어 있으면 경기 당시 계정을 확인하지 못한 경우다.
        /// </summary>
        public readonly string OwnerId;

        public PendingMatchRecord(string matchId, MatchRecordOutcome outcome, string ownerId)
        {
            MatchId = matchId;
            Outcome = outcome;
            OwnerId = ownerId ?? string.Empty;
        }
    }

    /// <summary>
    /// [2026-12-17 판정 3단계 3-2] 진행 중 경기 표시 1건.
    /// 경기 시작 때 로컬에 적어 두고, 정상 확정·기록 때 지운다.
    /// 다음 실행 때 남아 있으면 강제 종료 등으로 결론 없이 끝난 경기다.
    /// </summary>
    public readonly struct InProgressMatch
    {
        /// <summary>경기 식별자(전적 멱등 키와 같은 값).</summary>
        public readonly string MatchId;

        /// <summary>경기 당시 로그인 계정 식별자(UGS PlayerId). 비어 있을 수 있다.</summary>
        public readonly string OwnerId;

        public InProgressMatch(string matchId, string ownerId)
        {
            MatchId = matchId;
            OwnerId = ownerId ?? string.Empty;
        }
    }

    /// <summary>전적 기록 규칙과 대기열 직렬화(순수 함수 모음).</summary>
    public static class MatchRecordPolicy
    {
        /// <summary>
        /// 확정 결과(승자 팀·종료 사유)를 내 전적 결과로 바꾼다.
        /// 무승부 사유이거나 승자가 Neutral 이면 Draw 다 — Neutral 을
        /// 「내 팀이 아니므로 패배」로 세지 않기 위한 가드다.
        /// </summary>
        /// <param name="winner">확정된 승자 팀(무승부면 Neutral).</param>
        /// <param name="localTeam">내 팀(배정 정보 기준).</param>
        /// <param name="cause">종료 사유.</param>
        public static MatchRecordOutcome DecideOutcome(TeamId winner, TeamId localTeam, MatchEndCause cause)
        {
            if (cause == MatchEndCause.Invalid)
                return MatchRecordOutcome.Invalid;
            if (cause == MatchEndCause.Draw || winner == TeamId.Neutral)
                return MatchRecordOutcome.Draw;
            return winner == localTeam ? MatchRecordOutcome.Win : MatchRecordOutcome.Loss;
        }

        /// <summary>
        /// [3-3] 「상대 이탈 → 내 승리」로 확정할 증거가 충분한가(결정 4번).
        /// 요건은 셋이다.
        ///   ① 상대 신호를 한 번이라도 받았다(마지막 신호 시각이 있다).
        ///      첫 신호 전에 끊김 통보만 온 경기는 상대가 실제로 있었는지
        ///      이 기기 증거만으로 확정할 수 없어 무효로 본다.
        ///   ② 판정 시점 도달 확인이 끝났고, 끝난 확인이 1회 이상이다.
        ///   ③ 실패한 확인·앱 정지 기록 같은 자기 쪽 문제 기록이 없다.
        ///      (있으면 승리 확정이 아니라 내 이탈 판정으로 간다.)
        /// 하나라도 모자라면 승리로 확정하지 않고 무효 처리한다(전적 미반영).
        /// </summary>
        /// <param name="hasFirstSignal">상대 신호를 한 번이라도 받았는가.</param>
        /// <param name="completedProbes">이번 끊김 구간에서 끝난 도달 확인 수.</param>
        /// <param name="failedProbes">이번 끊김 구간에서 실패한 도달 확인 수.</param>
        /// <param name="judgeProbeCompleted">판정 시점 도달 확인이 끝났는가.</param>
        /// <param name="selfCauseRecorded">자기 쪽 문제 기록(확인 실패·앱 정지)이 있는가.</param>
        public static bool HasOpponentLeftEvidence(bool hasFirstSignal, int completedProbes,
            int failedProbes, bool judgeProbeCompleted, bool selfCauseRecorded)
        {
            if (!hasFirstSignal) return false;
            if (!judgeProbeCompleted || completedProbes < 1) return false;
            if (failedProbes > 0 || selfCauseRecorded) return false;
            return true;
        }

        /// <summary>이 결과를 wins/losses 에 반영해야 하는가(승/패만 true).</summary>
        public static bool ShouldRecord(MatchRecordOutcome outcome)
            => outcome == MatchRecordOutcome.Win || outcome == MatchRecordOutcome.Loss;

        /// <summary>
        /// 현재 전적에 결과 1건을 반영한 새 값을 계산한다.
        /// 음수로 깨진 저장값은 0으로 보고, totalGames 도 함께 1 올린다
        /// (승률 계산이 totalGames 를 분모로 쓰기 때문이다).
        /// Draw/Invalid 는 값을 바꾸지 않는다.
        /// </summary>
        public static void ApplyOutcome(int wins, int losses, int totalGames, MatchRecordOutcome outcome,
            out int newWins, out int newLosses, out int newTotalGames)
        {
            newWins = Math.Max(0, wins);
            newLosses = Math.Max(0, losses);
            newTotalGames = Math.Max(0, totalGames);
            if (!ShouldRecord(outcome)) return;
            if (outcome == MatchRecordOutcome.Win) newWins++;
            else newLosses++;
            newTotalGames++;
        }

        /// <summary>
        /// 대기열에 결과 1건을 넣는다. 같은 경기 식별자가 이미 있으면
        /// 먼저 적힌 결과를 바꾸지 않고 false 를 돌려준다(멱등·판정 불변).
        /// 기록 대상이 아닌 결과(Draw/Invalid)와 빈 식별자는 넣지 않는다.
        /// </summary>
        /// <returns>새로 넣었으면 true.</returns>
        public static bool TryEnqueue(List<PendingMatchRecord> queue, PendingMatchRecord record)
        {
            if (queue == null) return false;
            if (string.IsNullOrEmpty(record.MatchId)) return false;
            if (!ShouldRecord(record.Outcome)) return false;
            for (int i = 0; i < queue.Count; i++)
            {
                if (string.Equals(queue[i].MatchId, record.MatchId, StringComparison.Ordinal))
                    return false;
            }
            queue.Add(record);
            return true;
        }

        /// <summary>
        /// 대기열을 로컬 저장용 문자열로 만든다(한 줄에 1건, "경기식별자|W 또는 L|계정식별자").
        /// 식별자에 줄바꿈·구분자가 들어갈 수 없는 값만 쓴다(경기 식별자는 GUID, 계정 식별자는 UGS 발급값).
        /// </summary>
        public static string EncodeQueue(IReadOnlyList<PendingMatchRecord> queue)
        {
            if (queue == null || queue.Count == 0) return string.Empty;
            var lines = new List<string>(queue.Count);
            for (int i = 0; i < queue.Count; i++)
            {
                PendingMatchRecord r = queue[i];
                if (string.IsNullOrEmpty(r.MatchId) || !ShouldRecord(r.Outcome)) continue;
                lines.Add(r.MatchId + "|" + (r.Outcome == MatchRecordOutcome.Win ? "W" : "L")
                          + "|" + (r.OwnerId ?? string.Empty));
            }
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 로컬 저장 문자열을 대기열로 되돌린다. 깨진 줄은 건너뛰고,
        /// 같은 경기 식별자가 겹치면 먼저 나온 것만 남긴다(멱등).
        /// </summary>
        public static List<PendingMatchRecord> DecodeQueue(string encoded)
        {
            var queue = new List<PendingMatchRecord>();
            if (string.IsNullOrEmpty(encoded)) return queue;
            string[] lines = encoded.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split('|');
                if (parts.Length < 2 || parts[0].Length == 0) continue;
                MatchRecordOutcome outcome;
                if (parts[1] == "W") outcome = MatchRecordOutcome.Win;
                else if (parts[1] == "L") outcome = MatchRecordOutcome.Loss;
                else continue;
                string owner = parts.Length >= 3 ? parts[2] : string.Empty;
                TryEnqueue(queue, new PendingMatchRecord(parts[0], outcome, owner));
            }
            return queue;
        }

        /// <summary>진행 중 경기 표시를 로컬 저장용 문자열로 만든다("경기식별자|계정식별자").</summary>
        public static string EncodeInProgress(InProgressMatch marker)
        {
            if (string.IsNullOrEmpty(marker.MatchId)) return string.Empty;
            return marker.MatchId + "|" + (marker.OwnerId ?? string.Empty);
        }

        /// <summary>로컬 저장 문자열에서 진행 중 경기 표시를 읽는다. 없거나 깨졌으면 false.</summary>
        public static bool TryDecodeInProgress(string encoded, out InProgressMatch marker)
        {
            marker = default;
            if (string.IsNullOrEmpty(encoded)) return false;
            string[] parts = encoded.Trim().Split('|');
            if (parts.Length < 1 || parts[0].Length == 0) return false;
            marker = new InProgressMatch(parts[0], parts.Length >= 2 ? parts[1] : string.Empty);
            return true;
        }

        /// <summary>
        /// 남아 있는 진행 중 표시를 패배 기록으로 바꿔야 하는가.
        /// 지금 진행 중인 경기(activeMatchId)의 표시는 건드리지 않는다.
        /// 그 밖의 표시는 결론 없이 끝난 경기(강제 종료 등)이므로 패배로 기록한다.
        /// 화면 표시는 하지 않는다(결정 5번 — 전적만 수정).
        /// </summary>
        /// <param name="marker">로컬에 남아 있는 진행 중 표시.</param>
        /// <param name="activeMatchId">이번 실행에서 진행 중인 경기 식별자(없으면 빈 값).</param>
        /// <param name="lossRecord">바꿔야 하면 패배 대기 기록.</param>
        /// <returns>패배로 기록해야 하면 true.</returns>
        public static bool TryConvertStaleInProgress(InProgressMatch marker, string activeMatchId,
            out PendingMatchRecord lossRecord)
        {
            lossRecord = default;
            if (string.IsNullOrEmpty(marker.MatchId)) return false;
            if (string.Equals(marker.MatchId, activeMatchId, StringComparison.Ordinal)) return false;
            lossRecord = new PendingMatchRecord(marker.MatchId, MatchRecordOutcome.Loss, marker.OwnerId);
            return true;
        }

        /// <summary>
        /// 이 대기 기록을 지금 로그인한 계정의 전적에 넣어도 되는가.
        /// 경기 당시 계정과 지금 계정이 다르면 넣지 않는다(남의 전적 오염 방지).
        /// [2026-12-23 Play 게임즈 전용 로그인] 경기 당시 계정을 모르면(빈 값) 어느 계정에도 넣지 않는다 —
        /// 누구의 기록인지 모르는 전적이 지금 계정에 섞이는 것을 막는다.
        /// (종전에는 빈 값이면 지금 계정에 넣었다.)
        /// </summary>
        public static bool CanRecordForOwner(PendingMatchRecord record, string currentOwnerId)
        {
            if (string.IsNullOrEmpty(currentOwnerId)) return false;
            // [이전] if (string.IsNullOrEmpty(record.OwnerId)) return true;
            if (string.IsNullOrEmpty(record.OwnerId)) return false;
            return string.Equals(record.OwnerId, currentOwnerId, StringComparison.Ordinal);
        }
    }
}
