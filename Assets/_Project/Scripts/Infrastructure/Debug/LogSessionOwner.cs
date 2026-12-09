// ============================================================================
// LogSessionOwner.cs
// GameLog 의 sink 등록 · 파일 세션 · 전역 예외 훅을 "앱 전체에 단 하나"로 소유하는 정적 클래스.
//
// ── 왜 이 클래스가 필요한가 (씬과 무관한 로그 수집) ──────────────────────────
//   예전에는 이 배선이 GameBootstrapper 안에 인스턴스 멤버로 들어 있었다.
//   그런데 GameBootstrapper 는 Game.unity 씬에만 붙어 있어서,
//   Login 씬 / Lobby 씬에서 남긴 로그는 sink 가 하나도 없는 상태로 흘러가
//   **파일에 한 글자도 남지 않았다**(LogRules.md 1.8 의 "콘솔 폴백"만 탔다).
//   로그인 실패·매칭 실패는 라이브에서 가장 자주 들어오는 신고인데,
//   정작 그 구간의 기록이 비어 있어 원인을 추적할 수단이 없었다.
//
//   그래서 배선을 이 클래스로 옮기고 규칙을 이렇게 뒤집었다.
//     · 여는 쪽은 여럿 : 가장 먼저 뜨는 부트스트래퍼가 EnsureInitialized() 를 부른다.
//                        두 번째부터는 아무 일도 하지 않는다(멱등).
//     · 닫는 쪽은 하나 : 씬이 언로드될 때가 아니라 **앱/플레이모드가 끝날 때** 1회 닫는다.
//   결과적으로 로그인 → 로비 → 전투가 파일 하나에 한 흐름으로 이어진다.
//
// ── 왜 모든 상태가 static 인가 (이 파일에서 가장 중요한 부분) ────────────────
//   RuntimeLogger 가 여는 파일 스트림은 **전역에 하나뿐**이다.
//   그런데 예전 구조에서는 sink 를 담는 필드가 MonoBehaviour 의 인스턴스 필드였다.
//   씬이 바뀌면 인스턴스가 새로 생기므로, "이미 열었는가?" 라는 판단이
//   **씬 경계를 건너가지 못한다.** 그러면 이런 일이 벌어진다.
//
//     Login 씬 : sink A 를 만들어 세션을 연다        → A 는 "내가 주인" 이라고 기억
//     Game 씬  : 새 인스턴스라 아무것도 모른 채 sink B 를 만들어 또 연다
//                → RuntimeLogger 가 A 의 스트림을 닫고 새로 연다
//     그 뒤     : A 를 쥔 쪽이 EndSession() 을 부르면 **B 의 스트림이 닫힌다**
//                → 파일에 헤더만 남고 본문이 텅 빈다
//
//   이 프로젝트는 2026-08-10 에 실제로 이 사고를 겪었다(LogRules.md 1.10 근거 문단).
//   그때 도입된 FileSink._sessionOwned 가드는 **같은 인스턴스의 이중 열기**만 막을 뿐,
//   서로 다른 인스턴스끼리는 상대의 플래그를 볼 수 없다.
//   → 그래서 판단에 쓰이는 상태를 전부 static 으로 끌어올려,
//     "이미 열려 있는가?" 를 앱 전체에서 단 하나의 값으로 답하게 만든 것이 이 클래스다.
//   (기존 _sessionOwned 가드는 그대로 둔다. 이 클래스는 그 위에 한 겹 더 얹는 것이지 대체가 아니다.)
//
// ── 조합 루트 원칙과 충돌하지 않는 이유 (LogRules.md 1.8 "등록 주체") ─────────
//   이 클래스는 **의존성을 남에게 주입하지 않는다.** 자기가 만든 sink 를 자기 안에 들고 있을 뿐이다.
//   그리고 EnsureInitialized() 를 호출하는 주체는 여전히 Bootstrap 레이어의
//   LoginBootstrapper / GameBootstrapper 뿐이다.
//   즉 "누가 로그를 켰는가" 는 코드에서 그대로 추적된다.
//   (아무도 부르지 않았는데 저절로 켜지는 [RuntimeInitializeOnLoadMethod] 방식을 쓰지 않은 이유다.)
//
// ⚠️ 이름 충돌 주의 — Application
//   이 파일은 namespace Hexiege.Infrastructure 안에 있고, 그 바깥 네임스페이스는 Hexiege 다.
//   Hexiege.Application 네임스페이스가 존재하므로, 그냥 `Application` 이라고 쓰면
//   **네임스페이스 Hexiege.Application** 으로 해석되어 컴파일되지 않는다(이 프로젝트에서 CS0234 3건 발생 이력).
//   → UnityEngine 쪽은 이 파일 전체에서 예외 없이 `UnityEngine.` 을 붙여 완전 수식한다.
//     같은 이유로 `using UnityEngine;` / `using Hexiege.Application;` 을 일부러 넣지 않았다.
//
// ⚠️ 이름 충돌 주의 2 — LogLevel
//   LogLevel 이 Hexiege.Application 과 Hexiege.Infrastructure 양쪽에 존재한다.
//   이 클래스는 LogLevel 을 직접 다루지 않지만, 다루게 된다면 반드시 완전 수식해야 한다.
//
// 규격 출처: Assets/_Project/Docs/LogRules.md
//            (1.8 sink 구조 / 1.9 예외 처리 / 1.10 파일 기록 — 에디터 상시 활성)
//
// Infrastructure 레이어 — Application(안쪽 = GameLog) 참조는 정상 방향이다.
// ============================================================================

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// GameLog 의 sink · 파일 세션 · 전역 예외 훅을 앱 전체에서 단 하나로 소유하는 정적 클래스.
    /// 여는 것은 여러 부트스트래퍼가 호출해도 되고(멱등), 닫는 것은 앱 종료 시 1회 자동으로 일어난다.
    /// </summary>
    public static class LogSessionOwner
    {
        // ====================================================================
        // 상태 — 전부 static 이다 (파일 상단 "왜 모든 상태가 static 인가" 참조)
        // ====================================================================

        /// <summary>
        /// 이미 초기화했는지 여부. EnsureInitialized() 의 멱등성을 보장하는 유일한 판단 근거다.
        ///
        /// 에디터 도메인 리로드와의 관계:
        ///   static 필드는 플레이 모드에 들어갈 때 도메인 리로드로 false 로 되돌아간다.
        ///   그러면 다음 플레이에서 정상적으로 다시 열리므로 이것이 **정상 경로**다.
        ///   (도메인 리로드를 꺼 둔 프로젝트라면 이 값과 RuntimeLogger 의 스트림이 **함께** 살아남으므로
        ///    "열려 있다고 판단했는데 실제로는 닫혀 있다" 는 어긋남은 생기지 않는다.)
        /// </summary>
        private static bool _initialized;

        /// <summary>이미 로그 배선이 켜져 있는지(디버깅·검증용).</summary>
        public static bool IsInitialized => _initialized;

        // 두 필드를 #if 로 갈라 선언하는 이유:
        //   해당 환경에서 쓰이지 않는 필드를 남겨 두면
        //   "대입은 하는데 아무도 읽지 않는 필드" 라는 컴파일러 경고가 뜬다.
        //   등록하는 sink 가 환경마다 하나뿐이므로 필드도 하나만 존재하게 만든다.

#if UNITY_EDITOR
        /// <summary>에디터 전용 파일 로그 sink. 빌드에서는 아예 선언되지 않는다.</summary>
        private static FileSink _logFileSink;
#else
        /// <summary>빌드 전용 콘솔 로그 sink. 에디터에서는 아예 선언되지 않는다.</summary>
        private static ConsoleSink _logConsoleSink;
#endif

        /// <summary>
        /// 전역 로그 훅이 직전에 전달한 메시지(중복 수집 방지용).
        /// 우리가 남긴 로그가 훅으로 되돌아오는 경우를 걸러 낸다.
        /// 자세한 이유는 OnUnityLogMessageReceived() 주석 참조.
        /// </summary>
        private static string _lastHookCondition;

        /// <summary>
        /// 전역 예외 훅이 직전에 전달한 스택 트레이스(중복 수집 방지용).
        /// _lastHookCondition 과 짝으로 비교한다.
        /// </summary>
        private static string _lastHookStackTrace;

        // ────────────────────────────────────────────────────────────────────
        // 스팸 억제(스로틀) 상태 — 되먹임 방어와는 목적이 다르다
        //
        //   되먹임 방어(아래 방어 1~3) : "우리가 만든 출력을 우리가 다시 줍는 것" 을 막는다.
        //   스로틀(여기)             : "남이 매 프레임 뱉는 같은 오류" 가 파일을 뒤덮는 것을 막는다.
        //
        //   왜 필요한가: 엔진 오류는 Update 안에서 나면 **매 프레임 반복**된다.
        //   그리고 수집된 줄은 그때마다 파일에 즉시 기록된다(RuntimeLogger 의 AutoFlush=true).
        //   즉 파일 비대화와 프레임당 디스크 I/O 가 함께 온다.
        //   스팸은 정작 필요한 줄을 묻어 버린다(LogRules.md 1.14 금지 8 의 취지).
        // ────────────────────────────────────────────────────────────────────

        /// <summary>같은 메시지를 다시 통과시키기까지 기다리는 시간(초).</summary>
        private const double ThrottleWindowSeconds = 1.0;

        /// <summary>
        /// 스로틀 표의 최대 항목 수.
        ///
        /// 상한을 두는 이유(중요):
        ///   메시지에 좌표·Id 가 섞이면 **매번 다른 문자열**이 들어온다.
        ///   상한이 없으면 이 표가 끝없이 커져 **로그 시스템 자신이 메모리 누수의 원인**이 된다.
        ///   "로그 때문에 게임이 멈추면 본말전도" (LogRules.md 1.8).
        /// </summary>
        private const int ThrottleTableCapacity = 32;

        /// <summary>
        /// 훅이 수집한 메시지(condition)별 마지막 통과 시각과 그 뒤 억제된 횟수.
        /// 키를 condition 문자열로 잡는 이유:
        ///   같은 자리에서 반복되는 엔진 오류는 condition 이 동일하다.
        ///   stackTrace 는 여러 줄이라 비교 비용이 크고, 같은 사건인데도 프레임마다 달라질 여지가 있다.
        /// </summary>
        private static readonly System.Collections.Generic.Dictionary<string, ThrottleEntry> _throttleTable
            = new System.Collections.Generic.Dictionary<string, ThrottleEntry>();

        /// <summary>
        /// 시간 측정용 시계. DateTime 대신 Stopwatch 를 쓰는 이유는
        /// 사용자가 시스템 시각을 바꾸거나 서머타임이 적용돼도 값이 뒤로 가지 않기 때문이다(단조 증가).
        /// </summary>
        private static readonly System.Diagnostics.Stopwatch _throttleClock
            = System.Diagnostics.Stopwatch.StartNew();

        /// <summary>
        /// 스로틀 표의 한 칸. 클래스(참조 타입)로 둔 이유는
        /// 딕셔너리에서 꺼낸 뒤 그 자리에서 값을 고칠 수 있어야 하기 때문이다
        /// (구조체였다면 복사본이 고쳐져 표에 반영되지 않는다).
        /// </summary>
        private sealed class ThrottleEntry
        {
            /// <summary>이 메시지를 마지막으로 통과시킨 시각(초, Stopwatch 기준).</summary>
            public double LastPassedSeconds;

            /// <summary>마지막 통과 이후 스로틀이 걸러 낸 횟수. 다음 통과 줄에 Suppressed= 로 함께 남긴다.</summary>
            public int SuppressedCount;
        }

        // ====================================================================
        // 공개 API — 부트스트래퍼가 호출하는 유일한 진입점
        // ====================================================================

        /// <summary>
        /// GameLog 에 sink 를 등록하고, 전역 미처리 예외 훅과 종료 훅을 건다.
        /// **이미 켜져 있으면 아무 일도 하지 않는다(멱등).**
        ///
        /// 호출 위치: 각 씬 부트스트래퍼의 Awake() **가장 앞줄**.
        ///   (LoginBootstrapper.Awake / GameBootstrapper.Awake)
        ///   가장 앞에 두는 이유는 그 뒤에 일어나는 모든 초기화를 로그가 관측할 수 있어야 하기 때문이다.
        ///
        /// 어느 씬에서 게임을 시작하든 "가장 먼저 뜬 부트스트래퍼" 하나만 실제로 열고,
        /// 그 뒤 씬 전환으로 다시 호출되는 것들은 전부 첫 줄에서 되돌아간다.
        /// 그래서 씬을 오가도 파일 세션이 끊기지 않는다.
        /// </summary>
        public static void EnsureInitialized()
        {
            // ── 멱등 가드 ──
            //   씬 전환 때마다 다시 여는 것을 막는 핵심 한 줄이다.
            //   이것이 없으면 아래 GameLog.ClearSinks() 가 다시 돌아
            //   앞 씬이 등록해 둔 sink 가 목록에서 통째로 빠지고,
            //   RuntimeLogger 가 앞 세션의 스트림을 닫아 버린다(파일 상단 사고 시나리오).
            if (_initialized) return;

            // 플래그를 "실제 작업 전에" 세운다.
            //   아래 초기화 도중에 로그나 예외가 발생해 이 메서드로 되돌아 들어오더라도
            //   두 번 열리지 않게 하기 위해서다(재진입 방어).
            _initialized = true;

            // 이전 세션의 sink 를 먼저 비운다.
            // 에디터의 도메인 리로드 직후에는 "이미 닫힌 파일" 을 붙잡고 있는
            // 옛 sink 가 목록에 남아 있을 수 있고, 그대로 두면 로그가 조용히 사라진다.
            //
            // ⚠️ 이 호출은 반드시 멱등 가드 **뒤**에 있어야 한다.
            //    가드 앞에 두면 씬이 바뀔 때마다 sink 목록이 비워져 로그가 유실된다.
            Hexiege.Application.GameLog.ClearSinks();

#if UNITY_EDITOR
            // ── 에디터: 파일 sink 하나만 등록한다 ──
            //   FileSink 는 RuntimeLogger 를 재사용하는데, RuntimeLogger 는 파일과 콘솔에
            //   동시에 출력한다. 따라서 ConsoleSink 를 함께 등록하면 콘솔에 같은 줄이 두 번 찍힌다.
            _logFileSink = new FileSink();

            // 세션을 여닫는 주체는 오직 이 클래스다(LogRules.md 1.10 — 세션 소유권).
            //
            // 파일명에 역할(host/client)이 들어가지 않는 이유:
            //   ① 이 시점(Awake)에는 NGO 가 아직 연결되지 않아 host/client 를 알 수 없다.
            //      이 프로젝트의 멀티 테스트 구성은 "에디터 1개 + 실기기 빌드 1개"이고,
            //      어느 쪽이 host 가 될지는 정해져 있지 않다.
            //   ② 이 FileSink 경로는 #if UNITY_EDITOR 안에 있다. 개발 Android 파일은 앱 전용 run 폴더다.
            //      에디터 프로세스가 여러 개인 경우(MPPM 가상 플레이어)는 역할이 아니라
            //      프로세스(플레이어)별로 파일이 갈린다 — 메인 RuntimeLog.txt, 가상 RuntimeLog.<PlayerN>.txt.
            //   → 그래서 파일 이름에 역할은 들어가지 않고,
            //     역할은 NetworkCombatController.OnNetworkSpawn 이 역할 확정 시점에
            //     "Role=host / Role=client" 로그 한 줄로 남긴다(LogRules.md 1.4 / 1.10).
            //   [2026-12-08 이전 전제 — MPPM 도입으로 사실이 아니게 됨]
            //     「이 에디터 경로의 작성 프로세스는 에디터 1개뿐이라 역할별 파일이 충돌하지 않는다.」
            //     「그래서 파일은 RuntimeLog.txt 하나이고,」
            _logFileSink.BeginSession();

            Hexiege.Application.GameLog.AddSink(_logFileSink);

            // [2026-12-08 — MPPM 도입] sink 를 등록한 "직후" 에 어떤 파일을 열었는지 진단 로그를 남긴다.
            //   BeginSession 안에서는 sink 가 아직 등록되기 전이라 그 줄이 파일에 들어가지 않기 때문이다.
            //   (Diag=mppm-adoption — MppmLogFile / MppmProfile)
            _logFileSink.ReportSessionFile();
#else
            // ── 빌드(실기기): 콘솔 sink 하나만 등록한다 ──
            //   Development Android만 아래에서 파일 보존을 먼저 켠다. 나머지 빌드는 기존 Logcat 경로다.
            //   ConsoleSink 하나만 등록하므로 파일 기록과 중복 콘솔 여부도 호출당 한 번 결정한다.
#if UNITY_ANDROID && DEVELOPMENT_BUILD
            // 개발 Android만 전체 원문을 고유 run 폴더에 보존한다. 씬 변경으로 다시 열지 않는다.
            RuntimeLogger.BeginDeviceArchive(System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "DevelopmentLogs"));
            DevelopmentLogRetention.Schedule(System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "DevelopmentLogs"),
                RuntimeLogger.CurrentDeviceArchivePath);
