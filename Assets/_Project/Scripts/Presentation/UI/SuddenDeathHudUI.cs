// ============================================================================
// SuddenDeathHudUI.cs
// 경기 시간 판정(10분 70% · 서든데스 · 12분 강제 판정)을 화면에 보여 주는 HUD 연출.
//
// [무엇을 하나 — 초급 개발자용 설명]
//   판정 자체는 NetworkGameEndController(Host)가 이미 한다. 이 스크립트는 그 결과를 "읽어서 보여 주기만" 한다.
//   판정 규칙 · 시각 · 승패에는 전혀 손대지 않는다.
//   화면에 보이는 것은 다섯 가지다. (2026-12-20 사용자 결정 「C안」 — 가운데를 가리지 않도록 왼쪽 위 줄에 합쳤다)
//     ① 점유율 게이지 줄 : 왼쪽 위 StatsPanel 안, 인구 줄 아래. 멀티 경기 중에는 파랑/빨강 타일 수 두 줄 대신
//                       「파랑 수 · 작은 게이지 · 빨강 수」 한 줄이 보인다. 파랑은 왼쪽부터, 빨강은 오른쪽부터
//                       각 팀이 가진 타일 비율만큼 찬다. 분모는 중립 타일까지 포함한 맵 전체 타일 수다(판정과 같은 기준).
//                       싱글플레이에서는 원래 두 줄이 그대로 보인다.
//     ② 70% 핀 2개   : 파란 머리 핀 = 파랑이 여기까지 차면 이긴다(왼쪽에서 70% 지점).
//                       빨간 머리 핀 = 빨강이 여기까지 차면 이긴다(오른쪽에서 70% = 왼쪽에서 30% 지점).
//                       게이지가 작아 휴대폰에서 잘 보이도록 핀을 게이지보다 크게 두고, 게이지 안에 흰 눈금선을 함께 긋는다.
//     ③ 남은 시간 줄 : 골드 줄 위. 서든데스 전에는 「서든데스까지 남은 시간」(흰색),
//                       서든데스 중에는 「경기 종료(강제 판정)까지 남은 시간」(빨간색). 모래시계 아이콘과 함께 보인다.
//                       (2026-12-20 사용자 요청 「좌측위 골드위에 타이머도 표시해줘야할거같아 서든데스까지얼마나남았는지 알수잇게」)
//     ④ 경고 띠      : 체크포인트(기본 10분) 30초 전에 「서든데스 30초 전!」을 잠깐 띄운다(경기당 1번).
//     ⑤ 빨간 테두리   : 서든데스 동안 화면 가장자리 빨간 그라데이션이 밝아졌다 어두워지기를 반복한다.
//
// [값은 어디서 읽나]
//   - 경과 시간 · 서든데스 여부 : MatchClockState(Host 가 재고 Client 에 전파한 표시용 값).
//   - 체크포인트 · 강제 판정 시각 : MatchTimeJudgment.CheckpointSec / ForcedSec(테스트용 단축값 포함).
//   - 타일 수 : GameServicesLocator 의 HexGrid(판정 코드와 같은 함수 CountTilesOwnedBy · Tiles.Count).
//               Client 의 그리드도 NetworkTileSync 로 Host 와 같은 소유 상태를 받는다.
//
// [언제 보이나]
//   MatchClockState.IsRunning 이 true 일 때만(= 멀티 경기 타이머가 돌 때만) 게이지 줄 · 남은 시간 줄이 보인다.
//   지금 main 은 싱글플레이(AI 대전)에 시간 판정을 적용하지 않으므로, 싱글에서는 이 HUD 도 전부 숨는다.
//   (싱글 적용 여부는 사용자 결정 대기 — 2026-12-20)
//
// [씬 배치] Game.unity
//   [UI]/SafeAreaContainer/GameHUD/SuddenDeathHud    ← 이 스크립트만 붙은 빈 오브젝트(그림 없음)
//   [UI]/SafeAreaContainer/GameHUD/StatsPanel/TimerRow     ← 남은 시간 줄(골드 줄을 본떠 만듦, 처음엔 꺼져 있음)
//   [UI]/SafeAreaContainer/GameHUD/StatsPanel/TileGaugeRow ← 게이지 줄(처음엔 꺼져 있음). 켜질 때 BlueRow · RedRow 를 끈다
//   [UI]/SafeAreaContainer/SuddenDeathWarning        ← 경고 띠(CanvasGroup, 처음엔 꺼져 있음)
//   [UI]/SuddenDeathBorder                           ← 빨간 테두리(SafeArea 밖까지 덮으려고 Canvas 바로 아래, 처음엔 꺼져 있음)
//   씬은 메뉴 스크립트 없이 직접 배치했다. 참조가 비어 있으면 그 부분만 조용히 건너뛴다.
//
// task: Assets/_Project/Docs/_Tasks/2026-12-20/14_12_suddendeath-hud-hookup/Plan.md
// Presentation 레이어 — Unity 의존(MonoBehaviour). Unity.Netcode 참조 없음.
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Hexiege.Domain;
using Hexiege.Application;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 시간 판정 HUD(점유율 게이지 · 70% 핀 · 타이머 · 30초 전 경고 · 서든데스 테두리).
    /// 판정은 하지 않고 MatchClockState · HexGrid 값을 읽어 보여 주기만 한다.
    /// </summary>
    public sealed class SuddenDeathHudUI : MonoBehaviour
    {
        // ====================================================================
        // 상수
        // ====================================================================

        /// <summary>로그 카테고리 · 태그 · 개정 번호(진단 로그 검색용).</summary>
        private const string LogSystem = "UI";
        private const string LogTag = "[SDHUD-1220]";
        // 3 = 2026-12-24 남은 시간 글자의 줄 수 기록(Event=CountdownLines) 추가
        //     task: Assets/_Project/Docs/_Tasks/2026-12-24/13_30_timer-wrap-lobby-404/Plan.md
        private const int DiagRev = 3;

        /// <summary>
        /// Client 의 표시용 경과 시간은 Host 보다 최대 1초 정도 늦을 수 있다(0.5초마다 전파 + 이어 붙이기).
        /// 서든데스 진입 알림(ClientRpc)이 먼저 와도 표시가 바로 바뀌도록, 체크포인트보다 이만큼 이르면
        /// 서든데스 표시를 허용한다. 재경기 때 이전 경기의 서든데스 상태가 남아 있어도(경과 시간이 작으면)
        /// 서든데스로 보이지 않게 막는 역할도 한다.
        /// </summary>
        private const double SuddenDeathDisplayToleranceSec = 2d;

        // ====================================================================
        // Inspector 참조 — Game.unity 에 직접 연결
        // ====================================================================

        [Header("보이기/숨기기 묶음")]
        [Tooltip("게이지 줄(StatsPanel 안). 멀티 경기 타이머가 돌 때만 켠다. " +
                 "StatsPanel 의 세로 정렬(VerticalLayoutGroup)은 꺼진 줄을 건너뛰므로 켜고 끄는 대로 줄이 자리를 잡는다.")]
        [SerializeField] private GameObject _content;

        [Tooltip("게이지 줄이 보이는 동안 숨길 줄들(파랑/빨강 타일 수 두 줄). 게이지 줄이 같은 정보를 담기 때문이다. " +
                 "멀티 경기 타이머가 꺼지면(싱글플레이 · 경기 밖) 다시 켠다. 글자 갱신은 GameHudUI 가 계속 한다.")]
        [SerializeField] private GameObject[] _rowsHiddenWhileRunning;

        [Header("점유율 게이지")]
        [Tooltip("파란 채움 막대. 앵커 오른쪽 끝(anchorMax.x)을 파랑 비율로 바꾼다.")]
        [SerializeField] private RectTransform _blueFill;

        [Tooltip("빨간 채움 막대. 앵커 왼쪽 끝(anchorMin.x)을 1 - 빨강 비율로 바꾼다.")]
        [SerializeField] private RectTransform _redFill;

        [Tooltip("파란 머리 핀(파랑 승리선). 왼쪽에서 70% 지점에 놓는다.")]
        [SerializeField] private RectTransform _bluePin;

        [Tooltip("빨간 머리 핀(빨강 승리선). 오른쪽에서 70%(= 왼쪽에서 30%) 지점에 놓는다.")]
        [SerializeField] private RectTransform _redPin;

        [Tooltip("파랑 승리선 눈금(게이지 안의 흰 세로선). 핀과 같은 자리에 놓는다.")]
        [SerializeField] private RectTransform _blueTick;

        [Tooltip("빨강 승리선 눈금(게이지 안의 흰 세로선). 핀과 같은 자리에 놓는다.")]
        [SerializeField] private RectTransform _redTick;

        [Tooltip("게이지 왼쪽의 파랑 타일 수 글자.")]
        [SerializeField] private TextMeshProUGUI _blueCountText;

        [Tooltip("게이지 오른쪽의 빨강 타일 수 글자.")]
        [SerializeField] private TextMeshProUGUI _redCountText;

        [Header("왼쪽 위 남은 시간 줄 (골드 줄 위)")]
        [Tooltip("StatsPanel 맨 위의 남은 시간 줄 전체. 멀티 경기 타이머가 돌 때만 켠다. " +
                 "StatsPanel 의 세로 정렬(VerticalLayoutGroup)은 꺼진 줄을 건너뛰므로, 꺼져 있으면 골드 줄이 원래 자리에 온다.")]
        [SerializeField] private GameObject _countdownRow;

        [Tooltip("남은 시간 글자. 서든데스 전에는 서든데스까지, 서든데스 중에는 경기 종료까지 남은 시간.")]
        [SerializeField] private TextMeshProUGUI _countdownText;

        [Tooltip("서든데스 전 남은 시간 글자 색.")]
        [SerializeField] private Color _countdownNormalColor = Color.white;

        [Tooltip("서든데스 중 남은 시간 글자 색.")]
        [SerializeField] private Color _countdownSuddenDeathColor = new Color(1f, 0.33f, 0.28f, 1f);

        [Header("30초 전 경고 띠")]
        [Tooltip("경고 띠 전체의 CanvasGroup. 알파로 서서히 나타났다 사라진다.")]
        [SerializeField] private CanvasGroup _warningGroup;

        [Tooltip("체크포인트 몇 초 전에 띄울지.")]
        [SerializeField] private float _warningLeadSec = 30f;

        [Tooltip("경고 띠가 보이는 전체 시간(초). 나타나기 · 사라지기 시간을 포함한다.")]
        [SerializeField] private float _warningShowSec = 3f;

        [Tooltip("나타나는 데 걸리는 시간(초).")]
        [SerializeField] private float _warningFadeInSec = 0.25f;

        [Tooltip("사라지는 데 걸리는 시간(초).")]
        [SerializeField] private float _warningFadeOutSec = 0.5f;

        [Header("서든데스 테두리")]
        [Tooltip("화면 가장자리 빨간 그라데이션 이미지.")]
        [SerializeField] private Image _borderImage;

        [Tooltip("밝아졌다 어두워지는 한 번의 주기(초).")]
        [SerializeField] private float _borderPulsePeriodSec = 1.6f;

        [Tooltip("가장 어두울 때 알파.")]
        [Range(0f, 1f)]
        [SerializeField] private float _borderMinAlpha = 0.35f;

        [Tooltip("가장 밝을 때 알파.")]
        [Range(0f, 1f)]
        [SerializeField] private float _borderMaxAlpha = 0.9f;

        [Header("글자 외곽선")]
        [Tooltip("게이지 줄 타일 수 · 경고 문구에 두를 외곽선 두께(TMP outlineWidth, 0~1).")]
        [Range(0f, 1f)]
        [SerializeField] private float _outlineWidth = 0.25f;

        [Tooltip("외곽선 색.")]
        [SerializeField] private Color _outlineColor = new Color(0.08f, 0.04f, 0.04f, 1f);

        [Tooltip("외곽선을 함께 두를 경고 띠 문구(선택).")]
        [SerializeField] private TextMeshProUGUI _warningText;

        // ====================================================================
        // 상태
        // ====================================================================

        private IDisposable _gameEndSubscription;

        // 이번 경기 동안의 표시 상태. 새 경기가 시작되면 ResetMatchState() 로 되돌린다.
        private bool _wasRunning;
        private double _lastElapsedSec = -1d;
        private bool _matchEnded;
        private bool _warningShown;
        private float _warningStartTime = -1f;
        private bool _warningVisible;
        private bool _borderVisible;
        private bool _lastSuddenDeathShown;

        // 같은 값을 매 프레임 다시 쓰지 않기 위한 캐시.
        private int _lastBlueTiles = -1;
        private int _lastRedTiles = -1;
        private int _lastTotalTiles = -1;
        private int _lastCountdownKey = int.MinValue;

        // [진단] 남은 시간 글자가 몇 줄로 그려졌는지 경기 동안 모아 두는 값.
        // 매초 로그를 쓰지 않고 여기에 모았다가 경기마다 한 줄만 남긴다(CloseCountdownLines).
        private int _countdownMaxLines;           // 지금까지 본 가장 큰 줄 수. 정상이면 1
        private int _countdownCheckedCount;       // 줄 수를 확인한 글자 개수
        private string _countdownFirstWrappedText; // 처음으로 두 줄 이상이 된 글자. 없으면 null
        private bool _countdownLinesClosed;       // 이번 경기 기록을 이미 마감했는지. 두 번 남기지 않게 막는다

        // 글자별 외곽선을 이미 처리했는지. 외곽선은 글자에 한 번 넣으면 계속 남으므로 새 경기에서도 되돌리지 않는다.
        private bool _blueOutlineDone;
        private bool _redOutlineDone;
        private bool _warningOutlineDone;

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        private void Awake()
        {
            // 처음엔 모두 숨긴다. 멀티 경기 타이머가 돌기 시작하면 Update 가 켠다.
            SetRunningLayout(false);
            HideWarning();
            HideBorder();

            PlacePins();
            // 글자 외곽선은 여기서 넣지 않는다. 글자들이 아직 꺼져 있어 넣을 수 없다(이유는 ApplyPendingOutlines 설명 참고).

            // 어떤 경로로든 경기 결과가 정해지면(성 파괴 · 포기 · 이탈 · 시간 판정) 경고 띠와 테두리를 끈다.
            // 결과 화면 뒤에서 테두리가 계속 깜빡이지 않게 하기 위함이다.
            _gameEndSubscription = GameEvents.OnGameEnd.Subscribe(_ => OnGameEnd());
        }

        private void OnDestroy()
        {
            _gameEndSubscription?.Dispose();
            _gameEndSubscription = null;

            // 경기 도중 씬이 바뀌는 등 아직 남기지 못한 줄 수 기록이 있으면 여기서 남긴다.
            // 이때는 글자 오브젝트가 먼저 사라졌을 수 있으므로 마지막 글자는 읽지 않고, 모아 둔 값만 쓴다.
            CloseCountdownLines(checkLastText: false);
        }

        private void Update()
        {
            bool running = MatchClockState.IsRunning;

            // 타이머가 켜지고 꺼지는 순간에만 묶음을 켜고 끈다.
            if (running != _wasRunning)
            {
                _wasRunning = running;
                // 줄을 끄기 전에 남긴다. 끄고 나면 마지막 글자가 몇 줄이었는지 확인할 수 없다.
                if (!running) CloseCountdownLines(checkLastText: true);
                SetRunningLayout(running);
                if (running) ResetMatchState();
                else
                {
                    HideWarning();
                    HideBorder();
                }
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 시간 판정 HUD 표시 전환",
                    $"Event=HudVisible Visible={running} ElapsedSec={MatchClockState.ElapsedSec:F1} " +
                    $"CheckpointSec={MatchTimeJudgment.CheckpointSec} ForcedSec={MatchTimeJudgment.ForcedSec} Rev={DiagRev}");
            }
            if (!running) return;

            double elapsed = MatchClockState.ElapsedSec;

            // 재경기처럼 타이머가 켜진 채로 0부터 다시 시작하면 이번 경기 상태를 되돌린다.
            if (_lastElapsedSec >= 0d && elapsed + 1d < _lastElapsedSec) ResetMatchState();
            _lastElapsedSec = elapsed;

            double checkpoint = MatchTimeJudgment.CheckpointSec;
            double forced = MatchTimeJudgment.ForcedSec;
            bool ended = _matchEnded || NetworkLinkState.IsMatchResultDecided;
            bool suddenDeath = MatchClockState.IsSuddenDeath
                && elapsed >= checkpoint - SuddenDeathDisplayToleranceSec;

            UpdateGauge();
            UpdateCountdown(elapsed, checkpoint, forced, suddenDeath);
            UpdateWarning(elapsed, checkpoint, suddenDeath, ended);
            UpdateBorder(suddenDeath, ended);

            if (suddenDeath != _lastSuddenDeathShown)
            {
                _lastSuddenDeathShown = suddenDeath;
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 서든데스 표시 전환",
                    $"Event=SuddenDeathShown On={suddenDeath} ElapsedSec={elapsed:F1} " +
                    $"RemainSec={Math.Max(0d, forced - elapsed):F1} Rev={DiagRev}");
            }

            // 반드시 맨 끝에서 부른다. 위에서 게이지 줄 · 경고 띠를 켠 바로 그 프레임에 외곽선까지 넣어야
            // 외곽선 없는 글자가 한 프레임이라도 먼저 보이는 일이 없다(화면은 Update 가 모두 끝난 뒤에 그려진다).
            ApplyPendingOutlines();
        }

        // ====================================================================
        // 경기 상태
        // ====================================================================

        /// <summary>새 경기가 시작될 때 경고 · 테두리 · 캐시를 처음 상태로 되돌린다.</summary>
        private void ResetMatchState()
        {
            // 지난 경기의 줄 수 기록을 먼저 남긴 뒤 비운다. 아래에서 _lastCountdownKey 를 되돌리면
            // 지금 화면의 글자가 지난 경기 것인지 알 수 없게 되므로 반드시 맨 앞에서 부른다.
            // 이미 남겼거나(경기 종료 때) 확인한 글자가 없으면(첫 경기) 아무것도 남지 않는다.
            CloseCountdownLines(checkLastText: true);
            _countdownMaxLines = 0;
            _countdownCheckedCount = 0;
            _countdownFirstWrappedText = null;
            _countdownLinesClosed = false;

            _matchEnded = false;
            _warningShown = false;
            _warningStartTime = -1f;
            _lastSuddenDeathShown = false;
            _lastBlueTiles = -1;
            _lastRedTiles = -1;
            _lastTotalTiles = -1;
            _lastCountdownKey = int.MinValue;
            _lastElapsedSec = -1d;
            HideWarning();
            HideBorder();
        }

        /// <summary>경기 결과가 정해졌다. 경고 띠 · 테두리를 끈다(게이지 · 타이머는 멈춘 값 그대로 둔다).</summary>
        private void OnGameEnd()
        {
            if (_matchEnded) return;
            _matchEnded = true;
            CloseCountdownLines(checkLastText: true);
            HideWarning();
            HideBorder();
            if (_wasRunning)
            {
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 경기 종료로 연출 정리",
                    $"Event=GameEndCleanup ElapsedSec={MatchClockState.ElapsedSec:F1} " +
                    $"SuddenDeath={MatchClockState.IsSuddenDeath} Rev={DiagRev}");
            }
        }

        /// <summary>
        /// 멀티 경기 중(running=true): 게이지 줄 · 남은 시간 줄을 켜고 파랑/빨강 타일 두 줄을 끈다.
        /// 그 밖(false): 반대로 되돌려 싱글플레이 화면을 원래대로 둔다.
        /// </summary>
        private void SetRunningLayout(bool running)
        {
            if (_content != null) _content.SetActive(running);
            if (_countdownRow != null) _countdownRow.SetActive(running);
            if (_rowsHiddenWhileRunning == null) return;
            foreach (GameObject row in _rowsHiddenWhileRunning)
                if (row != null) row.SetActive(!running);
        }

        // ====================================================================
        // ① 게이지 · ② 핀
        // ====================================================================

        /// <summary>
        /// 핀 두 개와 눈금선 두 개를 승리선 위치에 놓는다. 비율은 판정 상수(7/10)를 그대로 쓴다.
        /// 핀의 부모는 게이지 안쪽 칸(Inner)이라, anchor x 가 곧 게이지 안에서의 비율이다.
        /// </summary>
        private void PlacePins()
        {
            float winRatio = (float)MatchTimeJudgment.TileWinRatioNumerator
                             / MatchTimeJudgment.TileWinRatioDenominator;
            SetAnchorX(_bluePin, winRatio);       // 파랑은 왼쪽부터 차므로 왼쪽에서 70%
            SetAnchorX(_redPin, 1f - winRatio);   // 빨강은 오른쪽부터 차므로 왼쪽에서 30%
            SetAnchorX(_blueTick, winRatio);
            SetAnchorX(_redTick, 1f - winRatio);
        }

        private static void SetAnchorX(RectTransform rt, float x)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(x, rt.anchorMin.y);
            rt.anchorMax = new Vector2(x, rt.anchorMax.y);
        }

        /// <summary>
        /// 타일 수가 바뀌었을 때만 채움 막대 길이와 숫자를 고친다.
        /// 판정 코드(TryGetTileCounts)와 같은 함수로 센다 — 팀 보유 수 · 중립 포함 전체 수.
        /// </summary>
        private void UpdateGauge()
        {
            HexGrid grid = GameServicesLocator.Current?.GetGrid();
            if (grid == null) return;

            int blue = grid.CountTilesOwnedBy(TeamId.Blue);
            int red = grid.CountTilesOwnedBy(TeamId.Red);
            int total = grid.Tiles.Count;
            if (blue == _lastBlueTiles && red == _lastRedTiles && total == _lastTotalTiles) return;

            bool firstRead = _lastTotalTiles < 0;
            _lastBlueTiles = blue;
            _lastRedTiles = red;
            _lastTotalTiles = total;

            float blueRatio = total > 0 ? Mathf.Clamp01((float)blue / total) : 0f;
            float redRatio = total > 0 ? Mathf.Clamp01((float)red / total) : 0f;

            if (_blueFill != null)
            {
                _blueFill.anchorMin = new Vector2(0f, 0f);
                _blueFill.anchorMax = new Vector2(blueRatio, 1f);
                _blueFill.offsetMin = Vector2.zero;
                _blueFill.offsetMax = Vector2.zero;
            }
            if (_redFill != null)
            {
                _redFill.anchorMin = new Vector2(1f - redRatio, 0f);
                _redFill.anchorMax = new Vector2(1f, 1f);
                _redFill.offsetMin = Vector2.zero;
                _redFill.offsetMax = Vector2.zero;
            }
            if (_blueCountText != null) _blueCountText.text = blue.ToString();
            if (_redCountText != null) _redCountText.text = red.ToString();

            // 첫 값과, 어느 한쪽이 승리선(70%)을 넘나드는 순간만 남긴다(점령마다 남기면 너무 많다).
            bool blueWin = MatchTimeJudgment.HasTileWinRatio(blue, total);
            bool redWin = MatchTimeJudgment.HasTileWinRatio(red, total);
            if (firstRead || blueWin || redWin)
            {
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 점유율 게이지 갱신",
                    $"Event=Gauge First={firstRead} BlueTiles={blue} RedTiles={red} TotalTiles={total} " +
                    $"BlueRatio={blueRatio:F3} RedRatio={redRatio:F3} BlueAtWinLine={blueWin} RedAtWinLine={redWin} Rev={DiagRev}");
            }
        }

        // ====================================================================
        // ③ 타이머
        // ====================================================================

        /// <summary>
        /// 남은 시간 줄: 서든데스 전에는 체크포인트(서든데스 시작)까지, 서든데스 중에는 강제 판정까지 남은 시간.
        /// 남은 시간은 올림해서 보여 준다(00:00 이 되는 순간 = 그 판정 순간이 되도록).
        /// 체크포인트를 지난 직후 서든데스 알림이 Client 에 닿기 전 짧은 순간에는 00:00 이 보일 수 있다.
        /// </summary>
        private void UpdateCountdown(double elapsed, double checkpoint, double forced, bool suddenDeath)
        {
            if (_countdownText == null) return;

            double target = suddenDeath ? forced : checkpoint;
            int whole = (int)Math.Ceiling(Math.Max(0d, target - elapsed));
            int key = suddenDeath ? -1 - whole : whole;
            if (key == _lastCountdownKey) return;

            // 새 글자를 넣기 직전, 지금 화면에 그려져 있는 글자의 줄 수를 확인한다(이유는 메서드 설명 참고).
            // _lastCountdownKey 를 새 값으로 바꾸기 전에 불러야 "이번 경기의 첫 글자"인지 알 수 있다.
            CollectCountdownLines();

            bool modeChanged = (key < 0) != (_lastCountdownKey < 0) || _lastCountdownKey == int.MinValue;
            _lastCountdownKey = key;

            _countdownText.text = FormatMinSec(whole);
            _countdownText.color = suddenDeath ? _countdownSuddenDeathColor : _countdownNormalColor;

            if (modeChanged)
            {
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 남은 시간 줄 구간 전환",
                    $"Event=Countdown Target={(suddenDeath ? "Forced" : "Checkpoint")} RemainSec={whole} " +
                    $"ElapsedSec={elapsed:F1} Rev={DiagRev}");
            }
        }

        /// <summary>
        /// [진단] 지금 화면에 그려져 있는 남은 시간 글자가 몇 줄인지 확인해 모아 둔다. 로그는 쓰지 않는다.
        ///
        /// [왜 새 글자를 넣은 직후가 아니라 다음 글자를 넣기 직전에 읽나]
        ///   TMP 는 text 를 바꾼 순간이 아니라 그 프레임 끝에 화면을 그릴 때 줄 수(textInfo.lineCount)를 계산한다.
        ///   넣자마자 읽으면 바로 전 글자의 줄 수가 나온다. 그래서 이미 그려진 뒤인 다음 갱신 때 읽는다.
        /// 표시할 초가 바뀔 때만(약 1초에 한 번) 불리고, 값만 읽으므로 메모리를 새로 쓰지 않는다.
        /// </summary>
        private void CollectCountdownLines()
        {
            // 이번 경기 기록을 이미 마감했다(경기 결과가 정해진 뒤). 더 모으지 않는다.
            if (_countdownLinesClosed || _countdownText == null) return;

            // 이번 경기에서 아직 글자를 넣은 적이 없다. 지금 있는 것은 씬의 기본 글자나 지난 경기의 글자다.
            if (_lastCountdownKey == int.MinValue) return;

            // havePropertiesChanged 가 true 면 글자를 바꿨지만 TMP 가 아직 다시 그리지 않은 상태다.
            // 같은 프레임에 막 넣은 글자가 여기에 해당한다. 줄 수가 이전 글자의 값이므로 세지 않는다.
            if (_countdownText.havePropertiesChanged) return;

            // 0 이면 한 번도 그려지지 않은 것이다.
            int lines = _countdownText.textInfo.lineCount;
            if (lines <= 0) return;

            _countdownCheckedCount++;
            if (lines > _countdownMaxLines) _countdownMaxLines = lines;
            if (lines >= 2 && _countdownFirstWrappedText == null)
                _countdownFirstWrappedText = _countdownText.text;
        }

        /// <summary>
        /// [진단] 이번 경기의 줄 수 기록을 마감하고 로그 한 줄을 남긴다.
        /// 경기 종료 · HUD 꺼짐 · 재경기 시작 · 오브젝트 파괴 중 먼저 오는 때에 남고, 나머지는 그냥 지나간다.
        /// 확인한 글자가 하나도 없으면(싱글플레이 등) 남기지 않는다.
        /// </summary>
        /// <param name="checkLastText">
        /// 화면에 남아 있는 마지막 글자도 확인할지. 마지막 글자는 "다음 글자"가 없어 아직 확인되지 않았다.
        /// 오브젝트가 사라지는 중이면 false 로 부른다.
        /// </param>
        private void CloseCountdownLines(bool checkLastText)
        {
            if (_countdownLinesClosed) return;
            if (checkLastText) CollectCountdownLines();
            _countdownLinesClosed = true;

            if (_countdownCheckedCount == 0) return;
            GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 남은 시간 글자 줄 수",
                $"Event=CountdownLines, MaxLines={_countdownMaxLines}, Checked={_countdownCheckedCount}, " +
                $"WrappedText={_countdownFirstWrappedText ?? "None"}, Rev={DiagRev}");
        }

        /// <summary>초를 "mm:ss"(예: 09:30, 01:42) 로 바꾼다.</summary>
        private static string FormatMinSec(int totalSec)
        {
            if (totalSec < 0) totalSec = 0;
            return (totalSec / 60).ToString("00") + ":" + (totalSec % 60).ToString("00");
        }

        // ====================================================================
        // ④ 30초 전 경고 띠
        // ====================================================================

        /// <summary>
        /// 체크포인트 30초 전부터 체크포인트 전까지 사이에 처음 들어온 순간 한 번 띄운다.
        /// 서든데스가 시작되거나 경기가 끝나면 바로 끈다.
        /// </summary>
        private void UpdateWarning(double elapsed, double checkpoint, bool suddenDeath, bool ended)
        {
            if (_warningGroup == null) return;

            if (!_warningShown && !suddenDeath && !ended
                && elapsed >= checkpoint - _warningLeadSec && elapsed < checkpoint)
            {
                _warningShown = true;
                _warningStartTime = Time.unscaledTime;
                _warningVisible = true;
                _warningGroup.gameObject.SetActive(true);
                _warningGroup.alpha = 0f;
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 서든데스 30초 전 경고",
                    $"Event=Warning ElapsedSec={elapsed:F1} CheckpointSec={checkpoint} " +
                    $"LeadSec={_warningLeadSec} ShowSec={_warningShowSec} Rev={DiagRev}");
            }

            if (!_warningVisible) return;
            if (suddenDeath || ended)
            {
                HideWarning();
                return;
            }

            // 나타나기 → 머물기 → 사라지기 순으로 알파를 정한다.
            float t = Time.unscaledTime - _warningStartTime;
            float alpha;
            if (t < _warningFadeInSec) alpha = _warningFadeInSec > 0f ? t / _warningFadeInSec : 1f;
            else if (t < _warningShowSec - _warningFadeOutSec) alpha = 1f;
            else if (t < _warningShowSec)
                alpha = _warningFadeOutSec > 0f ? (_warningShowSec - t) / _warningFadeOutSec : 0f;
            else
            {
                HideWarning();
                return;
            }
            _warningGroup.alpha = Mathf.Clamp01(alpha);
        }

        private void HideWarning()
        {
            _warningVisible = false;
            if (_warningGroup == null) return;
            _warningGroup.alpha = 0f;
            _warningGroup.gameObject.SetActive(false);
        }

        // ====================================================================
        // ⑤ 서든데스 테두리
        // ====================================================================

        /// <summary>
        /// 서든데스 동안 테두리 알파를 사인 곡선으로 오르내리게 한다(그라데이션이 숨 쉬듯 깜빡임).
        /// 일시정지(timeScale 0)와 상관없이 움직이도록 unscaledTime 을 쓴다.
        /// </summary>
        private void UpdateBorder(bool suddenDeath, bool ended)
        {
            if (_borderImage == null) return;

            bool show = suddenDeath && !ended;
            if (show != _borderVisible)
            {
                _borderVisible = show;
                _borderImage.gameObject.SetActive(show);
                GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 서든데스 테두리 전환",
                    $"Event=Border On={show} Ended={ended} ElapsedSec={MatchClockState.ElapsedSec:F1} " +
                    $"PeriodSec={_borderPulsePeriodSec} MinAlpha={_borderMinAlpha} MaxAlpha={_borderMaxAlpha} Rev={DiagRev}");
            }
            if (!show) return;

            float period = Mathf.Max(0.1f, _borderPulsePeriodSec);
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / period));
            Color c = _borderImage.color;
            c.a = Mathf.Lerp(_borderMinAlpha, _borderMaxAlpha, wave);
            _borderImage.color = c;
        }

        private void HideBorder()
        {
            _borderVisible = false;
            if (_borderImage != null) _borderImage.gameObject.SetActive(false);
        }

        // ====================================================================
        // 보조
        // ====================================================================

        /// <summary>
        /// 아직 외곽선을 넣지 않은 글자 중 지금 켜져 있는 글자에 외곽선을 넣는다. 셋 다 끝나면 더 하는 일이 없다.
        ///
        /// [왜 Awake 에서 한꺼번에 넣지 않나]
        ///   게이지 줄과 경고 띠는 씬에서 꺼진 채로 시작한다. Unity 는 꺼진 오브젝트의 Awake 를 부르지 않으므로,
        ///   한 번도 켜진 적 없는 TMP 글자는 자기 재질을 아직 준비하지 못한 상태다.
        ///   그때 outlineWidth 를 바꾸면 TMP 안에서 NullReferenceException 이 난다.
        ///   그래서 글자가 실제로 켜진 뒤에 넣는다. 게이지 글자는 경기 시작 때, 경고 문구는 경고 띠가 처음 뜰 때다.
        /// </summary>
        private void ApplyPendingOutlines()
        {
            if (_blueOutlineDone && _redOutlineDone && _warningOutlineDone) return;

            TryApplyOutline(_blueCountText, "BlueCount", ref _blueOutlineDone);
            TryApplyOutline(_redCountText, "RedCount", ref _redOutlineDone);
            TryApplyOutline(_warningText, "Warning", ref _warningOutlineDone);
        }

        /// <summary>
        /// 글자 하나에 지도 위에서도 잘 보이도록 외곽선을 한 번만 두른다. 아직 꺼져 있으면 다음 프레임에 다시 본다.
        /// TMP 는 이 값을 바꾸면 그 글자 전용 재질 사본을 만들어 쓴다(공용 글꼴 재질은 바뀌지 않는다).
        /// </summary>
        /// <param name="text">외곽선을 두를 글자. 비어 있으면 할 일이 없는 것으로 본다.</param>
        /// <param name="label">로그에 남길 글자 이름.</param>
        /// <param name="done">이 글자의 처리가 끝났는지. 끝나면 true 로 바꾼다.</param>
        private void TryApplyOutline(TextMeshProUGUI text, string label, ref bool done)
        {
            if (done) return;

            // 연결된 글자가 없거나 두께가 0 이하면 넣을 외곽선이 없다.
            if (text == null || _outlineWidth <= 0f)
            {
                done = true;
                return;
            }

            // 켜져 있다 = 그 글자의 Awake 가 이미 돌았다 = 외곽선을 넣어도 안전하다.
            if (!text.isActiveAndEnabled) return;

            // 먼저 끝난 것으로 표시한다. 혹시 아래에서 오류가 나더라도 매 프레임 같은 오류가 되풀이되지 않는다.
            done = true;
            text.outlineWidth = _outlineWidth;
            text.outlineColor = _outlineColor;

            GameLog.Dev.Info(LogSystem, nameof(SuddenDeathHudUI), $"{LogTag} 글자 외곽선 적용",
                $"Event=Outline Text={label} Width={_outlineWidth:F2} " +
                $"ElapsedSec={MatchClockState.ElapsedSec:F1} Rev={DiagRev}");
        }
    }
}
