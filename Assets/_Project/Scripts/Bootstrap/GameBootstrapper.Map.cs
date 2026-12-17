// ============================================================================
// GameBootstrapper.Map.cs (partial 파일)
//
// 본 파일은 GameBootstrapper의 "맵 로드/전환" 코드를 분리해 둔 partial이다.
// Inspector 필드 / 생명주기 메서드는 메인 파일(GameBootstrapper.cs)에 있다.
//
// 담당 영역:
//   1. LoadMap        — 현재 맵 정리 → 그리드 생성 → 무작위 맵 준비/투영 → UseCase 생성 →
//                        카메라/입력/건물/생산 와이어링 → Castle/시작 채굴소 배치 → 게임 시작 이벤트 발행
//   2. ClearAll       — 이전 게임의 유닛/건물/혼잡도/구독 모두 정리 (재경기 안전성)
//   3. PlaceCastles   — 투영 결과가 알려 준 자리에 양 팀 Castle 자동 배치
//   4. PlaceGoldMines — 투영 결과가 알려 준 시작 광산 위에 채굴소 자동 건설
//   5. PrepareAndProjectMap / CreateRootSeed
//                     — 이번 판의 맵을 만들고(MapPreparationUseCase) 격자에 새긴다(MapProjectionUseCase)
//
// 규칙:
//   * [SerializeField] 필드를 본 파일에 추가하지 않는다 — Inspector 추적성 보장.
//   * Unity 생명주기 메서드를 본 파일에 두지 않는다 — 중복 정의 방지.
// ============================================================================

using UnityEngine;
using UniRx;
using Hexiege.Domain;
using Hexiege.Core;
using Hexiege.Application;
using Hexiege.Infrastructure;
using Hexiege.Presentation; // UIManager(전역 로딩 인디케이터) 호출용

namespace Hexiege.Bootstrap
{
    public partial class GameBootstrapper
    {
        // ====================================================================
        // 최초 경기 맵 준비 실패 모달의 문구 (공통 UI 규칙 M-4)
        //
        // [초급자용 설명] 왜 [SerializeField] 가 아니라 const 인가
        //   [SerializeField] 로 두면 그 값이 씬 파일(Game.unity)에 저장되고, 런타임에는
        //   **씬에 저장된 값이 코드 기본값을 덮어쓴다.** 그러면 코드만 고쳐도 화면이 바뀌지 않는
        //   함정이 생긴다. 아래 값들은 규칙이 고정한 문구라 Inspector 에서 조절할 이유가 없으므로
        //   const 로 둬서 「코드 한 자리만 고치면 끝」이 되게 한다(씬 작업 불필요).
        //
        // ⚠️ 이 문구들을 주석·[Tooltip]·로그에 베껴 적지 말 것. 사본이 하나라도 생기면
        //    「문구가 코드에 한 곳만 있는가」를 확인하는 grep 이 무용해진다.
        //    가리켜야 할 때는 문구 대신 **아래 상수 이름**을 쓴다.
        // ====================================================================

        /// <summary>
        /// 최초 경기에서 맵을 만들지 못했을 때 모달 팝업 본문에 표시할 문구 (공통 UI 규칙 M-4).
        ///
        /// <para>
        /// 🔴 <b>실패 사유(다섯 가지)를 문구로 구분하지 않는다</b>(같은 규칙의 확정). 사유는 전부
        /// 에셋 문제여서 <b>사용자가 취할 행동이 같고</b>, 가르면 문구만 늘고 도움이 되지 않는다.
        /// 사유는 운영 로그(맵 준비 실패 키)에 이미 남는다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>결과 화면의 상태 줄 문구와 거의 같아 보이지만 상수는 일부러 따로 둔다.</b>
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>[2026-09-29 판정 — 합치지 않는다. 다음 사람이 「같은 문구 두 벌」로 보고 합치려 들 자리다.]</b>
        /// <b>[2026-10-12 갱신]</b> 판정은 그대로다. 다만 근거 중 「끝의 마침표 유무가 서로 다르다」가
        /// 거짓이 되어 현재 사실로 고쳤고, 남는 근거를 다시 적었다.
        /// <list type="number">
        ///   <item>🔴 <b>[2026-10-12 현재 사실] 지금은 이 값도 결과 화면의 상태 줄 값도 끝에 마침표가 있다.</b>
        ///         종전에는 상태 줄만 마침표가 있어 그 차이(규칙 M-4 는 모달 본문의 표기를 마침표 없이 확정,
        ///         규칙 D-7 은 상태 줄을 문장으로 정함)를 첫째 근거로 들었으나, 이번 사양 개정으로 이 값에도
        ///         마침표가 붙어 그 근거는 사라졌다. 두 값은 여전히 글자가 다르다 — 상태 줄은 재경기 상황의
        ///         문구라 앞에 「재」 한 글자가 더 붙는다. 그리고 세 번째 자리(멀티 로비의 알림 모달 본문)와는
        ///         글자가 <b>완전히 같다</b>(종전부터 같았고 지금도 같다).</item>
        ///   <item>🔴 <b>남는 근거: 사건이 다르고, 규칙이 따로 개정될 수 있다.</b> 이 값은 <b>전투 씬 안</b>(싱글 최초
        ///         경기)의 모달 본문이고 규칙 M-4 를 따른다. 결과 화면의 상태 줄은 <b>전투 씬 안</b>의 다른 자리이고
        ///         규칙 M-4 · D-7 을 따르며, 세 번째 자리는 <b>전투 씬에 들어가기 전</b>(접속·맵 전송 단계)의
        ///         안내이고 규칙 M-2 를 따른다. 규칙들은 서로 따로 개정된다 — 실제로 2026-10-12 에 규칙 M-2 와
        ///         M-4 의 표시 문구가 개정되는 동안 규칙 M-3(멀티 재경기 실패)은 한 글자도 바뀌지 않았다
        ///         (커밋 4208e468 전후의 규칙 본문을 대조해 확인). 셋을 한 상수로 모으면 한쪽 규칙만 개정돼도
        ///         다른 쪽 화면의 표기가 함께 바뀌는 <b>거짓 단일 소스</b>가 된다.</item>
        ///   <item>⚠️ <b>눈에 띄던 차이(마침표)가 없어져 「중복이니 합치자」는 압력은 오히려 커졌다 — 이 제약은
        ///         지금이 더 중요하다.</b> 합치면 어느 한 규칙이 확정한 표기를 코드가 바꾸는 것이 된다.
        ///         그것은 사양 변경이므로 사용자 승인 없이 할 수 없다.</item>
        ///   <item>세 번째 자리의 코드 옆에도 같은 판정을 적어 두었다 —
        ///         Presentation/UI/ViewModels/BattleViewModel.cs 의 맵 준비 실패 공통 진입점.</item>
        /// </list>
        /// ✅ <b>버튼 라벨은 이번에 합쳤다</b>(아래 두 라벨 상수 참조) — 라벨은 두 화면에서
        /// <b>글자가 완전히 같아야 한다</b>는 사용자 확정이 있어 사정이 다르다.
        /// </para>
        /// </summary>
        private const string SingleMapPreparationFailedMessage = "경기를 시작할 수 없습니다.";

        /// <summary>
        /// 위 모달의 <b>확정</b> 버튼 라벨 — 누르면 맵 로드를 다시 시도한다 (공통 UI 규칙 M-4).
        ///
        /// <para>
        /// ✅ <b>[2026-09-29] 글자를 직접 들고 있지 않다.</b> 결과 화면과 <b>같은 값</b>을 써야 하므로
        /// (사용자 확정: 두 화면의 라벨을 통일한다) 값은 <c>GameEndUI</c> 의 버튼 라벨 상수 한 곳에만
        /// 두고 여기서는 그것을 가리킨다. 🔴 <b>종전 주석은 「둘을 한 자리로 모으는 일은 이번 범위가
        /// 아니다」라고 적고 있었는데, 그 일을 이번에 했다.</b>
        /// </para>
        ///
        /// <para>
        /// [초급자용 설명] 왜 이름을 남겨 두는가 — 아래 모달 호출부에서 <b>「이 값이 어느 버튼의 라벨인가」</b>
        /// 를 이름으로 읽을 수 있게 하기 위해서다. 값은 한 곳, 이름은 쓰는 자리마다 알기 쉽게.
        /// 🔴 <c>const</c> 가 다른 <c>const</c> 를 가리키는 것은 컴파일 시점에 값이 박히므로
        /// 실행 중 비용이 없다.
        /// </para>
        /// </summary>
        private const string SingleMapPreparationFailedRetryLabel = GameEndUI.RestartButtonLabel;

        /// <summary>
        /// 위 모달의 <b>취소</b> 버튼 라벨 — 누르면 로비로 나간다 (공통 UI 규칙 M-4).
        ///
        /// 🔴 <b>이 버튼이 있어야 하는 이유는 규칙 D-3</b> 이다 — 「사용자가 스스로 화면을 빠져나갈
        /// 방법」이 항상 하나는 열려 있어야 한다. 재시도가 계속 실패해도 이쪽으로 나갈 수 있다.
        ///
        /// ✅ <b>[2026-09-29] 글자를 직접 들고 있지 않다</b> — 위 재시도 라벨과 같은 이유로
        ///    <c>GameEndUI</c> 의 버튼 라벨 상수를 가리킨다.
        /// </summary>
        private const string SingleMapPreparationFailedLobbyLabel = GameEndUI.BackToLobbyButtonLabel;

        // ====================================================================
        // 런타임 맵 로드/전환
        // ====================================================================

