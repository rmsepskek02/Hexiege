// ============================================================================
// PlayerProfileService.cs
// UGS Cloud Save 를 통해 플레이어 프로필(닉네임/전적)을 읽고 쓰는 서비스.
//
// 역할:
//   - Cloud Save Player Data 에서 닉네임/코드/전적 필드를 로드한다.
//   - 닉네임/코드를 Cloud Save 에 저장한다.
//   - IPlayerProfileService(Application) 인터페이스를 구현한다(의존성 역전).
//
// 접근 방식(패키지: com.unity.services.cloudsave 3.4.1):
//   CloudSaveService.Instance.Data.Player.<API>
//   - LoadAsync(ISet<string> keys)  → Dictionary<string, Item>
//   - SaveAsync(IDictionary<string, object> data)
//
// 주의:
//   - UGS SDK 의 정확한 API 시그니처(반환 타입, Item 값 접근 방식 등)는 실기 검증이
//     필요하다. SDK 접근부는 아래 Load/Save 헬퍼 메서드로 감쌌으며,
//     불확실한 지점에 // TODO: UGS SDK API 시그니처 실기 검증 필요 주석을 남겼다.
//   - MonoBehaviour 가 아닌 일반 C# 클래스다(Cloud Save 는 네트워크 리소스 접근만 수행).
//
// Infrastructure 레이어 — 외부 서비스(UGS) 연동 담당.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using UnityEngine;
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>「마지막 접속」 서버 저장 결과(로그에 그대로 적힌다).</summary>
    public enum LastSessionEndSaveResult
    {
        /// <summary>서버에 저장했다.</summary>
        Saved,

        /// <summary>서버에 같거나 더 늦은 시각이 이미 있어 그대로 뒀다.</summary>
        ServerNotOlder,

        /// <summary>기다리는 사이 로그인한 계정이 바뀌었거나 로그인이 풀려 저장하지 않았다.</summary>
        AccountChanged
    }

    /// <summary>
    /// UGS Cloud Save 기반 플레이어 프로필 저장소.
    /// IPlayerProfileService(Application) 구현체.
    /// </summary>
    public class PlayerProfileService : IPlayerProfileService
    {
        // ====================================================================
        // Cloud Save 키 상수
        // ====================================================================
        //
        // 주의(문서 불일치): AuthSystemRules.md 닉네임 규칙 6 은 코드 필드명을 "code" 로
        //   기술하지만, 본 작업의 Plan.md 스키마는 "nicknameCode" 로 명시한다. 여기서는
        //   Plan.md 를 따른다. 실제 UGS Dashboard 스키마와 반드시 일치시켜야 하므로,
        //   Dashboard 확정 시 이 상수값을 최종 확인할 것.
        //   // TODO: UGS Dashboard Cloud Save 키 스키마와 값 일치 여부 실기 검증 필요

        private const string KeyNickname = "nickname";
        private const string KeyNicknameCode = "nicknameCode";
        private const string KeyTotalGames = "totalGames";
        private const string KeyWins = "wins";
        private const string KeyLosses = "losses";
        private const string KeyLastSessionEndAt = "lastSessionEndAt";
        private const string KeyHasUsedFreeNicknameChange = "hasUsedFreeNicknameChange";

        /// <summary>
        /// [2026-12-17 판정 3단계 3-1] 마지막으로 전적에 반영한 경기 식별자.
        /// 같은 경기를 다시 기록하려 하면 이 값과 비교해 중복 반영을 막는다(멱등).
        /// wins/losses/totalGames 와 같은 SaveAsync 로 함께 저장하므로,
        /// 저장은 됐는데 응답을 못 받아 재시도하는 경우에도 두 번 세지 않는다.
        /// </summary>
        private const string KeyLastRecordedMatchId = "lastRecordedMatchId";

        // 지금 로그인한 계정을 확인하는 창구. 상태를 갖지 않고 부를 때마다 SDK 값을 읽는다.
        private static readonly UgsAuthenticationService Ugs = new UgsAuthenticationService();

        // ====================================================================
        // 공개 API (IPlayerProfileService 구현)
        // ====================================================================

        /// <summary>
        /// 현재 로그인된 플레이어의 프로필을 Cloud Save 에서 로드한다.
        /// 실패하거나 데이터가 없으면 필드가 비어 있는 PlayerProfileData 를 반환한다.
        /// </summary>
        public Task<PlayerProfileData> LoadProfileAsync() => LoadProfileAsync(false);

        /// <summary>초기 닉네임 생성 전에는 true를 사용하여 조회 오류로 기존 닉네임을 덮지 않는다.</summary>
        public async Task<PlayerProfileData> LoadProfileAsync(bool throwOnFailure)
        {
            var profile = new PlayerProfileData();

            try
            {
                // 응답을 기다리는 사이 계정이 바뀔 수 있어, 누구의 프로필을 읽는지 미리 적어 둔다.
                string playerId = CurrentPlayerId();

                // 필요한 키만 지정해서 로드(전체 로드보다 트래픽 절약).
                var keys = new HashSet<string>
                {
                    KeyNickname, KeyNicknameCode, KeyTotalGames,
                    KeyWins, KeyLosses, KeyLastSessionEndAt, KeyHasUsedFreeNicknameChange
                };

                // TODO: UGS SDK API 시그니처 실기 검증 필요
                //   3.4.1 기준: Data.Player.LoadAsync(ISet<string>) → Dictionary<string, Item>
                Dictionary<string, Unity.Services.CloudSave.Models.Item> data =
                    await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

                if (throwOnFailure)
                {
                    // 기존 GetString은 변환 실패도 빈 값으로 돌려준다. 생성 전 조회에서는
                    // 키가 없는 경우만 미설정이며, 응답/값이 손상되면 저장하지 않고 실패를 전달한다.
                    if (data == null) throw new InvalidOperationException("프로필 조회 응답 없음");
                    profile.Nickname = data.TryGetValue(KeyNickname, out var nicknameItem)
                        ? nicknameItem?.Value?.GetAsString() ?? throw new InvalidOperationException("닉네임 값 확인 불가")
                        : string.Empty;
                }
                else profile.Nickname = GetString(data, KeyNickname, string.Empty);
                profile.NicknameCode = GetString(data, KeyNicknameCode, string.Empty);
                profile.TotalGames = GetInt(data, KeyTotalGames, 0);
                profile.Wins = GetInt(data, KeyWins, 0);
                profile.Losses = GetInt(data, KeyLosses, 0);
                // 이 기기의 지난 실행 기록이 아직 서버에 올라가지 않았을 수 있어 둘 중 늦은 쪽을 쓴다.
                profile.LastSessionEndAt = LastSessionEndService.LatestFor(
                    playerId, GetString(data, KeyLastSessionEndAt, string.Empty));
                profile.HasUsedFreeNicknameChange = GetBool(data, KeyHasUsedFreeNicknameChange, false);
            }
            catch (Exception e)
            {
                // 기본 조회는 기존 빈 프로필 fallback을 유지하고, 엄격 조회만 같은 오류를 재전달한다.
                //
                // [운영] 축 A: 빈 프로필로 폴백해 화면은 계속 뜬다 → 복구됨 → Warn.
                //   축 B: ① UGS 회선·계정 상태에 좌우돼 개발 기기에서 재현되지 않는다.
                //         ② 호출부는 빈 PlayerProfileData 만 받아 "왜 비었는지"를 알 수 없고,
                //            화면에도 아무 안내가 뜨지 않는다 → 이 로그가 유일한 기록이다.
                //   예외 객체를 그대로 넘기는 이유: 예외 "타입"이 텔레메트리의 핵심 축이라
                //   "데이터 없음(최초 로그인)"과 "네트워크 오류"를 집계에서 구분할 수 있다(1.9).
                GameLog.Ops.Warn(LogEvent.CloudSaveOperationFailed, "Cloud", nameof(PlayerProfileService),
                                 throwOnFailure ? "프로필 로드 실패 — 호출자에게 전달한다" : "프로필 로드 실패 — 빈 프로필을 반환한다", e,
                                 "Operation=LoadProfile");
                if (throwOnFailure) throw;
            }

            return profile;
        }

        /// <summary>
        /// 닉네임과 코드를 Cloud Save 에 저장한다.
        /// </summary>
        public async Task SaveNicknameAsync(string nickname, string code)
        {
            try
            {
                var data = new Dictionary<string, object>
                {
                    { KeyNickname, nickname },
                    { KeyNicknameCode, code }
                };

                // TODO: UGS SDK API 시그니처 실기 검증 필요
                //   3.4.1 기준: Data.Player.SaveAsync(IDictionary<string, object>)
                //   최종 닉네임 확정/코드 중복 방지는 서버(Cloud Code)에서 수행하는 것이 원칙이나,
                //   현재는 클라이언트 Cloud Save 직접 저장으로 구현한다.
                await CloudSaveService.Instance.Data.Player.SaveAsync(data);
                // [개발] 성공 통보 → Info + 개발.
                //   ⚠️ 닉네임은 그대로 남긴다 — LogRules.md 1.6 이 규정한 세 항목
                //      (이메일 / UID·PlayerId / 토큰) 어디에도 해당하지 않고,
                //      유저가 게임 안에서 스스로 공개하는 이름이기 때문이다(사용자 결정, 2026-08-18).
                GameLog.Dev.Info("Cloud", nameof(PlayerProfileService), "닉네임 저장 완료",
                                 $"Nickname={nickname}#{code}");
            }
            catch (Exception e)
            {
                // [운영] ⚠️ 잠정 판정 — Warn + 운영.
                //   축 A: 저장은 실패했지만 예외를 다시 던져 화면이 "다시 시도하세요"를 띄우고,
                //         사용자는 같은 화면에서 곧바로 재시도할 수 있다 → 복구 경로 있음 → Warn.
                //         (원본은 LogError 였지만 축 A 의 기준은 "복구되었나?" 하나뿐이다 — 1.2)
                //   축 B: "Cloud Save 저장이 실패했다"는 맥락과 예외 타입을 아는 계층은 여기뿐이다.
                //         상위(NicknameSetupView)는 같은 예외를 받지만 무엇이 실패했는지 모른다.
                //
                //   ⚠️ 범위 밖 후속 항목: Presentation/UI/Views/Login/NicknameSetupView.cs 도
                //      같은 사건을 옛 방식(콘솔 전용)으로 남긴다. 그 파일은 배치 3 대상이며,
                //      이관 시 개발(GameLog.Dev)로 내려야 집계가 두 배로 부풀지 않는다(1.14 금지 9).
                GameLog.Ops.Warn(LogEvent.CloudSaveOperationFailed, "Cloud", nameof(PlayerProfileService),
                                 "닉네임 저장 실패 — 예외를 그대로 다시 던져 화면이 재시도를 안내한다", e,
                                 "Operation=SaveNickname");
                throw; // 상위(UseCase/View)가 실패를 인지하고 안내하도록 재던진다.
            }
        }

        /// <summary>
        /// 닉네임/코드와 함께 "무료 닉네임 변경 사용 여부"를 Cloud Save 에 저장한다.
        ///   - 닉네임 변경(무료 1회) 흐름에서 호출된다.
        ///   - KeyHasUsedFreeNicknameChange 는 그동안 읽기(LoadProfileAsync)만 되고
        ///     저장 경로가 없던 키였다(Research 2-3). 이 오버로드에서 처음으로 함께 저장한다.
        /// </summary>
        public async Task SaveNicknameAsync(string nickname, string code, bool hasUsedFreeNicknameChange)
        {
            try
            {
                var data = new Dictionary<string, object>
                {
                    { KeyNickname, nickname },
                    { KeyNicknameCode, code },
                    { KeyHasUsedFreeNicknameChange, hasUsedFreeNicknameChange }
                };

                // TODO: UGS SDK API 시그니처 실기 검증 필요
                //   3.4.1 기준: Data.Player.SaveAsync(IDictionary<string, object>)
                await CloudSaveService.Instance.Data.Player.SaveAsync(data);
                // [개발] 위 오버로드와 같은 사건이므로 판정도 같다(Info + 개발). 닉네임은 그대로 남긴다.
                GameLog.Dev.Info("Cloud", nameof(PlayerProfileService), "닉네임 저장 완료",
                                 $"Nickname={nickname}#{code}, HasUsedFreeNicknameChange={hasUsedFreeNicknameChange}");
            }
            catch (Exception e)
            {
                // [운영] 위 오버로드와 완전히 같은 사건 — 같은 키·같은 축 값·같은 Operation 값을 쓴다.
                //   같은 사건에 다른 값을 주면 한 지표가 조용히 둘로 갈라진다(1.4).
                GameLog.Ops.Warn(LogEvent.CloudSaveOperationFailed, "Cloud", nameof(PlayerProfileService),
                                 "닉네임 저장 실패 — 예외를 그대로 다시 던져 화면이 재시도를 안내한다", e,
                                 "Operation=SaveNickname");
                throw; // 상위(UseCase/View)가 실패를 인지하고 안내하도록 재던진다.
            }
        }

        /// <summary>
        /// Load/Save 가 던진 예외가 인터넷 문제(서버에 닿지 못함 · 응답 시간 초과) 때문이면 true.
        ///   판정 기준은 로그인과 같은 UgsRequestFailure.IsNetwork 를 그대로 쓴다(2026-12-18).
        ///   로그를 남기지 않는다 — 실패 사건은 위 catch 의 운영 로그(CloudSaveOperationFailed)가 이미 남겼다.
        ///   Task: Assets/_Project/Docs/_Tasks/2026-12-18/09_14_code-only-followups/Plan.md 2-2.
        /// </summary>
        public bool IsNetworkFailure(Exception error) => UgsRequestFailure.IsNetwork(error);

        // ====================================================================
        // [2026-12-22 뮤즈 발견 3] 계정 삭제 — 이 저장소가 쓰는 Cloud Save 키 전부 삭제
        // ====================================================================

        /// <summary>
        /// 이 저장소가 Cloud Save 에 쓰는 키 목록(계정 삭제 때 지울 대상).
        /// 위 Key 상수를 새로 만들면 여기에도 넣어야 계정 삭제 때 함께 지워진다.
        /// </summary>
        private static readonly string[] AllPlayerDataKeys =
        {
            KeyNickname, KeyNicknameCode, KeyTotalGames, KeyWins, KeyLosses,
            KeyLastSessionEndAt, KeyHasUsedFreeNicknameChange, KeyLastRecordedMatchId
        };

        /// <summary>
        /// 지금 로그인한 플레이어의 Cloud Save 키를 모두 지운다(되돌릴 수 없음).
        ///
        /// 유니티 초급 개발자를 위한 안내:
        ///   - 먼저 어떤 키가 실제로 저장돼 있는지 읽고(LoadAsync), 있는 키만 하나씩 지운다.
        ///     없는 키를 지우라고 했을 때 SDK 가 오류를 내는지 확인하지 못했기 때문에,
        ///     있는 것만 지워 그 경우를 아예 만들지 않는다.
        ///   - 하나라도 실패하면 예외를 그대로 던진다. 이미 지운 키는 되돌리지 않고,
        ///     다시 시도하면 남은 키만 지운다(이미 지운 키는 LoadAsync 에 나오지 않는다).
        ///   - ⚠️ 컴파일 확인 필요: cloudsave 3.4.1 의 Data.Player.DeleteAsync(string key) 시그니처를
        ///     이 환경에서 직접 보지 못했다(패키지 소스 없음). Task: …/2026-12-22/00_19_muse-findings-fixes/Plan.md 3절.
        ///   - [2026-12-23] 「마지막 접속」 저장이 뒤에서 진행 중이면 끝난 뒤에 지운다(지운 키가 되살아나지 않게).
        ///     다 지우면 이 기기에 적어 둔 그 계정의 시각도 지운다.
        /// </summary>
        public Task DeleteAllPlayerDataAsync()
        {
            string playerId = CurrentPlayerId();
            return LastSessionEndService.DeleteAccountDataAsync(playerId, () => DeleteAllKeysAsync(playerId));
        }

        /// <summary>실제 삭제. 순서를 기다리는 사이 계정이 바뀌었으면 남의 데이터를 지우지 않도록 멈춘다.</summary>
        /// <param name="playerId">삭제를 시작할 때의 계정.</param>
        private static async Task DeleteAllKeysAsync(string playerId)
        {
            if (!string.Equals(CurrentPlayerId(), playerId, StringComparison.Ordinal))
                throw new InvalidOperationException("삭제를 기다리는 사이 로그인 계정이 바뀌었습니다.");

            var keys = new HashSet<string>(AllPlayerDataKeys);
            Dictionary<string, Unity.Services.CloudSave.Models.Item> stored =
                await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

            int deleted = 0;
            if (stored != null)
            {
                foreach (string key in stored.Keys)
                {
                    await CloudSaveService.Instance.Data.Player.DeleteAsync(key);
                    deleted++;
                }
            }

            // 잠정 판정: 개발. 되돌릴 수 없는 조작이라 감사 기록 성격으로 남긴다(Plan 진단 로그 표 T2·T3).
            GameLog.Dev.Info("Cloud", nameof(PlayerProfileService), "계정 삭제 — Cloud Save 프로필 데이터 삭제 완료",
                             $"DeletedKeys={deleted}");
        }

        /// <summary>
        /// [2026-12-17 판정 3단계 3-1] 경기 결과 1건을 전적(wins/losses/totalGames)에 반영한다.
        /// 현재 값을 읽어 1 올린 뒤 마지막 기록 경기 식별자와 함께 한 번에 저장한다.
        /// 이미 반영된 경기 식별자면 아무것도 바꾸지 않고 false 를 돌려준다(멱등).
        /// 실패하면 예외를 그대로 던진다 — 호출부(MatchRecordService)가 대기열에
        /// 남겨 다음 접속 때 다시 시도한다. Leaderboards 제출은 하지 않는다.
        /// </summary>
        /// <param name="matchId">경기 식별자(멱등 키).</param>
        /// <param name="isWin">내 승리면 true, 내 패배면 false.</param>
        /// <returns>이번 호출로 반영했으면 true, 이미 반영된 경기면 false.</returns>
        public async Task<bool> RecordMatchResultAsync(string matchId, bool isWin)
        {
            try
            {
                var keys = new HashSet<string>
                {
                    KeyTotalGames, KeyWins, KeyLosses, KeyLastRecordedMatchId
                };
                Dictionary<string, Unity.Services.CloudSave.Models.Item> data =
                    await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

                string lastRecorded = GetString(data, KeyLastRecordedMatchId, string.Empty);
                if (string.Equals(lastRecorded, matchId, StringComparison.Ordinal))
                {
                    GameLog.Dev.Info("Cloud", nameof(PlayerProfileService),
                        "이미 전적에 반영된 경기 — 다시 세지 않는다",
                        $"MatchId={matchId}");
                    return false;
                }

                MatchRecordPolicy.ApplyOutcome(
                    GetInt(data, KeyWins, 0), GetInt(data, KeyLosses, 0), GetInt(data, KeyTotalGames, 0),
                    isWin ? MatchRecordOutcome.Win : MatchRecordOutcome.Loss,
                    out int newWins, out int newLosses, out int newTotalGames);

                var save = new Dictionary<string, object>
                {
                    { KeyWins, newWins },
                    { KeyLosses, newLosses },
                    { KeyTotalGames, newTotalGames },
                    { KeyLastRecordedMatchId, matchId }
                };
                await CloudSaveService.Instance.Data.Player.SaveAsync(save);
                GameLog.Dev.Info("Cloud", nameof(PlayerProfileService),
                    "전적 저장 완료",
                    $"MatchId={matchId}, IsWin={isWin}, Wins={newWins}, Losses={newLosses}, TotalGames={newTotalGames}");
                return true;
            }
            catch (Exception e)
            {
                // [운영] 닉네임 저장 실패와 같은 사건 종류(Cloud Save 쓰기 실패)라
                //   같은 키를 쓰고 Operation 값으로 가른다. 호출부가 대기열 재시도로
                //   복구하므로 Warn 이다.
                GameLog.Ops.Warn(LogEvent.CloudSaveOperationFailed, "Cloud", nameof(PlayerProfileService),
                                 "전적 저장 실패 — 예외를 그대로 다시 던져 대기열 재시도에 맡긴다", e,
                                 "Operation=RecordMatchResult");
                throw;
            }
        }

        /// <summary>
        /// 앞선 실행이 끝난 시각을 lastSessionEndAt 에 저장한다. 다른 키는 건드리지 않는다.
        /// 서버에 같거나 더 늦은 시각이 있으면 덮어쓰지 않는다(시계가 뒤로 감 · 다른 기기가 먼저 저장함).
        /// 실패하면 예외를 그대로 던진다 — LastSessionEndService 가 기기 기록을 남겨 다음 로그인에 다시 시도한다.
        /// </summary>
        /// <param name="playerId">이 시각의 주인. 지금 로그인한 계정과 다르면 저장하지 않는다.</param>
        /// <param name="endUtc">앞선 실행이 끝난 시각(UTC).</param>
        public async Task<LastSessionEndSaveResult> SaveLastSessionEndAsync(string playerId, DateTime endUtc)
        {
            try
            {
                if (CurrentPlayerId() != playerId) return LastSessionEndSaveResult.AccountChanged;
                Dictionary<string, Unity.Services.CloudSave.Models.Item> data =
                    await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { KeyLastSessionEndAt });

                string serverValue = GetString(data, KeyLastSessionEndAt, string.Empty);
                if (LastSessionEndPolicy.TryParse(serverValue, out DateTime serverUtc) && serverUtc >= endUtc)
                    return LastSessionEndSaveResult.ServerNotOlder;

                // 서버 응답을 기다리는 사이 계정이 바뀌었을 수 있어 저장 직전에 다시 본다.
                if (CurrentPlayerId() != playerId) return LastSessionEndSaveResult.AccountChanged;
                await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object>
                {
                    { KeyLastSessionEndAt, LastSessionEndPolicy.Format(endUtc) }
                });
                return LastSessionEndSaveResult.Saved;
            }
            catch (Exception e)
            {
                // [운영] 전적 저장 실패와 같은 사건 종류라 같은 키를 쓰고 Operation 으로 가른다.
                //   다음 로그인에 다시 시도하므로 Warn 이다.
                GameLog.Ops.Warn(LogEvent.CloudSaveOperationFailed, "Cloud", nameof(PlayerProfileService),
                                 "마지막 접속 시각 저장 실패 — 다음 로그인에 다시 시도한다", e,
                                 "Operation=SaveLastSessionEnd");
                throw;
            }
        }

        /// <summary>지금 로그인한 PlayerId. 초기화 전이거나 로그인하지 않았으면 빈 문자열.</summary>
        private static string CurrentPlayerId()
        {
            // 초기화 전에 SDK 를 건드리면 예외가 나므로 초기화 여부를 먼저 본다.
            return Ugs.IsInitialized && Ugs.IsSignedIn ? Ugs.PlayerId ?? string.Empty : string.Empty;
        }

        // ====================================================================
        // Cloud Save Item 파싱 헬퍼
        // ====================================================================
        //
        // Item.Value 는 저장된 원본 값을 여러 타입으로 변환해 주는 래퍼다.
        //   - GetAs<T>() 로 지정 타입 변환
        //   - GetAsString() 으로 문자열 변환
        // SDK 버전별로 접근 방식이 다를 수 있으므로 예외를 방어적으로 처리한다.
        // TODO: UGS SDK API 시그니처 실기 검증 필요 (Item.Value.GetAs<T>() 존재 여부/시그니처)

        /// <summary>지정 키의 문자열 값을 반환한다. 없거나 변환 실패 시 기본값.</summary>
        private static string GetString(
            Dictionary<string, Unity.Services.CloudSave.Models.Item> data, string key, string fallback)
        {
            if (data == null || !data.TryGetValue(key, out var item) || item?.Value == null)
                return fallback;

            try { return item.Value.GetAsString(); }
            catch (Exception e)
            {
                // [운영 · 신규 추가] 삼킨 예외 — LogRules.md 1.3 분류 원칙 4 가 "반드시 운영 로그"를 요구하고,
                //   1.2 조합표가 바로 이 자리를 Warn + 운영 으로 이미 판정해 두었다.
                //   여기에 로그가 없으면 변환이 실패해도 프로필이 "멀쩡한 기본값"으로 보여
                //   실패했다는 사실 자체가 아무 데도 남지 않는다.
                //
                //   ⚠️ catch 를 catch (Exception e) 로 바꾼 것은 예외 객체를 로그에 넘기기 위한
                //      최소 변경이며, return fallback 동작은 그대로다.
                GameLog.Ops.Warn(LogEvent.CloudSaveValueParseFailed, "Cloud", nameof(PlayerProfileService),
                                 "Cloud Save 값 변환 실패 — 기본값을 사용한다", e,
                                 $"Key={key}, Type=String, Fallback=Default");
                return fallback;
            }
        }

        /// <summary>지정 키의 정수 값을 반환한다. 없거나 변환 실패 시 기본값.</summary>
        private static int GetInt(
            Dictionary<string, Unity.Services.CloudSave.Models.Item> data, string key, int fallback)
        {
            if (data == null || !data.TryGetValue(key, out var item) || item?.Value == null)
                return fallback;

            try { return item.Value.GetAs<int>(); }
            catch (Exception e)
            {
                // [운영 · 신규 추가] 1차 변환(GetAs<int>) 실패 지점. 여기 한 곳에서만 로그를 남긴다.
                //
                // ⚠️ 왜 안쪽 catch 가 아니라 바깥 catch 에서 남기는가 (초급 개발자용 설명):
                //    이 메서드가 기본값으로 떨어지는 길은 세 갈래인데,
                //      ① GetAsString() 이 예외를 던짐        → 안쪽 catch 로 감
                //      ② GetAsString() 은 되는데 int.TryParse 가 false → **아무 catch 도 타지 않음**
                //      ③ int.TryParse 가 성공             → 문자열 폴백으로 복구됨
                //    안쪽 catch 에만 로그를 달면 ②가 통째로 누락된다. 반면 바깥 catch 는
                //    ①②③ 을 전부 지나가므로 "1차 변환이 깨졌다"는 사실을 한 번도 놓치지 않는다.
                //    그리고 사건 하나에 로그 한 줄이라 집계가 두 배로 부풀지 않는다(1.14 금지 사항 9).
                //
                //    축 A 가 Warn 인 이유도 여기서 갈리지 않는다 — 문자열 폴백으로 복구되든
                //    기본값으로 떨어지든 "대체 경로로 계속 진행"이므로 둘 다 Warn 이다(1.2).
                //
                //    ⚠️ catch → catch (Exception e) 는 예외 객체를 넘기기 위한 최소 변경이고,
                //       아래 폴백 파싱과 return 동작은 한 글자도 바뀌지 않았다.
                GameLog.Ops.Warn(LogEvent.CloudSaveValueParseFailed, "Cloud", nameof(PlayerProfileService),
                                 "Cloud Save 값 변환 실패 — 문자열 폴백 파싱을 시도한다", e,
                                 $"Key={key}, Type=Int32, Fallback=StringParse");

                // 숫자가 문자열로 저장된 경우를 대비한 폴백 파싱.
                try { return int.TryParse(item.Value.GetAsString(), out int v) ? v : fallback; }
                catch { return fallback; }
            }
        }

        /// <summary>지정 키의 bool 값을 반환한다. 없거나 변환 실패 시 기본값.</summary>
        private static bool GetBool(
            Dictionary<string, Unity.Services.CloudSave.Models.Item> data, string key, bool fallback)
        {
            if (data == null || !data.TryGetValue(key, out var item) || item?.Value == null)
                return fallback;

            try { return item.Value.GetAs<bool>(); }
            catch (Exception e)
            {
                // [운영 · 신규 추가] GetInt 와 완전히 같은 구조·같은 사건이므로
                //   같은 키·같은 축 값·같은 로그 위치(바깥 catch)를 쓴다. 근거는 GetInt 주석 참조.
                GameLog.Ops.Warn(LogEvent.CloudSaveValueParseFailed, "Cloud", nameof(PlayerProfileService),
                                 "Cloud Save 값 변환 실패 — 문자열 폴백 파싱을 시도한다", e,
                                 $"Key={key}, Type=Boolean, Fallback=StringParse");

                try { return bool.TryParse(item.Value.GetAsString(), out bool v) ? v : fallback; }
                catch { return fallback; }
            }
        }
    }
}