#endif
            _logConsoleSink = new ConsoleSink();
            Hexiege.Application.GameLog.AddSink(_logConsoleSink);
#endif

            // ── 전역 미처리 예외 수집 (LogRules.md 1.9) ──
            //   아무리 규율을 지켜도 try-catch 를 두지 않은 자리는 남고,
            //   실제 크래시는 대개 그런 자리에서 난다.
            //   등록(+=)과 해제(-=)를 반드시 짝으로 맞춘다 —
            //   해제하지 않으면 에디터의 도메인 리로드/씬 재진입 때마다 핸들러가 중복 등록되어
            //   같은 예외가 2번, 3번... 계속 늘어난 횟수만큼 기록된다.
            //
            //   ⚠️ Application 은 완전 수식한다(파일 상단 "이름 충돌 주의" 참조).
            UnityEngine.Application.logMessageReceived += OnUnityLogMessageReceived;

            // ── 종료 시 1회 정리 (이 작업의 핵심 — "닫는 쪽은 하나") ──
            //   예전에는 GameBootstrapper.OnDestroy 에서 닫았다. 그런데 OnDestroy 는
            //   **씬이 언로드될 때마다** 불리므로, 씬을 옮기는 것만으로 파일이 닫혀 버린다.
            //   그러면 로그인 → 로비 → 전투를 한 파일로 잇겠다는 목적 자체가 깨진다.
            //   그래서 정리 시점을 "앱이 끝날 때" 로 옮겼다.
            UnityEngine.Application.quitting += Shutdown;