        /// <summary>
        /// 런타임에서 맵을 로드/전환.
        /// orientation에 따라 전체 시스템 재초기화.
        /// 외부에서 호출하여 PointyTop ↔ FlatTop 전환 가능.
        /// </summary>
        public void LoadMap(HexOrientation orientation)
        {
            // UI 매니저에 모든 게임 UI 등록 + 이벤트 구독 초기화.
            // 중복 등록 방지는 GameUIManager.Register() 내부에서 처리하므로 매번 호출해도 안전.
            // Initialize()는 기존 구독을 Dispose 후 재구독하므로 중복 구독도 방지됨.
            if (_uiManager != null)
            {
                _uiManager.Register(_gameHudUI);
                _uiManager.Register(_productionUI);
                _uiManager.Register(_buildingUI);
                // 비생산 건물 공용 액션 패널도 IGameUI 구현체이므로 함께 등록한다.
                // 게임 시작/종료 시 자동으로 패널이 닫히도록 보장.
                _uiManager.Register(_buildingActionPanelUI);
                // 스킬 건물 전용 패널도 IGameUI(BuildingPanelBase) 구현체 — 게임 시작/종료 시 자동 닫힘 보장.
                //   (미등록 시 OnGameStarted/OnGameEnded가 호출되지 않아 시작/종료 후에도 스킬 패널이 남는다.)
                _uiManager.Register(_buildingSkillPanelUI);
                // 연구소 강화 패널도 IGameUI(BuildingPanelBase) 구현체 — 동일하게 게임 시작/종료 시 자동 닫힘 보장.
                _uiManager.Register(_researchPanelUI);
                // MistShrine 전용 패널도 IGameUI(BuildingPanelBase) 구현체 — 게임 시작/종료 시 자동 닫힘 보장
                //   (닫히면서 OnBeforeClose가 회복 범위 원까지 함께 지운다).
                _uiManager.Register(_mistShrinePanelUI);
                // 인게임 설정 메뉴도 IGameUI — 재경기/게임 종료 시 자동 닫힘 보장을 위해 등록.
                _uiManager.Register(_inGameSettingsUI);
                _uiManager.Register(_gameEndUI);
                _uiManager.Initialize();
            }

            // 게임 오버 상태에서 재시작 시 시간 복원
            Time.timeScale = 1f;

            bool isNetworkMode = IsNetworkMode();

            // [밸런싱] 하네스 모드: 지정 종족 쌍을 이번 판에 적용하고
            // UnityEngine.Random 순서를 경기 단위로 고정한다.
            // 재경기(하네스가 LoadMap을 직접 호출)에서도 종족이 바뀌어야 하므로
            // Start()가 아니라 여기(LoadMap 앞부분)가 적용 지점이다.
            if (!isNetworkMode && BalancingMatchOverride.Enabled)
            {
                GameRaceContext.Set(
                    BalancingMatchOverride.BlueRace,
                    BalancingMatchOverride.RedRace);
                UnityEngine.Random.InitState(BalancingMatchOverride.UnityRandomSeed);
            }

            if (_config == null)
            {
                // [개발] Inspector 배선 누락 = 설정 오류다.
                //   LogRules.md 1.3 분류 원칙 3 의 단서에 따라 Error 가 아니라 Warn + 개발로 낮춘다.
                //   플레이어 기기에서 벌어지는 일이 아니라 개발 환경의 문제이고, 빌드 전에 잡히기 때문이다.
                GameLog.Dev.Warn("Bootstrap", nameof(GameBootstrapper),
                                 "GameConfig 가 Inspector 에 연결되지 않아 맵을 로드할 수 없다");
                return;
            }

            OrientationConfig oc = (orientation == HexOrientation.FlatTop)
                ? _config.FlatTop : _config.PointyTop;

            // 1. 기존 유닛/건물 제거
            ClearAll();

            // 2. 설정 적용
            ApplyConfig(orientation, oc);

            // 싱글플레이: LocalPlayerTeam 기반으로 ViewConverter 초기화.
            // ApplyConfig() 이후에 호출해야 HexMetrics가 준비되어 GridCenter 계산이 정확함.
            // 멀티플레이는 StartNetworkGame()에서 LoadMap() 전에 이미 설정하므로 여기서는 건너뜀.
            //
            // [2026-11-10 버그 수정 — 멀티 Client(Red) 뒤 싱글이 Red·뒤집힘으로 시작되던 문제]
            //   LocalPlayerTeam 은 static 이라 멀티 Client 경기에서 Set(Red) 된 값이 로비로 돌아와도 남는다
            //   (Reset 호출처가 없었다). 예전에는 여기서 그 남은 Red 를 그대로 읽어 화면을 뒤집었다.
            //   이제 SinglePlayerPerspective.Apply 가 ① 팀을 Blue 로 되돌린 뒤 ② 기존과 같은 규칙
            //   ("Red 면 뒤집기")으로 ViewConverter 를 설정한다. 기존 두 줄(isRed 계산 · Setup)은 Apply 안으로 옮겼다.
            //   싱글 진입(Start) · 맵 준비 실패 재시도 · 결과 화면 재경기가 모두 이 LoadMap 을 거치므로 한 자리로 충분하다.
            //   멀티(isNetworkMode=true)는 이 분기를 타지 않으므로 다음 멀티 Client 가 Red 로 다시 설정되는 흐름은 그대로다.
            if (!isNetworkMode)
            {
                Vector3 mapCenter = HexMetrics.GridCenter(oc.GridWidth, oc.GridHeight);
                SinglePlayerPerspective.Result perspective = SinglePlayerPerspective.Apply(mapCenter);
                DiagLocalTeamSingleMatchStart(perspective);
            }

            // 3. 그리드 생성
            _grid = new HexGrid(oc.GridWidth, oc.GridHeight, orientation);

            // 3-A. 무작위 맵 준비 + 투영 (무작위 맵 2단계 H).
            //   여기서 이번 판의 지형(TileKind)과 광산(MineKind)이 격자에 실제로 새겨진다.
            //   반드시 "그리드 생성 뒤 · 타일 렌더링(5번) 앞"이어야 한다 —
            //   렌더러는 격자의 현재 상태를 읽어 그리므로, 투영이 늦으면 옛 상태가 그려진다.
            PrepareAndProjectMap();

            // 4. UseCase 생성
            CreateUseCases();

            // 5. 타일 렌더링
            if (_gridRenderer != null)
                _gridRenderer.RenderGrid(_grid);

            // 6. 카메라 설정
            SetupCamera(orientation, oc);

            // 7. 입력 연결
            SetupInput();

            // 8. 건물 시스템 초기화
            SetupBuildings();

            // 9. 생산 시스템 초기화
            SetupProduction();

            // 9-A. AI 시스템 초기화 (싱글플레이 전용)
            // SetupProduction() 직후 — UseCase가 모두 준비된 시점이어야 한다.
            // 멀티플레이에서는 AI를 생성하지 않는다.
            // AI On/Off(enableAI)는 InitializeAI() 내부에서 AIConfig 로드 후 점검한다.
            if (!NetworkContext.IsNetworkActive)
                InitializeAI();

            // 10. HUD 초기화
            if (_gameHudUI != null)
                _gameHudUI.Initialize(_resource, _population);

            // GameUIManager의 선행 종료 구독 → GameEndUI의 후행 결과 표시 순서를 유지한다.
            // 현재 씬의 상위 팝업 참조도 조합 루트에서만 교체하여 DDOL에 이전 씬 참조를 남기지 않는다.
            UIManager sharedUi = UIManager.Instance;
            RematchRequestPopup resultModal = FindFirstObjectByType<RematchRequestPopup>();
            sharedUi?.SetResultModalSource(resultModal);
            // 10-1. 게임 종료 UI 초기화
            if (_gameEndUI != null)
            {
                _gameEndUI.SetInteractionContext(_uiManager, sharedUi, resultModal);
                _gameEndUI.Initialize();
            }

            // 10-1-1. 인게임 설정 메뉴 초기화.
            // _gameEnd(GameEndUseCase)는 CreateUseCases() 내부에서 생성되므로 이 시점이면 준비됨.
            // 싱글플레이 포기 시 _gameEnd.Forfeit()을 호출하도록 주입한다.
            //
            // IForfeitService 주입:
            //   싱글플레이: _gameEnd가 IForfeitService를 구현 (RequestForfeit → Forfeit 위임)
            //   멀티플레이: _networkGameEnd가 IForfeitService를 구현 (RequestForfeit → ForfeitServerRpc)
            //   InGameSettingsUI는 FindFirstObjectByType<NetworkGameEndController> 호출이 사라진다.
            if (_inGameSettingsUI != null)
            {
                IForfeitService forfeitService = NetworkContext.IsNetworkActive
                    ? (IForfeitService)_networkGameEnd
                    : (IForfeitService)_gameEnd;
                _inGameSettingsUI.Initialize(_gameEnd, forfeitService);
            }

            // 10-2. 부유 HP 텍스트 스포너 초기화
            // 표시의 진입점은 public ShowDamage() — 아래 10-4의 HitPresentationQueue가 방출 시점에 호출한다.
            // (예전처럼 OnEntityDamaged를 직접 구독하지 않는다 — 이중 표시 방지, Phase 2 — 축 3)
            if (_floatingHpTextSpawner != null)
                _floatingHpTextSpawner.Initialize(
                    _presentationPoseProvider,
                    _floatingTextContainer,
                    _floatingHpTextPrefab);

            // 10-3. EffectManager 초기화 — VFX/SFX Pool 구성 및 Config 연결
            // 각 Config의 List → Dictionary 변환과 SFX Pool 사전 생성이 여기서 수행된다.
            if (_effectManager != null)
                _effectManager.Initialize(_unitEffectConfig, _buildingEffectConfig, _uiEffectConfig);

            // 10-3-1. [2026-11-03 지원 스킬 커밋 4] 스킬 발동 VFX 화면 구독자.
            //   발동 표현 이벤트(확정 · 수신)를 받아 조준 지점에 스킬 데이터의 발동 VFX를 재생한다(표현 전용).
            //   씬 배치 없이 이 GameObject에 AddComponent하고, 맵을 다시 불러오면 재사용 + Initialize만 다시 부른다
            //   (Initialize가 이전 구독을 먼저 해제하므로 중복 재생이 없다). _skillActivation은 4번 CreateUseCases에서 이번 맵 것으로 만들어졌다.
            var skillVfxPresenter = GetComponent<SkillActivationVfxPresenter>();
            if (skillVfxPresenter == null) skillVfxPresenter = gameObject.AddComponent<SkillActivationVfxPresenter>();
            //   (2026-11-09) 셋째 인자 = 스킬 발동 VFX 지면 높이(타일 윗면 0.05 위로 올려 이펙트가 타일에 잘리지 않게).
            //   값의 출처는 GameConfig 한 곳이다(UnitYOffset · BuildingYOffset 선례). Config가 없으면 같은 기본값 0.06.
            //   (2026-11-10 D3) 넷째 인자 = 건물 Id → 건물 데이터. 즉시 발동 스킬(조준 없음)의 발동 VFX를 시전 건물 위에서 재생한다.
            //   이번 맵의 건물 배치 UseCase를 붙잡아 둔다(람다가 다음 맵 것을 읽지 않게 — 탑 무력화 구독자와 같은 방식).
            var skillVfxPlacement = _buildingPlacement;
            skillVfxPresenter.Initialize(
                _skillActivation,
                _effectManager,
                _config != null ? _config.SkillVfxGroundYOffset : SkillActivationVfxPresenter.DefaultGroundYOffset,
                id => skillVfxPlacement?.GetBuilding(id));
            //   [2026-11-17 공습 Task L-5 — U-14 · R-14] 공습 경고 · 폭격 연출의 「맵 안 유효 길이」용 맵 경계 사각형 함수.
            //   서버 판정(_skillActivation.SetMapWorldBoundsProvider — Setup 쪽) · 조준 표시(_skillAimController)와 "같은 계산"
            //   (HexMetrics.ComputeMapWorldBounds)을 넣어야 화면 이펙트 길이 · 폭격 자리가 서버가 때린 범위와 같다.
            //   람다가 호출 시점의 _grid를 읽어 맵 재로드에도 최신 크기를 쓴다. 그리드가 없으면 false → 잘라내지 않는다.
            skillVfxPresenter.SetMapWorldBoundsProvider((out Vector3 boundsMin, out Vector3 boundsMax) =>
            {
                if (_grid == null)
                {
                    boundsMin = Vector3.zero;
                    boundsMax = Vector3.zero;
                    return false;
                }
                HexMetrics.ComputeMapWorldBounds(_grid.Width, _grid.Height, out boundsMin, out boundsMax);
                return true;
            });

            // 10-3-1b. [2026-11-11 지속 상태 구역 Task 구현 단위 ③] 구역 VFX(서리 감옥 V3 · 수액 늪 V9) 화면 구독자.
            //   구역 스킬 발동 표현(확정 · 수신)을 받아 조준 지점 바닥에 스킬 자산 「구역 VFX」 칸의 프리팹을 구역 지속 시간 동안 띄운다
            //   (표현 전용 — 사용자 결정 Z-2: 구역 VFX는 발동 채널 재사용, 끝은 화면 로컬 타이머).
            //   위 발동 VFX 구독자와 같은 방식 — AddComponent(없을 때만) + 맵마다 Initialize(이전 구독 · 이펙트를 먼저 정리).
            //   지면 높이는 발동 VFX와 같은 GameConfig 값(0.06)이다.
            var zoneVfxPresenter = GetComponent<SkillZoneVfxPresenter>();
            if (zoneVfxPresenter == null) zoneVfxPresenter = gameObject.AddComponent<SkillZoneVfxPresenter>();
            zoneVfxPresenter.Initialize(
                _skillActivation,
                _effectManager,
                _config != null ? _config.SkillVfxGroundYOffset : SkillZoneVfxPresenter.DefaultGroundYOffset);

            // 10-3-2. [EMP — 2026-11-04 EMP Task 커밋 3] 방어탑 무력화 VFX(V6) 화면 구독자.
            //   무력화 표현 이벤트(확정 · 수신)를 받아 멈춘 탑 위에 합선 · 연기 이펙트를 지속 시간 동안 띄운다(표현 전용).
            //   위 발동 VFX 구독자와 같은 방식 — AddComponent(없을 때만) + 맵마다 Initialize(이전 구독 · 이펙트를 먼저 정리).
            //   · 건물 데이터 조회: 이번 맵의 건물 배치 UseCase(클라이언트도 같은 Id로 건물 데이터를 갖는다).
            //   · 탑 위치: BuildingFactory(IBuildingObjectProvider) — 탑 GO가 이미 이 화면 좌표에 있다.
            //   · 팀 → 종족: TowerCombatUseCase에 넣은 것과 같은 규칙(Blue → BlueRace, Red → RedRace).
            //     Presentation이 Infrastructure의 GameRaceContext를 직접 부르지 않도록 조합 루트인 여기서 주입한다.
            //   ⚠️ IGameServices에는 아무것도 추가하지 않는다(Editor fixture 대역 구현 보호).
            var towerDisablePresenter = GetComponent<TowerDisableVfxPresenter>();
            if (towerDisablePresenter == null) towerDisablePresenter = gameObject.AddComponent<TowerDisableVfxPresenter>();
            var towerDisablePlacement = _buildingPlacement; // 이번 맵의 인스턴스를 붙잡아 둔다(람다가 다음 맵 것을 읽지 않게).
            towerDisablePresenter.Initialize(
                _effectManager,
                id => towerDisablePlacement?.GetBuilding(id),
                // Inspector 연결이 빠진 직렬화 필드는 C# null이 아닌 "가짜 null" 객체일 수 있다 → Unity 방식으로 검사해 진짜 null로 넘긴다
                //   (구독자 쪽 ?. 호출이 파괴된 객체를 부르지 않게). null이면 구독자가 타일 좌표로 위치를 대신한다.
                _buildingFactory != null ? _buildingFactory : null,
                team => team == TeamId.Blue
                    ? GameRaceContext.BlueRace
                    : GameRaceContext.RedRace);

            // 10-3-2a. [2026-12-13 물안개 VFX 제작] MistShrine 물안개 cast · loop 화면 구독자.
            //   시전 표현(확정 · 수신)을 받아 건물 중심에 cast 1회 + loop를 지속 시간 동안 띄운다(표현 전용).
            //   위 구독자들과 같은 방식 — AddComponent(없을 때만) + 맵마다 Initialize(이전 구독 · 이펙트를 먼저 정리).
            //   프리셋 칸은 BuildingEffectConfig의 MistShrine 칸, 반경 · 지속 시간은 _mistShrine(판정과 같은 값)에서 읽는다.
            var mistVfxPresenter = GetComponent<MistShrineMistVfxPresenter>();
            if (mistVfxPresenter == null) mistVfxPresenter = gameObject.AddComponent<MistShrineMistVfxPresenter>();
            var mistVfxPlacement = _buildingPlacement; // 이번 맵의 인스턴스를 붙잡아 둔다(람다가 다음 맵 것을 읽지 않게).
            mistVfxPresenter.Initialize(
                _mistShrine,
                _effectManager,
                _buildingEffectConfig,
                id => mistVfxPlacement?.GetBuilding(id),
                _buildingFactory != null ? _buildingFactory : null,
                _config != null ? _config.SkillVfxGroundYOffset : MistShrineMistVfxPresenter.DefaultGroundYOffset);

            // 10-3-2b. [2026-11-16 지원 스킬 새 상태 Task 단계 C — C-3] 일반 건물 상태 VFX(신목의 각성 건물 쉴드 · 단계 B 건물 재생) 화면 구독자.
            //   건물 대상 효과가 있는 스킬의 발동 표현(확정 · 수신)을 받아, 이 화면의 시전 팀 건물마다 스킬 자산 「건물 상태 VFX」 칸의
            //   프리팹을 효과 시간 동안 띄운다(표현 전용 — 발동 알림 재사용, 깨짐만 서버 알림). 위 탑 무력화 구독자와는 분리된 장치다.
            //   위 구독자들과 같은 방식 — AddComponent(없을 때만) + 맵마다 Initialize(이전 구독 · 이펙트를 먼저 정리).
            //   · 건물 목록: 이번 맵의 건물 배치 UseCase(클라이언트도 같은 Id로 건물 데이터를 갖는다).
            //   · 건물 위치: BuildingFactory(IBuildingObjectProvider) — 건물 GO가 이미 이 화면 좌표에 있다(가짜 null은 진짜 null로).
            //   ⚠️ IGameServices에는 아무것도 추가하지 않는다(Editor fixture 대역 구현 보호).
            var buildingStatusVfxPresenter = GetComponent<BuildingStatusVfxPresenter>();
            if (buildingStatusVfxPresenter == null) buildingStatusVfxPresenter = gameObject.AddComponent<BuildingStatusVfxPresenter>();
            buildingStatusVfxPresenter.Initialize(
                _skillActivation,
                _effectManager,
                _buildingPlacement,
                _buildingFactory != null ? _buildingFactory : null);

            var wavePresenter = GetComponent<WavePresentationPresenter>();
            if (wavePresenter == null) wavePresenter = gameObject.AddComponent<WavePresentationPresenter>();
            wavePresenter.Initialize(_unitCombat, _floatingHpTextSpawner);
            var bloomPresenter = GetComponent<BloomHealEffectPresenter>();
            if (bloomPresenter == null) bloomPresenter = gameObject.AddComponent<BloomHealEffectPresenter>();
            // 공통 pose provider만 사용한다. Root 쓰기/Red 재변환/target reparent 없음.
            var bloomFactory = _unitFactory;
            var bloomPoseProvider = _presentationPoseProvider;
            bloomPresenter.Initialize(_unitCombat.BloomHealEffects, _effectManager, target =>
            {
                var go = bloomFactory.GetUnitObject(target.Id);
                var view = go != null ? go.GetComponent<UnitView>() : null;
                return view != null && ReferenceEquals(view.Data, target) && go.activeInHierarchy
                    ? bloomPoseProvider.GetUnitTransform(target.Id) : null;
            });
            // 10-3-3. [2026-11-10 강화 상태 VFX — 지원 스킬 1차 강화 Task 구현 단위 ②] 강화 스킬 상태 VFX 화면 구독자.
            //   강화 스킬(타입 C) 발동 표현(확정 · 수신)을 받아, 효과를 받은 유닛마다 스킬 자산 「강화 상태 VFX」 칸의 프리팹을
            //   붙이고 · 따라가게 하고 · 끝나면 뗀다(표현 전용 — 서버 판정 · RPC · 스키마 무변경, Plan D2 안 A).
            //   위 발동 VFX · 탑 무력화 구독자와 같은 방식 — AddComponent(없을 때만) + 맵마다 Initialize(이전 구독 · 이펙트를 먼저 정리).
            //   · 스킬 데이터 조회: 이번 맵의 스킬 UseCase(FindSkillData — 발동 판정과 같은 로드아웃 · 팀→종족 변환).
            //   · 대상 유닛 목록: 이번 맵의 유닛 UseCase(이 화면 도메인의 유닛 — Client도 같은 Id로 유닛 데이터를 갖는다).
            //   · 몸 위치: 화상 · 독 · 힐과 같은 공통 pose 함수(유닛 View가 그 유닛 데이터를 들고 있고 활성일 때만 보이는 몸 Transform).
            //   ⚠️ IGameServices에는 아무것도 추가하지 않는다(Editor fixture 대역 구현 보호).
            var buffVfxPresenter = GetComponent<UnitBuffVfxPresenter>();
            if (buffVfxPresenter == null) buffVfxPresenter = gameObject.AddComponent<UnitBuffVfxPresenter>();
            buffVfxPresenter.Initialize(_skillActivation, _effectManager, _unitSpawn, target =>
            {
                var go = bloomFactory.GetUnitObject(target.Id);
                var view = go != null ? go.GetComponent<UnitView>() : null;
                return view != null && ReferenceEquals(view.Data, target) && go.activeInHierarchy
                    ? bloomPoseProvider.GetUnitTransform(target.Id) : null;
            });

            var waveOwnerCombat = _unitCombat;
            var damagePresenter = GetComponent<TimedDamageEffectPresenter>();
            if (damagePresenter == null) damagePresenter = gameObject.AddComponent<TimedDamageEffectPresenter>();
            damagePresenter.Initialize(_unitCombat.TimedDamageEffects, _effectManager, target =>
            {
                var go = bloomFactory.GetUnitObject(target.Id);
                var view = go != null ? go.GetComponent<UnitView>() : null;
                return view != null && ReferenceEquals(view.Data, target) && go.activeInHierarchy
                    ? bloomPoseProvider.GetUnitTransform(target.Id) : null;
            });
            _floatingHpTextSpawner?.SetWaveOwnerReady(() => waveOwnerCombat.WavePresentationOwned);

            // 10-4. 피격 표현 큐 초기화 (Phase 2 — 축 3).
            //   피격 연출(HP 텍스트·피격 VFX·타격 반응)을 공격자의 로컬 타격 프레임(OnAttackHit)에 맞춰 방출.
            //   씬에 수동 배치하지 않고 조합 루트인 이 GameObject에 AddComponent하여 Inspector 작업을 없앤다.
            //   맵 재로드 시 이미 부착돼 있으면 재사용(중복 AddComponent 방지)하고 Initialize만 다시 호출한다.
            //   EffectManager.Initialize 이후에 두어야 GetHit(피격 프리셋 조회)가 정상 동작한다.
            if (_hitPresentationQueue == null)
                _hitPresentationQueue = gameObject.AddComponent<HitPresentationQueue>();
            _hitPresentationQueue.SetAttackEffectClock(() => _unitCombat.WaveServerTime);
            if (_effectManager != null) _effectManager.AttackEffectClock = () => _unitCombat.WaveServerTime;
            _hitPresentationQueue.SetWaveOwnerReady(() => waveOwnerCombat.WavePresentationOwned);
            _hitPresentationQueue.Initialize(
                _floatingHpTextSpawner,
                _unitFactory,
                _buildingFactory,
                _unitSpawn,
                _buildingPlacement,
                _presentationPoseProvider);

            // 10-4-1. [2026-10-20 서버 권위 투사체] 투사체 화면 단일 소비자.
            //   서버 발사 기록으로 투사체를 그리고, 서버 착탄 결과로 착탄 이펙트·피해 숫자를 화면상 착탄 순간에 1회 낸다.
            //   피격 표현 큐 초기화 뒤에 둔다(착탄 순간 숫자를 이 큐로 방출하므로). 씬 배치 없이 AddComponent한다(파도 소비자와 같은 방식).
            var projectilePresenter = GetComponent<ProjectilePresentationPresenter>();
            if (projectilePresenter == null) projectilePresenter = gameObject.AddComponent<ProjectilePresentationPresenter>();
            projectilePresenter.Initialize(_unitCombat, _hitPresentationQueue, _unitFactory, _buildingFactory,
                _presentationPoseProvider);
            _hitPresentationQueue.SetProjectileOwnerReady(() => projectilePresenter != null && projectilePresenter.IsReady);

            // 10-4-2. [2026-10-26 수정안 (a)] 투사체 사망타의 "사망 표현"을 화면 착탄까지 미루는 조율자.
            //   피격 표현 큐 보관함의 사망타 번호표가 화면에 나오는 순간(숫자 "0"과 같은 순간)에 사망 대역이 쓰러짐·사망 VFX·SFX를 낸다.
            //   상한 0.3초. 서버 판정·도메인 제거·NGO Despawn 시각은 바꾸지 않는다. 맵 재로드 때 이전 경기 대역은 표현 없이 치운다.
            var deathPresenter = GetComponent<DeferredUnitDeathPresenter>();
            if (deathPresenter == null) deathPresenter = gameObject.AddComponent<DeferredUnitDeathPresenter>();
            deathPresenter.Initialize(_hitPresentationQueue);

            // 10-4-3. [2026-10-26 수정안 (a)] 화상(InfernoSpirit) VFX 시작을 투사체 화면 착탄에 맞춘다.
            //   표시 시각 = 서버 시계 − (순수 Client면 투사체 화면 지연, 싱글·Host면 0) — 투사체 화면 소비자와 같은 식(Presenter Update).
            //   같은 공격자의 투사체 피해가 아직 화면 착탄 대기 중이면 그 착탄까지 미룬다(상한 0.3초).
            //   [2026-10-27 단계 E] 독(MushroomBomber)도 같은 두 함수로 미룬다 — 어느 종류를 미룰지는
            //   ProjectileAlignedTimedDamageStart.IsProjectileAligned가 정하므로 여기 연결은 바뀌지 않는다(주석만 추가).
            var alignmentCombat = _unitCombat;
            var alignmentHits = _hitPresentationQueue;
            damagePresenter.SetProjectileImpactAlignment(
                () =>
                {
                    double serverNow = alignmentCombat.ProjectileServerTime;
                    bool pureClient = NetworkContext.IsNetworkActive && !NetworkContext.IsNetworkServer;
                    return serverNow - (pureClient ? ProjectilePresentationPresenter.ClientPresentationDelaySeconds : 0d);
                },
                (target, attackerId) => alignmentHits != null && alignmentHits.HasHeldProjectileHit(target, attackerId));

            // C3 read-only Presenter는 효과 writer를 주입받지 않는다. 기존 큐 초기화 뒤 조합해
            // 관측만 시작하며, Legacy HP/VFX/Animator/OnAttackHit 경로는 그대로 단일 emitter다.
            if (_unitAttackResultPresentationShadow == null)
                _unitAttackResultPresentationShadow =
                    gameObject.AddComponent<UnitAttackResultPresentationShadow>();
            // 이번 맵의 서비스를 캡처한다. 맵 재생성 뒤의 _unitCombat을 이전 공급자가
            // 읽으면 안 된다. WaveServerTime의 싱글용 fallback은 멀티 C3 시각으로 쓰지
            // 않도록 NGO 활성/Listening/shutdown을 먼저 검사하고 같은 서비스에서만 조회한다.
            var tickOwnerCombat = _unitCombat;
            _unitAttackResultPresentationShadow.Initialize(() =>
            {
                var network = Unity.Netcode.NetworkManager.Singleton;
                if (!ReferenceEquals(_unitCombat, tickOwnerCombat) || tickOwnerCombat == null
                    || !NetworkContext.IsNetworkActive || network == null
                    || !network.IsListening || network.ShutdownInProgress)
                    return double.NaN;
                return tickOwnerCombat.WaveServerTime;
            });

            // 11. Castle 자동 배치 (좌표는 3-A 의 투영 결과에서 온다)
            PlaceCastles(orientation, oc);

            // 12. 시작 채굴소 자동 건설 (광산 타일 자체는 3-A 에서 이미 새겨졌다)
            PlaceGoldMines(orientation, oc);

            // 13. 금광 렌더링
            if (_gridRenderer != null)
                _gridRenderer.RenderGoldMines(_grid);

            // 14. 게임 시작 이벤트 발행 — 등록된 UI 들에 새 게임이 시작됐음을 알린다.
            // 이 줄은 맵 로드의 마지막 줄이 아니다. 앞 단계(그리드·UseCase·와이어링·Castle/시작 채굴소 배치)는
            // 이미 끝나 있지만, 발행한 뒤에 마무리 단계가 이어진다:
            //   · 건물이 바뀔 때 유닛 경로를 즉시 다시 계산하게 하는 구독 걸기
            //   · 전역 로딩 표시 끄기
            // 그래서 이 이벤트를 받는 쪽은 위에 나열한 일들이 아직 실행되지 않았다는 전제로 써야 한다
            // (예: 받는 순간 로딩 표시가 이미 꺼져 있다고 가정하면 안 된다).
            // 같은 사실을 UI 계약 인터페이스의 시작 콜백 설명도 적고 있다.
            GameEvents.OnGameStarted.OnNext(Unit.Default);

            // 15. 새 규칙 4 — 건물 변경 시 모든 유닛 경로 즉시 재계산.
            //     이 시점이면 _unitFactory / _unitMovement / _flowFieldService 모두 준비됨.
            SetupEagerRepathOnBuildingChanges();

            // 16. Game 씬이 완전히 준비된 시점이다.
            //     게임 시작/재경기 등으로 다른 곳에서 켜둔 전역 로딩 인디케이터를 여기서 끈다(UI 규칙 L-3).
            //     어디서 켰든 목적지 씬(Game)이 준비되면 자동으로 꺼지도록 책임을 일원화한다.
            UIManager.Instance?.ShowLoading(false);

            // [밸런싱] 하네스 모드: 지정 배율로 시간 가속을 건다.
            // LoadMap 앞부분에서 timeScale을 1로 복원하므로 적용은 반드시 끝에서 한다.
            if (!isNetworkMode && BalancingMatchOverride.Enabled)
                Time.timeScale = BalancingMatchOverride.TimeScale;
        }

