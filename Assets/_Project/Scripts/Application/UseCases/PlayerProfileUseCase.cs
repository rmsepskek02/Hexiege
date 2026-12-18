// ============================================================================
// PlayerProfileUseCase.cs
// 닉네임 초기화 / 조회 / 전적 조회를 담당하는 Application 레이어 UseCase.
//
// 역할:
//   - 프로필(닉네임/전적) 로드
//   - 닉네임 유효성 검증 후 저장(코드 자동 생성)
//   - 스킵 시 자동 닉네임 생성
//   - 최초 로그인 여부 판정(Cloud Save 에 nickname 없음)
//
// 의존성:
//   - IPlayerProfileService(Application 인터페이스). 구현은 Infrastructure 의
//     PlayerProfileService(UGS Cloud Save). 의존성 역전으로 Infrastructure 역참조 없음.
//
// Application 레이어 — 순수 C# + Task.
// ============================================================================

using System;
using System.Text;
using System.Threading.Tasks;

namespace Hexiege.Application
{
    /// <summary>
    /// 닉네임 검증 결과.
    /// View 가 결과별 안내 메시지를 표시하는 데 사용한다.
    /// </summary>
    public enum NicknameValidation
    {
        /// <summary>유효한 닉네임.</summary>
        Valid,
        /// <summary>빈 값.</summary>
        Empty,
        /// <summary>길이 규칙 위반(한글 2~12자 / 영문·숫자 2~24자).</summary>
        LengthOutOfRange,
        /// <summary>허용되지 않는 특수문자 포함.</summary>
        InvalidCharacter
    }

