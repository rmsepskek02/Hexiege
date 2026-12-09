// ============================================================================
// MppmPlayerProfile.cs
// Multiplayer Play Mode(MPPM)의 "가상 플레이어"를 알아보고,
// 그 플레이어가 쓸 UGS 프로필 이름과 로그 파일 이름을 한 곳에서 정해 주는 에디터 전용 헬퍼.
//
// ── MPPM 이 무엇이고 왜 이 파일이 필요한가 (유니티 초급자용) ─────────────────
//   MPPM 은 에디터 한 대에서 플레이어를 최대 4명(메인 에디터 1 + 가상 플레이어 3) 띄워
//   빌드 없이 서로 대전시켜 보는 Unity 공식 도구다(com.unity.multiplayer.playmode).
//   가상 플레이어는 메인 에디터와 **다른 프로세스(별도 프로그램)** 로 실행된다.
//
//   그런데 UGS 익명 로그인 정보(토큰)는 PC 단위 저장소에 캐시된다.
//   가상 플레이어들이 이 캐시를 같이 쓰면 모두 **같은 PlayerId** 로 로그인할 수 있다(추정 — Research §2-2).
//   같은 PlayerId 면 로비의 "HostId == 내 PlayerId" 비교가 양쪽에서 참이 되어
//   두 플레이어 모두 자기가 방장(Host)이라고 판단한다 → 정상 대전이 불가능하다.
//   UGS 의 「프로필」 기능은 이 캐시를 프로필 이름별로 나눠 주므로,
//   가상 플레이어마다 다른 프로필을 쓰면 각자 다른 PlayerId 를 받는다.
//
//   로그 파일도 같은 이유로 나눈다. 두 프로세스가 같은 RuntimeLog.txt 를 열면
//   두 번째 프로세스가 열기에 실패해 한쪽 로그만 남는다(Research §3).
//
// ── 왜 메인 에디터는 나누지 않는가 ──────────────────────────────────────────
//   메인 에디터는 지금까지 써 온 기본 프로필·RuntimeLog.txt 를 그대로 써야
//   기존 테스트 흐름과 저장된 계정(닉네임·전적 등)이 바뀌지 않는다(사용자 결정 D2·D5).
//   그래서 "가상 플레이어일 때만" 프로필·파일 이름이 갈라진다.
//
// ── 몇 번째 플레이어인지 어떻게 아는가 (사용자 결정 D3) ─────────────────────
//   1) MPPM API(있으면): 리플렉션으로 CurrentPlayer.IsMainEditor 를 찾아 읽는다.
//      MPPM 패키지 소스를 이 저장소에서 확인할 수 없어(2026-12-08 — Library 없음)
//      API 이름에 컴파일 의존하지 않는다. 못 찾으면 조용히 2) 로 넘어간다.
//   2) 명령줄 인자 `-name PlayerN`: 프로세스 시작 인자를 직접 읽는다.
//   3) 둘 다 없으면 메인 에디터(기본 프로필)로 본다.
//
// ── 빌드(Android)에는 영향이 없다 ────────────────────────────────────────────
//   판별·로그·프로필 적용은 전부 #if UNITY_EDITOR 안에 있다.
//   빌드에서는 항상 "메인(프로필 없음)" 이고, UGS 초기화도 종전과 똑같이 옵션 없이 호출한다.
//
// ── 위치를 Infrastructure 로 둔 이유 ─────────────────────────────────────────
//   이 헬퍼를 쓰는 곳은 UgsAuthenticationService(Infrastructure/Auth),
//   UnityServicesInitializer(Infrastructure/Network), RuntimeLogger·FileSink(Infrastructure/Debug)
//   로 모두 Infrastructure 다. UGS SDK(Unity.Services.*)를 직접 다루므로 Application 으로 올릴 수 없고,
//   같은 레이어끼리의 참조라 의존 방향(Domain → … → Infrastructure)을 어기지 않는다.
//   판별 로직은 이 파일 하나에만 둔다 — 프로필과 로그 파일 이름이 서로 다른 판별 결과를 쓰지 않도록.
//
// 진단 로그(Plan §5): Diag=mppm-adoption, DiagRev=1 — 축 B=개발(존속 제안 「개발」, 최종 결정은 사용자).
// ============================================================================