        // ====================================================================
        // 유닛 관리
        // ====================================================================

        /// <summary>
        /// 기존 유닛/건물 전체 제거. 맵 전환 시 호출.
        /// </summary>
        private void ClearAll()
        {
            _unitAttackResultPresentationShadow?.CloseClock();
            _unitCombat?.CloseTorrentLaunches("map-clear");
            _unitCombat?.CloseProjectiles("map-clear");
            if (_unitFactory != null)
                _unitFactory.DestroyAllUnits();

            if (_buildingFactory != null)
                _buildingFactory.DestroyAllBuildings();

            _buildingPlacement?.Clear();

            // ────────────────────────────────────────────────────────────
            // 혼잡도 시스템 정리.
            //   - 누적된 혼잡도 비우기: 다음 게임이 0에서 시작하도록.
            //   - OnUnitEnteredTile 구독 해제: 다음 LoadMap()의 CreateUseCases가 새로 구독한다.
            // ────────────────────────────────────────────────────────────
            _congestionMap?.Clear();

            _congestionSub?.Dispose();
            _congestionSub = null;

            // [Phase 4] 연구소 파괴 구독 해제 + 연구 강화 상태 리셋(재경기/맵 전환 시 잔여 레벨 차단).
            _labDestroyedSub?.Dispose();
            _labDestroyedSub = null;
            _unitUpgrade?.Reset();

            // [MistShrine] 신전 파괴 구독 해제 + 물안개/자동 모드/쿨다운 전체 초기화
            //   (재경기·맵 전환 시 이전 게임의 물안개나 쿨다운이 남지 않도록).
            _mistShrineDestroyedSub?.Dispose();
            _mistShrineDestroyedSub = null;
            _mistShrine?.ClearAll();

            // [EMP — 2026-11-04 EMP Task 커밋 1] 방어탑 파괴 시 무력화 기록 정리 구독 해제.
            //   서비스 자체는 다음 LoadMap()의 CreateUseCases가 새로 만들고 구독도 다시 건다(이전 경기 무력화가 남지 않는다).
            _towerDisableDestroyedSub?.Dispose();
            _towerDisableDestroyedSub = null;

            // [2026-11-11 지속 상태 구역 Task] 유닛 사망 → 구역 구성원 정리 구독 해제(다음 LoadMap이 새 서비스와 함께 다시 건다).
            _skillZoneUnitDiedSub?.Dispose();
            _skillZoneUnitDiedSub = null;

            // [2026-11-16 지원 스킬 새 상태 — A-1 · A-3] 유닛 사망 → 지원 스킬 효과 정리 구독 · 순수 클라 생산 막대 거울 구독 해제
            //   (다음 LoadMap이 새 서비스 · 새 생산 UseCase와 함께 다시 건다).
            _supportEffectUnitDiedSub?.Dispose();
            _supportEffectUnitDiedSub = null;
            _productionMirrorActivationSub?.Dispose();
            _productionMirrorActivationSub = null;
            // [2026-11-16 단계 C — C-1] 건물 파괴 · 업그레이드 → 지원 스킬 효과 정리 구독 해제(다음 LoadMap이 새 서비스와 함께 다시 건다).
            _supportEffectBuildingDiedSub?.Dispose();
            _supportEffectBuildingDiedSub = null;
            _supportEffectBuildingUpgradedSub?.Dispose();
            _supportEffectBuildingUpgradedSub = null;

            // 이전 게임 종료 UseCase 정리
            _gameEnd?.Dispose();
            _gameEnd = null;

            // 인구 UseCase 이벤트 구독 해제 — 재경기 시 누적 카운트 방지.
            _population?.Dispose();
            _population = null;

            // 게임 종료 UI 숨김
            if (_gameEndUI != null)
                _gameEndUI.Hide();

            // eager 재경로 트리거 구독 정리. 다음 LoadMap에서 다시 구독한다.
            _eagerRepathSubscriptions?.Dispose();
            _eagerRepathSubscriptions = null;
        }

