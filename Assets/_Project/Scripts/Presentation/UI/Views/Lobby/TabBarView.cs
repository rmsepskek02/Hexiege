// ============================================================================
// TabBarView.cs
// 로비 하단 탭 바. 탭 버튼 5개의 이벤트를 ViewModel 커맨드로 연결.
//
// 역할:
//   - 버튼 클릭 → vm.SelectTab.OnNext(탭)
//   - vm.CurrentTab 구독 → 선택된 탭 버튼 시각 강조(고르지 않은 탭은 버튼과 아이콘을 어둡게)
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using UnityEngine;
using UnityEngine.UI;
using UniRx;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 로비 탭 바 View. 탭 버튼 클릭을 LobbyViewModel에 전달.
    /// </summary>
    public class TabBarView : MonoBehaviour, IView<LobbyViewModel>
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("탭 버튼")]
        [SerializeField] private Button _battleTabButton;
        [SerializeField] private Button _shopTabButton;
        [SerializeField] private Button _profileTabButton;
        // 설정 탭 버튼. 씬 계층에서는 SettingTabBtn 오브젝트의 Button 컴포넌트를 연결한다.
        // (탭바 배치 순서상 프로필 버튼과 랭킹 버튼 사이에 위치)
        [SerializeField] private Button _settingTabButton;
        [SerializeField] private Button _rankingTabButton;

        [Header("탭 아이콘")]
        // 각 탭 버튼의 자식 Icon 오브젝트. 비어 있으면 그 탭은 아이콘 강조만 건너뛴다.
        [SerializeField] private Image _battleTabIcon;
        [SerializeField] private Image _shopTabIcon;
        [SerializeField] private Image _profileTabIcon;
        [SerializeField] private Image _settingTabIcon;
        [SerializeField] private Image _rankingTabIcon;

        [Header("선택 표시")]
        [Tooltip("탭 버튼 기본 색상")]
        [SerializeField] private Color _normalColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        [Tooltip("탭 버튼 선택 색상")]
        [SerializeField] private Color _selectedColor = Color.white;
        [Tooltip("고르지 않은 탭의 아이콘 색상. 고른 탭의 아이콘은 원래 색으로 보인다")]
        [SerializeField] private Color _normalIconColor = new Color(0.8f, 0.8f, 0.8f, 1f);

        // ====================================================================
        // 내부 상태
        // ====================================================================

        private readonly CompositeDisposable _disposables = new();

        // 로그인하지 못한 로비에서 상점 · 프로필 · 랭킹 탭을 막는 문지기(2026-12-23). 연결 전에는 null 이고 막지 않는다.
        private LobbyLoginGate _loginGate;

        // ====================================================================
        // IView 구현
        // ====================================================================

        /// <summary>
        /// LobbyViewModel에 바인딩. 탭 버튼 이벤트 + 선택 상태 구독.
        /// </summary>
        public void Bind(LobbyViewModel vm)
        {
            Unbind();

            // 버튼 클릭 → 탭 전환 커맨드
            BindButton(_battleTabButton, vm, LobbyViewModel.LobbyTab.Battle);
            BindButton(_shopTabButton, vm, LobbyViewModel.LobbyTab.Shop);
            BindButton(_profileTabButton, vm, LobbyViewModel.LobbyTab.Profile);
            BindButton(_settingTabButton, vm, LobbyViewModel.LobbyTab.Setting);
            BindButton(_rankingTabButton, vm, LobbyViewModel.LobbyTab.Ranking);

            // 현재 탭 → 버튼 시각 강조
            vm.CurrentTab
                .Subscribe(tab =>
                {
                    UpdateTabVisual(_battleTabButton, _battleTabIcon, tab == LobbyViewModel.LobbyTab.Battle);
                    UpdateTabVisual(_shopTabButton, _shopTabIcon, tab == LobbyViewModel.LobbyTab.Shop);
                    UpdateTabVisual(_profileTabButton, _profileTabIcon, tab == LobbyViewModel.LobbyTab.Profile);
                    UpdateTabVisual(_settingTabButton, _settingTabIcon, tab == LobbyViewModel.LobbyTab.Setting);
                    UpdateTabVisual(_rankingTabButton, _rankingTabIcon, tab == LobbyViewModel.LobbyTab.Ranking);
                })
                .AddTo(_disposables);
        }

        /// <summary>
        /// 구독 해제. 버튼 리스너는 OnDestroy에서 자동 정리되므로 Subject 구독만 해제.
        /// </summary>
        public void Unbind()
        {
            _disposables.Clear();
            _loginGate = null;
        }

        /// <summary>
        /// 로그인 잠금 상태를 연결한다. 잠겨 있으면 상점 · 프로필 · 랭킹 탭을 흐리게 보이고, 누르면 이유를 안내한다.
        /// 전투 · 설정 탭은 잠그지 않는다. Bind() 뒤에 부른다.
        /// </summary>
        /// <param name="gate">로비의 로그인 문지기.</param>
        public void SetLoginGate(LobbyLoginGate gate)
        {
            _loginGate = gate;
            if (gate == null) return;
            gate.Restricted
                .Subscribe(locked =>
                {
                    LobbyLoginGate.SetLockedVisual(_shopTabButton, locked);
                    LobbyLoginGate.SetLockedVisual(_profileTabButton, locked);
                    LobbyLoginGate.SetLockedVisual(_rankingTabButton, locked);
                })
                .AddTo(_disposables);
        }

        /// <summary>로그인해야 쓸 수 있는 탭인가.</summary>
        private static bool NeedsLogin(LobbyViewModel.LobbyTab tab) =>
            tab == LobbyViewModel.LobbyTab.Shop ||
            tab == LobbyViewModel.LobbyTab.Profile ||
            tab == LobbyViewModel.LobbyTab.Ranking;

        // ====================================================================
        // 헬퍼
        // ====================================================================

        /// <summary>
        /// 버튼 클릭 이벤트를 탭 선택 커맨드에 연결.
        /// </summary>
        private void BindButton(Button button, LobbyViewModel vm, LobbyViewModel.LobbyTab tab)
        {
            if (button == null) return;
            button.onClick.AddListener(() =>
            {
                if (NeedsLogin(tab) && _loginGate != null && _loginGate.BlockIfRestricted()) return;
                vm.SelectTab.OnNext(tab);
            });
        }

        /// <summary>
        /// 탭 버튼과 아이콘의 시각 상태를 갱신 (선택/비선택).
        /// Button 색은 버튼 배경에만 적용되므로 아이콘 색은 따로 바꾼다.
        /// </summary>
        private void UpdateTabVisual(Button button, Image icon, bool isSelected)
        {
            if (icon != null) icon.color = isSelected ? Color.white : _normalIconColor;
            if (button == null) return;

            var colors = button.colors;
            colors.normalColor = isSelected ? _selectedColor : _normalColor;
            button.colors = colors;
        }
    }
}