using System;
using System.Threading.Tasks;
using Unity.Services.Core;
// GameLog 는 Application 레이어에 있다. Infrastructure → Application 은 허용된 방향이다.
using Hexiege.Application;
#if UNITY_EDITOR
using System.Reflection;
using System.Text.RegularExpressions;
using Unity.Services.Authentication;
// 별칭이 필요한 이유: 우리 프로젝트(Hexiege.Application)에도 같은 이름의 IAuthenticationService 가 있어
// 두 using 을 함께 쓰면 컴파일러가 어느 쪽인지 몰라 CS0104(모호한 참조) 오류를 낸다.
// 이 파일에서 쓰는 것은 전부 UGS SDK 쪽이므로, 그쪽을 UgsAuthService 라는 별명으로 분명히 가리킨다.
using UgsAuthService = Unity.Services.Authentication.IAuthenticationService;
#endif

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// MPPM 가상 플레이어 판별과 그에 따른 UGS 프로필·로그 파일 이름 결정을 담당한다.
    /// 판별 결과는 프로세스당 한 번만 계산해 모든 호출자가 같은 값을 쓴다.
    /// </summary>
    public static class MppmPlayerProfile
    {
        // ====================================================================
        // 진단 로그 공통 값
        // ====================================================================

        /// <summary>진단 로그 회차 구분(WORKFLOW [4] 「테스트 항목 진단 로그 규칙」).</summary>
        internal const string DiagPrefix = "Diag=mppm-adoption, DiagRev=1";

        /// <summary>로그의 [System/Class] 중 System 자리.</summary>
        private const string LogSystem = "Auth";

        /// <summary>메인 에디터(또는 빌드)를 가리키는 로그용 이름.</summary>
        private const string MainPlayerLabel = "Main";

        /// <summary>프로필을 쓰지 않는(=SDK 기본 프로필) 상태를 가리키는 로그용 이름.</summary>
        private const string DefaultProfileLabel = "Default";

#if UNITY_EDITOR
        /// <summary>
        /// MPPM 이 메인 에디터에 붙이는 이름. 이 이름이면 가상 플레이어가 아니다.
        /// (메인 에디터 = Player1, 가상 플레이어 = Player2~Player4 — Plan D3)
        /// </summary>
        private const string MainEditorPlayerName = "Player1";

        /// <summary>명령줄에서 플레이어 이름을 담는 인자 이름(`-name Player2`).</summary>
        private const string NameArgument = "-name";

        /// <summary>
        /// UGS 프로필 이름 규칙: 영문·숫자·`-`·`_` 만, 1~30자(Research §2-2 — UGS 프로필 관리 문서).
        /// 이 규칙을 어긴 이름을 SDK 에 넘기면 예외가 나므로 미리 걸러 낸다.
        /// 로그 파일 이름(RuntimeLog.{이름}.txt)에도 같은 이름을 쓰므로 파일 이름으로도 안전하다.
        /// </summary>
        private static readonly Regex ProfileNamePattern = new Regex("^[A-Za-z0-9_-]{1,30}$");

        /// <summary>판별을 이미 했는지(프로세스당 1회 계산).</summary>
        private static bool _resolved;

        /// <summary>가상 플레이어로 판별됐고 이름이 규칙에 맞으면 그 이름(예: "Player2"). 아니면 null.</summary>
        private static string _virtualPlayerName;

        /// <summary>판별 결과를 사람이 읽을 이름(Main / Player2 …). 로그 전용.</summary>
        private static string _playerLabel = MainPlayerLabel;

        /// <summary>판별 근거(Api / Args / Default). 로그 전용.</summary>
        private static string _source = "Default";

        /// <summary>판별 중 발견한 문제(없으면 null). 로그 전용 — 예: 가상 플레이어인데 이름이 규칙 위반.</summary>
        private static string _problem;

        /// <summary>MppmProfile 판별 로그를 이번 플레이에서 이미 남겼는지.</summary>
        private static bool _decisionLogged;

        /// <summary>UGS SignedIn 이벤트에 진단 핸들러를 붙였는지.</summary>
        private static bool _signedInHooked;
#endif

        // ====================================================================
        // 공개 조회
        // ====================================================================

        /// <summary>
        /// 이 프로세스가 MPPM 가상 플레이어이면 그 플레이어 이름(예: "Player2")을, 아니면 null 을 돌려준다.
        /// null 이면 메인 에디터(또는 빌드)이므로 기본 프로필·기본 로그 파일을 그대로 쓴다.
        /// 빌드에서는 항상 null 이다.
        /// </summary>
        public static string VirtualPlayerName
        {
            get
            {
#if UNITY_EDITOR
                Resolve();
                return _virtualPlayerName;
#else
                return null;
#endif
            }
        }

        // ====================================================================
        // UGS 초기화 — 두 초기화 지점이 같은 이 메서드를 쓴다
        // ====================================================================

        /// <summary>
        /// UGS(UnityServices)를 초기화한다. 가상 플레이어면 그 플레이어의 프로필로 초기화한다.
        ///
        /// 종전 동작과의 관계:
        ///   - 빌드·메인 에디터: 종전과 똑같이 <c>UnityServices.InitializeAsync()</c> 를 옵션 없이 호출한다.
        ///   - 이미 초기화(또는 초기화 중)인 경우: 프로필을 바꾸지 않고 종전과 똑같이 옵션 없이 호출한다(멱등).
        ///     UGS 프로필은 초기화 시점에 정해지므로, 먼저 초기화한 쪽이 이미 같은 프로필을 적용해 두었다.
        ///   - 가상 플레이어의 첫 초기화만 프로필을 넣는다.
        /// </summary>
        /// <param name="siteSystem">호출 지점의 로그 System 이름(예: "Auth", "Network").</param>
        /// <param name="siteClass">호출 지점의 클래스 이름(로그 [System/Class] 와 Site= 값에 쓴다).</param>
        /// <returns>UGS SDK 의 초기화 Task.</returns>
        public static Task InitializeUnityServicesAsync(string siteSystem, string siteClass)
        {
#if UNITY_EDITOR
            return InitializeInEditorAsync(siteSystem, siteClass);
#else
            return UnityServices.InitializeAsync();
#endif
        }

        /// <summary>
        /// 호출 지점이 "이미 초기화됨" 이라 UGS 초기화를 건너뛸 때 그 사실을 진단 로그로 남긴다.
        /// (UnityServicesInitializer 의 기존 건너뛰기 분기용. 빌드에서는 아무것도 하지 않는다.)
        /// </summary>
        /// <param name="siteSystem">호출 지점의 로그 System 이름.</param>
        /// <param name="siteClass">호출 지점의 클래스 이름.</param>
        public static void ReportInitializeSkipped(string siteSystem, string siteClass)
        {
#if UNITY_EDITOR
            LogDecisionOnce();
            LogApply(siteSystem, siteClass, "Skipped", "AlreadyInitialized", "None", false);
            HookSignedInDiagnostics();
#endif
        }

        /// <summary>
        /// 판별 결과(MppmProfile)를 이번 플레이에서 아직 남기지 않았다면 한 번 남긴다.
        /// 로그 파일 sink 가 등록된 뒤 호출해야 파일에 남는다(LogSessionOwner → FileSink 가 호출).
        /// 빌드에서는 아무것도 하지 않는다.
        /// </summary>
        public static void LogDecisionOnce()
        {
#if UNITY_EDITOR
            if (_decisionLogged) return;
            _decisionLogged = true;
            Resolve();

            string data = $"{DiagPrefix}, Event=MppmProfile, Player={_playerLabel}, Source={_source}, " +
                          $"Profile={(_virtualPlayerName ?? DefaultProfileLabel)}";
            if (_problem == null)
            {
                GameLog.Dev.Info(LogSystem, nameof(MppmPlayerProfile), "MppmProfile — 플레이어 판별 완료", data);
            }
            else
            {
                // 가상 플레이어로 보이는데 프로필을 쓸 수 없는 상태. 게임은 기본 프로필로 계속 진행되므로
                // 복구된 상태 → Warn(LogRules 1.2 축 A). 에디터 전용 테스트 환경 문제 → 개발(축 B).
                GameLog.Dev.Warn(LogSystem, nameof(MppmPlayerProfile),
                                 "MppmProfile — 가상 플레이어로 보이지만 프로필을 적용하지 않는다(기본 프로필 사용)",
                                 $"{data}, Problem={_problem}");
            }
#endif
        }

#if UNITY_EDITOR
        // ====================================================================
        // 에디터 전용 구현
        // ====================================================================

        /// <summary>
        /// 플레이 모드에 들어갈 때마다 "이번 플레이에서 로그를 남겼는가" 표시만 초기화한다.
        /// 도메인 리로드를 끄는 설정(Enter Play Mode Options)에서도 플레이마다 판별 로그가 한 번씩 남게 하기 위해서다.
        /// 판별 결과 자체(명령줄 인자)는 프로세스가 살아 있는 동안 바뀌지 않으므로 그대로 둔다.
        /// </summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPerPlayFlags()
        {
            _decisionLogged = false;
            _signedInHooked = false;
        }

        /// <summary>
        /// 이 프로세스가 어떤 플레이어인지 판별한다(프로세스당 1회).
        /// 이 메서드는 로그를 남기지 않는다 — RuntimeLogger 가 파일을 열기 전에 부르므로
        /// 여기서 로그를 남기면 파일에 들어가지 않는다. 로그는 LogDecisionOnce 가 담당한다.
        /// </summary>
        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;

            string argName = ReadNameArgument();
            bool? apiIsMain = TryReadMppmIsMainEditor();

            // ① MPPM API 가 "메인 에디터" 라고 답하면 이름과 관계없이 메인이다.
            if (apiIsMain == true)
            {
                _source = "Api";
                return;
            }

            // ② 이름 인자가 없을 때
            if (string.IsNullOrEmpty(argName))
            {
                if (apiIsMain == false)
                {
                    // API 는 가상 플레이어라는데 이름을 모른다 → 프로필 이름을 정할 수 없다.
                    _source = "Api";
                    _playerLabel = "Unknown";
                    _problem = "MissingNameArgument";
                }
                // apiIsMain == null(=API 없음) 이고 이름도 없으면 일반 에디터 실행 → 메인(기본값 그대로).
                return;
            }

            _source = apiIsMain.HasValue ? "Api" : "Args";

            // ③ Player1 은 메인 에디터다(가상 플레이어는 Player2~Player4).
            if (string.Equals(argName, MainEditorPlayerName, StringComparison.Ordinal))
            {
                return;
            }

            // ④ 가상 플레이어. 이름이 UGS 프로필 규칙에 맞을 때만 프로필·파일 이름으로 쓴다.
            if (!ProfileNamePattern.IsMatch(argName))
            {
                // 원본 이름은 규칙을 어겼으므로 로그에 그대로 싣지 않고 길이만 남긴다(형식 깨짐 방지).
                _playerLabel = "Invalid";
                _problem = $"InvalidProfileName(Length={argName.Length})";
                return;
            }

            _virtualPlayerName = argName;
            _playerLabel = argName;
        }

        /// <summary>
        /// 프로세스 시작 인자에서 `-name 값` 을 찾아 값을 돌려준다. 없으면 null.
        /// MPPM 은 가상 플레이어를 실행할 때 이 인자로 플레이어 이름을 넘긴다(Plan D3).
        /// </summary>
        private static string ReadNameArgument()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (string.Equals(args[i], NameArgument, StringComparison.OrdinalIgnoreCase))
                    {
                        return args[i + 1];
                    }
                }
            }
            catch (Exception)
            {
                // 인자를 못 읽는 환경이면 메인으로 본다(기존 동작 유지가 가장 안전하다).
            }
            return null;
        }

        /// <summary>
        /// MPPM 패키지의 CurrentPlayer.IsMainEditor 를 리플렉션으로 읽는다.
        /// 패키지가 없거나 API 이름이 다르면 null(=모름) 을 돌려준다.
        ///
        /// 왜 리플렉션인가:
        ///   MPPM 패키지 소스가 이 저장소에 없어(2026-12-08) API 이름·형태를 확인할 수 없다.
        ///   직접 호출하면 이름이 하나만 달라도 컴파일 오류로 에디터 전체가 멈춘다.
        ///   리플렉션은 못 찾으면 조용히 명령줄 인자 판별로 넘어갈 수 있다.
        /// </summary>
        private static bool? TryReadMppmIsMainEditor()
        {
            // 네임스페이스 표기(PlayMode/Playmode)가 버전마다 다를 수 있어 두 가지를 모두 시도한다(미확인).
            string[] typeNames =
            {
                "Unity.Multiplayer.PlayMode.CurrentPlayer",
                "Unity.Multiplayer.Playmode.CurrentPlayer",
            };

            try
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    foreach (string typeName in typeNames)
                    {
                        Type type = assembly.GetType(typeName, false);
                        if (type == null) continue;

                        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
                        PropertyInfo property = type.GetProperty("IsMainEditor", flags);
                        if (property != null && property.PropertyType == typeof(bool))
                        {
                            return (bool)property.GetValue(null);
                        }

                        FieldInfo field = type.GetField("IsMainEditor", flags);
                        if (field != null && field.FieldType == typeof(bool))
                        {
                            return (bool)field.GetValue(null);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 리플렉션 실패는 "API 없음" 과 같게 본다(명령줄 인자로 판별).
            }
            return null;
        }

        /// <summary>
        /// 에디터에서의 UGS 초기화 본체. 공개 메서드 InitializeUnityServicesAsync 의 주석 참조.
        /// </summary>
        private static async Task InitializeInEditorAsync(string siteSystem, string siteClass)
        {
            LogDecisionOnce();
            string profile = VirtualPlayerName;

            // 이미 초기화됐거나 초기화 중이면 프로필을 건드리지 않는다(멱등).
            // 종전 코드처럼 옵션 없이 호출해, 진행 중인 초기화 Task 를 그대로 기다리게 한다.
            if (UnityServices.State != ServicesInitializationState.Uninitialized)
            {
                LogApply(siteSystem, siteClass, "Skipped",
                         UnityServices.State == ServicesInitializationState.Initialized ? "AlreadyInitialized" : "AlreadyInitializing",
                         "None", false);
                await UnityServices.InitializeAsync();
                HookSignedInDiagnostics();
                return;
            }

            // 메인 에디터: 종전과 완전히 같은 호출.
            if (profile == null)
            {
                LogApply(siteSystem, siteClass, "Default", "MainOrNoProfile", "None", false);
                await UnityServices.InitializeAsync();
                HookSignedInDiagnostics();
                return;
            }

            // 가상 플레이어: 1순위 — 초기화 옵션에 프로필을 넣는다(InitializationOptions.SetProfile).
            var options = new InitializationOptions();
            if (TryInvokeSetProfile(options, profile))
            {
                LogApply(siteSystem, siteClass, "Applied", "FirstInitialize", "SetProfile", true);
                await UnityServices.InitializeAsync(options);
                HookSignedInDiagnostics();
                return;
            }

            // 2순위 — SetProfile 을 찾지 못하면 기본 초기화 후, 로그인 전에 SwitchProfile 로 바꾼다.
            //   SwitchProfile 은 로그아웃 상태에서만 호출할 수 있다(Research §2-2).
            //   초기화 직후에는 아직 아무도 로그인하지 않았으므로(로그인은 LoginUseCase.BridgeToUGSAsync
            //   또는 UnityServicesInitializer 폴백이 초기화 "뒤에" 수행) 이 자리에서 바꾼다.
            await UnityServices.InitializeAsync();
            if (AuthenticationService.Instance.IsSignedIn)
            {
                // 다른 지점이 같은 초기화 Task 를 기다리다 먼저 로그인한 경우. 로그인 상태에서는 바꿀 수 없다.
                LogApply(siteSystem, siteClass, "Failed", "SignedInBeforeSwitch", "SwitchProfile", false);
            }
            else if (TryInvokeSwitchProfile(profile, out string failure))
            {
                LogApply(siteSystem, siteClass, "Applied", "FirstInitialize", "SwitchProfile", true);
            }
            else
            {
                LogApply(siteSystem, siteClass, "Failed", failure, "SwitchProfile", false);
            }
            HookSignedInDiagnostics();
        }

        /// <summary>
        /// Authentication 패키지의 확장 메서드 SetProfile(this InitializationOptions, string) 을 찾아 호출한다.
        ///
        /// 왜 직접 호출하지 않는가:
        ///   설치된 Authentication 3.6.0 소스가 이 저장소에 없어(Library 없음) 메서드 존재를
        ///   로컬에서 확인하지 못했다(2026-12-08). 직접 호출했는데 없으면 컴파일 오류로 에디터가 멈춘다.
        ///   메서드를 담은 클래스 이름에 의존하지 않도록, Authentication 어셈블리의 정적 메서드 중
        ///   (InitializationOptions, string) 을 받는 "SetProfile" 을 찾는다.
        /// </summary>
        /// <returns>호출에 성공하면 true. 메서드가 없거나 예외가 나면 false.</returns>
        private static bool TryInvokeSetProfile(InitializationOptions options, string profile)
        {
            try
            {
                Assembly authAssembly = typeof(AuthenticationService).Assembly;
                foreach (Type type in authAssembly.GetTypes())
                {
                    if (!type.IsAbstract || !type.IsSealed) continue; // static class 만(확장 메서드는 static class 에 있다)

                    MethodInfo method = type.GetMethod("SetProfile", BindingFlags.Public | BindingFlags.Static,
                                                       null, new[] { typeof(InitializationOptions), typeof(string) }, null);
                    if (method == null) continue;

                    method.Invoke(null, new object[] { options, profile });
                    return true;
                }
            }
            catch (Exception)
            {
                // 일부 형식을 읽지 못하거나 호출 중 예외가 나면 2순위(SwitchProfile)로 넘어간다.
            }
            return false;
        }

        /// <summary>
        /// IAuthenticationService.SwitchProfile(string) 을 찾아 호출한다(SetProfile 이 없을 때의 대안).
        /// 이 메서드도 로컬에서 존재를 확인하지 못해 리플렉션으로 호출한다.
        /// </summary>
        /// <param name="profile">적용할 프로필 이름.</param>
        /// <param name="failure">실패 이유(성공이면 null).</param>
        private static bool TryInvokeSwitchProfile(string profile, out string failure)
        {
            failure = null;
            try
            {
                MethodInfo method = typeof(UgsAuthService).GetMethod("SwitchProfile", new[] { typeof(string) });
                if (method == null)
                {
                    failure = "ProfileApiNotFound";
                    return false;
                }
                method.Invoke(AuthenticationService.Instance, new object[] { profile });
                return true;
            }
            catch (Exception e)
            {
                // 예외 "타입" 만 남긴다(메시지에 계정 정보가 섞일 가능성을 피한다 — LogRules 1.6).
                Exception inner = (e as TargetInvocationException)?.InnerException ?? e;
                failure = $"SwitchProfileException({inner.GetType().Name})";
                return false;
            }
        }

        /// <summary>
        /// UGS 로그인 완료(SignedIn) 때 진단 로그를 남기도록 핸들러를 붙인다(이번 플레이에서 1회).
        /// 메인·가상 플레이어 모두 남긴다 — 두 로그의 PlayerIdHash 가 서로 다른지 비교하는 것이 테스트 항목이다.
        /// </summary>
        private static void HookSignedInDiagnostics()
        {
            if (_signedInHooked) return;
            try
            {
                UgsAuthService auth = AuthenticationService.Instance;
                if (auth == null) return;

                // -= 후 += : 혹시 이전 플레이의 핸들러가 남아 있어도 한 번만 붙게 한다(중복 로그 방지).
                auth.SignedIn -= OnSignedIn;
                auth.SignedIn += OnSignedIn;
                _signedInHooked = true;
            }
            catch (Exception)
            {
                // 진단 로그 배선 실패가 로그인 흐름을 막으면 안 된다.
            }
        }

        /// <summary>UGS 로그인 완료 시 1줄. PlayerId 원본은 남기지 않고 해시만 남긴다(LogRules 1.6).</summary>
        private static void OnSignedIn()
        {
            try
            {
                UgsAuthService auth = AuthenticationService.Instance;
                GameLog.Dev.Info(LogSystem, nameof(MppmPlayerProfile), "MppmProfileSignedIn — UGS 로그인 완료",
                                 $"{DiagPrefix}, Event=MppmProfileSignedIn, Player={_playerLabel}, " +
                                 $"Profile={(_virtualPlayerName ?? DefaultProfileLabel)}, SdkProfile={ReadSdkProfile(auth)}, " +
                                 $"PlayerIdHash={GameLog.HashId(auth?.PlayerId)}");
            }
            catch (Exception)
            {
                // 이벤트 핸들러에서 예외가 새면 SDK 의 다른 구독자까지 영향을 받을 수 있어 삼킨다.
            }
        }

        /// <summary>
        /// SDK 가 실제로 쓰고 있는 프로필 이름(IAuthenticationService.Profile)을 리플렉션으로 읽는다.
        /// 프로필이 정말 적용됐는지 로그로 확인하기 위한 값이다. 읽지 못하면 "Unknown".
        /// </summary>
        private static string ReadSdkProfile(UgsAuthService auth)
        {
            try
            {
                PropertyInfo property = typeof(UgsAuthService).GetProperty("Profile");
                object value = property?.GetValue(auth);
                string text = value as string;
                // SDK 기본 프로필 이름은 그대로 싣되, 규칙 밖 문자가 섞이면 형식이 깨지므로 걸러 낸다.
                if (!string.IsNullOrEmpty(text) && ProfileNamePattern.IsMatch(text)) return text;
            }
            catch (Exception)
            {
                // 읽기 실패는 아래 Unknown 으로 표시한다.
            }
            return "Unknown";
        }

        /// <summary>
        /// 프로필 적용 결과 1줄(MppmProfileApply). 각 초기화 지점의 [System/Class] 로 남긴다.
        /// </summary>
        /// <param name="siteSystem">호출 지점 System.</param>
        /// <param name="siteClass">호출 지점 Class(Site= 값).</param>
        /// <param name="result">Applied / Default / Skipped / Failed.</param>
        /// <param name="reason">결과 이유.</param>
        /// <param name="method">SetProfile / SwitchProfile / None.</param>
        /// <param name="changed">이번 호출로 프로필이 바뀌었는지.</param>
        private static void LogApply(string siteSystem, string siteClass, string result, string reason,
                                     string method, bool changed)
        {
            string data = $"{DiagPrefix}, Event=MppmProfileApply, Site={siteClass}, Player={_playerLabel}, " +
                          $"Profile={(_virtualPlayerName ?? DefaultProfileLabel)}, Result={result}, Reason={reason}, " +
                          $"Method={method}, Changed={changed}";

            if (result == "Failed")
            {
                // 프로필 적용 실패 → 기본 프로필로 계속 진행(복구됨) → Warn. 에디터 테스트 환경 문제 → 개발.
                GameLog.Dev.Warn(siteSystem, siteClass, "MppmProfileApply — 프로필 적용 실패(기본 프로필로 진행)", data);
            }
            else
            {
                GameLog.Dev.Info(siteSystem, siteClass, "MppmProfileApply", data);
            }
        }
#endif
    }
}