        // ====================================================================
        // Castle / 금광 자동 배치
        // ====================================================================

        /// <summary>
        /// 양 팀 Castle 자동 배치. 게임 시작 시 호출.
        /// 좌표는 이번 판의 맵 설계도(MapDefinition)를 투영한 결과에서 온다.
        /// </summary>
        /// <param name="orientation">헥스 방향(옛 하드코딩 경로를 되살릴 때 쓰인다)</param>
        /// <param name="oc">해당 방향의 격자 설정(옛 하드코딩 경로를 되살릴 때 쓰인다)</param>
        private void PlaceCastles(HexOrientation orientation, OrientationConfig oc)
        {
            if (_buildingPlacement == null) return;

            // ────────────────────────────────────────────────────────────────
            // [2단계 대체 대기] 무작위 맵 이전의 "좌표를 코드에 박아 두는" 배치 경로.
            //   맵마다 성 자리가 달라졌으므로 더 이상 쓰지 않는다. 아래 무작위 맵
            //   경로가 실기로 검증될 때까지 되돌릴 수단으로 남겨 둔다(WORKFLOW.md [4]).
            //   최종 삭제 시 이 표식을 grep 으로 한 번에 찾는다.
            // ────────────────────────────────────────────────────────────────
            //
            // // Blue Castle: 하단 중앙
            // // 종족에 따라 Castle HP가 다르므로 GameRaceContext에서 종족을 조회하여 전달
            // HexCoord bluePos = HexGrid.OffsetToCube(
            //     oc.GridWidth / 2, oc.GridHeight - 2, orientation);
            // _buildingPlacement.PlaceBuilding(BuildingType.Castle, TeamId.Blue, bluePos,
            //     GameRaceContext.BlueRace);
            //
            // // Red Castle: 상단 중앙
            // HexCoord redPos = HexGrid.OffsetToCube(
            //     oc.GridWidth / 2, 1, orientation);
            // _buildingPlacement.PlaceBuilding(BuildingType.Castle, TeamId.Red, redPos,
            //     GameRaceContext.RedRace);

            // ── 무작위 맵 경로 ──────────────────────────────────────────────
            // 맵 준비/투영이 실패했다면 성을 세울 자리를 모른다. 이때 임의의 자리에
            // 세우면 "맵이 이상하다"가 아니라 "게임이 이상하다"로 보이게 되므로,
            // 아무것도 하지 않는다. 실패 사유는 PrepareAndProjectMap 이 이미 남겼다.
            if (_mapProjection == null || !_mapProjection.IsSucceeded) return;

            foreach (MapTeamPlacement castle in _mapProjection.Castles)
            {
                // 종족에 따라 Castle HP가 다르므로 GameRaceContext에서 종족을 조회하여 전달.
                RaceId race = (castle.Team == TeamId.Blue)
                    ? GameRaceContext.BlueRace
                    : GameRaceContext.RedRace;

                _buildingPlacement.PlaceBuilding(BuildingType.Castle, castle.Team, castle.Coord, race);
            }
        }

        /// <summary>
        /// 시작 채굴소 자동 건설.
        ///
        /// 금광 타일 자체(MineKind)는 이제 이 메서드가 찍지 않는다.
        /// 3-A 의 투영(MapProjectionUseCase)이 설계도의 광산 목록을 보고 이미 새겨 두었다.
        /// 여기 남는 일은 "각 팀 시작 광산 위에 채굴소를 세우는 것" 하나뿐이다.
        /// </summary>
        /// <param name="orientation">헥스 방향(옛 하드코딩 경로를 되살릴 때 쓰인다)</param>
        /// <param name="oc">해당 방향의 격자 설정(옛 하드코딩 경로를 되살릴 때 쓰인다)</param>
        private void PlaceGoldMines(HexOrientation orientation, OrientationConfig oc)
        {
            if (_grid == null) return;

            // ────────────────────────────────────────────────────────────────
            // [2단계 대체 대기] 무작위 맵 이전의 "좌표를 코드에 박아 두는" 금광 배치 경로.
            //   광산 자리가 맵마다 달라졌으므로 더 이상 쓰지 않는다. 아래 무작위 맵
            //   경로가 실기로 검증될 때까지 되돌릴 수단으로 남겨 둔다(WORKFLOW.md [4]).
            //   최종 삭제 시 이 표식을 grep 으로 한 번에 찾는다.
            //
            //   🔴 1단계에서 지우지 못했던 "숨은 참조"가 바로 이 구간이다.
            //      아래 시작 채굴소 자동 건설이 좌표 배열을 직접 읽고 있었기 때문에
            //      배열만 지우면 채굴소 건설이 함께 깨졌다. 이번에는 그 연결을 끊어
            //      채굴소 좌표를 투영 결과(설계도의 시작 광산 목록)에서 받는다.
            // ────────────────────────────────────────────────────────────────
            //
            // int centerCol = oc.GridWidth / 2; // 맵 중앙 열
            // int blueRow = oc.GridHeight - 2;  // Blue Castle 행
            // int redRow = 1;                   // Red Castle 행
            // int midRow = oc.GridHeight / 2;   // 맵 중앙 행
            //
            // // 시작 금광 (각 팀 Castle 횡 2칸, 채굴소 자동 건설)
            // int[][] startingMines = new int[][]
            // {
            //     new int[] { centerCol - 2, blueRow }, // Blue 시작 금광
            //     new int[] { centerCol - 2, redRow },  // Red 시작 금광
            // };
            //
            // // 중립 금광 (맵 중앙 부근 2개)
            // int[][] neutralMines = new int[][]
            // {
            //     new int[] { 2, midRow },
            //     new int[] { 8, midRow },
            // };
            //
            // // 금광 타일 설정.
            // // 예전에는 "금광이 있다" 플래그와 "이동 불가" 플래그를 나란히 두 번 대입했지만,
            // // 이제는 MineKind 하나만 설정하면 이동 가능 여부가 자동으로 계산된다.
            // // 어떤 팀의 광산인지(BlueStart/RedStart/Neutral)까지 구분해 넣기 위해
            // // 매개변수로 MineKind를 받는다.
            // void SetGoldMine(int col, int row, MineKind mineKind)
            // {
            //     HexCoord coord = HexGrid.OffsetToCube(col, row, orientation);
            //     HexTile tile = _grid.GetTile(coord);
            //     if (tile != null)
            //     {
            //         tile.MineKind = mineKind;
            //     }
            // }
            //
            // // 시작 금광은 팀별로 MineKind가 다르므로 배열 순회 대신 하나씩 명시적으로 호출한다.
            // // 좌표는 위 배열을 그대로 사용해 좌표 계산이 두 벌로 갈라지지 않게 한다.
            // SetGoldMine(startingMines[0][0], startingMines[0][1], MineKind.BlueStart);
            // SetGoldMine(startingMines[1][0], startingMines[1][1], MineKind.RedStart);
            //
            // // 중립 금광은 전부 같은 종류이므로 기존처럼 순회한다.
            // foreach (var m in neutralMines) SetGoldMine(m[0], m[1], MineKind.Neutral);
            //
            // // 시작 채굴소 자동 건설 (금광 타일 위에 직접 배치)
            // if (_buildingPlacement != null)
            // {
            //     // Blue 시작 채굴소
            //     // 종족에 따라 MiningPost HP가 다르므로 GameRaceContext에서 종족을 조회하여 전달
            //     HexCoord blueMinePos = HexGrid.OffsetToCube(
            //         startingMines[0][0], startingMines[0][1], orientation);
            //     _buildingPlacement.PlaceMiningPostDirect(TeamId.Blue, blueMinePos,
            //         GameRaceContext.BlueRace);
            //
            //     // Red 시작 채굴소
            //     HexCoord redMinePos = HexGrid.OffsetToCube(
            //         startingMines[1][0], startingMines[1][1], orientation);
            //     _buildingPlacement.PlaceMiningPostDirect(TeamId.Red, redMinePos,
            //         GameRaceContext.RedRace);
            // }

            // ── 무작위 맵 경로 ──────────────────────────────────────────────
            if (_buildingPlacement == null) return;
            if (_mapProjection == null || !_mapProjection.IsSucceeded) return;

            foreach (MapTeamPlacement mine in _mapProjection.StartingMines)
            {
                // 종족에 따라 MiningPost HP가 다르므로 GameRaceContext에서 종족을 조회하여 전달.
                RaceId race = (mine.Team == TeamId.Blue)
                    ? GameRaceContext.BlueRace
                    : GameRaceContext.RedRace;

                // PlaceMiningPostDirect 는 "인접 타일이 우리 팀인가" 조건을 건너뛴다.
                // 경기 시작 시점에는 아직 아무 영토도 없으므로 그 조건을 만족할 수 없다.
                _buildingPlacement.PlaceMiningPostDirect(mine.Team, mine.Coord, race);
            }
        }

