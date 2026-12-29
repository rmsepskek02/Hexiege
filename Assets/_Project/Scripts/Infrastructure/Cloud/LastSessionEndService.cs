// ============================================================================
// LastSessionEndService.cs
// 프로필 「마지막 접속」 = 이번 실행보다 앞선 실행이 끝난 시각. 그 값을 적고, 서버에 올리고, 돌려준다.
// (2026-12-23 신설 — 서버 키 lastSessionEndAt 을 읽기만 하고 저장하는 코드가 없던 버그 수정)
//
// [흐름 — 초급자용 설명]
//   1. 로그인한 상태에서 앱이 화면에서 내려가거나 꺼지면 그 시각을 폰(PlayerPrefs)에 적는다.
//      그 순간에 서버로 보내지 않는 이유: 앱이 곧 멈추므로 통신이 끝난다는 보장이 없다.
//   2. 다음 실행에서 폰의 기록을 처음 쓰기 전에 읽어 「지난 실행의 기록」(s_previous)으로 따로 들고 있는다.
//      이번 실행 중에 앱을 내리면 폰의 기록은 새 시각으로 바뀌지만 s_previous 는 그대로다.
//      화면 표시와 서버 저장은 s_previous 만 쓰므로, 앱을 내렸다 올려도 표시가 바뀌지 않는다.
//   3. 로그인에 성공하면 기다리지 않고 뒤에서 서버에 올린다. 실패해도 폰의 기록이 남아 다음 로그인에 다시 올린다.
//   4. 프로필을 읽을 때(PlayerProfileService)는 서버 값과 s_previous 중 늦은 쪽을 쓴다.
//      그래서 서버 저장이 끝나기 전이나 실패한 뒤에 프로필을 열어도 맞는 시각이 나온다.
//
// [계정이 섞이지 않게]
//   시각마다 계정 표시를 함께 적고, 같은 계정으로 로그인했을 때만 쓴다.
//   PlayerId 원본은 폰에 저장하지 않으므로(LoginSessionState) 해시(GameLog.HashId)를 적는다.
//   에디터의 가상 플레이어(MPPM)는 PlayerPrefs 를 함께 쓸 수 있어 저장 키도 플레이어마다 나눈다.
//
// 모든 메서드는 Unity 메인 스레드에서 부른다. Infrastructure 레이어.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>「마지막 접속」 시각의 기기 기록과 서버 저장을 맡는 정적 서비스.</summary>
    public static class LastSessionEndService
    {
        /// <summary>기기 기록을 담는 PlayerPrefs 키(값 형식은 LastSessionEndPolicy.Encode).</summary>
        private const string PrefsKeyBase = "Hexiege.Profile.LastSessionEnd.v1";

        private static readonly PlayerProfileService ProfileService = new PlayerProfileService();

        // 지난 실행까지의 기기 기록(계정 표시 → 시각). 이번 실행에서 처음 쓰기 전에 한 번 읽는다. null = 아직 안 읽음.
        private static Dictionary<string, DateTime> s_previous;

        // 서버 저장과 계정 데이터 삭제가 겹치지 않게 하나씩만 돌린다.
        private static SemaphoreSlim s_gate = new SemaphoreSlim(1, 1);

        // 계정 데이터 삭제를 시작한 계정 — 이번 실행에서는 서버에 올리지 않는다.
        private static readonly HashSet<string> s_uploadBlocked = new HashSet<string>(StringComparer.Ordinal);

        // 서버 데이터를 다 지운 계정 — 이번 실행에서는 기기에도 다시 적지 않는다.
        private static readonly HashSet<string> s_forgotten = new HashSet<string>(StringComparer.Ordinal);

        // ====================================================================
        // 로그인 성공 → 서버에 올리기
        // ====================================================================

        /// <summary>
        /// 로그인에 성공할 때마다 PlayGamesLoginUseCase 가 부른다(자동 로그인 · 다시 시도 · 로비에서 늦게 된 로그인 모두).
        /// 바로 돌아온다. 서버 저장은 뒤에서 진행되고, 실패해도 로그인과 화면 이동에 영향이 없다.
        /// </summary>
        public static void OnLoggedIn()
        {
            EnsurePreviousLoaded();
            LastSessionEndRecorder.EnsureCreated();
            _ = UploadPreviousAsync(LoginSessionState.LoginPlayerId);
        }

        /// <summary>지난 실행의 종료 시각을 서버에 올린다. 예외를 밖으로 던지지 않는다.</summary>
        /// <param name="playerId">방금 로그인한 계정.</param>
        private static async Task UploadPreviousAsync(string playerId)
        {
            SemaphoreSlim gate = s_gate;
            await gate.WaitAsync();
            string result;
            string endText = "(none)";
            try
            {
                string ownerKey = OwnerKey(playerId);
                if (ownerKey == null || !s_previous.TryGetValue(ownerKey, out DateTime endUtc))
                {
                    result = "NoRecord";
                }
                else
                {
                    endText = LastSessionEndPolicy.Format(endUtc);
                    if (s_uploadBlocked.Contains(ownerKey))
                    {
                        result = "AccountDeleting";
                    }
                    else if (LastSessionEndPolicy.IsInFuture(endUtc, DateTime.UtcNow))
                    {
                        // 시계가 잘못 맞춰진 동안 적힌 값이다. 남겨 두면 이보다 늦은 시각이 올 때까지
                        // 새 기록이 막히므로 지운다.
                        RemoveRecord(ownerKey);
                        result = "FutureTime";
                    }
                    else
                    {
                        result = (await ProfileService.SaveLastSessionEndAsync(playerId, endUtc)).ToString();
                    }
                }
            }
            catch (Exception)
            {
                // 원인은 PlayerProfileService 가 운영 로그로 남겼다. 기기 기록은 그대로라 다음 로그인에 다시 올린다.
                result = "Failed";
            }
            finally
            {
                gate.Release();
            }
            PlayGamesLoginUseCase.LogDiag("LastEndUpload",
                $"Result={result}, PlayerId={GameLog.HashId(playerId)}, EndUtc={endText}", nameof(LastSessionEndService));
        }

        // ====================================================================
        // 프로필 읽기
        // ====================================================================

        /// <summary>서버에서 읽은 값과 이 기기의 지난 실행 기록 중 늦은 쪽을 돌려준다.</summary>
        /// <param name="playerId">프로필을 읽은 계정. 비어 있으면 서버 값을 그대로 돌려준다.</param>
        /// <param name="serverValue">서버에서 읽은 lastSessionEndAt. 없으면 빈 문자열.</param>
        public static string LatestFor(string playerId, string serverValue)
        {
            EnsurePreviousLoaded();
            string ownerKey = OwnerKey(playerId);
            if (ownerKey == null || !s_previous.TryGetValue(ownerKey, out DateTime endUtc)) return serverValue;
            if (LastSessionEndPolicy.IsInFuture(endUtc, DateTime.UtcNow)) return serverValue;
            return LastSessionEndPolicy.TryParse(serverValue, out DateTime serverUtc) && serverUtc >= endUtc
                ? serverValue
                : LastSessionEndPolicy.Format(endUtc);
        }

        // ====================================================================
        // 기기에 적기 — LastSessionEndRecorder 가 부른다
        // ====================================================================

        /// <summary>지금을 이번 실행의 끝으로 적는다. 로그인 전이거나 계정을 삭제한 뒤면 적지 않는다.</summary>
        /// <param name="reason">Pause(화면에서 내려감) 또는 Quit(종료). 로그용.</param>
        public static void RecordEnd(string reason)
        {
            try
            {
                // 로그인이 끝까지 성공한 계정만 값이 있고, 로그인 다시 시도 · 계정 삭제 때 비워진다.
                string playerId = LoginSessionState.LoginPlayerId;
                string ownerKey = OwnerKey(playerId);
                if (ownerKey == null || s_forgotten.Contains(ownerKey)) return;

                EnsurePreviousLoaded(); // 덮어쓰기 전에 지난 실행의 기록을 먼저 챙긴다
                Dictionary<string, DateTime> records = LoadRecords();
                DateTime now = DateTime.UtcNow;
                bool recorded = LastSessionEndPolicy.TryRecord(records, ownerKey, now);
                if (recorded) SaveRecords(records);
                PlayGamesLoginUseCase.LogDiag("LastEndRecorded",
                    $"Reason={reason}, Recorded={recorded}, PlayerId={GameLog.HashId(playerId)}, " +
                    $"EndUtc={LastSessionEndPolicy.Format(now)}", nameof(LastSessionEndService));
            }
            catch (Exception e)
            {
                // 앱이 내려가는 길이다. 적지 못해도 게임에는 영향이 없다(지난 기록이 그대로 남는다).
                GameLog.Dev.Warn("Cloud", nameof(LastSessionEndService), "마지막 접속 시각을 기기에 적지 못했다",
                                 $"Reason={reason}, Exception={e.GetType().Name}");
            }
        }

        // ====================================================================
        // 계정 삭제
        // ====================================================================

        /// <summary>
        /// 이 계정의 서버 데이터 삭제를 「마지막 접속」 저장과 겹치지 않게 실행한다.
        /// 겹치면 방금 지운 데이터를 뒤늦은 저장이 되살릴 수 있기 때문이다.
        /// 삭제가 성공하면 기기 기록도 지운다. 실패하면 예외를 그대로 던지고 기기 기록은 남긴다.
        /// </summary>
        /// <param name="playerId">삭제하는 계정.</param>
        /// <param name="deleteServerData">실제 삭제.</param>
        public static async Task DeleteAccountDataAsync(string playerId, Func<Task> deleteServerData)
        {
            string ownerKey = OwnerKey(playerId);
            if (ownerKey != null) s_uploadBlocked.Add(ownerKey);

            SemaphoreSlim gate = s_gate;
            await gate.WaitAsync(); // 진행 중인 저장이 있으면 끝날 때까지 기다린다
            try
            {
                await deleteServerData();
                if (ownerKey == null) return;
                s_forgotten.Add(ownerKey);
                RemoveRecord(ownerKey);
            }
            finally
            {
                gate.Release();
            }
        }

        // ====================================================================
        // 보조
        // ====================================================================

        /// <summary>기기에 적는 계정 표시. 계정이 없거나 해시를 만들지 못했으면 null(그 기록은 쓰지 않는다).</summary>
        private static string OwnerKey(string playerId)
        {
            string hash = GameLog.HashId(playerId);
            return hash.StartsWith("(", StringComparison.Ordinal) ? null : hash; // "(none)" · "(hash-failed)"
        }

        private static string PrefsKey()
        {
            string virtualPlayer = MppmPlayerProfile.VirtualPlayerName; // 폰 빌드와 메인 에디터는 null
            return virtualPlayer == null ? PrefsKeyBase : PrefsKeyBase + "." + virtualPlayer;
        }

        private static void EnsurePreviousLoaded()
        {
            if (s_previous == null) s_previous = LoadRecords();
        }

        private static Dictionary<string, DateTime> LoadRecords()
            => LastSessionEndPolicy.Decode(PlayerPrefs.GetString(PrefsKey(), string.Empty));

        private static void SaveRecords(Dictionary<string, DateTime> records)
        {
            if (records.Count == 0) PlayerPrefs.DeleteKey(PrefsKey());
            else PlayerPrefs.SetString(PrefsKey(), LastSessionEndPolicy.Encode(records));
            PlayerPrefs.Save(); // 이 뒤에 앱이 강제로 꺼져도 남도록 바로 저장한다
        }

        /// <summary>이 계정의 기록을 메모리와 기기에서 모두 지운다.</summary>
        private static void RemoveRecord(string ownerKey)
        {
            EnsurePreviousLoaded();
            s_previous.Remove(ownerKey);
            Dictionary<string, DateTime> records = LoadRecords();
            if (records.Remove(ownerKey)) SaveRecords(records);
        }

        /// <summary>에디터의 「도메인 리로드 끄기」에서도 재생할 때마다 새 실행으로 시작하게 한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_previous = null;
            s_gate = new SemaphoreSlim(1, 1);
            s_uploadBlocked.Clear();
            s_forgotten.Clear();
        }
    }
}