    /// <summary>
    /// 로그인 직후 닉네임 확인 결과.
    /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 13절]
    ///   종전 IsFirstLogin 은 「읽기 실패」를 「닉네임 없음」으로 처리해,
    ///   프로필을 잠깐 못 읽은 기존 유저도 닉네임 설정 화면으로 보냈다.
    ///   이 결과값은 두 경우를 나눠, 읽기 실패면 닉네임 화면 대신 안내 팝업을 띄우게 한다.
    /// </summary>
    public enum NicknameCheckResult
    {
        /// <summary>저장된 닉네임이 있다 → 로비로 간다.</summary>
        HasNickname,
        /// <summary>닉네임 키가 없거나 빈 값이다(실제 미설정) → 닉네임 설정 화면으로 간다.</summary>
        NeedsNickname,
        /// <summary>프로필을 읽지 못했다(응답 없음 · 값 손상 · 통신 실패 등) → 닉네임 화면으로 보내지 않는다.</summary>
        ReadFailed
    }

    /// <summary>
    /// 플레이어 프로필/닉네임 관련 UseCase.
    /// </summary>
    public class PlayerProfileUseCase
    {
        // ====================================================================
        // 닉네임 규칙 상수 (AuthSystemRules.md 닉네임 규칙 1)
        // ====================================================================

        /// <summary>공통 최소 길이.</summary>
        private const int MinLength = 2;

        /// <summary>한글이 포함된 경우 최대 길이.</summary>
        private const int MaxLengthKorean = 12;

        /// <summary>영문/숫자만인 경우 최대 길이.</summary>
        private const int MaxLengthAlnum = 24;

        // ====================================================================
        // 의존성
        // ====================================================================

        private readonly IPlayerProfileService _profileService;

        // 자동 닉네임 접미사/코드 생성용 난수. Application 은 메인 스레드 종속이 아니므로 System.Random 사용.
        private static readonly Random _rng = new Random();

        /// <summary>
        /// 생성자. IPlayerProfileService 를 주입받는다(Bootstrap 이 구현체를 넣어준다).
        /// </summary>
        public PlayerProfileUseCase(IPlayerProfileService profileService)
        {
            _profileService = profileService;
        }

        // ====================================================================
        // 조회
        // ====================================================================

        /// <summary>
        /// 현재 플레이어의 프로필(닉네임/전적)을 로드한다.
        /// </summary>
        public Task<PlayerProfileData> LoadProfileAsync()
        {
            return _profileService.LoadProfileAsync();
        }

        /// <summary>기존 닉네임 보존을 위해 조회 실패와 실제 미설정을 구분한다.</summary>
        public Task<PlayerProfileData> LoadProfileAsync(bool throwOnFailure)
        {
            return _profileService.LoadProfileAsync(throwOnFailure);
        }

        /// <summary>
        /// 최초 로그인 여부를 판정한다.
        /// Cloud Save 에 nickname 값이 없거나 비어 있으면 true(최초 로그인).
        /// </summary>
        public async Task<bool> IsFirstLogin()
        {
            PlayerProfileData profile = await _profileService.LoadProfileAsync();
            return profile == null || !profile.HasNickname;
        }

        /// <summary>
        /// 로그인 직후 닉네임을 「엄격하게」 확인한다. 읽기 실패와 실제 미설정을 구분한다.
        /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 13절]
        ///   - 게스트 로비 진입(LoginBootstrapper.GoToNextScene)이 이미 쓰는 엄격 조회
        ///     LoadProfileAsync(true) 를 Google · 이메일 계정에도 쓴다.
        ///   - 엄격 조회는 실패하면 예외를 던지므로, 여기서 잡아 ReadFailed 로 바꿔 돌려준다.
        ///     실패 원인(예외)은 PlayerProfileService 가 운영 로그(CloudSaveOperationFailed)로 이미 남긴다.
        /// </summary>
        public async Task<NicknameCheckResult> CheckNicknameAsync()
        {
            try
            {
                PlayerProfileData profile = await _profileService.LoadProfileAsync(true);
                return profile != null && profile.HasNickname
                    ? NicknameCheckResult.HasNickname
                    : NicknameCheckResult.NeedsNickname;
            }
            catch (Exception)
            {
                // 원인 기록은 PlayerProfileService 의 운영 로그가 맡는다(같은 사건을 두 번 남기지 않는다 — LogRules 1.14).
                return NicknameCheckResult.ReadFailed;
            }
        }

        /// <summary>
        /// 프로필 저장·조회가 던진 예외가 인터넷 문제 때문인지 판정한다.
        /// [2026-12-18 코드만으로 할 수 있는 남은 작업 — Plan 2-2]
        ///   - 닉네임 화면(NicknameSetupView)이 저장 실패 문구를 고를 때 쓴다.
        ///     인터넷 원인이면 "인터넷 연결을 확인하고 다시 시도하세요.", 아니면 종전 문구.
        ///   - 판정 자체가 예외를 내면 false 를 돌려준다 → 화면은 종전 문구를 쓴다(지금보다 나빠지지 않는 쪽).
        ///     LoginUseCase.IsNetworkCause 와 같은 방식이다.
        /// </summary>
        /// <param name="error">SaveNicknameAsync · SaveAutoNicknameAsync 등이 던진 예외.</param>
        public bool IsNetworkFailure(Exception error)
        {
            try
            {
                return _profileService.IsNetworkFailure(error);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ====================================================================
        // 저장
        // ====================================================================

        /// <summary>
        /// 닉네임을 검증한 뒤 4자리 코드를 자동 생성하여 저장한다.
        /// 검증 실패 시 저장하지 않고 실패 결과를 반환한다.
        /// </summary>
        /// <param name="nickname">사용자가 입력한 닉네임.</param>
        /// <returns>검증 결과. Valid 이면 저장까지 완료된 것이다.</returns>
        public async Task<NicknameValidation> SaveNicknameAsync(string nickname)
        {
            NicknameValidation validation = ValidateNickname(nickname);
            if (validation != NicknameValidation.Valid)
                return validation;

            // 4자리 코드 자동 생성.
            //   최종 저장 및 같은 닉네임 내 코드 중복 방지는 서버(Cloud Code)에서 처리하는 것이
            //   원칙이나, 현재는 클라이언트에서 임의 코드를 생성해 Cloud Save 에 직접 저장한다.
            //   // TODO: 서버(Cloud Code)에서 코드 중복 없는 최종 할당으로 대체 필요
            string code = GenerateCode();

            await _profileService.SaveNicknameAsync(nickname.Trim(), code);
            return NicknameValidation.Valid;
        }

        /// <summary>
        /// 닉네임을 변경한다(무료 1회 변경 흐름 전용).
        ///   - 확정 결정 3: "코드(#4729)는 변경해도 유지" → 기존 프로필을 먼저 로드해
        ///     NicknameCode 를 그대로 재사용한다(SaveNicknameAsync(nickname) 처럼 매번 새
        ///     코드를 생성하지 않는다).
        ///   - 저장 시 hasUsedFreeNicknameChange=true 를 함께 기록해 무료 소진을 남긴다.
        ///   - 무료 소진 여부의 사전 판정은 호출부(NicknameChangePopup)가 담당하므로,
        ///     이 메서드는 방어적 재확인을 하지 않는다(서버 강제는 후속 과제 — 범위 밖).
        /// </summary>
        /// <param name="newNickname">변경할 새 닉네임.</param>
        /// <returns>검증 결과. Valid 이면 저장까지 완료된 것이다.</returns>
        public async Task<NicknameValidation> ChangeNicknameAsync(string newNickname)
        {
            NicknameValidation validation = ValidateNickname(newNickname);
            if (validation != NicknameValidation.Valid)
                return validation;

            // 기존 코드를 유지하기 위해 현재 프로필을 먼저 로드한다.
            //   코드가 비어 있으면(예외적 상황) 새로 생성해 최소한 유효한 코드를 보장한다.
            PlayerProfileData current = await _profileService.LoadProfileAsync();
            string existingCode = current != null && !string.IsNullOrEmpty(current.NicknameCode)
                ? current.NicknameCode
                : GenerateCode();

            await _profileService.SaveNicknameAsync(
                newNickname.Trim(), existingCode, hasUsedFreeNicknameChange: true);
            return NicknameValidation.Valid;
        }

        /// <summary>
        /// 자동 생성 닉네임(스킵용)을 만들어 저장한다.
        /// 형식: {prefix}_{임의문자숫자} (예: 구글_a3F9kd)
        /// </summary>
        /// <param name="prefix">접두사(예: "구글", "사용자", "게스트").</param>
        public async Task SaveAutoNicknameAsync(string prefix)
        {
            string auto = GenerateAutoNickname(prefix);
            string code = GenerateCode();
            await _profileService.SaveNicknameAsync(auto, code);
        }

        // ====================================================================
        // 생성 헬퍼
        // ====================================================================

        /// <summary>
        /// 자동 닉네임을 생성한다. 형식: {prefix}_{임의 영숫자 6자}.
        /// </summary>
        public string GenerateAutoNickname(string prefix)
        {
            const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++)
                sb.Append(chars[_rng.Next(chars.Length)]);

            string safePrefix = string.IsNullOrWhiteSpace(prefix) ? "사용자" : prefix;
            return $"{safePrefix}_{sb}";
        }

        /// <summary>0000~9999 범위의 4자리 코드 문자열을 생성한다.</summary>
        private static string GenerateCode()
        {
            return _rng.Next(0, 10000).ToString("D4");
        }

        // ====================================================================
        // 검증 (AuthSystemRules.md 닉네임 규칙 1)
        // ====================================================================

        /// <summary>
        /// 닉네임 유효성을 검증한다.
        ///   - 빈 값 불가
        ///   - 허용 문자: 한글(가-힣), 영문(a-zA-Z), 숫자(0-9). 그 외 특수문자 불가.
        ///   - 길이: 한글 포함 시 2~12자, 영문/숫자만이면 2~24자(혼용은 한글 규칙 적용).
        /// </summary>
        public NicknameValidation ValidateNickname(string nickname)
        {
            if (string.IsNullOrWhiteSpace(nickname))
                return NicknameValidation.Empty;

            string trimmed = nickname.Trim();

            bool hasKorean = false;
            foreach (char c in trimmed)
            {
                if (IsKorean(c))
                {
                    hasKorean = true;
                }
                else if (!IsAlnum(c))
                {
                    // 한글/영문/숫자가 아닌 문자 → 특수문자(공백 포함)로 간주.
                    return NicknameValidation.InvalidCharacter;
                }
            }

            int len = trimmed.Length;
            int max = hasKorean ? MaxLengthKorean : MaxLengthAlnum;
            if (len < MinLength || len > max)
                return NicknameValidation.LengthOutOfRange;

            return NicknameValidation.Valid;
        }

        /// <summary>한글 완성형 음절(가-힣) 여부.</summary>
        private static bool IsKorean(char c) => c >= '가' && c <= '힣';

        /// <summary>영문 또는 숫자 여부.</summary>
        private static bool IsAlnum(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
    }
}