        // ====================================================================
        // 무작위 맵 준비 + 투영 (2단계 H)
        // ====================================================================

        /// <summary>
        /// 이번 판의 맵을 만들고(<see cref="PrepareMap"/>) 곧바로 격자에 새긴다(<see cref="ProjectMap"/>).
        ///
        /// 🔴 이 함수는 <b>이름만 남은 래퍼</b>다(무작위 맵 3단계 D).
        ///    원래 한 함수 안에서 하던 "준비"와 "투영"을 두 함수로 갈랐는데,
        ///    <b>부르는 쪽(LoadMap)은 한 글자도 바뀌지 않게</b> 하려고 옛 이름을 그대로 남겼다.
        ///    가른 이유는 멀티플레이 때문이다 — 규칙 16 이 "해시 대조가 씬 전환보다 먼저"라고
        ///    정하므로, Host 는 <b>로비에서 준비</b>하고 <b>전투 씬에서 투영</b>해야 하고
        ///    Client 는 <b>준비 없이 투영만</b> 해야 한다. 즉 두 일이 다른 시점·다른 주체가 된다.
        ///    ✅ 그 배선은 끝났다. 이 래퍼는 <b>먼저 멀티인지 보고 갈라진다</b> —
        ///       멀티면 로비에서 확정된 맵을 인계받아 <b>새기기만</b> 하고 곧바로 돌아가며,
        ///       싱글만 준비와 투영을 연달아 실행한다(아래 본문의 멀티 분기 참조).
        ///
        /// 🔴 동기 호출이다. 코루틴으로 바꾸지 않았다.
        ///    실측(데스크톱, 300회)에서 맵 준비는 중앙값 0ms · 95번째 0ms · 최대 7ms 였고,
        ///    첫 시도에서 검증을 통과하는 비율이 사실상 100% 라 실제로는 "한 번 만들고 끝"이다.
        ///    최악의 경우(100번 재시도)에도 로딩 화면에서 한 번 걸리는 수준이다.
        ///
        /// 💡 이상적으로는 이 함수를 부르기 직전에 한 프레임을 넘기는 것이 좋다.
        ///    그래야 로딩 UI 가 화면에 실제로 그려진 뒤에 계산이 시작된다.
        ///    지금은 LoadMap 전체가 동기 함수라 그 자리가 없다. 프레임을 넘기려면
        ///    LoadMap 을 코루틴으로 바꿔야 하는데, 그러면 LoadMap 을 부르는 모든 곳이
        ///    함께 흔들린다. H 단계는 이미 화면이 바뀌는 가장 위험한 단계라
        ///    그 개조를 겹치지 않기로 했다(별도 작업으로 제안).
        /// </summary>
        private void PrepareAndProjectMap()
        {
            // 이전 판의 결과가 남아 새 판에 섞여 들지 않도록 먼저 비운다.
            //
            // 🔴 이 두 줄과 바로 아래 가드는 <b>일부러 래퍼에 남겨 두었다.</b>
            //    가르기 전과 실행 순서가 한 칸도 달라지면 안 되기 때문이다. 특히
            //    _mapProjection 을 비우는 일은 "맵 준비가 실패한 판"에서도 반드시 실행돼야 한다 —
            //    준비 실패로 일찍 돌아가면 투영은 아예 안 하는데, 그때 이 줄이 없으면
            //    <b>지난 판의 투영 결과가 그대로 남아</b> 성·시작 채굴소가 옛 자리에 배치된다.
            _mapPreparation = null;
            _mapProjection = null;

            // _config 는 준비에, _grid 는 투영에 필요하다. 둘 중 하나라도 없으면
            // 아무것도 하지 않는다 — 가르기 전과 같은 조건·같은 자리다.
            if (_config == null || _grid == null) return;

            // ── 멀티플레이: 준비하지 않고 「새기기만」 한다 (무작위 맵 3단계 I) ──────────
            //
            // 🔴 왜 멀티는 여기서 갈라지는가 (초급자용):
            //    멀티에서 맵을 정하는 권한은 Host 에게만 있다(규칙 12). Host 는 **로비에서**
            //    맵을 만들어 Client 에게 통째로 보내고, 양쪽 해시가 같을 때만 전투 씬으로
            //    넘어온다(규칙 16). 그러니 전투 씬에 도착한 시점에는 **이번 판의 맵이 이미
            //    확정돼 있다.** 여기서 또 만들면 그 확정된 맵과 다른 맵이 하나 더 생기고,
            //    둘이 갈라질 자리가 생긴다. 그래서 Host 도 Client 도 똑같이,
            //    로비에서 확정된 것을 MapHandoff 로 받아 **투영만** 한다.
            //
            // ⚠️ 싱글플레이는 이 분기에 들어오지 않는다 — 아래 기존 경로 그대로 준비 + 투영이다.
            if (IsNetworkMode())
            {
                ProjectHandedOverMap();
                return;
            }

            MapPreparationResult prepared = PrepareMap();

            // 준비가 실패했으면 여기서 끝난다(실패 로그는 PrepareMap 안에서 이미 남겼다).
            // 가르기 전의 "if (!prepared.IsSucceeded) { 로그; return; }" 와 완전히 같은 지점이다.
            if (prepared == null)
            {
                // 🔴 [2026-09-28 신설] 종전에는 **조용히 돌아갔다.** 그러면 땅이 그려지지 않은
                //    텅 빈 전투 화면만 남고 안내도, 나갈 방법도 없다(공통 UI 규칙 M-4 가 고치려는 것).
                //    ⚠️ 돌아가는 동작 자체는 그대로다 — 알리는 일만 더했다.
                NotifySingleMapPreparationFailed();
                return;
            }

            // 🔴 [2026-09-29 확장] 격자에 새기는 단계의 실패도 「맵 생성 실패」로 다룬다
            //    (공통 UI 규칙 M-4 — 적용 범위가 사용자 확정으로 「어떤 시점이건」이 됐다).
            //
            //    ⚠️ 통보 수단을 새로 만들지 않고 바로 위 준비 실패와 **완전히 같은 것**을 쓴다.
            //       같은 사건(이번 판의 맵을 쓸 수 없다)이고 사용자가 취할 행동도 같기 때문이다.
            //       사유별로 채널·문구를 쪼개지 않는다는 판단은 규칙 M-4 가 이미 확정해 두었다.
            //
            //    ⚠️ 여기서도 「돌아가는 동작 자체」는 그대로다 — 실패해도 LoadMap 은 끝까지 진행한다.
            //       알리는 일만 더했다.
            if (!ProjectMap(prepared))
            {
                NotifySingleMapPreparationFailed();
            }
        }

        /// <summary>
        /// 🔴 <b>싱글플레이에서 이번 판의 맵을 만들지 못했을 때 화면에 알린다</b>
        /// (<c>GameSystemRules_UI.md</c> 「공통 UI 규칙」 규칙 M-4).
        ///
        /// <para>
        /// 🔴 <b>[2026-09-29] 부르는 자리가 둘이 됐다</b> — ① 맵을 <b>만들지</b> 못했을 때
        /// ② 만든 맵을 격자에 <b>새기지</b> 못했을 때(<see cref="ProjectMap"/> 가 false 를 돌려준 경우).
        /// 규칙 M-4 의 적용 범위가 「어떤 시점이건 맵 생성 실패로 본다」로 확정돼 두 실패를 <b>한 사건</b>으로
        /// 다루며, 그래서 이 함수도 채널도 <b>둘로 늘리지 않았다.</b>
        /// ⚠️ 이름이 앞 단계만 가리키는 것처럼 보이지만 실제 범위는 두 단계다 — 이름을 바꾸지 않은 이유는
        /// 이 함수가 쓰는 <b>이벤트 채널 이름과 짝을 맞춘 것</b>이고, 그 채널 이름을 바꾸면 구독부와 문서까지
        /// 함께 흔들려 이번 범위를 넘기 때문이다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>이 자리는 구조적으로 싱글 전용이다.</b> 부르는 <see cref="PrepareAndProjectMap"/> 가
        /// 맨 앞에서 멀티를 걸러내므로(멀티는 맵을 만들지 않고 로비에서 확정된 것을 새기기만 한다 —
        /// 규칙 12 · 16) 멀티플레이는 여기에 도달하지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>하는 일은 둘이다.</b>
        /// <list type="number">
        ///   <item><b>싱글 전용 채널로 실패를 방송한다</b> — 결과 화면(<c>GameEndUI</c>)이 구독해
        ///         <b>깃발만</b> 세운다. 그 화면이 스스로 되살아나는 것은
        ///         「다시하기」가 맵 재로드에서 돌아온 뒤다(규칙 M-4 둘째 불릿).</item>
        ///   <item><b>최초 경기라면 모달 팝업을 띄운다</b>(규칙 M-4 첫 불릿 · 규칙 8 · 9).</item>
        /// </list>
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>왜 같은 실패에 안내가 둘로 갈리는가</b> — 실패가 나는 코드 지점은 <b>한 곳</b>인데
        /// 상황은 <b>둘</b>이고(최초 경기 / 결과 화면의 「다시하기」), 규칙 M-4 가 그 둘에
        /// <b>서로 다른 화면</b>을 정해 두었다. 🔴 <b>둘을 함께 띄우면 규칙 D-3 을 어긴다</b> —
        /// 모달이 결과 화면의 「로비로」 버튼을 덮어 사용자가 스스로 나갈 길을 가린다.
        /// 그래서 <b>「다시하기」 구간에는 모달을 띄우지 않는다.</b>
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>전역 로딩 표시를 여기서 끄지 않는다.</b> 이 함수가 돌아간 뒤에도
        /// <see cref="LoadMap"/> 은 끝까지 진행하고, 그 <b>마지막 줄이 무조건 로딩을 끈다</b>
        /// (UI 규칙 L-3 — 목적지 씬이 준비되면 끄는 책임이 한 곳에 모여 있다).
        /// 여기서 또 끄면 그 책임이 두 곳으로 흩어진다.
        /// </para>
        /// </summary>
        private void NotifySingleMapPreparationFailed()
        {
            // ① 결과 화면에 알린다(구독자는 깃발만 세운다).
            //    🔴 발행이 동기라서 이 줄 안에서 구독자가 곧바로 실행된다 —
            //       그래서 구독자 쪽이 화면을 건드리지 않는다는 계약이 중요하다.
            GameEvents.OnSingleMapPreparationFailed.OnNext(Unit.Default);

            // ② 결과 화면의 「다시하기」가 부른 재로드라면 여기서 끝낸다 —
            //    그 상황의 안내는 결과 화면이 스스로 한다.
            if (IsMapReloadFromResultScreen())
            {
                return;
            }

            // ③ 최초 경기 실패 — 모달 팝업으로 알린다.
            //
            //    🔴 새 UI 컴포넌트를 만들지 않는다. 이미 프로젝트 전역에서 쓰는 확인/취소 팝업을
            //       그대로 쓴다(같은 Game 씬의 InGameSettingsUI 도 이것을 쓴다 — 검증된 경로).
            //       확정 사양에 제목이 없고 이 팝업도 제목을 받지 않아 모양이 정확히 맞는다.
            //    🔴 배경을 눌러도 닫히지 않는다(규칙 9) — 이 팝업은 모달이라 버튼으로만 닫힌다.
            //       그래서 「아무것도 고르지 않고 갇히는」 상태가 생기지 않는다.
            //    ⚠️ UIManager 는 Login 씬에서 만들어져 살아 있는 전역 객체라, 씬을 직접 열어
            //       실행하면 없을 수 있다. 그래서 프로젝트 관례대로 null 안전 호출을 쓴다.
            UIManager.Instance?.ShowConfirm(
                SingleMapPreparationFailedMessage,
                onConfirm: () => LoadMap(HexOrientation.FlatTop),
                onCancel: ReturnToLobbyFromMapFailure,
                confirmLabel: SingleMapPreparationFailedRetryLabel,
                cancelLabel: SingleMapPreparationFailedLobbyLabel);
        }

        /// <summary>
        /// 지금 맵 로드가 <b>결과 화면의 「다시하기」</b>가 부른 것인가.
        ///
        /// <para>
        /// 🔴 <b>이것이 「최초 경기」와 「다시하기」를 가르는 유일한 기준</b>이며, 판단의 원천은
        /// 결과 화면 자신이다(<c>GameEndUI.IsRestartMapLoadInProgress</c>) — 그 버튼을 누른 것을
        /// 아는 것은 그 화면뿐이기 때문이다. 여기서는 <b>읽기만</b> 한다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ 결과 화면이 Inspector 에 연결돼 있지 않으면 <b>「최초 경기」로 본다</b>(false).
        /// 그쪽이 안전한 기본값이다 — 모달이라도 떠야 사용자가 나갈 길을 얻는다(규칙 D-3).
        /// </para>
        /// </summary>
        /// <returns>결과 화면이 부른 재로드면 true</returns>
        private bool IsMapReloadFromResultScreen()
        {
            return _gameEndUI != null && _gameEndUI.IsRestartMapLoadInProgress;
        }

