// ============================================================================
// BattleRootView.cs
// 전투 탭 루트 View. BattleViewModel을 생성하고 서브뷰에 바인딩.
//
// 역할:
//   - Bind()에서 모든 서브뷰(BattleMainView, CustomGameView 등)에 ViewModel 전달
//   - Unbind()에서 서브뷰 구독 해제
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using UnityEngine;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 전투 탭 루트 View. 서브뷰에 BattleViewModel을 바인딩.
    /// </summary>
    public class BattleRootView : MonoBehaviour, IView<BattleViewModel>
    {
        // ====================================================================
        // Inspector 참조 — 서브뷰
        // ====================================================================

        [Header("서브뷰")]
        [SerializeField] private BattleMainView _battleMainView;
        [SerializeField] private CustomGameView _customGameView;
        [SerializeField] private CustomHostView _customHostView;
        [SerializeField] private CustomJoinView _customJoinView;
        [SerializeField] private RandomMatchView _randomMatchView;

        [Tooltip("싱글플레이 난이도 선택 화면 View. " +
                 "Lobby.unity 의 전투 패널 아래에 있는 난이도 선택 오브젝트가 이 슬롯에 연결돼 있다.")]
        [SerializeField] private DifficultySelectView _difficultySelectView;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary>
        /// 종족 선택 ViewModel. Bind()에서 생성, Unbind()에서 Dispose.
        /// BattleMainView에 별도 BindRace()로 전달.
        /// </summary>
        private RaceSelectionViewModel _raceVm;

        // ====================================================================
        // IView 구현
        // ====================================================================

        /// <summary>
        /// 모든 서브뷰에 BattleViewModel을 바인딩.
        /// </summary>
        public void Bind(BattleViewModel vm)
        {
            Unbind();

            // 종족 선택 ViewModel 생성 — BattleMainView에 별도 메서드로 전달
            _raceVm = new RaceSelectionViewModel();

            if (_battleMainView != null)
            {
                _battleMainView.Bind(vm);
                _battleMainView.BindRace(_raceVm);
            }
            if (_customGameView != null)      _customGameView.Bind(vm);
            if (_customHostView != null)      _customHostView.Bind(vm);
            if (_customJoinView != null)      _customJoinView.Bind(vm);
            if (_randomMatchView != null)     _randomMatchView.Bind(vm);
            // 싱글플레이 난이도 선택 화면 바인딩
            if (_difficultySelectView != null) _difficultySelectView.Bind(vm);
        }

        /// <summary>
        /// 로그인 잠금 상태를 전투 메인 화면(커스텀 · 랜덤 버튼)에 전달한다. Bind() 뒤에 부른다.
        /// [2026-12-23 Play 게임즈 전용 로그인]
        /// </summary>
        /// <param name="gate">로비의 로그인 문지기.</param>
        public void SetLoginGate(LobbyLoginGate gate)
        {
            if (_battleMainView != null) _battleMainView.SetLoginGate(gate);
        }

        /// <summary>
        /// 모든 서브뷰의 구독 해제.
        /// </summary>
        public void Unbind()
        {
            if (_battleMainView != null)      _battleMainView.Unbind();
            if (_customGameView != null)      _customGameView.Unbind();
            if (_customHostView != null)      _customHostView.Unbind();
            if (_customJoinView != null)      _customJoinView.Unbind();
            if (_randomMatchView != null)     _randomMatchView.Unbind();
            if (_difficultySelectView != null) _difficultySelectView.Unbind();

            // 종족 선택 ViewModel Dispose (구독 해제)
            _raceVm?.Dispose();
            _raceVm = null;
        }
    }
}