#if UNITY_EDITOR
            // ── 에디터 보조 배선 ──
            //   UnityEngine.Application.quitting 이 에디터에서 플레이 모드를 멈출 때도
            //   반드시 발생하는지를 이 코드베이스만으로는 단정할 수 없다(선례 0건).
            //   발생하지 않으면 파일 스트림이 닫히지 않은 채 남는다.
            //   그래서 에디터에서는 "플레이 모드가 완전히 끝나고 편집 모드로 돌아온 시점" 에도
            //   한 번 더 정리를 시도한다. Shutdown() 은 멱등이라 둘 다 불려도 안전하다.
            //
            //   ExitingPlayMode 가 아니라 EnteredEditMode 를 고른 이유:
            //     ExitingPlayMode 는 오브젝트들의 OnDestroy 보다 앞설 수 있어,
            //     종료 과정에서 남는 로그를 놓칠 위험이 있다.
            //     EnteredEditMode 는 정리가 모두 끝난 뒤라 그럴 일이 없다.
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
#endif
        }

        // ====================================================================
        // 정리 — 외부에서 호출하지 않는다 (닫는 주체를 하나로 못 박기 위해 private)
        // ====================================================================

        /// <summary>
        /// 전역 예외 훅을 해제하고, 파일 세션을 닫고, 등록한 sink 를 뺀다.
        /// 앱/플레이 모드 종료 시 1회만 실행된다. 여러 경로에서 불려도 안전하다(멱등).
        ///
        /// private 인 이유:
        ///   "닫는 주체는 하나" 라는 규칙을 코드로 못 박기 위해서다.
        ///   외부에서 임의로 닫을 수 있게 열어 두면, 예전처럼 씬 전환 시점에 닫는 코드가
        ///   다시 생겨나 같은 사고가 반복된다.
        /// </summary>
        private static void Shutdown()
        {
            // 이미 정리됐거나 애초에 켠 적이 없으면 아무 일도 하지 않는다.
            if (!_initialized) return;

            // 훅부터 뗀다. 이 뒤로는 되먹임 걱정 없이 정리 작업을 진행할 수 있다.
            UnityEngine.Application.logMessageReceived -= OnUnityLogMessageReceived;

            // 등록(+=)과 해제(-=)는 언제나 짝으로 맞춘다.
            UnityEngine.Application.quitting -= Shutdown;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
#endif

#if UNITY_EDITOR
            if (_logFileSink != null)
            {
                Hexiege.Application.GameLog.RemoveSink(_logFileSink);

                // 자기가 연 세션만 자기가 닫는다(FileSink 내부 소유권 가드).
                _logFileSink.EndSession();
                _logFileSink = null;
            }
#else
            if (_logConsoleSink != null)
            {
                Hexiege.Application.GameLog.RemoveSink(_logConsoleSink);
                _logConsoleSink = null;
            }
#if UNITY_ANDROID && DEVELOPMENT_BUILD
            RuntimeLogger.EndSession();
#endif
#endif

            // 훅 중복 방지용 캐시도 비운다.
            // 다음 플레이에서 "직전 예외" 로 남은 옛 문자열과 비교되는 일이 없도록 한다.
            _lastHookCondition = null;
            _lastHookStackTrace = null;

            // 스로틀 표도 비운다.
            //   ① 다음 플레이가 지난 플레이의 "마지막 통과 시각" 을 물려받아
            //      첫 오류 한 건이 조용히 억제되는 일을 막는다.
            //   ② 문자열을 붙잡고 있을 이유가 없으므로 메모리도 함께 놓아 준다.
            _throttleTable.Clear();

            // 마지막에 내린다. 다시 EnsureInitialized() 가 불리면 정상적으로 새로 열 수 있다.
            _initialized = false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// 에디터 플레이 모드 상태 변화 콜백(보조 배선).
        /// 플레이 모드가 끝나 편집 모드로 돌아온 시점에 정리를 한 번 더 시도한다.
        /// </summary>
        /// <param name="state">플레이 모드 상태 변화 종류.</param>
        private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state != UnityEditor.PlayModeStateChange.EnteredEditMode) return;

            // quitting 이 이미 정리를 마쳤다면 Shutdown() 첫 줄에서 그대로 되돌아간다.
            Shutdown();
        }