        /// <summary>
        /// 최초 경기 맵 준비 실패 모달에서 <b>「로비로」</b>를 골랐을 때의 처리.
        ///
        /// <para>
        /// 🔴 <b>팝업을 닫는 호출을 여기에 넣지 않는다.</b> 확인/취소 팝업은 <b>버튼을 누른 그 자리에서
        /// 스스로 먼저 닫고</b> 그 다음에 이 콜백을 부른다. 즉 화면 점유(입력 차단 오버레이)가
        /// <b>이미 해제된 뒤</b>에 여기로 온다. 결과 화면의 로비 복귀 경로가 「팝업 닫기 →
        /// 로딩 표시 → 씬 전환」 순서를 지키라고 못 박은 것과 <b>같은 순서가 구조적으로 보장</b>된다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>시간(<c>Time.timeScale</c>)을 되돌리지 않는다</b> — <see cref="LoadMap"/> 이 이미
        /// 시작부에서 1 로 돌려 놓았고, 이 경로는 그 뒤에만 도달한다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>네트워크 종료 처리가 없다.</b> 이 자리는 싱글 전용이라 끌 네트워크가 없다
        /// (멀티의 로비 복귀는 <c>NetworkGameManager.BackToLobby</c> 가 맡는 별개 경로다).
        /// </para>
        /// </summary>
        private void ReturnToLobbyFromMapFailure()
        {
            // 로딩 표시는 이 호출이 안에서 함께 켠다(UI 규칙 L-3 · L-4 —
            // 씬 전환은 반드시 이 통로를 거쳐야 로딩 표시 누락이 생기지 않는다).
            SceneLoader.Load(SceneLoader.Lobby);
        }

        /// <summary>
        /// 이번 판의 맵 설계도를 만든다(<see cref="MapPreparationUseCase"/>). <b>격자에는 손대지 않는다.</b>
        ///
        /// 하는 일은 세 가지다 — ① root seed 를 정해 맵을 만들고 ② 그 결과를 _mapPreparation 에
        /// 보관하고 ③ 규칙 12 의 로그를 한 줄 내보낸다.
        ///
        /// ⚠️ <b>전제</b>: 호출 전에 _config 가 null 이 아니어야 한다(안에서 _config 를 읽는다).
        ///    현재 유일한 호출부인 <see cref="PrepareAndProjectMap"/> 가 앞에서 확인하고 부른다.
        /// </summary>
        /// <returns>준비에 성공한 결과. 실패했으면 null(실패 로그는 이 안에서 남긴다)</returns>
        private MapPreparationResult PrepareMap()
        {
            // 폴백 템플릿은 Resources 에서 읽는다(Infrastructure 구현체).
            // Application 의 조정자는 인터페이스만 알고 Unity 를 모른다.
            var preparation = new MapPreparationUseCase(new ResourcesMapFallbackTemplateSource());

            ulong rootSeed = CreateRootSeed();

            // 🔴 2026-09-14: 종전에는 두 번째 인자로 _config.MapTestModeEnabled 를 함께 넘겼다.
            //    「맵 테스트 모드」가 규칙에서 삭제돼(GameSystemRules_RandomMap.md 규칙 3 아래
            //    2026-09-14 개정 블록) Prepare 의 인자가 root seed 하나로 줄었다.
            MapPreparationResult prepared = preparation.Prepare(rootSeed);

#if UNITY_EDITOR
            // ────────────────────────────────────────────────────────────────
            // 🔴 [에디터 전용 개발 도구] 싱글 맵 준비 강제 실패 플래그
            //
            //   무엇인가: 「다음 싱글 맵 준비를 무조건 실패시킨다」는 1회용 토글이다.
            //             켜는 곳은 상단 메뉴 Hexiege/Debug/... 이고 저장은 EditorPrefs 다.
            //             왜 필요한지의 단일 소스는 ForcedMapPreparationFailure.cs 머리말이다.
            //
            //   🔴 릴리스 빌드에는 **이 블록이 존재하지 않는다** — 바로 위 에디터 전용 가드로 감쌌고
            //      ForcedMapPreparationFailure 자체도 같은 가드 안에만 있다. 즉 컴파일 단계에서
            //      통째로 사라지므로, 출시본에 실패를 만들어 내는 코드가 남을 수 없다.
            //
            //   ⚠️ 실패 처리는 **기존 실패 경로를 그대로 탄다** — 아래 「준비 실패」 분기가
            //      진짜 실패가 쓰는 바로 그 결말 자리다. 강제 실패용 경로를 따로 만들면
            //      「테스트에서 본 화면」과 「실제로 나는 화면」이 다를 수 있어 의미가 없어진다.
            //
            //   ⚠️ 이 자리는 멀티에 닿지 않는다 — PrepareMap() 자체가 싱글 전용 경로다.
            // ────────────────────────────────────────────────────────────────
            if (ForcedMapPreparationFailure.TryConsume())
            {
                // [개발/Warn] 🔴 로그를 보는 사람이 「진짜 실패」와 「강제 실패」를 반드시 구분할
                //   수 있어야 한다. 표식은 두 겹이다 — 이 안내 한 줄과, 아래 운영 실패 로그의
                //   사유 문장(ForcedFailureReason)이다.
                GameLog.Dev.Warn(MapLogSystem, nameof(GameBootstrapper),
                                 "[강제 실패] 개발용 플래그가 켜져 있어 이번 싱글 맵 준비를 " +
                                 "실패로 바꾼다(실제 장애가 아니다)",
                                 "Forced=" + nameof(ForcedMapPreparationFailure));

                prepared = BuildForcedFailureResult(prepared);
            }
#endif

            // 🔴 결과를 반드시 보관한다.
            //    문제가 생긴 맵을 다시 만들어 보려면 그 판의 root seed 가 있어야 하는데,
            //    seed 는 매 판 새로 뽑히므로 여기서 놓치면 영영 재현할 수 없다.
            //    보관은 로그와 별개로 필요하다 — 로그에는 해시 앞 16자만 실리지만
            //    여기에는 최종 맵 바이트·해시 원본까지 통째로 남기 때문이다.
            //    ⚠️ 종전에는 이 자리에 「다른 코드가 GetLastMapPreparation() 으로 같은 판의
            //       결과를 다시 읽는다」고 적혀 있었으나 사실이 아니어서 고쳤다(2026-09-09).
            //       그 접근자의 호출자는 0건이고 3단계가 끝나도 0건으로 남는다 —
            //       확정된 맵을 전투 씬으로 넘기는 일은 그 접근자가 아니라
            //       Application/MapHandoff.cs(정적 홀더)가 맡기 때문이다.
            _mapPreparation = prepared;

            // ── 규칙 12 「로그 필수 항목」을 운영 로그로 내보낸다 (2단계 K) ──────
            //
            // 🔴 왜 여기(호출부)에서 내보내고 MapPreparationUseCase 안에서 내보내지 않는가:
            //    그 조정자는 **일부러** UnityEngine 을 참조하지 않는 순수 C# 으로 두었다.
            //    그래야 Unity 없이 그 파일만 따로 컴파일해서 "100회 실패 → 폴백" 같은
            //    좀처럼 안 걸리는 경로까지 실제로 돌려 볼 수 있다. 거기에 로그 호출을 넣으면
            //    그 검증 수단이 통째로 사라진다. 그래서 조정자는 값만 결과 객체에 담아 주고,
            //    실제 발신은 Unity 를 아는 이 자리에서 한 번만 한다.
            //
            // 🔴 결말마다 줄은 **정확히 하나**다(LogRules 1.14 금지 8·9).
            //    성공/폴백/실패는 서로 배타적이므로 한 판에 두 줄이 남지 않는다.
            string preparationData = BuildMapPreparationLogData(prepared);

            if (!prepared.IsSucceeded)
            {
                // [운영/Error] 폴백 템플릿까지 실패했다 = 경기를 진행할 수 없다(복구 경로 없음).
                //   ⚠️ 실패 사유(FailureReason)는 사람이 읽는 자유 문장이라 message 쪽에 넣는다.
                //      key=value 에 넣으면 안 된다 — 그 문장에는 ", " 가 들어 있어 구분자와
                //      충돌해 필드 하나가 둘로 쪼개진다(LogRules 1.4).
                //   ⚠️ 종전에는 여기서 개발 로그만 남겼다. "운영 키 신설이 K 단계 범위" 라서였고,
                //      그 키가 이번에 생겼으므로 운영으로 올린다. 개발 로그로 두면 릴리스에서
                //      컴파일 단계에 사라져(LogRules 1.7) 정작 필요한 출시본에 기록이 없다.
                GameLog.Ops.Error(LogEvent.MapPreparationFailed, MapLogSystem, nameof(GameBootstrapper),
                                  "맵 준비 실패 — 성/광산을 배치하지 않는다: " +
                                  (prepared.FailureReason ?? "사유 없음"), preparationData);
                return null;
            }

            if (prepared.UsedFallback)
            {
                // [운영/Warn] 생성 시도가 전부 거부되어 폴백 템플릿으로 경기를 연다.
                //   맵 자체는 검증을 통과한 정상 맵이라 경기는 그대로 진행된다 → 축 A 는 Warn.
                GameLog.Ops.Warn(LogEvent.MapPreparationUsedFallbackTemplate, MapLogSystem,
                                 nameof(GameBootstrapper),
                                 "맵 생성 시도가 모두 거부되어 폴백 템플릿을 사용했다", preparationData);
            }
            else
            {
                // [운영/Info] 정상 경로로 맵이 확정됐다. 경기당 한 줄이며,
                //   위 두 키의 발생률을 계산할 때의 분모가 된다.
                GameLog.Ops.Info(LogEvent.MapPreparationSucceeded, MapLogSystem,
                                 nameof(GameBootstrapper), "맵 준비 완료", preparationData);
            }

            return prepared;
        }

#if UNITY_EDITOR
        /// <summary>
        /// 🔴 <b>[에디터 전용]</b> 강제 실패 플래그가 켜져 있을 때, 방금 만들어진 결과를
        /// <b>같은 판의 정보를 유지한 「실패 결과」로 바꿔</b> 돌려준다.
        ///
        /// <para>
        /// [초급자용 설명] 왜 그 자리에서 곧바로 돌아가지 않는가<br/>
        /// 곧바로 돌아가면 <b>진짜 실패가 남기는 운영 로그 한 줄이 빠진다.</b> 그러면
        /// 「테스트에서 본 것」과 「실제로 나는 것」이 로그에서부터 달라진다. 그래서 결과 객체만
        /// 실패로 바꿔 두고, <b>그 뒤의 실패 처리는 진짜 실패와 완전히 같은 줄들이 하게</b> 한다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>error code 를 <see cref="MapPreparationErrorCode.None"/> 으로 둔 것이 표식이다.</b>
        /// 진짜 실패는 언제나 구체적인 사유 코드를 싣고 돌아오므로
        /// <b>「실패인데 사유 코드가 None」인 조합은 정상 경로에서 만들어질 수 없다.</b>
        /// 그래서 로그만 보고도 강제 실패임을 알 수 있고, <b>새 enum 값을 추가하지 않아도 된다</b>
        /// (그 enum 의 숫자 값은 로그에 그대로 남는 값이라 함부로 늘리지 않는다).
        /// </para>
        ///
        /// <para>
        /// ⚠️ 맵 버전 · seed · 유형 같은 <b>「어느 판인가」 정보는 그대로 옮긴다.</b> 실패 로그가
        /// 그 값들을 싣기 때문이며, 비워 두면 강제 실패 로그만 모양이 달라진다.
        /// </para>
        /// </summary>
        /// <param name="real">조정자가 실제로 돌려준 결과(성공일 수도, 실패일 수도 있다)</param>
        /// <returns>같은 판의 정보를 유지한 실패 결과</returns>
        private static MapPreparationResult BuildForcedFailureResult(MapPreparationResult real)
        {
            // 조정자는 성공이든 실패든 반드시 결과 객체를 돌려주므로 여기서 null 이 될 수 없다.
            // 그래도 방어적으로 그대로 돌려준다 — 강제 실패가 없던 것과 동작이 같아진다.
            if (real == null) return null;

            return new MapPreparationResult(false, MapPreparationErrorCode.None,
                ForcedFailureReason, null, null, null,
                real.MapVersion, real.RootSeed, real.MapType, real.NeutralMineCount,
                real.StartingMineSide, real.InitialGold,
                real.ElapsedMilliseconds, real.AttemptCount, real.UsedFallback);
        }

        /// <summary>
        /// 🔴 <b>[에디터 전용]</b> 강제 실패가 운영 실패 로그의 <b>사유 문장</b>으로 싣는 값.
        /// 이 문장이 로그에 그대로 뜨므로, 한 줄만 보고도 실제 장애가 아님을 알 수 있다.
        /// </summary>
        private const string ForcedFailureReason =
            "[강제 실패] 개발용 플래그로 이번 싱글 맵 준비를 실패시켰다(실제 장애가 아니다)";
#endif

        /// <summary>
        /// [멀티플레이 전용] 로비에서 확정된 맵을 <see cref="MapHandoff"/> 에서 받아 그대로 새긴다.
        /// <b>맵을 만들지 않는다</b> — Host 든 Client 든 이 자리에서는 받아 쓰기만 한다.
        ///
        /// 🔴 인계가 비어 있으면(= 로비에서 확정된 맵이 넘어오지 않았다) <b>그 판은 성립하지 않는다.</b>
        ///    이때 "지난 판 맵"이나 "여기서 새로 만든 맵"으로 때우면 안 된다. 화면에는 멀쩡한 맵이
        ///    뜨고 경기도 굴러가므로 아무도 이상을 눈치채지 못하는데, 그것이 규칙 16
        ///    (*"전투 씬에서는 로비에서 확정한 맵 데이터만 사용해 맵을 구성한다"*)을 어기는
        ///    <b>가장 조용한 방식</b>이다. 최악의 경우 두 사람이 서로 다른 맵으로 싸우게 된다.
        ///    그래서 여기서는 <b>아무것도 새기지 않고 실패 로그만 남긴다</b> —
        ///    성·시작 광산이 배치되지 않으므로 "맵이 없다"는 사실이 화면에서도 곧바로 드러난다.
        ///    (지난 판 맵이 남는 일 자체는 MapHandoff.TryTake 의 「읽고 비운다」가 이미 막고 있다.)
        ///
        /// ⚠️ <b>전제</b>: 호출 전에 _grid 가 null 이 아니어야 한다.
        ///    현재 유일한 호출부인 <see cref="PrepareAndProjectMap"/> 가 앞에서 확인하고 부른다.
        /// </summary>
        private void ProjectHandedOverMap()
        {
            MapPreparationResult handedOver;

            if (!MapHandoff.TryTake(out handedOver))
            {
                // [운영/Error] 이 판은 진행할 수 없다(성·시작 광산을 배치하지 않는다).
                //
                // 🔴 왜 하필 MapPreparationFailed 키인가 — 키 선택의 근거를 남긴다.
                //    · 결과가 같다: 이 키의 정의가 "맵을 끝내 얻지 못해 **경기를 진행할 수 없다**
                //      (성·시작 광산을 배치하지 않는다)" 이고, 여기서 벌어지는 일이 정확히 그것이다.
                //    · MapProjectionFailed 는 쓰지 않는다: 그 키는 "맵은 있는데 격자에 못 새겼다"
                //      (격자 크기·헥스 방향 불일치)는 **설정 계통** 지표다. 여기서는 새길 맵 자체가
                //      없으므로 그 지표에 섞으면 "설정이 문제인가"를 영영 가릴 수 없게 된다.
                //    · 🔴 전송 결말 키 4종(MapTransferSucceeded / MapTransferFailed /
                //      MapHashMismatch / MapClientVerificationFailed)은 **절대 쓰지 않는다.**
                //      그 넷은 「한 번의 전송 회차는 그중 정확히 하나로 끝난다」는 배타 관계이고,
                //      NetworkMapTransfer 안에서 회차마다 한 줄만 나가도록 강제돼 있다.
                //      여기(전투 씬, 다른 객체)에서 같은 키를 한 줄 더 내보내면 그 배타성이
                //      깨지고 전송 성공/실패 집계가 조용히 망가진다.
                //
                // ⚠️ 필드에 ErrorCode 를 싣지 않는다 — MapPreparationErrorCode 는 "생성기·폴백
                //    템플릿이 왜 실패했나"의 코드라서, 생성 자체를 하지 않은 이 사건에 해당하는
                //    값이 없다. 없는 값을 억지로 끼워 넣으면 그 코드의 통계가 오염된다.
                //    대신 이 사건을 가리키는 고유 필드 Reason=MapHandoffEmpty 를 싣는다.
                GameLog.Ops.Error(LogEvent.MapPreparationFailed, MapLogSystem, nameof(GameBootstrapper),
                                  "멀티플레이인데 로비에서 확정된 맵이 전투 씬으로 인계되지 않았다 — " +
                                  "지난 판 맵이나 새로 만든 맵으로 대체하지 않고 아무것도 배치하지 않는다",
                                  "Reason=MapHandoffEmpty, NetworkMode=True" +
                                  ", GridWidth=" + _grid.Width +
                                  ", GridHeight=" + _grid.Height);
                return;
            }

            // 🔴 받은 결과도 반드시 보관한다. 싱글의 PrepareMap 과 같은 이유다 —
            //    문제가 생긴 판을 다시 만들어 보려면 그 판의 root seed·최종 바이트·해시가 있어야 한다.
            //    Client 는 맵을 만들지 않았으므로 이 값이 **그 판의 맵에 대한 유일한 기록**이다.
            _mapPreparation = handedOver;

            // 🔴 규칙 12 「로그 필수 항목」을 여기서 다시 내보내지 않는다.
            //    그 한 줄은 맵을 **확정한 자리**에서 이미 나갔다 — Host 는 로비의
            //    NetworkMapTransfer.BeginHostMapTransfer 에서, Client 는 같은 파일의
            //    전송 성공 결말(MapTransferSucceeded)에서. 여기서 또 내보내면 같은 판이
            //    두 번 세어진다(LogRules 1.14 금지 9 — 같은 사건을 두 줄로 남기지 않는다).

            ProjectMap(handedOver);
        }