#endif

        // ====================================================================
        // 전역 미처리 예외 훅
        // ====================================================================

        /// <summary>
        /// UnityEngine.Application.logMessageReceived 콜백.
        /// 계측하지 않은 곳에서 터진 **미처리 예외**와, 엔진·플러그인이 스스로 뱉는 **오류(Error)** 를
        /// GameLog 로 끌어온다.
        ///
        /// ── 여기서 무한 루프가 나는 구조 (이 구현에서 가장 위험한 지점) ──────────
        ///   이 훅은 Debug.Log 계열이 호출될 때마다 되불린다.
        ///   그런데 GameLog 의 sink 도 결국 Debug.Log 계열을 호출한다.
        ///   따라서 아무 방어 없이 이 훅에서 GameLog 를 호출하면
        ///
        ///       훅 → GameLog → sink → Debug.LogError → 훅 → GameLog → sink → ...
        ///
        ///   이 고리가 끝없이 돌아 스택이 터지고 앱이 죽는다.
        ///   로그 시스템이 크래시를 기록하는 대신 크래시의 **원인**이 되는 것이다.
        ///   그래서 방어를 **네 겹** 둔다(아래 1 · 1-b · 2 · 3). 그 뒤에 스팸 억제(스로틀)가 한 번 더 걸린다.
        /// </summary>
        /// <param name="condition">로그 메시지(예외 메시지 또는 오류 문구).</param>
        /// <param name="stackTrace">스택 트레이스(여러 줄).</param>
        /// <param name="type">로그 종류. 예외(Exception)와 오류(Error)만 수집한다.</param>
        private static void OnUnityLogMessageReceived(string condition, string stackTrace, UnityEngine.LogType type)
        {
            // ── 방어 1: 예외(Exception)와 오류(Error)만 수집한다 ──
            //   Log(일반) / Warning / Assert 는 여기서 걸러 낸다.
            //   → 되먹임 고리가 만들어질 수 있는 표면 자체를 줄인다.
            //
            //   Assert 를 넣지 않는 이유:
            //     Debug.Assert 는 UNITY_ASSERTIONS(에디터·개발 빌드)에서만 살아 있어
            //     릴리스 빌드에서는 발화 자체가 불가능하다. 이 수집의 목적인 「라이브 운영 지표」에
            //     기여할 수 있는 양이 원리적으로 0이다. (실제 사용처도 현재 0건이다.)
            //
            //   ⚠️ 2026-08-18 변경 — 예전에는 Exception 만 수집했다. 그 판단이 틀렸던 것이 아니라
            //      **전제가 바뀌었다.** 되돌리기 전에 반드시 읽을 것:
            //        · 당시 근거는 "우리 코드가 Debug.LogError 로 남긴 로그를 훅이 다시 주우면
            //          같은 사건이 두 번 집계된다" 였다. 그때는 프로젝트 코드가 raw Debug.LogError 를
            //          널리 쓰고 있었기 때문에 옳은 판단이었다.
            //        · 그 뒤 누적 386건의 GameLog 이관이 끝나 **게임 런타임 코드의 raw 호출이 0건**이 되었다.
            //          지금 남은 Debug.LogError 는 로그 시스템 자신의 출력뿐이고,
            //          그것은 「이중 집계」가 아니라 「되먹임」 문제이며 방어 1-b·2 가 담당한다.
            //        · 반대로 엔진·NGO·플러그인이 내는 오류는 통째로 유실되고 있었다.
            //          (실측: 753줄짜리 실기 로그에 [ERROR] 가 0건. 그 사이 콘솔에는 RPC 오류가 나 있었다.)
            //      즉 이 조건을 원래대로 좁히면 **엔진 계층의 오류가 다시 전부 사라진다.**
            if (type != UnityEngine.LogType.Exception && type != UnityEngine.LogType.Error) return;

            // ── 방어 1-b: RuntimeLogger 가 지금 콘솔로 출력하는 중이면 무시한다 ──
            //   우리 로그 시스템은 "오류를 남기는 방식" 자체가 Debug.LogError 호출이다.
            //   그래서 Error 를 수집하기로 한 이상, 우리 자신의 출력을 확실히 알아볼 표식이 필요하다.
            //   RuntimeLogger 가 콘솔 출력 구간에서만 드는 플래그가 그 표식이다.
            //
            //   방어 2(GameLog.IsEmitting)만으로 부족한 이유:
            //     LogRules.md 1.11 은 축 B 「임시」 로그에 대해 RuntimeLogger 직접 호출을 허용한다.
            //     그 경로는 GameLog 를 거치지 않아 IsEmitting 이 거짓이다(= 구멍).
            //     플래그를 출력하는 코드 바로 옆에 두면 GameLog 경유와 직접 호출을 한꺼번에 덮는다.
            if (RuntimeLogger.IsEmittingToConsole) return;

            // ── 방어 2: 재진입 가드 ──
            //   GameLog 가 sink 로 내보내는 도중이라면, 지금 들어온 이 줄은
            //   우리 자신이 방금 만든 출력(예: ConsoleSink 의 Debug.LogException)이 되돌아온 것이다.
            //   즉시 반환해 고리를 끊는다.
            //   (GameLog.Emit 안에도 같은 취지의 가드가 있다 — 방어를 한 겹만 두지 않는다.)
            if (Hexiege.Application.GameLog.IsEmitting) return;

            // ── 방어 3: 직전과 동일한 메시지면 무시한다 ──
            //   훅 전달이 혹시라도 즉시(동기)가 아니라 나중에 이루어지는 경우,
            //   방어 2 의 플래그가 이미 내려가 있어 같은 줄을 다시 받을 수 있다.
            //   메시지 + 스택이 직전과 똑같으면 우리가 되쏜 것으로 보고 버린다.
            //
            //   ⚠️ 이 방어는 **우리 자신의 출력에 대해서는 기대할 수 없다.**
            //      우리가 만드는 줄에는 [HH:mm:ss.fff] 처럼 밀리초까지 들어간 시각이 붙어
            //      메아리마다 문자열이 달라지기 때문이다. 그래서 방어 1-b 를 따로 둔 것이다.
            //      이 방어가 실제로 잡는 것은 "형식이 그대로 유지되는 남의 출력" 이다.
            if (condition == _lastHookCondition && stackTrace == _lastHookStackTrace) return;

            _lastHookCondition = condition;
            _lastHookStackTrace = stackTrace;

            // ── 스팸 억제(스로틀) ──
            //   여기까지 온 줄은 "우리 것이 아니고, 직전과도 다른" 진짜 수집 대상이다.
            //   그런데 엔진 오류는 Update 안에서 나면 매 프레임 반복되므로 한 번 더 조인다.
            if (!TryPassThrottle(condition, out int suppressedCount)) return;

            // 수집한 종류에 따라 이벤트 키를 가른다(LogRules.md 1.5).
            //   Exception → 흐름이 끊긴 미처리 예외
            //   Error     → 흐름은 그대로 진행되는 엔진 계층 오류
            //   두 키를 섞으면 "크래시 건수" 지표가 크래시 아닌 사건으로 부풀어 못 쓰게 된다.
            bool isException = type == UnityEngine.LogType.Exception;
            Hexiege.Application.LogEvent logEvent = isException
                ? Hexiege.Application.LogEvent.UnhandledException
                : Hexiege.Application.LogEvent.UnhandledEngineError;
            string headline = isException ? "미처리 예외" : "엔진 계층 오류";

            // 운영 로그로 남긴다 — 둘 다 정확히 "플레이어 기기에서만 벌어지고,
            // 이 로그가 없으면 추적할 수단이 없는" 사건이다(LogRules.md 1.2 축 B).
            //
            // 스택을 message 뒤에 줄바꿈으로 붙이는 이유:
            //   여기서는 Exception 객체가 아니라 문자열만 전달받으므로 예외 오버로드를 쓸 수 없다.
            //   스택을 key=value 자리에 넣으면 여러 줄·쉼표 때문에 구조화 필드가 깨지므로
            //   메시지 쪽에 붙인다(LogRules.md 1.4 — 자유 문장은 메시지에).
            //
            // Source= 는 예전 그대로 둔다. LogType= 같은 잉여 필드는 두지 않는다 —
            //   이벤트 키가 이미 둘을 가르고 있어 집계에서 아무 질문에도 답하지 않기 때문이다.
            //
            // className 이 GameBootstrapper 가 아니라 이 클래스인 이유:
            //   훅의 소유자가 여기로 옮겨 왔기 때문이다. Infrastructure 인 이 파일이
            //   Bootstrap 레이어의 GameBootstrapper 를 참조하면 의존 방향이 거꾸로 뒤집힌다.
            Hexiege.Application.GameLog.Ops.Error(
                logEvent,
                "Runtime",
                nameof(LogSessionOwner),
                $"{headline}: {condition}\n{stackTrace}",
                $"Source=UnityLogHook, Suppressed={suppressedCount}");
        }

        /// <summary>
        /// 같은 메시지가 짧은 시간에 몰려 들어오는 것을 걸러 낸다(스팸 억제).
        /// 같은 condition 은 1초에 한 건만 통과시키고, 그 사이에 들어온 것들은 횟수만 세어 둔다.
        ///
        /// 왜 "버리기만" 하지 않고 횟수를 세는가:
        ///   억제했다는 사실 자체가 사라지면 "그 오류가 몇 번 났는가" 를 영원히 알 수 없다.
        ///   그래서 다음에 통과하는 줄에 Suppressed=n 으로 함께 남긴다.
        ///   n 은 숫자라서 서버 집계에서 그대로 쓸 수 있다(LogRules.md 1.4).
        ///
        /// ⚠️ 이 값이 세는 것은 **이 스로틀이 걸러 낸 횟수뿐**이다.
        ///    바로 앞의 방어 3(직전과 동일하면 무시)이 이미 버린 줄은 여기까지 오지 않으므로 세지 않는다.
        ///    즉 Suppressed 는 "실제 발생 횟수" 의 하한이지 정확한 발생 횟수가 아니다.
        ///
        /// ⚠️ [Conditional] 을 붙이지 않는다. 이것은 로그 시스템 본체 코드이고,
        ///    릴리스에서 사라지면 정작 스팸이 문제가 되는 환경에서 억제가 없어진다.
        /// </summary>
        /// <param name="condition">훅이 전달한 메시지 문자열(스로틀 판정 키).</param>
        /// <param name="suppressedCount">
        /// 통과하는 경우, 마지막 통과 이후 이 스로틀이 걸러 낸 횟수. 통과하지 못하면 0.
        /// </param>
        /// <returns>이번 줄을 기록해도 되면 true, 걸러야 하면 false.</returns>
        private static bool TryPassThrottle(string condition, out int suppressedCount)
        {
            suppressedCount = 0;

            // 키가 null 이면 딕셔너리에 넣을 수 없다. 이런 줄은 억제하지 않고 그대로 통과시킨다
            //   (수집을 놓치는 것보다 한 줄 더 남는 편이 낫다).
            if (condition == null) return true;

            double now = _throttleClock.Elapsed.TotalSeconds;

            if (_throttleTable.TryGetValue(condition, out ThrottleEntry entry))
            {
                // 아직 창(1초) 안이면 통과시키지 않고 횟수만 올린다.
                if (now - entry.LastPassedSeconds < ThrottleWindowSeconds)
                {
                    entry.SuppressedCount++;
                    return false;
                }

                // 창이 지났다 — 통과시키면서, 그동안 억제한 횟수를 함께 넘겨 준다.
                suppressedCount = entry.SuppressedCount;
                entry.SuppressedCount = 0;
                entry.LastPassedSeconds = now;
                return true;
            }

            // ── 처음 보는 메시지 ──
            //   표가 상한에 닿았으면 **통째로 비우고 다시 시작**한다.
            //
            //   왜 "가장 오래된 것 제거(LRU)" 가 아닌가:
            //     가장 오래된 항목을 찾으려면 순서 정보를 따로 유지하거나 표 전체를 훑어야 한다.
            //     이 메서드는 오류가 쏟아지는 상황에서 매 프레임 여러 번 불릴 수 있는 자리라
            //     그런 비용을 지고 싶지 않다.
            //   왜 "새 항목 무시(= 스로틀 없이 통과)" 가 아닌가:
            //     그러면 상한을 넘긴 뒤 들어오는 새 오류가 전부 억제 없이 통과해
            //     정작 상한을 둔 목적(스팸 방지)이 사라진다.
            //   통째로 비우기의 대가는 "그 순간 쌓여 있던 Suppressed 카운트를 잃고,
            //     직후 한 번씩은 다시 통과한다" 는 것뿐이다. 스스로 회복되는 성질의 손해라 받아들인다.
            if (_throttleTable.Count >= ThrottleTableCapacity)
            {
                _throttleTable.Clear();
            }

            _throttleTable[condition] = new ThrottleEntry
            {
                LastPassedSeconds = now,
                SuppressedCount = 0
            };
            return true;
        }
    }
}