        /// <summary>
        /// 이미 확정된 맵 설계도를 격자(_grid)에 실제로 새긴다(<see cref="MapProjectionUseCase"/>).
        /// <b>맵을 새로 만들지 않는다</b> — 받은 것을 그대로 쓴다.
        ///
        /// 이렇게 "받아서 새기기만" 하도록 갈라 둔 덕분에, 뒤 단계에서 Client 가
        /// <b>자기가 만들지 않은 맵</b>(Host 에게서 받은 맵)을 그대로 새길 수 있게 된다.
        ///
        /// ⚠️ <b>전제</b>: 호출 전에 _grid 가 null 이 아니어야 한다.
        ///    호출부 <b>두 곳</b>(싱글 = <see cref="PrepareAndProjectMap"/> · 멀티 =
        ///    <see cref="ProjectHandedOverMap"/>)이 모두 그 앞에서 확인하고 부른다.
        ///    ⚠️ 종전 주석은 이 자리를 「유일한 호출부」로 적고 있었는데 그때 이미 둘이었다 —
        ///       반환값을 더하면서 「어느 호출부가 그 값을 읽는가」를 적어야 해 함께 바로잡았다.
        /// </summary>
        /// <param name="prepared">확정된 맵 준비 결과. 설계도(Definition)와 실패 로그 재료를 함께 들고 있다</param>
        /// <returns>
        /// 격자에 새기는 데 성공했으면 true, 실패했으면 false.
        ///
        /// <para>
        /// 🔴 <b>[2026-09-29 확장] 종전에는 반환형이 없어(<c>void</c>) 새기기 실패를 부르는 쪽이 알 방법이
        /// 아예 없었다</b> — 실패해도 아래 운영 로그 한 줄만 남고 화면은 땅이 그려지지 않은 채 텅 비었다.
        /// 공통 UI 규칙 M-4 의 적용 범위가 사용자 확정으로 <b>「맵을 만드는 단계뿐 아니라 새기는 단계까지」</b>
        /// 넓어졌으므로, 이 단계의 실패도 화면에 알릴 수 있어야 한다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>이 값을 실제로 「읽는」 호출부는 싱글 경로 하나뿐이다.</b> 멀티 경로
        /// (<see cref="ProjectHandedOverMap"/>)는 이 값을 그대로 무시하며 <b>한 글자도 바뀌지 않았다.</b>
        /// [초급자용 설명] C# 은 반환값을 쓰지 않아도 그대로 컴파일되므로, 반환형을 더해도 기존 호출부는
        /// 손댈 필요가 없다. 멀티를 일부러 빼 둔 이유는 <b>멀티의 맵 실패 안내는 규칙 M-2 · M-3 이 따로
        /// 규정하고 이미 구현·검증된 자기 경로를 갖고 있기</b> 때문이다 — 여기서 또 알리면 안내가 두 겹이 된다.
        /// </para>
        /// </returns>
        private bool ProjectMap(MapPreparationResult prepared)
        {
            // 설계도를 격자에 새긴다. 격자 크기(11x21)가 설계도와 다르면 여기서 실패한다.
            MapProjectionResult projected = MapProjectionUseCase.Project(prepared.Definition, _grid);

#if UNITY_EDITOR
            // ────────────────────────────────────────────────────────────────
            // 🔴 [에디터 전용 개발 도구] 싱글 맵 투영 강제 실패 플래그
            //
            //   무엇인가: 「다음 싱글 맵 투영을 무조건 실패시킨다」는 1회용 토글이다.
            //             켜는 곳은 상단 메뉴 Hexiege/Debug/... 이고 저장은 EditorPrefs 다.
            //             왜 필요한지의 단일 소스는 그 토글 클래스의 파일 머리말이다
            //             (Bootstrap/Debug/ 폴더 · 파일명은 클래스명과 같다).
            //
            //   🔴 릴리스 빌드에는 **이 블록이 존재하지 않는다** — 바로 위 에디터 전용 가드로 감쌌고
            //      토글 클래스 자체도 같은 가드 안에만 있다. 즉 컴파일 단계에서 통째로 사라지므로,
            //      출시본에 실패를 만들어 내는 코드가 남을 수 없다.
            //
            //   🔴 **왜 조건이 두 개인가 (초급자용 설명 — 이 자리에서 가장 중요하다)**
            //      이 메서드는 싱글과 멀티가 **함께 쓰는 자리**다. 그래서 토글만 보고 실패시키면
            //      **멀티 경기도 함께 실패한다.** 멀티의 맵 실패 안내는 다른 규칙(M-2 · M-3)이
            //      따로 규정하고 이미 자기 경로를 갖고 있으므로, 여기서 건드리면 안 된다.
            //      → 그래서 「싱글인가」를 **먼저** 확인한다.
            //
            //   🔴 **조건 순서를 바꾸지 말 것.** C# 의 && 는 앞이 거짓이면 뒤를 **실행하지 않는다**.
            //      「싱글인가」를 앞에 두었으므로 멀티에서는 토글을 **읽지도 않는다** —
            //      즉 멀티 경기가 예약을 조용히 먹어 치우는 일이 없다. 순서를 뒤집으면
            //      멀티 경기가 예약을 소비해 버려서 정작 싱글에서 아무 일도 일어나지 않는다.
            //
            //   ⚠️ 실패 처리는 **기존 실패 경로를 그대로 탄다** — 아래 실패 분기가 진짜 실패가
            //      쓰는 바로 그 결말 자리다(운영 로그 한 줄 + 부르는 쪽으로 false).
            //      강제 실패용 경로를 따로 만들면 「테스트에서 본 화면」과 「실제로 나는 화면」이
            //      다를 수 있어 도구의 의미가 없어진다.
            // ────────────────────────────────────────────────────────────────
            if (!IsNetworkMode() && ForcedMapProjectionFailure.TryConsume())
            {
                // [개발/Warn] 🔴 로그를 보는 사람이 「진짜 실패」와 「강제 실패」를 반드시 구분할
                //   수 있어야 한다. 표식은 두 겹이다 — 이 안내 한 줄과, 아래 운영 실패 로그가
                //   싣는 사유 문장(이 아래 블록의 상수)이다.
                GameLog.Dev.Warn(MapLogSystem, nameof(GameBootstrapper),
                                 "[강제 실패] 개발용 플래그가 켜져 있어 이번 싱글 맵 투영을 " +
                                 "실패로 바꾼다(실제 장애가 아니다)",
                                 "Forced=" + nameof(ForcedMapProjectionFailure));

                // 🔴 결과 객체만 실패로 바꾼다. 조기 반환하지 않는 이유는 아래 실패 분기가
                //    남기는 **운영 로그 한 줄**이 빠지면 안 되기 때문이다(진짜 실패와 같은 모양).
                projected = MapProjectionResult.Failure(ForcedProjectionFailureReason);
            }
#endif

            _mapProjection = projected;

            if (!projected.IsSucceeded)
            {
                // [운영/Error] 크기·헥스 방향 불일치 등이다. GameConfig 의 격자 크기를 먼저 본다.
                //   맵 준비와는 별개의 사건이라 키를 나눴다(LogEvent.MapProjectionFailed 주석 참조).
                //   여기서는 그 필드들을 다시 싣지 않는다 — 바로 위에서 이미 한 줄로 남겼고,
                //   같은 값을 두 줄에 반복하면 집계에서 같은 판이 두 번 세어질 여지가 생긴다.
                //   이 줄에는 "어느 판인가"(MapVersion/Seed/Hash)와 "무엇과 안 맞았나"(격자 크기)만 싣는다.
                GameLog.Ops.Error(LogEvent.MapProjectionFailed, MapLogSystem, nameof(GameBootstrapper),
                                  "맵 투영 실패 — 성/광산을 배치하지 않는다: " +
                                  (projected.FailureReason ?? "사유 없음"),
                                  BuildMapProjectionLogData(prepared));

                // 🔴 실패 사실만 부르는 쪽으로 돌려준다 — 여기서 화면을 직접 건드리지 않는다.
                //    이 메서드는 싱글·멀티가 함께 쓰는 자리라, 안내를 이 안에 넣으면 멀티에서도 발화한다.
                //    「누구에게 어떻게 알리는가」는 부르는 쪽이 정한다(이 메서드의 반환값 설명 참조).
                return false;
            }

            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// 🔴 <b>[에디터 전용]</b> 투영 단계의 강제 실패가 운영 실패 로그의 <b>사유 문장</b>으로
        /// 싣는 값. 이 문장이 로그에 그대로 뜨므로, 한 줄만 보고도 실제 장애가 아님을 알 수 있다.
        ///
        /// <para>
        /// ⚠️ <b>맵 준비 단계용 문장과 일부러 따로 둔다.</b> 두 단계는 원인도 확인할 곳도 다르므로
        /// (준비 = 생성기·폴백 템플릿 에셋 / 투영 = 격자 크기·헥스 방향 설정) 로그를 읽는 사람이
        /// <b>어느 단계를 강제로 실패시킨 것인지</b> 문장만으로 구별할 수 있어야 한다.
        /// </para>
        /// </summary>
        private const string ForcedProjectionFailureReason =
            "[강제 실패] 개발용 플래그로 이번 싱글 맵 투영을 실패시켰다(실제 장애가 아니다)";
#endif

        // ====================================================================
        // 맵 로그의 구조화 필드 조립 (무작위 맵 2단계 K)
        //
        // LogRules 1.4: "| key=value, key=value" 부분은 사람이 읽으라고 붙인 꼬리표가 아니라
        // **서버로 보낼 때 그대로 구조화 필드가 되는 부분**이다. 그래서 아래 규약을 지킨다.
        //   · 키 이름과 값 표기를 그때그때 바꾸지 않는다(한 지표가 조용히 둘로 갈라진다).
        //   · 값에 구분자 ", " 를 넣지 않는다. 자유 문장은 message 쪽으로 보낸다.
        //   · 실수(float)를 값에 그대로 넣지 않는다 — 문화권에 따라 소수점이 ',' 가 되어
        //     기기마다 표기가 갈린다. 아래 값은 전부 정수·bool·enum 이름이라 이 문제가 없다.
        //
        // 🔴 이 헬퍼들에는 [Conditional] 을 붙이지 않는다(LogRules 1.14 금지 7).
        //    운영 로그의 재료이므로 릴리스 빌드에서도 살아 있어야 한다.
        // ====================================================================

        /// <summary>
        /// 맵 로그의 System 값. LogRules 1.4 는 System 을 "그 로그가 다루는 기능"으로 정하라고
        /// 규정한다. 맵 준비는 지형·광산을 **정하는** 기능이라 격자를 **그리는** HexGrid 와
        /// 다른 영역이므로 별도 값으로 둔다. 상수로 뽑아 둔 이유는 오타 하나로 같은 지표가
        /// 두 갈래로 갈라지는 것을 막기 위해서다.
        /// </summary>
        private const string MapLogSystem = "Map";

        /// <summary>
        /// 최종 맵 해시를 로그에 실을 때 쓰는 길이(16진수 자릿수).
        /// 원본은 32바이트(64자)라 그대로 실으면 로그 한 줄이 세 배로 길어진다.
        /// 앞 8바이트(16자)만 써도 "두 기기가 같은 맵을 받았는가"를 가리는 데는 충분하고,
        /// 이는 GameLog.HashId 가 UID 해시를 16자로 자르는 것과 같은 판단이다.
        /// 🔴 3단계의 Host/Client 해시 대조는 이 문자열이 아니라 **원본 32바이트**로 한다.
        ///    이 값은 사람이 읽고 집계하기 위한 지문일 뿐이다.
        /// </summary>
        private const int MapHashLogLength = 16;

        /// <summary>
        /// 규칙 12 가 요구하는 맵 준비 로그 항목을 "key=value, key=value" 로 조립한다.
        ///
        /// 담는 항목은 10가지다 — MapVersion · seed · 맵 유형 · 중립 광산 수 · 시작 광산 방향 ·
        /// 실제 초기 골드 · 생성 소요 시간 · 시도 횟수 · 폴백 사용 여부 · 최종 맵 해시.
        /// 여기에 내부 error code 를 더해 11개 필드가 된다.
        /// (종전에는 「테스트 모드 표식」이 한 항목 더 있었다 — 아래 본문의 2026-09-14 제거 주석 참조.)
        /// 규칙 12 의 나머지 두 항목(전송/재전송 횟수 · Host/Client 해시 비교 결과)은
        /// 값이 3단계에서 처음 생기므로 **일부러 넣지 않는다**(항상 비는 필드가 되기 때문).
        /// </summary>
        /// <param name="prepared">맵 준비 결과(성공/실패 모두 받는다)</param>
        /// <returns>구조화 필드 문자열</returns>
        private static string BuildMapPreparationLogData(MapPreparationResult prepared)
        {
            // 실패했을 때도 같은 필드 집합을 낸다. 성공과 실패에서 필드가 달라지면
            // 서버 집계 쪽에서 "없는 필드"와 "값이 0인 필드"를 구분하는 처리가 또 필요해진다.
            return
                "MapVersion=" + prepared.MapVersion +
                ", Seed=" + prepared.RootSeed +
                ", MapType=" + prepared.MapType +
                ", NeutralMineCount=" + prepared.NeutralMineCount +
                ", StartingMineSide=" + prepared.StartingMineSide +
                // 🔴 2026-09-14 제거: 여기에 ", TestMode=" + prepared.MapTestModeEnabled 필드가 있었다.
                //    기록할 값이 없어졌다. ⚠️ LogEvent 키는 하나도 늘거나 줄지 않았다 —
                //    한 회차가 남기는 줄 수는 그대로이고 그 줄의 필드가 하나 빠질 뿐이다
                //    (키를 지우면 과거 로그와의 대조가 끊기므로 지우지 않는다).
                ", InitialGold=" + prepared.InitialGold +
                ", ElapsedMs=" + prepared.ElapsedMilliseconds +
                ", AttemptCount=" + prepared.AttemptCount +
                ", UsedFallback=" + prepared.UsedFallback +
                ", Hash=" + ToMapHashField(prepared.HashHex) +
                ", ErrorCode=" + prepared.ErrorCode;
        }

        /// <summary>
        /// 맵 투영 실패 로그의 구조화 필드를 조립한다.
        /// "어느 판의 맵인가"(MapVersion/Seed/Hash)와 "무엇과 안 맞았나"(격자 크기)만 담는다.
        /// </summary>
        /// <param name="prepared">방금 만들어진 맵의 준비 결과</param>
        /// <returns>구조화 필드 문자열</returns>
        private string BuildMapProjectionLogData(MapPreparationResult prepared)
        {
            // 격자 크기를 함께 싣는 이유: 이 실패의 가장 흔한 원인이 GameConfig 의 격자 크기와
            // 맵 정의 크기의 불일치이고, 그 두 숫자가 있어야 로그만 보고 바로 조치할 수 있다.
            // (_grid 는 이 메서드가 불리는 시점에 반드시 살아 있다 — PrepareAndProjectMap 가
            //  앞쪽에서 null 이면 이미 돌아갔다.)
            return
                "MapVersion=" + prepared.MapVersion +
                ", Seed=" + prepared.RootSeed +
                ", Hash=" + ToMapHashField(prepared.HashHex) +
                ", GridWidth=" + _grid.Width +
                ", GridHeight=" + _grid.Height;
        }

        /// <summary>
        /// 최종 맵 해시(16진수 64자)를 로그용 길이로 자른다.
        /// 값이 없으면 "-" 를 돌려준다 — 빈 값으로 두면 "key=" 뒤가 비어 파싱이 애매해진다.
        /// </summary>
        /// <param name="hashHex">최종 맵 해시의 16진수 문자열(없으면 null)</param>
        /// <returns>로그에 실을 해시 문자열</returns>
        private static string ToMapHashField(string hashHex)
        {
            if (string.IsNullOrEmpty(hashHex)) return "-";

            return hashHex.Length <= MapHashLogLength
                ? hashHex
                : hashHex.Substring(0, MapHashLogLength);
        }

        /// <summary>
        /// 이번 판의 64비트 root seed 를 정한다.
        ///
        /// 싱글플레이는 로컬이 권위이므로 매 판 새로 뽑는다(규칙 3).
        ///
        /// 🔴 <b>실제로 뽑는 계산은 이 파일에 없다.</b> <see cref="MapRootSeed.Create"/>(Domain)에 있다.
        ///    이유는 하나다 — 멀티플레이 Host 는 <b>로비에서</b> seed 를 뽑아야 하는데
        ///    (규칙 12 "Host 가 유일한 권위자"), 로비 씬에는 이 GameBootstrapper 가 없다.
        ///    그래서 같은 계산이 두 군데 필요해졌고, 복사해 두 벌로 만들면 언젠가 한쪽만
        ///    고쳐져 싱글과 멀티의 seed 생성 방식이 조용히 갈라진다. 한 곳에만 두고 양쪽이
        ///    그것을 불러 쓴다. (무작위 맵 3단계 I)
        ///
        /// ⚠️ 옮기면서 계산식은 한 글자도 바꾸지 않았다 — 「GUID 앞 8바이트 ^ UtcNow.Ticks」 그대로다.
        ///    즉 싱글플레이가 뽑는 값의 성질은 옮기기 전과 완전히 같다.
        /// </summary>
        /// <returns>이번 판의 root seed</returns>
        private ulong CreateRootSeed()
        {
            // ── [주석 비활성화] 멀티플레이 임시 고정 seed 분기 (무작위 맵 3단계 I) ──────
            //
            // 🔴 왜 지우지 않고 주석으로 남기는가:
            //    무작위 맵 3단계는 「멀티 경로 전체를 한 커밋으로 갈아끼우는」 작업이라
            //    문제가 생겼을 때 임시 고정 seed 경로로 되돌릴 수 있어야 한다.
            //    아래 두 줄의 주석을 푸는 것이 그 되돌리기의 전부가 되도록 남겨 둔다.
            //
            // 🔴 왜 지금 비활성화하는가 — <b>이 분기는 이미 죽은 코드다.</b>
            //    3단계에서 멀티의 seed 는 Host 가 **로비에서** 뽑아 맵을 통째로 Client 에게
            //    보낸다(NetworkMapTransfer). 그래서 멀티에서는 이 CreateRootSeed() 자체가
            //    호출되지 않는다 — Host 는 로비에서 이미 뽑았고, Client 는 아예 뽑지 않고
            //    받은 맵을 그대로 새기기만 한다(PrepareAndProjectMap 의 멀티 분기 참조).
            //    동작이 바뀌는 것이 아니라 **죽은 코드를 치우는 것**이다.
            //    그럼에도 굳이 치우는 이유는, 남겨 두면 다음 사람이 이 줄을 보고
            //    "멀티는 고정 seed 를 쓰는구나" 라고 **사실과 다르게** 읽기 때문이다.
            //
            // if (IsNetworkMode())
            //     return NetworkInterimRootSeed;

            // [밸런싱] 하네스 모드에서 seed가 지정됐으면 그 값을 쓴다.
            // 같은 seed = 같은 맵이므로 종족 조합 간 동일 맵 비교가 가능해진다.
            if (BalancingMatchOverride.Enabled && BalancingMatchOverride.HasMapSeed)
            {
                BalancingMatchOverride.RecordMapSeedUsed(BalancingMatchOverride.MapSeed);
                return BalancingMatchOverride.MapSeed;
            }

            // ── 싱글플레이: 매 판 다른 값 ───────────────────────────────────
            ulong seed = MapRootSeed.Create();
            BalancingMatchOverride.RecordMapSeedUsed(seed);
            return seed;
        }

        // ====================================================================
        // [진단 — [LOCAL-TEAM] MatchStart (싱글)] 2026-11-10 로컬 팀 잔존 버그 수정 확인용
        // ====================================================================

        /// <summary>
        /// [진단 — [LOCAL-TEAM] MatchStart] 싱글 경기 맵 로드 시 1줄.
        /// 이전 경기(멀티 Client=Red)의 팀 · 화면 뒤집힘이 남아 있었는지(Prev*) 와,
        /// 되돌린 뒤의 최종 값(LocalTeam=Blue, ViewFlipped=false 가 정상)을 함께 남긴다.
        /// Reset 은 싱글에서 항상 수행되며, Reason 으로 "실제로 남아 있던 값을 되돌렸는지" 를 구분한다.
        /// 개발 빌드 · 에디터 전용(릴리스에서는 호출째 사라진다).
        /// </summary>
        /// <param name="r">SinglePlayerPerspective.Apply 의 결과.</param>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void DiagLocalTeamSingleMatchStart(SinglePlayerPerspective.Result r)
        {
            // StaleFromPreviousMatch = 이전 멀티 경기의 값이 남아 있어 이번에 되돌림(버그 상황이 재현됐고 고쳐짐)
            // AlreadyDefault         = 원래 Blue · 뒤집힘 없음이라 바뀐 것이 없음(정상 첫 싱글)
            string reason = r.WasStale ? "StaleFromPreviousMatch" : "AlreadyDefault";
            GameLog.Dev.Info("Bootstrap", nameof(GameBootstrapper), "[LOCAL-TEAM] MatchStart",
                System.FormattableString.Invariant(
                    $"Diag=LocalTeam, DiagRev=1, Event=MatchStart, Mode=Single, Reset=true, Reason={reason}, PrevTeam={r.PreviousTeam}, PrevAssigned={(r.PreviousAssigned ? "true" : "false")}, PrevFlipped={(r.PreviousFlipped ? "true" : "false")}, LocalTeam={r.CurrentTeam}, ViewFlipped={(r.CurrentFlipped ? "true" : "false")}"));
        }
    }
}
