// ============================================================================
// GameEndUI.cs
// 게임 종료 시 승리/패배 팝업을 표시하고 다시하기 버튼을 제공.
//
// 역할:
//   1. Initialize()에서 OnGameEnd 이벤트 구독 → 승리/패배 텍스트 표시
//   2. Time.timeScale = 0 으로 게임 일시정지
//   3. 다시하기 버튼 → 싱글플레이는 GameBootstrapper.LoadMap() 호출로 재시작한다.
//      멀티플레이는 SetupRematchButton 이 이 버튼의 동작을 재경기 요청 절차로 갈아 끼운다.
//
// 씬 구조 (Inspector에서 수동 배치 — 2026-10-05 에 Game.unity 를 직접 열어 실측했다):
//   [UI] Canvas
//     └─ SafeAreaContainer
//         └─ GameEndPanel  ← 이 컴포넌트가 붙어 있는 오브젝트
//             ├─ ResultText (TMP — 승리/패배 문장. 글자는 아래 게임 종료 핸들러가 정한다)
//             ├─ CountdownText (상태 줄 — 자동 복귀 카운트다운과 상태 문구가 뜨는 자리)
//             ├─ RestartButton (버튼 — 라벨 글자는 이 파일의 문구 상수가 정한다)
//             └─ LobbyButton (로비 복귀 버튼)
//   ⚠️ GameEndPanel 은 씬에 **활성 상태로 저장돼 있다.** 공통 UI 규칙 5 가 AnimatedPanel 이 붙은
//      오브젝트를 항상 active 로 두라고 정하기 때문이며, 보이지 않게 만드는 일은 그쪽이 맡는다.
//   ⚠️ 전체 화면을 덮는 반투명 배경은 이 패널의 자식이 아니다 — 그 역할은 UIManager 가 혼자
//      들고 있는 공유 막이 맡는다.
//
// 초기화 방식:
//   GameBootstrapper.LoadMap()에서 Initialize() 호출.
//   다른 UI 컴포넌트(GameHudUI, ProductionPanelUI)와 동일한 패턴.
//   Awake()를 사용하지 않고 Initialize() 에서 구독을 건다 — Initialize() 는 LoadMap() 때마다 불려
//   이전 구독을 정리한 뒤 다시 구독한다. (종전 설명은 「패널이 비활성 상태로 시작할 수 있어서」라고
//   적었으나, 위 ⚠️ 대로 이 패널은 씬에 활성 상태로 저장돼 있어 현재 씬과 맞지 않는다.)
//
// 로컬 플레이어의 팀과 승패 판정:
//   싱글플레이는 로컬 플레이어가 Blue, AI 가 Red 다. 멀티플레이는 로컬 플레이어의 팀이
//   LocalPlayerTeam.Current 이며 Red 일 수도 있다(그래서 Blue 로 고정해 비교하지 않는다).
//   게임이 끝나는 사유는 세 부류다 — 성(Castle) 파괴 / 포기(싱글은 UseCase, 멀티는 서버) /
//   상대 연결 끊김으로 인한 승리. 어느 사유든 이 화면은 종료 이벤트에 실린 승자 팀이
//   로컬 플레이어의 팀과 같은지만 보고 승리/패배를 가른다(OnGameEnd 참조).
//
// Presentation 레이어 — Unity 의존 (MonoBehaviour).
// ============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UniRx;
using Hexiege.Domain;
using Hexiege.Application;
using Hexiege.Bootstrap;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    public class GameEndUI : MonoBehaviour, IGameUI
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("UI References")]
        [Tooltip("게임 종료 패널 (AnimatedPanel 부착, Show()/Hide()로 토글)")]
        [SerializeField] private AnimatedPanel _panel;

        [Tooltip("승리/패배 결과 텍스트")]
        [SerializeField] private TextMeshProUGUI _resultText;

        // ----------------------------------------------------------------
        // [2026-12-20 결과 배너] 결과 글자(_resultText) 뒤에 까는 리본 배너 그림.
        //   - 씬에서 ResultText 바로 앞 형제(= 뒤에 그려짐) 오브젝트 「ResultBanner」 의 Image 를 연결한다.
        //   - 평소에는 꺼 두고(씬 기본값 비활성), 결과 화면이 뜰 때 승리면 _victoryBanner, 패배면 _defeatBanner,
        //     무승부면 _drawBanner 로 바꿔 켠다.
        //   - 「끊긴 쪽」 결과 화면(MatchFlowUI C-5)은 승패 글자를 비우므로 배너도 끈다.
        //   - 배너 Image · 승리 그림 · 패배 그림 셋 중 하나라도 비어 있으면 승패 배너를 쓰지 않는다(글자만 — 안전 가드).
        //   - [2026-12-27 사용자 결정] 무승부도 전용 그림을 쓴다(종전에는 승리가 아니면 모두 패배 그림이라 깨진 방패가 나왔다).
        //     _drawBanner 가 비어 있으면 무승부 때만 배너를 숨긴다. 승리 · 패배 배너는 이 칸과 상관없이 나온다.
        //   근거: Docs/_Tasks/2026-12-20/11_26_ui-art-and-suddendeath-assets/Plan.md
        // ----------------------------------------------------------------
        [Tooltip("결과 글자 뒤 배너 Image (ResultBanner). 비워 두면 배너 없이 종전처럼 글자만 보인다.")]
        [SerializeField] private Image _resultBanner;

        [Tooltip("승리 배너 그림 (Sprites/UI/Decorations/ui_banner_victory)")]
        [SerializeField] private Sprite _victoryBanner;

        [Tooltip("패배 배너 그림 (Sprites/UI/Decorations/ui_banner_defeat)")]
        [SerializeField] private Sprite _defeatBanner;

        [Tooltip("무승부 배너 그림 (Sprites/UI/Decorations/ui_banner_draw). " +
                 "비워 두면 무승부 때 배너 없이 「무승부!」 글자만 보인다.")]
        [SerializeField] private Sprite _drawBanner;

        [Tooltip("다시하기 버튼")]
        [SerializeField] private Button _restartButton;

        [Header("Dependencies")]
        [Tooltip("GameBootstrapper (재시작용)")]
        [SerializeField] private GameBootstrapper _bootstrapper;

        // NGO 종료는 NetworkGameManager.BackToLobby()에 위임한다(GameEndUI는 Unity.Netcode를 직접 참조하지 않음).
        // (NetworkGameManager는 Infrastructure 레이어 컴포넌트로 NGO를 안전하게 종료하는 책임을 가짐)
        [Tooltip("네트워크 게임 매니저. 멀티플레이 시 로비 복귀 처리 위임용. 싱글플레이면 null이어도 됨.")]
        [SerializeField] private NetworkGameManager _networkGameManager;

        [Header("로비 복귀")]
        [Tooltip("로비로 돌아가기 버튼")]
        [SerializeField] private Button _backToLobbyButton;

        // ⚠️ Tooltip 에는 **표시될 문구를 적지 않는다.** 적어 두면 문구 사본이 하나 더 생겨
        //    「문구가 한 곳뿐인가」를 grep 으로 확인할 때 잡히고, 문구를 고칠 때 한쪽만 남는다.
        //    게다가 이 자리는 평시 말고도 세 상황(상대 이탈 / 재경기 실패 / 재경기 실패-상대 이탈)의
        //    문구가 뜨는 **상태 줄**이라 예시 하나를 적는 것 자체가 틀린 설명이 된다.
        [Tooltip("자동 복귀 카운트다운 겸 상태 줄 텍스트. 표시 문구는 이 클래스의 " +
                 "NormalCountdownFormat / OpponentLeftCountdownFormat / RematchFailedCountdownFormat / " +
                 "RematchFailedByOpponentLeftCountdownFormat 네 상수가 단일 소스다(여기에 문구를 적지 않는다).")]
        [SerializeField] private TextMeshProUGUI _countdownText;

        // 공통 UI 규칙 D-4 「자동 로비 복귀 카운트다운 — 기본 60초」.
        // ⚠️ 이 값은 씬(Game.unity)에 직렬화된 Inspector 값이 우선한다.
        //    여기만 고치면 실제 동작은 바뀌지 않으므로 씬 값도 함께 맞춰야 한다.
        [Tooltip("자동 복귀까지 대기 시간 (초). 기본 60초.")]
        [SerializeField] private float _autoReturnSeconds = 60f;

        [Header("다시하기 버튼 텍스트")]
        [Tooltip("다시하기 버튼의 텍스트 컴포넌트. 요청 중 상태 표시용.")]
        [SerializeField] private TextMeshProUGUI _restartButtonText;

        // ====================================================================
        // 🔴 상태 줄(_countdownText) 문구 네 개 + 상대 이탈 관련 고정값
        //    (공통 UI 규칙 D-1 · D-4 · D-7 · M-3 · GameSystemRules_RandomMap.md 규칙 18)
        //
        // [초급자용 설명] 왜 [SerializeField] 가 아니라 const 인가
        //   [SerializeField] 로 두면 그 값이 씬 파일(Game.unity)에 저장되고,
        //   런타임에는 **씬에 저장된 값이 코드 기본값을 덮어쓴다.**
        //   그래서 코드만 고치면 실제 동작이 바뀌지 않는 함정이 생긴다
        //   (바로 위 _autoReturnSeconds 가 실제로 그 함정에 걸려 코드와 씬을 모두 고쳐야 했다).
        //   아래 값들은 규칙이 고정한 값이라 Inspector 에서 조절할 이유가 없으므로
        //   const 로 둬서 「코드 한 자리만 고치면 끝」이 되게 한다(씬 작업 불필요).
        //
        // 🔴 [2026-09-27] 상태 줄 문구 **네 개를 전부 이 한 자리에 모았다.**
        //   상태 줄에 뜨는 문구는 넷이다 — ① 평시 ② 상대 이탈 ③ 재경기 실패
        //   ④ 재경기 실패(상대가 나감). 그런데 종전에는 ①만 CountdownCoroutine 안에
        //   **보간 문자열($"...")로 박혀 있고** ②③④만 const 였다.
        //   🔴 **문구가 한 개라도 코드 안쪽에 숨어 있으면 다음에 고칠 때 그 하나만 옛 모양으로
        //      남는다.** 상태 줄은 상황에 따라 문구가 바뀌는 자리이므로, 하나만 모양이 다르면
        //      **상황마다 화면 모양(줄 수·높이)이 달라진다.** 그래서 ①도 const 로 빼서
        //      ②③④ 와 나란히 뒀다. **다음에 문구를 고칠 때는 이 네 개를 함께 본다.**
        //   ⚠️ ②③④ 는 종전에 이 파일의 다른 두 자리에 흩어져 있던 것을 여기로 옮긴 것이며,
        //      문자열 자체는 아래 개행 규약 말고는 바뀌지 않았다.
        //
        // 🔴 개행 규약 — **사건과 남은 초를 함께 알리는 세 문구**(② 상대 이탈 · ③ 재경기 실패 ·
        //   ④ 재경기 실패-상대 이탈)는 **남은 초 바로 앞에서 \n 으로 한 번** 줄을 나눈다(사용자 확정).
        //   · 「무슨 일이 있었는가」와 「몇 초 뒤에 로비로 가는가」는 서로 다른 정보라
        //     한 줄에 이어 붙이면 줄이 길어져 읽기 어렵다.
        //   · 🔴 **\n 뒤에 공백을 넣지 않는다.** 상태 줄은 가운데 정렬(TMP Center)이라
        //     공백 하나가 그 줄 전체를 한쪽으로 밀어 버린다. 이 규약은 **그대로 유지된다.**
        //   · ✅ **[2026-09-27 사용자 확정] ① 평시 문구만 한 줄이다 — \n 을 넣지 않는다.**
        //     평시에는 알릴 사건이 없어 남은 초 **앞에 올 문장이 아예 없다.** 종전에는 네 문구의
        //     줄 수를 맞추려고 \n 을 **맨 앞**에 붙여 뒀는데, 그러면 앞이 빈 채로 줄이 나뉘어
        //     **화면 첫 줄이 그냥 빈 줄로 남는다.** 사용자가 실제 화면을 보고 「평시는 한 줄」로
        //     확정했으므로 그 맨 앞 \n 을 제거했다.
        //   · 🔴 **그래서 「네 문구의 줄 수를 맞춘다」는 종전 근거는 이 자리에서 성립하지 않는다.**
        //     [초급자용 설명] 줄 수가 달라져도 화면이 위아래로 튀지 않는 이유 —
        //     상태 줄 오브젝트(씬 Game.unity 의 `CountdownText`, fileID 194798719)에는
        //     글자 수에 맞춰 자기 크기를 바꾸는 **ContentSizeFitter 도**, 형제를 밀어내는
        //     **LayoutGroup 도 붙어 있지 않다**(부모 `GameEndPanel` 도 마찬가지).
        //     앵커가 (0,0)~(1,0.35) 로 잡힌 **고정 사각형**이라 줄 수가 늘어도 **그 사각형의
        //     크기가 변하지 않고, 따라서 형제 UI 가 밀려나지 않는다.** 정렬이 Center/Middle 이라
        //     두 줄이 되면 사각형 안에서 세로 가운데를 기준으로 위아래로 반 줄씩 퍼질 뿐이다.
        //     (2026-09-27 씬 파일을 직접 열어 확인한 사실이며 추정이 아니다.)
        //   · ⚠️ 단, **문구 네 개를 이 한 자리에 모아 둔다**는 규약은 위 근거와 무관하게
        //     **그대로 유지된다** — 하나라도 메서드 안쪽에 숨으면 다음에 고칠 때 빠뜨린다.
        //     **지우지 말 것.**
        // ====================================================================

        /// <summary>
        /// <b>① 평시</b> 상태 줄 문구 형식 — 남은 초만 알린다. <c>{0}</c> 자리에 남은 초가 들어간다.
        ///
        /// <para>
        /// 🔴 <b>[2026-09-27] 종전에는 이 문구만 <see cref="CountdownCoroutine"/> 안에 보간
        /// 문자열(<c>$"..."</c>)로 박혀 있었다. 이번에 const 로 빼 나머지 셋과 같은 자리에 뒀다.</b>
        /// 이유는 <b>하나를 빠뜨리는 것을 막기 위해서</b>다 — 상태 줄 문구는 넷이고, 넷이 같은
        /// 모양이어야 상황이 바뀔 때 화면이 튀지 않는다. 문구 하나가 메서드 안쪽에 숨어 있으면
        /// 다음에 문구를 손볼 때 <b>그 하나만 옛 모양으로 남는다</b>(자세한 근거는 이 절 머리말).
        /// </para>
        ///
        /// <para>
        /// ✅ <b>[2026-09-27 사용자 확정] 이 문구는 한 줄이다 — 맨 앞에 줄바꿈(<c>\n</c>)을 넣지 않는다.</b>
        /// 평시에는 알릴 사건이 없어 남은 초 앞에 올 문장이 아예 없다. 종전에는 네 문구의 줄 수를
        /// 맞추려고 맨 앞에 줄바꿈을 붙여 뒀지만, 그러면 <b>화면 첫 줄이 그냥 빈 줄로 남는다.</b>
        /// 사용자가 실제 화면을 보고 「평시는 한 줄」로 확정했다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>줄 수가 달라져도 화면이 위아래로 튀지 않는다.</b> 상태 줄 오브젝트에는
        /// <c>ContentSizeFitter</c> 도 <c>LayoutGroup</c> 도 없고 앵커가 고정 사각형이라,
        /// 글자 줄 수가 <b>그 사각형의 크기를 바꾸지 못한다</b>(씬 실측 근거는 이 절 머리말의
        /// 개행 규약 참조). <b>그러므로 여기에 줄바꿈을 다시 붙일 이유가 없다.</b>
        /// </para>
        /// </summary>
        private const string NormalCountdownFormat = "{0}초 뒤 로비로 돌아가요.";

        /// <summary>
        /// 상대 이탈 시 타이머 텍스트 문구 형식 (공통 UI 규칙 D-1).
        /// <c>{0}</c> 자리에 남은 초가 들어간다.
        ///
        /// 🔴 <b>이 문자열은 코드 전체에 이 한 곳에만 둔다.</b> 평시 문구와는
        /// <c>CountdownCoroutine</c> 안의 분기 하나로만 갈린다 — 같은 문구를 두 곳에 적으면
        /// 한쪽만 고쳐졌을 때 화면에 두 가지 표현이 섞여 나온다.
        /// </summary>
        private const string OpponentLeftCountdownFormat = "상대가 떠났어요.\n{0}초 뒤 로비로 이동해요.";

        /// <summary>
        /// 재경기가 <b>성립하지 못했을 때</b> 상태 줄에 표시할 문구. <c>{0}</c> 자리에 남은 초가 들어간다.
        ///
        /// <para>
        /// 🔴 <b>재경기가 안 되는 길은 셋인데 이 문구 하나로 끝난다.</b>
        /// <list type="number">
        ///   <item>수락을 서버로 <b>아예 못 보냈다</b>(연결이 이미 내려가는 중).</item>
        ///   <item>서버가 <b>새 맵 준비에 실패</b>했다고 통보해 왔다.</item>
        ///   <item><b>준비 한도가 지났는데 아무 통보도 오지 않았다.</b></item>
        /// </list>
        /// 사용자는 이 셋을 구분할 수 없고 <b>구분할 필요도 없다</b> — 전부 「재경기가 안 됐다」다.
        /// 그래서 셋이 <b>같은 화면으로 끝난다</b>(공통 진입점은 <see cref="EnterRematchFailedState"/>).
        /// 이것은 이번 작업의 대전제 — <b>같은 결과면 같은 화면</b> — 의 연장이다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>실패를 알리는 팝업(<c>ShowAlert</c>)을 띄우지 않는다.</b> 팝업은 화면을 덮어
        /// 「로비로」 버튼을 가리거나 못 누르게 만들고, 그것은 규칙 D-3(로비 복귀 버튼은 항상 활성)
        /// 위반이다. 그래서 <b>이미 떠 있는 상태 줄 자리</b>를 쓴다 — 규칙 D-1 이 상대 이탈을 알릴 때
        /// 쓴 것과 같은 판단이다. <b>나중에 여기에 팝업을 다시 넣지 말 것.</b>
        /// (규칙 M-3 이 2026-09-16 에 「알림 팝업으로 알린다」로 확정했던 것을 상태 줄로 바꾸는
        ///  개정이며, 그 개정은 규칙 문서에도 이미 반영돼 있다 — 규칙 M-3 의 2026-09-22 (2차)
        ///  개정 블록이 「알리는 자리」를 상태 줄로 바꾸고 표시 문구까지 확정해 두었다.)
        /// </para>
        ///
        /// ⚠️ 위 <see cref="OpponentLeftCountdownFormat"/> 과 같은 모양의 형식 문자열이지만
        ///    <b>다른 사실을 알린다.</b> 「상대가 떠났다」와 「재경기를 시작할 수 없다」는 원인이 다르고,
        ///    둘이 동시에 성립할 수도 있다(그때의 우선순위는 <see cref="CountdownCoroutine"/> 참조).
        /// </summary>
        private const string RematchFailedCountdownFormat = "재경기를 시작할 수 없어요.\n{0}초 뒤 로비로 돌아가요.";

        /// <summary>
        /// 재경기가 <b>상대가 나가서</b> 성립하지 못했을 때 상태 줄에 표시할 문구.
        /// <c>{0}</c> 자리에 남은 초가 들어간다.
        ///
        /// <para>
        /// 🔴 <b>왜 실패 문구를 둘로 가르는가</b> —
        /// <c>GameSystemRules_RandomMap.md</c> 규칙 18: *"플레이어에게 「맵 준비가 실패했다」와
        /// 「상대가 나갔다」는 **할 수 있는 일이 다르다.** 앞쪽은 다시 시도할 여지가 있고 뒤쪽은 없다."*
        /// 그런데 <b>되돌리는 절차 자체는 두 경우가 완전히 같으므로</b>, 절차를 복제하지 않고
        /// <b>표시만</b> 가른다(같은 규칙: *"가르는 것은 화면 문구 하나뿐이다"*).
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>이 문구를 쓰는 조건은 하나뿐이다</b> — 실패 사유가
        /// <see cref="RematchMapFailureCause.OpponentDisconnected"/> 일 때. 사유를 <b>모를 때는
        /// 이 문구를 쓰지 않는다</b>(위 <see cref="RematchFailedCountdownFormat"/> 을 쓴다).
        /// 모르는데 「상대가 나갔다」고 쓰면 <b>거짓을 말할 수 있기</b> 때문이다
        /// (<c>CLAUDE.md</c> 규칙 10 — 추정 금지. 자세한 근거는
        /// <c>NetworkGameEndController.SendAcceptRematchSafely</c> 의 catch 주석).
        /// </para>
        ///
        /// ⚠️ <b>이 문구를 주석이나 다른 파일에 베껴 적지 말 것.</b> 사본이 하나라도 생기면
        ///    「문구가 코드에 한 곳만 있는가」를 확인하는 grep 이 무용해진다
        ///    (<see cref="OpponentLeftCountdownFormat"/> 에서 실제로 겪은 일이다).
        ///    가리켜야 할 때는 문구 대신 <b>이 상수 이름</b>을 쓴다.
        ///
        /// ⚠️ <see cref="OpponentLeftCountdownFormat"/>(규칙 D-1)과 <b>다른 자리·다른 사실</b>이다.
        ///    그쪽은 「경기가 끝난 뒤 상대가 사라졌다」는 이탈 판정 문구이고, 이쪽은
        ///    「재경기를 만들다가 상대가 사라져 재경기가 안 됐다」는 실패 문구다.
        ///    둘이 동시에 성립하면 <b>이탈 문구가 이긴다</b>(우선순위는 <see cref="CountdownCoroutine"/> 참조).
        /// </summary>
        private const string RematchFailedByOpponentLeftCountdownFormat =
            "상대가 나가서 재경기를 시작할 수 없어요.\n{0}초 뒤 로비로 돌아가요.";

        /// <summary>
        /// 상대 이탈 판정 시 자동 로비 복귀 카운트다운을 다시 시작할 길이(초) — 공통 UI 규칙 D-4.
        ///
        /// [초급자용 설명] 왜 남은 시간을 그대로 쓰지 않는가
        ///   이탈은 카운트다운이 거의 끝나갈 때 판정될 수도 있다. 그때 남은 시간을 그대로 두면
        ///   바뀐 타이머 문구를 읽기도 전에 화면이 사라져 버린다. 그래서 판정 시점의
        ///   남은 시간이 얼마였든 **무조건 30초로 다시 시작**해 읽을 시간을 보장한다.
        ///
        /// ⚠️ <b>규칙 M-3(재경기 맵 준비 실패)의 카운트다운 재시작과 섞지 않는다.</b>
        ///    그쪽은 <b>전체 길이</b>(_autoReturnSeconds)로 재시작하고 이쪽은 <b>30초</b>다.
        ///    재시작 시점도 길이도 다르므로 진입 메서드를 공유하지 않는다
        ///    (이탈 전용 진입점은 <c>RestartCountdownForOpponentLeft()</c> 하나뿐이다).
        /// </summary>
        private const float OpponentLeftCountdownSeconds = 30f;

        /// <summary>
        /// [2026-11-26 인게임 이탈 판정 — U-7 · Plan 2-6 · 개정안 C-5] <b>이 기기가 끊긴 쪽</b>일 때 상태 줄 문구 형식.
        /// <c>{0}</c> 자리에 남은 초가 들어간다. 「내 이탈」 판정 · 앱 정지 스스로 패배 · 연결 없는 포기 세 경우가 쓴다.
        ///
        /// <para>
        /// 🔴 줄바꿈 규약은 <see cref="OpponentLeftCountdownFormat"/> 과 같다 — 사건을 알리는 문장 뒤에서 줄을 나누고
        /// 남은 초를 둘째 줄에 둔다(사건을 함께 알리는 문구의 개행 규약). 🔴 이 문자열은 코드 전체에 이 한 곳에만 둔다.
        /// </para>
        /// ⚠️ 정확한 문장·줄바꿈은 테스트 후 규칙 개정안 C-5 로 확정된다(Plan 9-2) — 바뀌면 이 상수 하나만 고친다.
        /// </summary>
        private const string SelfDisconnectedCountdownFormat = "연결이 끊겼어요.\n{0}초 뒤 로비로 이동해요.";

        /// <summary>
        /// [2026-12-17 판정 3단계 3-3] 증거 부족 무효 경기 상태 줄 문구 형식.
        /// 승패 글자는 비우고(_selfDisconnected 와 같은 처리) 무효 사실만 알린다.
        /// 전적에는 반영되지 않는다.
        /// </summary>
        private const string InvalidMatchCountdownFormat = "무효 경기예요.\n{0}초 뒤 로비로 이동해요.";

        /// <summary>
        /// [2026-11-26 인게임 이탈 판정 — U-8 · Plan 2-1] 연결 판정으로 끝난 결과 화면의 자동 복귀 길이(초).
        /// 남은 쪽 · 끊긴 쪽 모두 처음부터 이 길이로 시작한다(평시 60초가 아니다 — 개정안 D-4 「판정 결과 화면은 30초」).
        /// ⚠️ 값은 결과 화면 상대 이탈 재시작(<see cref="OpponentLeftCountdownSeconds"/>)과 같은 30초지만
        ///    <b>다른 규정</b>이라 상수를 공유하지 않는다(한쪽만 바뀔 때 다른 쪽이 조용히 끌려가지 않게).
        /// </summary>
        private const float LinkVerdictCountdownSeconds = 30f;

        /// <summary>
        /// 상대 이탈 알림 팝업의 타이틀 (공통 UI 규칙 D-6 2항).
        /// </summary>
        private const string OpponentLeftAlertTitle = "알림";

        /// <summary>
        /// 상대 이탈 알림 팝업의 본문 (공통 UI 규칙 D-6 2항).
        ///
        /// ⚠️ 위 <see cref="OpponentLeftCountdownFormat"/> 의 앞부분과 겹쳐 보이지만
        ///    <b>같은 문자열이 아니다.</b> 타이머 쪽은 남은 초가 함께 들어가는 형식 문자열이고,
        ///    이쪽은 남은 초가 없는 한 문장이다. 규칙 D-1 과 규칙 D-6 이 두 자리의 문구를
        ///    각각 따로 정하고 있으므로 하나로 합치지 않는다.
        /// </summary>
        private const string OpponentLeftAlertMessage = "상대가 떠났어요.";

        // ====================================================================
        // 🔴 버튼 라벨의 단일 소스 (2026-09-29 신설)
        //
        // [초급자용 설명] 왜 굳이 public 인가
        //   같은 글자가 **결과 화면(이 클래스)과 맵 실패 모달(Bootstrap 레이어)** 두 곳에서 쓰인다.
        //   글자가 두 벌이면 한쪽만 고쳐 화면마다 라벨이 달라지는 사고가 난다. 그래서
        //   **값은 여기 한 곳에만 두고** 다른 계층은 이 상수를 가리키게 한다.
        //
        // 🔴 왜 여기(Presentation)에 두는가 — 레이어 방향 때문이다.
        //   레이어 순서는 Domain → Application → Core → Infrastructure → Presentation → Bootstrap
        //   이고, **바깥 계층이 안쪽을 참조하는 것만 허용된다.** 즉 Bootstrap → Presentation 은
        //   허용이고 그 반대는 아니다. 그리고 그 참조는 **이미 존재한다**(Bootstrap 의 맵 로드
        //   코드가 이 클래스를 필드로 들고 있고 using 도 이미 걸려 있다).
        //   🔴 그래서 이 선택은 **새 의존 관계를 하나도 만들지 않는다.** 반대로 Bootstrap 쪽에
        //   값을 두면 Presentation → Bootstrap 참조가 새로 생겨 방향이 뒤집힌다.
        //
        // ⚠️ 여기 모으는 것은 **버튼 라벨 두 개뿐이다.** 실패 안내 문구는 일부러 합치지 않았다 —
        //    사유는 이 파일의 상태 줄 실패 문구 상수 주석에 적어 두었다.
        // ====================================================================

        /// <summary>
        /// <b>다시 시작 버튼의 라벨</b> — 결과 화면의 그 버튼과, 맵 실패 모달의 재시도 버튼이
        /// <b>같은 값을 쓴다</b>(사용자 확정: 두 화면의 라벨을 통일한다).
        ///
        /// <para>
        /// 🔴 <b>값을 담은 자리는 이 상수 하나다.</b> Bootstrap 의 모달 쪽 상수는 이 값을 가리키기만 한다.
        /// ⚠️ 이 글자를 주석·<c>[Tooltip]</c>·로그에 베껴 적지 말 것 — 사본이 생기면
        ///    「값이 코드에 한 곳만 있는가」를 세는 grep 이 무용해진다.
        /// </para>
        /// </summary>
        public const string RestartButtonLabel = "다시하기";

        /// <summary>
        /// <b>로비로 나가는 버튼의 라벨</b> — 결과 화면의 상대 이탈 알림 팝업 버튼과,
        /// 맵 실패 모달의 취소 버튼이 <b>같은 값을 쓴다.</b>
        ///
        /// <para>
        /// ⚠️ <c>"로비로 이동 중..."</c> 류의 진행 표시 문구와는 <b>다른 문자열</b>이다 —
        /// 낱말만으로 세면 사본 수가 부풀려진다.
        /// </para>
        /// </summary>
        public const string BackToLobbyButtonLabel = "로비로";

        /// <summary>
        /// 상대 이탈 알림 팝업의 버튼 라벨 (공통 UI 규칙 D-6 2항). 누르면 로비로 이동한다.
        ///
        /// ⚠️ <b>[2026-09-29] 글자를 직접 들고 있지 않고 위 단일 소스를 가리킨다.</b>
        ///    이름은 그대로 두었다 — 이 이름이 「어느 팝업의 버튼인가」를 말해 주므로 쓰는 자리에서
        ///    읽기 쉽고, 이름을 바꾸면 이유 없이 사용처까지 흔들린다.
        /// </summary>
        private const string OpponentLeftAlertButtonLabel = BackToLobbyButtonLabel;

        // ====================================================================
        // 재경기 수락 접수 이후의 「재경기 준비 중」 상태 (2026-09-22)
        //
        // [초급자용 설명] 이 상태가 왜 필요한가
        //   재경기는 ① 한 쪽이 요청하고 ② 다른 쪽이 수락하면 성립한다. 수락이 접수되면
        //   서버가 새 맵을 만들어 상대에게 보내고 검증까지 마친 뒤에야 씬이 재로드된다.
        //   그 사이에 자동 로비 복귀 카운트다운이 그대로 돌면, 맵을 만드는 도중에
        //   혼자 로비로 나가 버린다. 그래서 이 구간에는 **타이머를 멈추고**
        //   상태 줄을 「재경기 준비 중...」으로 바꾼다.
        //
        // 🔴 판단 기준 — 「사람을 기다리면 타이머가 돈다. 시스템을 기다리면 타이머가 멈춘다.」
        //   · 재경기를 **요청만** 해 둔 동안에는 *상대가 수락할지*(사람)를 기다린다.
        //     상대가 팝업을 띄운 채 아무것도 누르지 않으면 답이 영영 오지 않으므로
        //     **타이머가 계속 돌아야** 사용자가 갇히지 않는다(그래서 요청 직후에는 이 상태로 가지 않는다).
        //   · 수락이 접수된 뒤에는 *서버가 맵을 만드는 것*(시스템)을 기다린다.
        //     끝나는 시점이 정해져 있으므로 **타이머를 멈춘다.**
        //
        // 🔴 이 상태로 들어가는 경로가 두 쪽이 다르다 — 이것이 2026-09-22 수정의 핵심이다.
        //   · **수락한 쪽**: 수락 버튼을 누른 **즉시**(OnLocalRematchAccepted) 자기 화면을 바꾼다.
        //     서버 응답을 기다리지 않는다 — 수락자가 Client 이고 Host 가 이미 떠났으면
        //     수락 ServerRpc 가 받을 서버 자체가 없어 **응답이 영영 오지 않기 때문**이다.
        //     기다리게 만들면 **수락자가 Host 냐 Client 냐에 따라 화면이 달라진다.**
        //   · **요청한 쪽**: 서버가 수락을 접수했다는 **통보**(OnNetworkRematchAccepted)를 받고 바꾼다.
        //     요청자는 달리 수락 사실을 알 길이 없어서, 지금까지는 수락이 됐는데도
        //     자기 60초 타이머가 만료되면 혼자 로비로 나가 버렸다.
        // ====================================================================

        /// <summary>
        /// 재경기 수락이 접수된 뒤 상태 줄(<see cref="_countdownText"/>)에 표시할 문구.
        ///
        /// ⚠️ 같은 문구가 <c>OnNetworkRematchStarting</c> 구독의 전역 로딩 메시지에도 쓰이지만
        ///    <b>그 자리는 이번 범위가 아니라 손대지 않았다.</b> 둘은 서로 다른 자리다 —
        ///    이쪽은 결과 화면 위에 그대로 떠 있는 **상태 줄**이고, 그쪽은 씬 재로드 직전에
        ///    화면을 덮는 **로딩 화면**이다.
        ///
        /// 🔴 <b>로딩 화면(<c>ShowLoading</c>)을 이 상태에 띄우지 않는다.</b>
        ///    공용 UI 관리자가 로딩 표시를 켤 때 그 CanvasGroup 의 레이캐스트 차단을 함께 켜서
        ///    화면 전체의 입력을 막는다. 그러면 「로비로」 버튼을 누를 수 없게 되고, 그것은
        ///    규칙 D-3(로비 복귀 버튼은 항상 활성) 위반이다. 그래서 상태 줄 문구만 바꾼다.
        ///
        /// ⚠️ <b>[2026-10-05 정정]</b> 종전 주석은 이 입력 차단을 <b>다른 전역 로딩 컴포넌트</b>의
        ///    몫으로 적고 있었다. 그 컴포넌트는 <b>지금 어느 씬·프리팹에도 배치돼 있지 않다.</b>
        ///    전체 이력으로 확인한 범위는 이렇다 — 로비 씬에는 2026-03-17(커밋 89fb7605)부터
        ///    2026-06-18(커밋 48996aca)까지 붙어 있었으나, <b>이 결과 화면이 있는 게임 씬</b>·로그인 씬·
        ///    프리팹에는 이력 어느 시점에도 붙은 적이 없다. 실제로 막는 것은 <b>공용 UI 관리자가
        ///    들고 있는 로딩 인디케이터</b>이며, 그 다른 컴포넌트는 지금 정적 인스턴스가 늘 비어 있어
        ///    아무것도 하지 않는다.
        /// </summary>
        private const string RematchPreparingStatusText = "재경기 준비 중...";

        /// <summary>
        /// 🔴 <b>싱글플레이에서 이번 판의 맵을 만들지 못했을 때</b> 상태 줄(<see cref="_countdownText"/>)에
        /// 표시할 문구 (공통 UI 규칙 M-4).
        ///
        /// <para>
        /// <b>[초급자용 설명] 왜 형식 문자열(<c>{0}</c>)이 아닌가</b><br/>
        /// 위쪽 「상태 줄 문구 네 개」는 모두 <b>남은 초</b>를 함께 알리기 때문에 <c>{0}</c> 자리가 있다.
        /// 🔴 그러나 <b>싱글에는 자동 로비 복귀 카운트다운이 없다</b>(규칙 D-4 의 싱글 적용 범위) —
        /// 그래서 알릴 초가 없고, 채울 자리도 없는 <b>완성된 한 문장</b>이다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>그래서 개행 규약의 예외가 아니다.</b> 그 규약은 줄바꿈을 <b>남은 초 바로 앞</b>에
        /// 넣으라는 것인데, 이 문구에는 <b>나눌 자리 자체가 없다</b>. 같은 사유로 규약의 대상에서
        /// 빠진 선례가 바로 위 <see cref="RematchPreparingStatusText"/> 와
        /// <see cref="OpponentLeftAlertMessage"/> 다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>이 문구를 주석·<c>[Tooltip]</c>·로그에 베껴 적지 말 것.</b> 사본이 하나라도 생기면
        /// 「문구가 코드에 한 곳만 있는가」를 확인하는 grep 이 무용해진다. 가리켜야 할 때는
        /// 문구 대신 <b>이 상수 이름</b>을 쓴다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>비슷한 문구가 최초 경기 실패 모달에도 있지만 그 상수는 여기가 아니다.</b>
        /// 모달을 띄우는 자리는 Bootstrap 레이어(<c>GameBootstrapper.Map.cs</c>)다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>[2026-09-29 판정 — 합치지 않는다. 다음 사람이 「같은 문구 두 벌」로 보고 합치려 들 자리다.]</b>
        /// <b>[2026-10-12 갱신]</b> 판정은 그대로다. 다만 근거 중 「끝의 마침표 유무가 서로 다르다」가
        /// 거짓이 되어 현재 사실로 고쳤고, 남는 근거를 다시 적었다.
        /// <list type="number">
        ///   <item>🔴 <b>[2026-10-12 현재 사실] 지금은 이 값도 최초 경기 실패 모달의 본문도 끝에 마침표가 있다.</b>
        ///         이 값은 <b>상태 줄</b>이라 규칙 D-7 이 문장으로 정해 종전부터 마침표로 끝났고(이 파일 위쪽
        ///         상태 줄 문구 상수들도 모두 그렇다), 모달 본문은 종전에 마침표 없이 확정돼 있다가 이번 사양
        ///         개정으로 마침표가 붙었다. 그래서 종전의 첫째 근거(마침표 유무의 차이)는 사라졌다.
        ///         두 값은 여전히 글자가 다르다 — 이 값은 재경기 상황의 문구라 모달 본문에 없는 「재」 한 글자가
        ///         앞에 더 붙는다. 그리고 세 번째 자리(멀티 로비의 알림 모달 본문)는 모달 본문과 글자가
        ///         <b>완전히 같다</b>(종전부터 같았고 지금도 같다).</item>
        ///   <item>🔴 <b>남는 근거: 사건이 다르고, 규칙이 따로 개정될 수 있다.</b> 이 값과 최초 경기 실패 모달은
        ///         둘 다 <b>전투 씬 안</b>의 자리이고 규칙 M-4 · D-7 을 따른다. 세 번째 자리는 <b>전투 씬에 들어가기
        ///         전</b>(접속·맵 전송 단계)의 안내이고 규칙 M-2 를 따른다. 규칙들은 서로 따로 개정된다 —
        ///         실제로 2026-10-12 에 규칙 M-2 와 M-4 의 표시 문구가 개정되는 동안 규칙 M-3(멀티 재경기 실패)은
        ///         한 글자도 바뀌지 않았다(커밋 4208e468 전후의 규칙 본문을 대조해 확인). 셋을 한 상수로 모으면
        ///         한쪽 규칙만 개정돼도 다른 쪽 화면의 표기가 함께 바뀌는 <b>거짓 단일 소스</b>가 된다.</item>
        ///   <item>⚠️ <b>눈에 띄던 차이(마침표)가 없어져 「중복이니 합치자」는 압력은 오히려 커졌다 — 이 제약은
        ///         지금이 더 중요하다.</b> 합치면 어느 한 규칙이 확정한 표기를 코드가 바꾸는 것이 된다.
        ///         그것은 사양 변경이므로 사용자 승인 없이 할 수 없다.</item>
        ///   <item>세 번째 자리의 코드 옆에도 같은 판정을 적어 두었다 —
        ///         Presentation/UI/ViewModels/BattleViewModel.cs 의 맵 준비 실패 공통 진입점.</item>
        ///   <item>🔴 <b>[2026-10-12 새로 생긴 닮음] 이 값은 이제 멀티 재경기 실패 문구
        ///         (<see cref="RematchFailedCountdownFormat"/>)의 첫 문장과 글자가 같다.</b> 그쪽은 뒤에 남은 초를
        ///         알리는 문장이 이어지는 형식 문자열이고, 이쪽은 싱글에 카운트다운이 없어 그 문장이 없다(위
        ///         설명). 따르는 규칙도 서로 다르다(멀티 M-3 · 싱글 M-4). 같은 근거로 이것도 합치지 않는다.</item>
        /// </list>
        /// ✅ <b>버튼 라벨 두 개는 이번에 합쳤다</b>(이 파일의 버튼 라벨 단일 소스 절 참조) —
        /// 라벨은 두 화면에서 <b>글자가 완전히 같아야 한다</b>는 사용자 확정이 있어 사정이 다르다.
        /// </para>
        /// </summary>
        private const string SingleMapPreparationFailedStatusText = "재경기를 시작할 수 없어요.";

        // 🔴 [2026-09-27] 재경기 실패 문구 두 개(RematchFailedCountdownFormat /
        //    RematchFailedByOpponentLeftCountdownFormat)는 **종전에 이 자리에 있었지만**
        //    이 파일 위쪽 「상태 줄 문구 네 개」 절로 옮겼다. 상태 줄에 뜨는 문구 넷이
        //    한자리에 모여 있지 않으면 문구를 고칠 때 하나를 빠뜨리기 때문이다.
        //    ⚠️ 바로 위 RematchPreparingStatusText 는 **남은 초가 들어가지 않는** 문구라
        //       개행 규약(남은 초 앞에서 줄을 나눈다)의 대상이 아니어서 이 자리에 남아 있다.

        // ====================================================================
        // 색상 설정
        // ====================================================================

        [Header("색상 설정")]
        [Tooltip("프로젝트 공용 UI 색상 설정 에셋. Resources/Config/UIColorConfig.asset 을 연결. " +
                 "승리/패배 결과 텍스트 색상이 이 에셋에서 결정된다.")]
        [SerializeField] private UIColorConfig _colorConfig;

        /// <summary> 현재 이벤트 구독. 재초기화 시 이전 구독 정리용. </summary>
        private System.IDisposable _gameEndSubscription;

        /// <summary> 멀티플레이 재경기 활성화 이벤트 구독 해제용. </summary>
        private System.IDisposable _rematchAvailableSubscription;

        /// <summary> 멀티플레이 재경기 거절 이벤트 구독 해제용. </summary>
        private System.IDisposable _rematchDeclinedSubscription;

        /// <summary>
        /// [수락한 쪽] 로컬 재경기 수락(팝업의 「수락」 버튼) 이벤트 구독 해제용.
        /// 🔴 <b>서버 응답이 아니라 자기 버튼 입력</b>을 듣는다 — 이유는 위 「재경기 준비 중」 절 참조.
        /// </summary>
        private System.IDisposable _localRematchAcceptedSubscription;

        /// <summary>
        /// [요청한 쪽] 서버의 재경기 수락 접수 통보 구독 해제용.
        /// </summary>
        private System.IDisposable _rematchAcceptedSubscription;

        /// <summary>
        /// [회차 경계] 상대의 <b>재경기 요청 도착</b> 구독 해제용.
        /// 🔴 이 구독이 하는 일은 <b>회차 경계 표시를 내리는 것</b>뿐이다 —
        /// <see cref="_rematchAcceptSignalHandled"/> 와 <see cref="_rematchFailed"/>
        /// (그리고 사유 <see cref="_rematchFailureCause"/>)를 함께 내린다.
        /// 요청 팝업을 띄우는 것은 <c>RematchRequestPopup</c> 의 몫이다.
        /// </summary>
        private System.IDisposable _rematchRequestedSubscription;

        /// <summary> 멀티플레이 재경기 맵 준비 실패 이벤트 구독 해제용(재경기 맵 C 단계). </summary>
        private System.IDisposable _rematchMapFailedSubscription;

        /// <summary> 멀티플레이 재경기 시작(씬 재로드 직전) 이벤트 구독 해제용. </summary>
        private System.IDisposable _rematchStartingSubscription;

        /// <summary> 네트워크 로비 복귀(씬 전환) 이벤트 구독 해제용. </summary>
        private System.IDisposable _backToLobbySubscription;

        /// <summary> 결과 화면에서의 상대 이탈 알림 구독 해제용 (공통 UI 규칙 D-1 · D-2 · D-4 · D-6). </summary>
        private System.IDisposable _opponentLeftSubscription;

        /// <summary>
        /// 싱글플레이 맵 준비 실패 통보 구독 해제용 (공통 UI 규칙 M-4).
        /// 🔴 <b>멀티에서는 이 신호가 오지 않는다</b> — 발행 지점이 구조적으로 싱글 전용이다.
        /// </summary>
        private System.IDisposable _singleMapPreparationFailedSubscription;

        /// <summary>
        /// 상대가 이탈한 것으로 판정됐는지 여부.
        /// 카운트다운 문구를 평시/이탈 중 어느 쪽으로 쓸지 가르고(규칙 D-1),
        /// 이탈 뒤에 재경기 버튼이 다시 켜지지 않게 막는 데도 쓴다(규칙 D-2).
        /// </summary>
        private bool _opponentLeft;

        /// <summary>
        /// [2026-11-26 인게임 이탈 판정 — U-7] 이 기기가 <b>끊긴 쪽</b>으로 결과가 났는가
        /// (「내 이탈」 판정 · 앱 정지 스스로 패배 · 연결 없는 포기). 켜지면 승패 글자를 비우고
        /// 상태 줄을 <see cref="SelfDisconnectedCountdownFormat"/> 로, 다시하기를 비활성으로 둔다.
        /// 🔴 내리는 자리는 <c>Initialize()</c> 하나뿐이다(새 판). 같은 판 안에서는 되돌리지 않는다 — 판정은 뒤집지 않는다.
        /// </summary>
        private bool _selfDisconnected;

        /// <summary>
        /// [2026-12-17 판정 3단계 3-3] 증거 부족 무효 경기인가. 상태 줄 문구만
        /// <see cref="InvalidMatchCountdownFormat"/> 로 가르고, 승패 글자 비움·
        /// 다시하기 비활성은 _selfDisconnected 를 함께 켜서 같은 처리를 쓴다.
        /// </summary>
        private bool _invalidMatch;

        /// <summary> 자동 로비 복귀 카운트다운 코루틴. </summary>
        private Coroutine _countdownCoroutine;

        /// <summary>
        /// 지금 「재경기 준비 중」 상태인가. 같은 상태로 두 번 들어가지 않게 막는 깃발이다.
        ///
        /// [초급자용 설명] 왜 필요한가 — 수락한 쪽은 <b>버튼을 누른 즉시</b> 이 상태에 들어가고,
        ///   그 직후 서버가 보낸 「수락 접수」 통보를 <b>수락한 쪽도 함께</b> 받는다(대상을
        ///   한 쪽으로 좁히지 않기 때문이다). 깃발이 없으면 그 두 번째 신호로 맵 준비 한도가
        ///   처음부터 다시 시작돼, 한도가 실제보다 길어진다.
        /// </summary>
        private bool _rematchPreparing;

        /// <summary>
        /// 🔴 <b>이 회차의 「재경기 수락 접수」를 이미 처리했는가.</b> 수락 접수를 알리는 신호가
        /// <b>둘</b>이라, 그 둘 중 <b>먼저 온 하나만</b> 화면에 반영하기 위한 표시다.
        ///
        /// <para>
        /// [초급자용 설명] 신호가 왜 둘인가 — 수락한 쪽은 ① 자기 「수락」 버튼 입력
        /// (<c>OnLocalRematchAccepted</c>)과 ② 서버의 수락 접수 통보
        /// (<c>OnNetworkRematchAccepted</c>)를 <b>둘 다</b> 받는다(통보 대상을 한 쪽으로 좁히지
        /// 않기 때문이다). 같은 사건이므로 <b>화면 전이는 한 번만</b> 일어나야 한다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>왜 <see cref="_rematchPreparing"/> 만으로는 부족한가 — 2026-09-27 실기로 확인된 버그.</b>
        /// 그 깃발은 <see cref="StopRematchPreparingLimit"/> 가 내린다. 그래서 두 신호 <b>사이에</b>
        /// 실패 처리가 끼어들면(아주 빠른 실패) 그 자리에서 깃발이 내려가고, 뒤따라온 두 번째 신호가
        /// 가드를 <b>통과해</b> 화면이 「재경기 실패」에서 「재경기 준비 중」으로 되돌아간다.
        /// 🔴 이 표시는 <b>실패 처리가 건드리지 않는 값</b>이라 그 경쟁을 이긴다 —
        /// <b>그것이 이 깃발을 따로 두는 유일한 이유다. 실패 처리에서 이 값을 내리지 말 것.</b>
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>왜 <see cref="_rematchFailed"/> 로 막으면 안 되는가</b> —
        /// 「이미 실패했으면 준비 상태로 들어가지 않는다」로 막으면 <b>실패한 뒤 상대가 다시 요청해서
        /// 이쪽이 다시 수락하는, 정상적인 재시도까지 막힌다.</b> 그 깃발을 내리는 자리는
        /// <b>요청 버튼</b>(<see cref="SetupRematchButton"/> 의 onClick)과
        /// <see cref="EnterRematchPreparingState"/> 인데, <b>수락하는 쪽은 요청 버튼을 누르지 않고</b>
        /// 진입이 막히면 <see cref="EnterRematchPreparingState"/> 에도 도달하지 못한다 —
        /// 즉 깃발을 내릴 기회가 사라져 <b>영구 고착</b>된다. 그래서 별개의 표시가 필요하다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>[2026-09-28 갱신 — 위 단락은 지우지 않는다. 전제가 바뀌었을 뿐이다.]</b>
        /// 🔴 위 단락이 말한 <b>영구 고착의 원인은 「깃발을 내릴 기회가 없다」였고, 그 기회가
        /// <see cref="OnOpponentRematchRequested"/> 에 새로 생겼다</b>(상대가 재요청하면 내려간다).
        /// 그래서 이제는 <see cref="EnterRematchPreparingState"/> 에
        /// <see cref="_rematchFailed"/> 가드를 <b>둘 수 있고, 실제로 두었다</b> —
        /// 「실패 통보가 먼저 오고 수락 신호가 뒤에 오는」 경로를 막기 위한 것이다.
        /// ⚠️ 그 가드가 생긴 결과 <b>위 단락이 「깃발을 내리는 자리」로 꼽은
        /// <see cref="EnterRematchPreparingState"/> 안의 깃발 내리는 두 줄은 도달 불가가 되어
        /// 2026-09-28 에 삭제됐다</b>(메서드 자체는 남아 있다) —
        /// 지금 <see cref="_rematchFailed"/> 를 내리는 자리는 <b>세 곳</b>이다(그 필드 주석 참조).
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>그래도 이 표시를 그 가드로 대체할 수는 없다 — 둘은 다른 불변식이다.</b>
        /// 이 표시가 지키는 것은 「한 회차의 수락 접수를 <b>한 번만</b> 처리한다」이고,
        /// 그 가드가 지키는 것은 「이미 실패로 끝난 회차에는 <b>들어가지 않는다</b>」다.
        /// 예컨대 <b>실패가 없는 정상 재경기</b>에서 두 신호가 모두 도착할 때 두 번째를 삼키는 것은
        /// 이 표시뿐이다(그때 <see cref="_rematchFailed"/> 는 내내 <c>false</c> 다).
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>내리는 자리는 「회차 경계」 셋뿐이다 — 신호는 이 표시를 내리지 않는다.</b>
        /// (두 번째 신호가 표시를 내리게 만들면 세 번째 신호가 다시 통과할 수 있고,
        ///  「한 회차에 한 번」이라는 뜻이 「신호 두 개마다 한 번」으로 약해진다.)
        /// <list type="number">
        ///   <item><c>Initialize()</c> — 새 판이 시작될 때(<see cref="_rematchFailed"/> 와 같은 자리).</item>
        ///   <item><see cref="SetupRematchButton"/> 의 onClick — <b>내가 요청했다</b> = 새 회차 시작.</item>
        ///   <item><see cref="OnOpponentRematchRequested"/> — <b>상대가 요청했다</b> = 새 회차 시작.
        ///         🔴 이 자리가 없으면 실패한 뒤 <b>상대의 재요청을 수락할 때 표시가 남아 삼켜진다.</b></item>
        /// </list>
        /// </para>
        /// </summary>
        private bool _rematchAcceptSignalHandled;

        /// <summary>
        /// 재경기가 성립하지 못했는가. 상태 줄 문구를 <see cref="RematchFailedCountdownFormat"/> 으로
        /// 가르는 데 쓴다(실패 3경로가 모두 이 깃발 하나를 세운다).
        ///
        /// <para>
        /// 🔴 <b>내리는 자리 — 다시 시도할 때 반드시 내려야 한다.</b> 사용자가 실패 문구를 보고
        /// 「다시하기」를 다시 눌렀는데(상대가 살아 있으면 가능하다) 이 깃발이 남아 있으면
        /// <b>이미 다시 시도하는 중인데도 화면은 계속 실패를 말한다.</b>
        /// <list type="bullet">
        ///   <item><see cref="SetupRematchButton"/> 이 설치한 onClick — <b>내가</b> 버튼을 다시 누른 순간.</item>
        ///   <item>🔴 <see cref="OnOpponentRematchRequested"/> — <b>상대가</b> 다시 요청해 온 순간.
        ///         <b>[2026-09-28 신설]</b> 수락하는 쪽은 요청 버튼을 누르지 않으므로 위 자리를
        ///         지나지 않는다. 이 자리가 없으면 <b>상대의 재요청을 수락하는 정상 경로</b>에서
        ///         깃발이 켜진 채로 남는다.</item>
        ///   <item><c>Initialize()</c> — 새 판이 시작될 때(<c>_opponentLeft</c> 와 같은 자리).</item>
        ///   <item>⚠️ <see cref="EnterRematchPreparingState"/> — <b>더 이상 내리는 자리가 아니다.</b>
        ///         같은 메서드에 이 깃발을 보는 가드가 생겨 <b>도달할 수 없는 자리</b>가 됐고,
        ///         <b>2026-09-28 에 최종 삭제됐다</b>(WORKFLOW.md [4] 절차의 마지막 단계.
        ///         삭제 근거와 <b>되살려야 하는 조건</b>은 그 메서드에 남긴 주석 블록 참조).</item>
        /// </list>
        /// 🔴 <b>그래서 지금 이 깃발을 내리는 자리는 위 목록의 「활성」 세 곳뿐이다</b> —
        /// <c>Initialize()</c> · <see cref="SetupRematchButton"/> 의 onClick ·
        /// <see cref="OnOpponentRematchRequested"/>. 네 번째 자리는 없다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>「이 깃발이 켜져 있다」의 뜻(2026-09-28 확정) = 「이번 회차는 이미 실패로 끝났다」.</b>
        /// 위 세 개의 <b>활성</b> 자리가 전부 <b>회차 경계</b>(새 판 · 내가 요청 · 상대가 요청)이므로
        /// 그 뜻이 항상 참이다. 🔴 <b>회차 경계가 아닌 자리에서 이 깃발을 내리지 말 것</b> —
        /// 하나라도 늘면 그 뜻이 깨지고, 그 뜻에 의존하는
        /// <see cref="EnterRematchPreparingState"/> 의 가드가 정상 경로를 막기 시작한다.
        /// </para>
        /// </summary>
        private bool _rematchFailed;

        /// <summary>
        /// 재경기가 실패했다면 <b>그 사유</b>. 상태 줄이 실패 문구 <b>둘 중 하나</b>를 고를 때만 쓴다
        /// (규칙 18 — 가르는 것은 화면 문구 하나뿐이다).
        ///
        /// <para>
        /// 🔴 <b>가르는 기준은 「연결 끊김인가 아닌가」 하나뿐이다.</b>
        /// <see cref="RematchMapFailureCause.OpponentDisconnected"/> 면
        /// <see cref="RematchFailedByOpponentLeftCountdownFormat"/>, 그 밖이면
        /// <see cref="RematchFailedCountdownFormat"/> 을 쓴다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>기본값이 <see cref="RematchMapFailureCause.Unknown"/> 인 것이 중요하다.</b>
        /// 실패 3경로 중 <b>둘은 사유를 모른다</b> — ① 수락을 서버로 못 보낸 경우와
        /// ③ 준비 한도가 만료된 경우다. 모를 때 「상대가 나갔다」로 단정하면 거짓이 될 수 있으므로
        /// <b>중립적인 기본 문구</b>로 떨어진다(CLAUDE.md 규칙 10 — 추정 금지).
        /// </para>
        ///
        /// ⚠️ 내리는(되돌리는) 자리는 <see cref="_rematchFailed"/> 와 완전히 같다 —
        ///    깃발이 내려가면 이 값도 의미가 없어지므로 함께 되돌린다.
        /// </summary>
        private RematchMapFailureCause _rematchFailureCause = RematchMapFailureCause.Unknown;

        /// <summary>
        /// 재경기 실패가 <b>「상대가 연결이 끊겼다」는 사유로</b> 성립해 있는가.
        ///
        /// <para>
        /// [초급자용 설명] 왜 이런 프로퍼티를 따로 두는가<br/>
        /// 이 판별식(<c>_rematchFailureCause == OpponentDisconnected</c>)을 필요한 곳마다
        /// 직접 적으면, 나중에 기준이 바뀔 때 <b>한 곳만 고쳐지고 다른 곳은 옛 기준으로 남는다.</b>
        /// 지금 이 기준을 보는 곳은 <b>둘</b>이다 —
        /// <list type="bullet">
        ///   <item><see cref="SelectRematchFailedFormat"/> — 상태 줄에 어떤 <b>문구</b>를 쓸지.</item>
        ///   <item><see cref="RestoreRematchButton"/> — 「다시하기」 버튼을 <b>켤지</b>.</item>
        /// </list>
        /// 그래서 기준을 <b>이 한 자리에만</b> 둔다. 두 곳은 이 프로퍼티를 읽기만 한다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>둘이 같은 기준을 보는 것은 우연이 아니다.</b> 문구를 둘로 가른 판단 자체가
        /// <c>GameSystemRules_RandomMap.md</c> 규칙 18 의
        /// *「앞쪽은 다시 시도할 여지가 있고 뒤쪽은 없다」* 였다(근거 전문은
        /// <see cref="RematchFailedByOpponentLeftCountdownFormat"/> 주석). 즉 <b>「다시 시도할 여지가
        /// 있는가」가 곧 「버튼을 켜도 되는가」</b>이므로, 문구와 버튼이 같은 기준을 보는 것이 옳다.
        /// </para>
        ///
        /// ⚠️ <b>이 값만으로 「실패했는가」를 판단하지 말 것.</b> 이것은 <b>사유</b>이며
        ///    실패 자체의 깃발은 <see cref="_rematchFailed"/> 다. 다만 사유는 실패 상태에
        ///    들어갈 때만 대입되고 내려가는 자리도 <see cref="_rematchFailed"/> 와 완전히 같으므로,
        ///    이 값이 <c>OpponentDisconnected</c> 이면 <b>그 사유의 실패가 성립해 있다</b>는 뜻이다.
        /// </summary>
        private bool IsRematchFailedByOpponentDisconnected =>
            _rematchFailureCause == RematchMapFailureCause.OpponentDisconnected;

        /// <summary>
        /// 🔴 <b>지금 <see cref="OnRestartClicked"/> 가 맵 재로드를 부르고 있는 중인가</b>
        /// (싱글플레이 「다시하기」 구간).
        ///
        /// <para>
        /// <b>[초급자용 설명] 왜 이런 표시가 필요한가</b><br/>
        /// 맵을 만들거나 격자에 새기다가 실패하는 지점은 둘이지만 그 실패를 알리는 통로는 <b>하나</b>인데, 그 실패가 일어나는 상황은 <b>둘</b>이다 —
        /// ① 경기를 <b>처음</b> 시작할 때와 ② 결과 화면에서 <b>다시하기</b>를 눌렀을 때.
        /// 규칙 M-4 는 이 둘에 <b>서로 다른 화면</b>을 정해 두었다(①은 모달 팝업, ②는 결과 화면
        /// 되살리기 + 상태 줄). 그래서 실패를 알아챈 쪽이 「지금 어느 상황인가」를 알아야 한다.
        /// 이 표시가 <b>그 둘을 가르는 유일한 기준</b>이다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>켜고 끄는 자리는 <see cref="OnRestartClicked"/> 한 곳뿐이다</b> — 맵 재로드를
        /// 부르기 직전에 켜고, 돌아온 직후에 끈다. 🔴 <b>다른 곳에서 켜지 말 것</b>: 이 값이
        /// 참인 동안에는 최초 경기용 모달이 <b>억제</b>되므로, 구간을 넓히면 최초 경기 실패에
        /// 아무 안내도 뜨지 않게 된다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>멀티플레이에서는 이 구간에 들어가지 않는다.</b> 멀티에서는
        /// <see cref="SetupRematchButton"/> 이 버튼의 리스너를 전부 갈아 끼우므로
        /// <see cref="OnRestartClicked"/> 자체가 불리지 않는다.
        /// </para>
        /// </summary>
        private bool _restartMapLoadInProgress;

        /// <summary>
        /// 🔴 <b>[Bootstrap 이 읽는 유일한 창구]</b> 지금 결과 화면의 「다시하기」가 부른 맵 재로드
        /// 구간인가. <see cref="_restartMapLoadInProgress"/> 를 읽기만 한다.
        ///
        /// <para>
        /// 이 값이 참이면 <c>GameBootstrapper</c> 는 <b>최초 경기용 모달을 띄우지 않는다</b> —
        /// 그 상황의 안내는 결과 화면이 스스로 하기 때문이다(규칙 M-4 둘째 불릿).
        /// 🔴 <b>모달을 함께 띄우면 규칙 D-3 을 어긴다</b>: 모달이 결과 화면의 「로비로」 버튼을
        /// 덮어 사용자가 스스로 나갈 길을 가린다(규칙 M-3 의 2026-09-22 개정 사유와 같은 판단).
        /// </para>
        /// </summary>
        public bool IsRestartMapLoadInProgress => _restartMapLoadInProgress;

        /// <summary>
        /// 🔴 <b>「다시하기」가 부른 맵 재로드가 실패했는가</b> — 싱글 전용 실패 통보가 세우는 깃발.
        ///
        /// <para>
        /// 🔴 <b>깃발을 세우는 자리와 쓰는 자리가 일부러 떨어져 있다.</b> 통보를 받은 자리에서
        /// 곧바로 결과 화면을 다시 띄우면 <b>같은 호출 안에서 두 번 도로 닫힌다</b> —
        /// 맵 재로드는 실패한 뒤에도 끝까지 진행하면서 결과 화면을 두 번 더 닫기 때문이다
        /// (<c>GameEndUI.Initialize()</c> 끝의 <see cref="Hide"/> 와
        ///  <see cref="OnGameStarted"/> 의 <see cref="Hide"/>).
        /// 그래서 <b>통보를 받은 자리는 이 깃발만 세우고</b>, 재로드에서 돌아온
        /// <see cref="OnRestartClicked"/> 가 그것을 보고 화면을 되살린다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>되돌리는 자리는 <see cref="OnRestartClicked"/> 한 곳뿐이다</b> — 맵 재로드를 부르기
        /// <b>직전</b>에 비우고, 돌아온 <b>직후</b>에 읽고 다시 비운다. 그 두 지점이 같은 메서드 안에
        /// 붙어 있어 <b>지난 회차의 값이 남을 창이 애초에 없다.</b>
        /// </para>
        ///
        /// <para>
        /// 🔴 <b><c>Initialize()</c> 에서 되돌리지 않는다 — 넣으면 기능이 조용히 죽는다.</b>
        /// 그 메서드는 맵 로드의 <b>중간 단계</b>에서 불리고, 실패 통보는 그보다 <b>앞</b>에서 온다.
        /// 즉 실패한 회차에서는 <b>깃발이 세워진 뒤에</b> 그 메서드가 지나가므로, 거기서 지우면
        /// <see cref="OnRestartClicked"/> 가 읽기 전에 사라진다(근거는 그 메서드 안의 경고 주석).
        /// </para>
        /// </summary>
        private bool _restartMapLoadFailed;

        /// <summary>
        /// 🔴 <b>자동 로비 복귀 카운트다운을 돌려야 하는가</b> — 공통 UI 규칙 D-4 의 적용 범위.
        ///
        /// <para>
        /// <b>[초급자용 설명] 왜 <c>if</c> 를 직접 쓰지 않고 이름을 붙였는가</b><br/>
        /// 조건식을 쓰는 자리에 그대로 적으면 <b>「왜 그 조건인가」가 코드에 남지 않는다.</b>
        /// 이름을 붙여 두면 사양(「싱글에는 자동 복귀 타이머가 없다」)이 <b>식별자 하나로</b>
        /// 드러나고, 나중에 적용 범위가 바뀔 때 고칠 자리가 한 곳으로 모인다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>판별의 원천은 <c>NetworkContext</c> 의 「네트워크 활성」 정적 값 하나뿐이다</b> —
        /// 이 파일이 이미 네 곳에서 쓰고 있는 그 값이며 <b>새 판별 수단을 만든 것이 아니다.</b>
        /// 이 프로퍼티는 그 값에 <b>이름만</b> 붙인다(정확한 식별자는 바로 아래 본문 한 줄이 보여 준다).
        ///
        /// ⚠️ 위 문장에 그 식별자를 <b>그대로 베껴 적지 않았다.</b> 「판별 수단이 새로 생겼는가」를
        /// 세는 검증 grep 이 그 식별자를 찾기 때문에, 설명문에 사본을 남기면 그 검사가 오염된다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>싱글에서 타이머를 돌리지 않아도 사용자가 갇히지 않는 근거는 규칙 D-3</b> 이다 —
        /// 「로비 복귀 버튼은 어떤 상태에서도 비활성화하지 않는다」. 나가는 길이 늘 열려 있으므로
        /// 시간 제한이 사용자를 구조할 필요가 없다. 반대로 <b>멀티는 그대로 돈다</b> —
        /// 기다릴 상대가 있어 60초/30초 규정(규칙 D-4 · M-3)이 그대로 유효하다.
        /// </para>
        /// </summary>
        // ⚠️ [2026-11-26 인게임 이탈 판정 — Plan 3절 9단계] 「멀티 경기 씬」 판별을 하나 더 OR 로 붙였다.
        //   연결이 끊겨 NetworkContext 의 「네트워크 활성」이 이미 꺼진 뒤에 결과가 나도 카운트다운이 돌아야 하기 때문이다
        //   (NetworkLinkState.IsMultiplayerMatch 는 Game 씬이 내려갈 때까지 유지된다). 싱글은 둘 다 false 라 종전과 같다.
        private bool ShouldStartAutoReturnCountdown => NetworkContext.IsNetworkActive || NetworkLinkState.IsMultiplayerMatch;

        /// <summary>
        /// 「재경기 준비 중」 상태의 맵 준비 한도 코루틴. null 이면 돌고 있지 않다.
        ///
        /// 🔴 <b>이 시계는 아무것도 판정하지 않는다.</b> 승패도, 상대 이탈도, 연결 종료도 하지 않는다.
        ///    <b>하는 일은 상태 줄 문구를 평시로 되돌리는 것 하나뿐</b>이다
        ///    (되돌리는 방법은 자동 복귀 카운트다운을 전체 길이로 다시 시작하는 것이며,
        ///     그 카운트다운이 매 초 평시 문구를 다시 쓴다 — 규칙 M-3).
        ///    🔴 <b>나중에 여기에 판정을 얹지 말 것.</b> 이 화면에서 무엇을 판정하는 시계는
        ///    이미 두 개(자동 복귀 카운트다운 · 결과 화면 이탈 감시) 있고, 세 번째가 생기면
        ///    같은 사건을 서로 다른 시계가 두 번 결론 내리게 된다.
        /// </summary>
        private Coroutine _rematchPreparingCoroutine;

        /// <summary>
        /// 재경기 요청 수락/거절 팝업. 공통 UI 규칙 D-6 에서 「응답 전 요청자 이탈」일 때 닫을 대상이다.
        ///
        /// [초급자용 설명] 왜 <c>[SerializeField]</c> 로 Inspector 배선을 하지 않는가
        ///   <c>[SerializeField]</c> 로 두면 그 참조가 씬 파일(Game.unity)에 저장되고,
        ///   <b>씬을 손으로 배선하지 않으면 런타임에 null</b> 이 되어 규칙이 조용히 성립하지 않는다.
        ///   이 팝업은 Game 씬의 <c>[UI]</c> 아래에 이미 활성 상태로 놓여 있으므로
        ///   런타임 탐색(<c>FindFirstObjectByType</c>)만으로 확실히 찾을 수 있다.
        ///   이 클래스가 <c>_networkGameManager</c> 를 찾을 때 쓰는 것과 같은 탐색 방식이며
        ///   (그 필드는 Inspector 참조 묶음에 함께 선언돼 있다 — 이 줄 바로 위가 아니다),
        ///   덕분에 이 단계는 <b>씬 작업이 필요 없다.</b>
        ///
        ///   탐색은 필요한 순간(이탈 통보 수신)에 1회만 하고 이 필드에 캐시한다 —
        ///   <c>FindFirstObjectByType</c> 은 씬 전체를 훑는 무거운 호출이라 매번 부르지 않는다.
        /// </summary>
        private RematchRequestPopup _rematchRequestPopup;

        private GameUIManager _gameplayUi;
        private UIManager _interactionUi;
        private RematchRequestPopup _interactionModalSource;
        private System.IDisposable _resultOverlayLease;
        private CanvasGroup _restartInteractionGroup;
        private CanvasGroup _lobbyInteractionGroup;

        /// <summary>현재 경기와 공용 UI 참조는 Bootstrapper만 전달한다.</summary>
        public void SetInteractionContext(GameUIManager gameplayUi, UIManager sharedUi, RematchRequestPopup modalSource)
        {
            if (_interactionUi != null)
                _interactionUi.BlockingUiStateChanged -= RefreshResultButtonInteraction;
            if (_interactionUi != sharedUi)
            {
                _interactionUi?.ClearResultModalSource(_interactionModalSource);
                ReleaseResultOverlay();
            }
            _gameplayUi = gameplayUi;
            _interactionUi = sharedUi;
            _interactionModalSource = modalSource;
            if (_interactionUi != null)
                _interactionUi.BlockingUiStateChanged += RefreshResultButtonInteraction;
            _restartInteractionGroup = GetResultButtonInteractionGroup(_restartButton);
            _lobbyInteractionGroup = GetResultButtonInteractionGroup(_backToLobbyButton);
            RefreshResultButtonInteraction();
        }

        private static CanvasGroup GetResultButtonInteractionGroup(Button button)
        {
            if (button == null) return null;
            CanvasGroup group = button.GetComponent<CanvasGroup>();
            if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
            // AnimatedPanel root와 다른 group이므로 표시 Tween의 입력 설정과 경쟁하지 않는다.
            group.ignoreParentGroups = false;
            group.blocksRaycasts = true;
            return group;
        }

        // [2027-01-01] 결과 글자와 두 버튼 글자의 외곽선. 두께와 색은 경기 HUD(GameHudUI)와 같은 계열로 맞춘다.
        private const float ResultOutlineWidth = 0.25f;
        private static readonly Color ResultOutlineColor = new Color(0.08f, 0.04f, 0.04f, 1f);
        private bool _resultOutlinesDone;

        /// <summary>
        /// 두 버튼 글자에 진한 외곽선을 한 번만 두른다. 결과 글자는 승패마다 색이 달라 ApplyResultTextOutline 이 맡는다.
        /// 한 번도 켜진 적 없는 TMP 글자는 재질이 준비되지 않아 오류가 나므로, 화면이 실제로 뜰 때 부른다.
        /// TMP 가 그 글자만 쓰는 재질 사본을 만들므로 공용 글꼴 파일은 바뀌지 않는다.
        /// </summary>
        private void ApplyResultOutlinesOnce()
        {
            if (_resultOutlinesDone) return;
            _resultOutlinesDone = true;

            ApplyOutline(_restartButtonText);
            if (_backToLobbyButton != null)
                ApplyOutline(_backToLobbyButton.GetComponentInChildren<TextMeshProUGUI>(true));
        }

        // 은색 패배 판에서는 흰 글자가 판에 묻힌다. 글자를 짙은 남색으로, 외곽선을 밝게 뒤집는다(2027-01-02 사용자 승인).
        private static readonly Color DefeatTextColor = new Color(0.13f, 0.16f, 0.26f, 1f);
        private static readonly Color DefeatOutlineColor = new Color(0.97f, 0.98f, 1f, 1f);
        private const float DefeatOutlineWidth = 0.15f; // 외곽선은 글자 안쪽도 먹으므로, 짙은 글자가 가늘어지지 않게 얇게 둔다
        private bool _resultTextIsDark;

        /// <summary> 결과 글자의 외곽선. 재경기로 승패가 바뀔 수 있어 결과 화면이 뜰 때마다 다시 정한다. </summary>
        private void ApplyResultTextOutline()
        {
            if (_resultText == null || !_resultText.isActiveAndEnabled) return;
            _resultText.outlineWidth = _resultTextIsDark ? DefeatOutlineWidth : ResultOutlineWidth;
            _resultText.outlineColor = _resultTextIsDark ? DefeatOutlineColor : ResultOutlineColor;
        }

        private static void ApplyOutline(TextMeshProUGUI label)
        {
            if (label == null || !label.isActiveAndEnabled) return;
            label.outlineWidth = ResultOutlineWidth;
            label.outlineColor = ResultOutlineColor;
        }

        private void ShowResultWithInputBlock()
        {
            _gameplayUi?.SetGameplayInputBlocked(true);
            if (_resultOverlayLease == null && _interactionUi != null)
                _resultOverlayLease = _interactionUi.AcquireBlockingOverlayModal();
            _panel?.Show();
            ApplyResultOutlinesOnce();
            ApplyResultTextOutline();
            RefreshResultButtonInteraction();
        }

        private void RefreshResultButtonInteraction()
        {
            bool allow = _panel != null && _panel.IsVisible
                && !(_interactionUi != null && _interactionUi.HasForegroundModal);
            if (_restartInteractionGroup != null) _restartInteractionGroup.interactable = allow;
            if (_lobbyInteractionGroup != null) _lobbyInteractionGroup.interactable = allow;
            // Button.interactable은 건드리지 않아 재시도 사유와 로비 선택지 정책을 유지한다.
        }

        private void ReleaseResultOverlay()
        {
            System.IDisposable lease = _resultOverlayLease;
            _resultOverlayLease = null;
            lease?.Dispose();
        }

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// GameBootstrapper에서 호출. 이벤트 구독 + 패널 숨김.
        /// LoadMap() 때마다 호출되므로 이전 구독을 정리 후 재구독.
        /// </summary>
        public void Initialize()
        {
            // NetworkGameManager 자동 탐색 (Inspector에 연결 안 된 경우)
            // NetworkGameManager는 DontDestroyOnLoad 오브젝트라 Game 씬 인스펙터에서 연결이 불가능하다.
            // 따라서 미연결 시 런타임에 직접 탐색해야 한다. 미탐색이면 로비 복귀 시 NGO Shutdown이 누락되어
            // 두 번째 매칭에서 "Cannot start Host while an instance is already running" 에러가 발생한다.
            // (LobbyUI.cs와 동일한 패턴)
            if (_networkGameManager == null)
                _networkGameManager = FindFirstObjectByType<NetworkGameManager>();

            // 멀티플레이에서 NGM을 못 찾으면 로비 복귀 시 네트워크 종료가 누락되므로 경고만 남긴다.
            // (싱글플레이는 NGM이 없는 것이 정상이므로 NetworkContext.IsNetworkActive로 분기)
            if (_networkGameManager == null && NetworkContext.IsNetworkActive)
            {
                // [개발] Warn + 개발 — LobbyUI · LobbyRootView 와 같은 사건, 같은 판정이다.
                //   FindFirstObjectByType 이 null 이라는 것은 "씬(또는 DontDestroyOnLoad)에 없다" 는 뜻이고,
                //   그건 배치 누락이라는 설정 오류다(1.3 원칙 3 단서) → Warn + 개발.
                GameLog.Dev.Warn("Network", nameof(GameEndUI),
                                 "NetworkGameManager 를 찾을 수 없다 — 로비 복귀 시 NGO Shutdown 이 누락될 수 있다");
            }

            // 이전 구독 정리 (재시작 시 중복 방지)
            _gameEndSubscription?.Dispose();
            _rematchAvailableSubscription?.Dispose();
            _rematchDeclinedSubscription?.Dispose();
            _localRematchAcceptedSubscription?.Dispose();
            _rematchAcceptedSubscription?.Dispose();
            _rematchRequestedSubscription?.Dispose();
            _rematchMapFailedSubscription?.Dispose();
            _rematchStartingSubscription?.Dispose();
            _backToLobbySubscription?.Dispose();
            _opponentLeftSubscription?.Dispose();
            _singleMapPreparationFailedSubscription?.Dispose();

            // 새 판이 시작되므로 지난 판의 이탈 상태를 지운다.
            // (이 플래그가 남아 있으면 새 결과 화면이 처음부터 이탈 문구로 뜬다)
            _opponentLeft = false;

            // [2026-11-26 인게임 이탈 판정] 끊긴 쪽 표시도 같은 자리에서 지운다(같은 이유 — 새 판).
            _selfDisconnected = false;
            _invalidMatch = false; // [3-3] 무효 표시도 같은 자리에서 지운다(새 판)

            // 🔴 [실패 깃발 내리는 자리] 지난 판의 실패가 새 결과 화면까지 따라오면 안 된다.
            _rematchFailed = false;
            // 깃발과 **같은 자리에서** 사유도 되돌린다(지난 판의 사유가 새 화면 문구를 고르면 안 된다).
            _rematchFailureCause = RematchMapFailureCause.Unknown;

            // 🔴 [수락 접수 표시 내리는 자리 ①/③] 지난 판에서 처리한 수락이 새 판까지 따라오면
            //    새 판의 첫 수락 접수 신호가 삼켜져 상태 줄이 「재경기 준비 중...」으로 바뀌지 않는다.
            _rematchAcceptSignalHandled = false;

            // 🔴 **[여기에 _restartMapLoadFailed 를 되돌리는 코드를 넣지 말 것.]**
            //    다른 깃발들과 나란히 「새 판이니까 지운다」로 두면 맞아 보이는데, **정반대로 동작한다.**
            //
            //    [초급자용 설명] 왜 그런가 —
            //      이 Initialize() 는 맵 로드의 **중간 단계**에서 불린다. 그리고 싱글 맵 준비 실패는
            //      그보다 **앞** 단계에서 통보된다. 즉 「다시하기」가 실패한 회차에서는
            //      **깃발이 세워진 뒤에 이 메서드가 지나간다.** 여기서 지우면 그 깃발은
            //      「다시하기」가 맵 로드에서 돌아와 읽기 **전에** 사라지고, 결과 화면은
            //      영영 되살아나지 않는다(그리고 아무 오류도 나지 않아 조용히 틀린다).
            //
            //    🔴 그래서 이 깃발을 되돌리는 자리는 **OnRestartClicked 한 곳뿐**이다 —
            //       맵 로드를 부르기 직전에 비우고, 돌아온 직후에 읽고 다시 비운다.
            //       지난 회차의 값이 남을 창이 애초에 없다.

            // 지난 판의 「재경기 준비 중」 시계가 남아 있으면 여기서 확실히 끊는다.
            // (재경기로 씬이 재로드되면 이 컴포넌트도 새로 만들어지지만,
            //  같은 씬에서 Initialize 가 다시 불리는 경로도 있으므로 방어해 둔다)
            StopRematchPreparingLimit();

            // 게임 종료 이벤트 구독
            // GameEvents.OnGameEnd 는 싱글플레이에서는 GameEndUseCase(성 파괴·포기)가, 멀티플레이에서는
            // 서버의 GameEndUseCase 와 NetworkGameEndController 가 발행한다. 싱글/멀티 모두 본 구독으로 처리된다.
            // 🔴 [2026-09-28 정정] 종전 주석은 진입점을 다른 메서드 이름으로 적고 있었으나 사실이 아니다 —
            //    이 구독이 부르는 것은 OnGameEnd() 이고, 그 다른 메서드는 이 파일에 더 이상
            //    존재하지 않는다 — 당시 주석 처리로 비활성화한 뒤 WORKFLOW.md [4] 절차의
            //    마지막 단계로 최종 삭제됐다. 그래서 그 이름으로 찾아도 나오지 않는다.
            _gameEndSubscription = GameEvents.OnGameEnd
                .Subscribe(OnGameEnd);

            // 멀티 재경기 버튼 활성화 신호 구독.
            _rematchAvailableSubscription = GameEvents.OnNetworkRematchAvailable
                .Subscribe(e => SetupRematchButton(e.IsRandomMatch));

            // 멀티 재경기 거절 신호 구독 — 버튼/카운트다운 상태 복원.
            _rematchDeclinedSubscription = GameEvents.OnNetworkRematchDeclined
                .Subscribe(_ => RestoreRematchButton());

            // [재경기 맵 준비 실패] 새 맵을 못 만들었거나 전송·검증이 실패했다.
            //   씬은 재로드되지 않고 결과 화면이 그대로 있으므로, 여기서는 **눌리기 전 상태로
            //   되돌리는 것**만 한다(GameSystemRules_UI.md 「공통 UI 규칙」 규칙 M-3 —
            //   "결과 화면의 기존 선택지를 모두 복원한다").
            //   🔴 거절과 같은 메서드(RestoreRematchButton)를 부르지만 **이벤트 채널은 다르다** —
            //      거절과 실패는 원인도 다르고 나중에 붙을 안내 문구도 다르다.
            //   🔴 [정정] 종전 주석은 *「실패를 알리는 팝업·문구는 여전히 이번 범위가 아니다
            //      (규칙 M-3 의 표시 문구 미정)」* 였으나 **둘 다 더 이상 사실이 아니다.**
            //      ① 규칙 M-3 은 2026-09-22 (2차) 개정으로 **팝업을 쓰지 않기로** 바꿨고
            //         (알리는 자리를 상태 줄로 옮겼다), 그래서 띄울 팝업이 애초에 없다.
            //      ② 그 개정이 **표시 문구를 확정**했고 이 파일이 이미 그 문구를 상수로 들고 있다
            //         (상태 줄 실패 문구 상수 둘 — 문구 자체는 여기 베껴 적지 않는다).
            //      실패를 화면에 드러내는 일은 아래 공통 진입점이 깃발을 세워 처리한다.
            //   ✅ **[2026-09-22 갱신]** 종전 주석은 "자동 로비 복귀 카운트다운 재시작도 이번 범위가
            //      아니다" 였으나 **더 이상 사실이 아니다** — 규칙 M-3 의 「전체 길이로 다시 시작」을
            //      이번에 구현했다. 처리는 OnRematchMapFailed() 가 모아서 한다.
            //   🔴 [2026-09-24] 이 채널이 **실패 사유를 함께 나른다**(규칙 18 — 사유에 따라 문구를
            //      가른다). 채널을 새로 만들지 않고 **기존 채널의 타입만** 바뀌었으므로
            //      🔴 구독은 여전히 **이 한 곳뿐**이다(늘거나 줄지 않았다).
            _rematchMapFailedSubscription = GameEvents.OnNetworkRematchMapFailed
                .Subscribe(e => OnRematchMapFailed(e.Cause));

            // ----------------------------------------------------------------
            // [재경기 수락 — 수락한 쪽] 🔴 자기 버튼 입력을 듣는다. 서버 응답이 아니다.
            //
            //   RematchRequestPopup 의 「수락」 버튼이 OnLocalRematchAccepted 를 발행하고,
            //   NetworkGameEndController 도 같은 이벤트를 구독해 ServerRpc 로 바꿔 보낸다.
            //   즉 이 구독은 **ServerRpc 와 나란히** 달리는 것이지 그 결과를 기다리는 것이 아니다.
            //
            //   🔴 왜 서버 응답을 기다리지 않는가:
            //     수락한 사람이 Client 이고 Host 가 이미 떠났다면 ServerRpc 는 받을 서버가 없어
            //     **증발한다.** 그러면 응답이 영영 오지 않으므로, 응답을 기다리게 만든 화면은
            //     수락을 눌러도 아무 반응이 없다. 반대로 수락한 사람이 Host 면 ServerRpc 가
            //     자기 자신에게 가므로 곧바로 실행된다 — 즉 **역할에 따라 화면이 갈린다.**
            //     플레이어는 자기가 Host 인지 Client 인지 알 수 없으므로 그 자체로 결함이다.
            // ----------------------------------------------------------------
            _localRematchAcceptedSubscription = GameEvents.OnLocalRematchAccepted
                .Subscribe(_ => HandleRematchAcceptSignal(RematchAcceptSignal.LocalAccept));

            // ----------------------------------------------------------------
            // [재경기 수락 — 요청한 쪽] 서버가 수락을 접수했다는 통보를 받고 상태를 바꾼다.
            //
            //   요청자는 달리 「상대가 수락했다」를 알 길이 없다. 그래서 지금까지는 수락이
            //   성사됐는데도 자기 자동 복귀 카운트다운(60초)이 만료되면 맵 준비 도중에
            //   혼자 로비로 나가 버렸다.
            //
            //   ⚠️ 이 통보는 양쪽 모두에게 간다 — 수락한 쪽도 받는다.
            //
            //   🔴 **[2026-09-27 갱신]** 종전 주석은 *「수락한 쪽은 위 구독으로 이미 같은 상태에
            //      들어가 있으므로 EnterRematchPreparingState 의 멱등 가드가 두 번째 신호를 그냥
            //      무시한다」* 였다. **그 가드만으로는 부족하다는 것이 실기로 확인됐다** —
            //      두 신호 사이에 실패 처리가 끼어들면 그 가드(_rematchPreparing)가 내려가
            //      두 번째 신호가 통과하고, 화면이 「재경기 실패」에서 「재경기 준비 중」으로
            //      되돌아간다. 그래서 두 구독을 **공통 입구 HandleRematchAcceptSignal** 로 모아
            //      **먼저 온 신호 하나만** 통과시킨다(자세한 이유는 _rematchAcceptSignalHandled 주석).
            // ----------------------------------------------------------------
            _rematchAcceptedSubscription = GameEvents.OnNetworkRematchAccepted
                .Subscribe(_ => HandleRematchAcceptSignal(RematchAcceptSignal.ServerNotice));

            // ----------------------------------------------------------------
            // [회차 경계] 상대가 **새 재경기 요청**을 보내 왔다.
            //
            //   🔴 이 구독이 하는 일은 **지난 회차의 표시를 내리는 것**뿐이다 — 버튼도 타이머도
            //      팝업도 건드리지 않는다(요청 팝업은 RematchRequestPopup 의 몫이다).
            //   🔴 왜 필요한가: 재경기가 한 번 실패하면 결과 화면은 그대로 남고 **상대가 다시
            //      요청할 수 있다.** 그때 이쪽은 요청 버튼을 누르지 않고 **수락**만 하므로,
            //      요청 버튼에서 표시를 내리는 자리를 지나지 않는다. 이 구독이 없으면
            //      지난 회차의 표시가 남아 **새 회차의 수락이 삼켜진다.**
            //   🔴 **[2026-09-28 갱신]** 종전 주석은 *「화면을 아무것도 바꾸지 않는다」* 였는데
            //      **더 이상 사실이 아니다** — 이 자리가 실패 깃발도 함께 내리므로, 실패 문구가
            //      떠 있던 상태 줄이 **평시 문구로 돌아간다.** 🔴 그것이 의도다: 상대가 요청을
            //      보냈다는 것은 상대가 살아 있다는 뜻이므로 실패 문구는 그 순간부터 거짓이다.
            //      (자세한 근거는 OnOpponentRematchRequested 의 주석.)
            //   ⚠️ 이 채널은 RematchRequestPopup 도 구독한다(구독자 둘).
            // ----------------------------------------------------------------
            _rematchRequestedSubscription = GameEvents.OnNetworkRematchRequested
                .Subscribe(_ => OnOpponentRematchRequested());

            // [재경기 로딩] 서버가 재경기를 시작(씬 재로드 직전)하면 모든 클라이언트가
            // 전역 로딩 인디케이터를 표시한다. 씬이 재로드되어 새 GameBootstrapper.LoadMap()이
            // 완료되면 자동으로 꺼진다(UI 규칙 L-3).
            //
            // 🔴 [맵 준비 한도 정지 자리 — 재경기 시작 통보] 재경기가 실제로 시작되면 「재경기 준비 중」 구간은
            //    끝났으므로 맵 준비 한도를 멈춘다. 멈추지 않으면 씬 재로드 뒤까지 살아남을 수는 없지만,
            //    재로드 직전 몇 프레임 동안 **아무것도 지키지 않는 죽은 시계**로 남는다.
            //    ⚠️ 아래 ShowLoading 호출(기존 동작)은 한 글자도 바꾸지 않았다.
            _rematchStartingSubscription = GameEvents.OnNetworkRematchStarting
                .Subscribe(_ =>
                {
                    StopRematchPreparingLimit();
                    UIManager.Instance?.ShowLoading(true, "재경기 준비 중...");
                });

            // [로비 복귀] NetworkGameManager.BackToLobby(Infrastructure)가 NGO Shutdown 완료 후
            //   본 이벤트를 발행한다. 씬 전환(SceneLoader)은 Presentation 책임이므로
            //   Infrastructure가 직접 호출하지 않고 이 구독을 통해 처리한다
            //   (근거는 「로딩 인디케이터」 절 끝에 붙어 있는 레이어 방향 보호 안내다 —
            //    번호 붙은 규칙이 아니라 그 절 마지막의 인용 블록이므로 번호로 가리키지 않는다).
            _backToLobbySubscription = GameEvents.OnNetworkBackToLobby
                .Subscribe(sceneName => SceneLoader.Load(sceneName));

            // [상대 이탈] 결과 화면이 떠 있는 동안 상대가 사라졌다는 통보.
            //   발행자는 Infrastructure 의 NetworkGameEndController 이며 두 갈래가 이 한 채널을 쓴다 —
            //     ① 상대가 로비 복귀 버튼으로 스스로 나간 정상 퇴장(상대가 나가기 직전에 보낸 통보)
            //     ② 30초 동안 상대의 신호가 끊긴 무반응 이탈(내 쪽에서 직접 판정)
            //   🔴 화면이 해야 할 일은 두 갈래가 완전히 같으므로(규칙 17) 구독도 하나만 둔다.
            //   🔴 규칙 D-6(응답 전 요청자 이탈)도 이 구독 하나에 이어 붙였다 — OnOpponentLeft() 안에서
            //      처리하며, 같은 신호에 구독을 새로 만들지 않는다(처리 순서를 보장할 수 없게 된다).
            _opponentLeftSubscription = GameEvents.OnNetworkOpponentLeft
                .Subscribe(_ => OnOpponentLeft());

            // ----------------------------------------------------------------
            // [싱글 맵 준비 실패] 싱글플레이에서 이번 판의 맵을 만들지 못했다는 통보.
            //   발행자는 Bootstrap 의 GameBootstrapper 이며, 그 지점은 구조적으로 싱글 전용이다
            //   (멀티는 맵을 만들지 않고 로비에서 확정된 것을 새기기만 하므로 그 앞에서 갈라진다).
            //
            //   🔴 여기서 화면을 바꾸지 않는다 — 깃발만 세운다. 이유는 그 깃발
            //      (_restartMapLoadFailed)의 주석에 적어 두었다. 요지는 **이 통보가 오는 시점이
            //      맵 재로드의 한가운데**라서, 지금 결과 화면을 띄워도 같은 호출이 끝나기 전에
            //      두 번 더 닫힌다는 것이다.
            // ----------------------------------------------------------------
            _singleMapPreparationFailedSubscription = GameEvents.OnSingleMapPreparationFailed
                .Subscribe(_ => OnSingleMapPreparationFailed());

            // 다시하기 버튼 이벤트 (중복 등록 방지)
            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(OnRestartClicked);
                _restartButton.onClick.AddListener(OnRestartClicked);
            }

            // 로비 복귀 버튼 이벤트 (중복 등록 방지)
            if (_backToLobbyButton != null)
            {
                _backToLobbyButton.onClick.RemoveListener(OnBackToLobbyClicked);
                _backToLobbyButton.onClick.AddListener(OnBackToLobbyClicked);
            }

            // 패널 숨김
            Hide();
        }

        private void OnDestroy()
        {
            if (_interactionUi != null)
                _interactionUi.BlockingUiStateChanged -= RefreshResultButtonInteraction;
            _interactionUi?.ClearResultModalSource(_interactionModalSource);
            _interactionModalSource = null;
            ReleaseResultOverlay();
            _interactionUi = null;
            _gameplayUi = null;
            StopCountdown();

            // 🔴 [맵 준비 한도 정지 자리 — 오브젝트 파괴] 오브젝트가 사라질 때 시계도 함께 끊는다.
            //    파괴되면 코루틴도 함께 멈추지만, 「켜는 자리마다 끄는 자리를 짝지어 둔다」는
            //    규칙을 지켜야 나중에 이 코루틴이 DontDestroyOnLoad 쪽으로 옮겨져도 안전하다.
            StopRematchPreparingLimit();

            _gameEndSubscription?.Dispose();
            _rematchAvailableSubscription?.Dispose();
            _rematchDeclinedSubscription?.Dispose();
            _localRematchAcceptedSubscription?.Dispose();
            _rematchAcceptedSubscription?.Dispose();
            _rematchRequestedSubscription?.Dispose();
            _rematchMapFailedSubscription?.Dispose();
            _rematchStartingSubscription?.Dispose();
            _backToLobbySubscription?.Dispose();
            _opponentLeftSubscription?.Dispose();
            _singleMapPreparationFailedSubscription?.Dispose();
        }

        // ====================================================================
        // IGameUI 구현
        // ====================================================================

        /// <summary>
        /// 게임 시작/재시작 시 호출.
        /// 재경기(Rematch) 시 이전 게임의 결과 패널이 남아있는 것을 숨김.
        /// </summary>
        public void OnGameStarted()
        {
            Hide();
        }

        // OnGameEnded(): GameUIManager에서 호출 제외 대상.
        // GameEndUI는 게임 종료 시 "표시"되어야 하는 UI이므로 닫기 동작이 아닌
        // 자체 OnGameEnd 이벤트 구독으로 결과 패널을 표시함.
        // IGameUI의 default 빈 구현을 그대로 사용.

        // ====================================================================
        // 이벤트 핸들러
        // ====================================================================

        /// <summary>
        /// [2026-12-20] 결과 글자 뒤 배너를 결과에 맞게 켜고 끈다.
        ///   - 끊긴 쪽(_selfDisconnected) : 배너 끔 — 승패 글자를 쓰지 않는 화면(C-5)이므로 그림도 보이지 않게 한다.
        ///   - 무승부                     : 무승부 배너. 그림이 비어 있으면 배너 끔 — 패배 그림을 대신 쓰지 않는다.
        ///   - 그 밖                       : 승리면 승리 배너, 패배면 패배 배너로 바꿔 켠다.
        ///   - 배너 Image 가 연결되어 있지 않으면 아무것도 하지 않는다(글자만 보인다).
        /// </summary>
        /// <param name="isWin">이 폰이 이겼는가. 무승부면 쓰지 않는다.</param>
        /// <param name="isDraw">무승부인가. 「무승부!」 글자를 정한 것과 같은 값을 받아 글자와 그림이 어긋나지 않게 한다.</param>
        private void ApplyResultBanner(bool isWin, bool isDraw)
        {
            // Inspector 배선 누락 — 배너 없이 진행한다.
            if (_resultBanner == null) return;

            // 이번 결과에 쓸 그림을 고른다. null 로 남으면 「배너를 숨긴다」는 뜻이다.
            Sprite banner = null;
            if (_selfDisconnected)
            {
                // 끊긴 쪽은 승패를 알리지 않는 화면이다 — 그림을 고르지 않는다.
            }
            else if (isDraw)
            {
                // 무승부는 승자가 없어 isWin 이 false 다. 여기서 먼저 가르지 않으면 패배 그림이 나온다.
                banner = _drawBanner;
            }
            else if (_victoryBanner != null && _defeatBanner != null)
            {
                banner = isWin ? _victoryBanner : _defeatBanner;
            }

            // [초급자용] 숨길 때도 SetActive(false) 를 꼭 부른다 — 다시하기로 여러 판을 하면
            //   같은 오브젝트를 또 쓰므로, 끄지 않으면 지난 판의 배너가 그대로 남아 보일 수 있다.
            if (banner == null)
            {
                _resultBanner.gameObject.SetActive(false);
                return;
            }
            _resultBanner.sprite = banner;
            _resultBanner.gameObject.SetActive(true);
        }

        /// <summary>
        /// 게임 종료 시 호출. 승리/패배 텍스트 표시 + 게임 일시정지.
        ///
        /// 싱글/멀티 모두 GameEvents.OnGameEnd 발행으로 본 핸들러에서 처리된다.
        /// 로컬 팀 비교는 LocalPlayerTeam.Current(멀티)로 처리하되, 싱글은 LocalPlayerTeam이
        /// 설정되지 않으므로 Blue 고정 폴백을 사용한다.
        /// </summary>
        private void OnGameEnd(GameEndEvent e)
        {
            if (_panel == null) return;

            // 멀티플레이면 LocalPlayerTeam.Current(자신의 팀)과 비교, 싱글이면 Blue 기본.
            // ⚠️ [2026-11-26] 판별에 NetworkLinkState.IsMultiplayerMatch 를 OR 로 붙였다 — 연결이 끊긴 뒤의 결과에서도
            //    내 팀을 멀티 방식으로 읽게 하기 위함이다(위 ShouldStartAutoReturnCountdown 과 같은 이유).
            bool isNetworkMatch = NetworkContext.IsNetworkActive || NetworkLinkState.IsMultiplayerMatch;
            TeamId localTeam = isNetworkMatch ? LocalPlayerTeam.Current : TeamId.Blue;
            bool isWin = (e.Winner == localTeam);

            // ----------------------------------------------------------------
            // [2026-11-26 인게임 이탈 판정 — Plan 2-6 · U-7 · U-8] 연결 판정으로 끝났는지 본다.
            //   사유는 감시기가 OnGameEnd 발행 **직전에** NetworkLinkState 에 적어 둔다(그래서 여기서 한 번에 그린다).
            //   - OpponentLeft(남은 쪽)          : 「승리」 + 기존 상대 이탈 문구(_opponentLeft 재사용) · 다시하기 비활성
            //   - SelfDisconnected/SelfPause/
            //     OfflineForfeit(끊긴 쪽)        : 승패 글자 없음 + 「연결이 끊겼습니다」 · 다시하기 비활성
            //   - Normal(그 밖)                  : 종전 그대로
            //   🔴 싱글플레이에서는 사유가 항상 Normal 이다(감시기가 없다).
            // ----------------------------------------------------------------
            MatchEndCause endCause = isNetworkMatch ? NetworkLinkState.MatchEndCause : MatchEndCause.Normal;
            // [2026-12-17 판정 2단계 2-4] 무승부(승자 Neutral)는 연결 판정이 아니다.
            //   재경기·카운트다운은 정상 종료와 같게 두고 글자만 「무승부」로 바꾼다.
            // [2026-12-17 판정 3단계 3-3] 무효도 승자 Neutral 이지만 무승부가 아니다 —
            //   승패 글자 없이 무효 문구를 보여 주는 연결 판정 쪽으로 보낸다.
            bool isInvalid = endCause == MatchEndCause.Invalid;
            bool isDraw = !isInvalid && (e.Winner == TeamId.Neutral || endCause == MatchEndCause.Draw);
            bool endedByLinkVerdict = endCause != MatchEndCause.Normal && !isDraw;
            // [2026-12-07 인게임 이탈 판정 3차 추가분 2] PeerFaultCastle(Client 가 끊겨 있는 동안 성이 무너져 Host 승리)도
            //   「승리 + 상대방이 떠났습니다」 화면이다(사용자 결정 — OpponentLeft 화면 재사용). 사유 값만 달라 로그로 구분된다.
            //   SelfFaultCastleVoided(Host 자기 문제 중 성 파괴)는 아래 끊긴 쪽 갈래(else if)로 간다.
            if (endCause == MatchEndCause.OpponentLeft || endCause == MatchEndCause.PeerFaultCastle)
            {
                _opponentLeft = true;   // 상태 줄 문구(D-7 상대 이탈)와 다시하기 비활성(D-2)을 기존 깃발 그대로 쓴다
            }
            else if (endedByLinkVerdict)
            {
                _selfDisconnected = true;
                _invalidMatch = isInvalid; // [3-3] 상태 줄 문구만 무효로 가른다
                isWin = false;          // 진단 로그 IsWin 용 — 끊긴 쪽은 승리가 아니다(화면에는 승패 글자를 쓰지 않는다)
            }

            if (_resultText != null && _selfDisconnected)
            {
                // 🔴 U-7 「승패 글자 없이」 — 결과 글자를 비운다. 최종 승패는 다음 task(전적)에서 로비 팝업으로 알린다.
                _resultText.text = string.Empty;
            }
            else if (_resultText != null)
            {
                _resultText.text = isDraw ? "무승부!" : isWin ? "승리!" : "패배!";
                // 색상 설정 에셋이 연결되어 있으면 그 값을, 아니면 합리적인 폴백 색을 사용한다.
                // (Inspector 미연결 시에도 시각적으로 승/패 구분이 가능하도록 안전 가드.)
                // 무승부는 승/패 색이 아닌 일반 텍스트 색을 쓴다.
                // [2027-01-01] 배너 그림이 승(금색) · 패(회색) · 무(보라)를 색으로 이미 알려 준다.
                //   그 위에 파랑 · 빨강 글자를 얹으면 배경에 묻히므로, 배너가 있으면 흰 글자에 진한 외곽선을 쓴다.
                //   은색 패배 판만 짙은 글자에 밝은 외곽선이다.
                //   배너가 배선되지 않았을 때는 종전처럼 글자 색으로 승패를 가른다.
                bool hasBanner = _resultBanner != null
                    && (isDraw ? _drawBanner : isWin ? _victoryBanner : _defeatBanner) != null;
                _resultTextIsDark = hasBanner && !isDraw && !isWin;
                if (hasBanner)
                    _resultText.color = _resultTextIsDark ? DefeatTextColor : Color.white;
                else if (_colorConfig != null)
                    _resultText.color = isDraw ? _colorConfig.normalTextColor
                        : isWin ? _colorConfig.winColor : _colorConfig.loseColor;
                else
                    _resultText.color = isDraw ? Color.white
                        : isWin ? new Color(0.3f, 0.5f, 0.9f) : new Color(0.9f, 0.3f, 0.3f);
            }

            // [2026-12-20 결과 배너] 글자와 같은 기준(끊긴 쪽이면 숨김, 아니면 승리 · 패배 · 무승부 그림)으로 배너를 맞춘다.
            ApplyResultBanner(isWin, isDraw);

            ShowResultWithInputBlock();

            // [진단 DISC-DIAG ⑧ — 2026-11-26, 인게임 끊김 실측] 결과 화면이 뜬 순간을 1줄 남긴다(Event=ResultShown, IsWin).
            //   상대가 끊긴 뒤 「몇 초 만에 결과 화면이 떴는가」를 재기 위한 기록일 뿐, 화면·시간 흐름은 바꾸지 않는다.
            //   이 메서드에는 [Conditional] 이 붙어 있어 릴리스 빌드에서는 호출 자체가 사라지고,
            //   안에서 난 예외는 밖으로 나오지 않는다. 멀티 경기 중일 때만 기록한다(싱글은 아무 일도 없음).
            //   [2026-11-26 DiagRev=2] 사유(Cause)와 카운트다운 길이(Countdown)를 함께 싣는다(Plan 6절 T-7).
            float countdownSeconds = endedByLinkVerdict ? LinkVerdictCountdownSeconds : _autoReturnSeconds;
            DisconnectDiag.ReportResultShown(nameof(GameEndUI), isWin, endCause.ToString(),
                ShouldStartAutoReturnCountdown ? Mathf.RoundToInt(countdownSeconds) : -1);

            // [2026-11-26 인게임 이탈 판정 — D-2 · U-7 · U-8] 연결 판정으로 끝났으면 다시하기를 끈다.
            //   이 경로에서는 승자 발표(AnnounceWinnerClientRpc)가 오지 않아 SetupRematchButton 이 불리지 않는다 —
            //   그대로 두면 다시하기 버튼에 싱글용 리스너(OnRestartClicked)가 남아 **눌리면 혼자 맵을 다시 불러온다.**
            //   RestoreRematchButton 이 _opponentLeft / _selfDisconnected 를 보고 interactable 을 끈다(로비 버튼은 켠다 — D-3).
            if (endedByLinkVerdict)
            {
                RestoreRematchButton();
            }

            // 게임 일시정지
            Time.timeScale = 0f;

            // 자동 로비 복귀 카운트다운 시작 (평시 = 전체 길이)
            //
            // 🔴 [단계 F] **멀티에서만 돈다.** 판별은 ShouldStartAutoReturnCountdown 하나가 맡고,
            //    그 이름이 「왜 그런가」를 대신 말한다(근거는 그 프로퍼티의 주석 — 규칙 D-3 · D-4).
            //    ⚠️ 코루틴 본문 · StopCountdown() · 두 재시작 진입점은 **그대로 남는다**(멀티가 쓴다).
            //    즉 이것은 코드를 지우는 것이 아니라 **조건부 실행**이다.
            if (ShouldStartAutoReturnCountdown)
            {
                // [2026-11-26] 연결 판정 결과 화면은 처음부터 30초(U-8 · 개정안 D-4). 그 밖은 종전 그대로(전체 길이).
                _countdownCoroutine = StartCoroutine(CountdownCoroutine(countdownSeconds));
            }
            else
            {
                // 🔴 [단계 E] 싱글은 카운트다운이 없으므로 **상태 줄에 글씨를 쓰는 사람이 없다.**
                //    그래서 여기서 **명시적으로** 비운다.
                //
                //    [초급자용 설명] 왜 「알아서 비어 있을 것」에 기대지 않는가 —
                //      이 프로젝트에서는 **직렬화된 값이 코드 기본값보다 우선**한다. 그래서 누군가
                //      에디터에서 상태 줄에 글자를 넣어 저장해 두면, 아무도 쓰지 않는 싱글 경로에서는
                //      그 글자가 그대로 보인다. 지금은 Hide()→StopCountdown() 의 부수효과가 상태 줄을
                //      비우고 있지만, 🔴 **부수효과에 기대는 상태를 남기지 않는다** — 그 부수효과가
                //      사라지는 순간 조용히 되살아나는 종류의 함정이다.
                //
                //    🔴 [2026-10-05 정정] 종전 주석은 *「씬의 상태 줄 오브젝트에 자리표시용 문자열이
                //       직렬화돼 있다」* 고 현재형으로 적고 있었다. **지금은 사실이 아니다** —
                //       Game.unity 의 그 오브젝트에 저장된 글자는 비어 있다(직접 열어 확인).
                //       🔴 그래도 이 줄은 지우지 않는다. 위 함정은 글자가 다시 들어가는 순간
                //       되살아나며, 이 한 줄이 그것을 막는 유일한 수단이다.
                //
                //    🔴 씬 값을 손보는 것으로 이 줄을 대신하지 않는다. 씬만 고치면 같은 함정이
                //       다른 씬·다른 경로에서 되살아난다(코드가 단일 소스가 아니게 된다).
                SetStatusLineText(string.Empty);
            }
        }

        /// <summary>
        /// 다시하기 버튼 클릭 시 게임 재시작.
        ///
        /// <para>
        /// 🔴 <b>이 핸들러는 싱글플레이 전용이다.</b> 멀티플레이에서는
        /// <see cref="SetupRematchButton"/> 이 이 버튼의 리스너를 전부 갈아 끼우므로
        /// (<c>RemoveAllListeners</c>) 여기로 들어오지 않는다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>맵 재로드가 실패하면 결과 화면을 되살린다</b>(공통 UI 규칙 M-4 둘째 불릿).
        /// 되살리는 자리가 <b>여기 하나뿐</b>인 이유는 <see cref="_restartMapLoadFailed"/> 주석에 있다 —
        /// 요지는 맵 재로드가 실패한 뒤에도 끝까지 진행하면서 결과 화면을 <b>두 번 더 닫기</b> 때문에,
        /// 그것이 전부 끝난 <b>이 자리에서만</b> 다시 띄우는 것이 안전하다는 것이다.
        /// </para>
        /// </summary>
        private void OnRestartClicked()
        {
            StopCountdown();

            // 시간 복원
            Time.timeScale = 1f;

            // 패널 닫기
            Hide();

            // 맵 재로드 (전체 재초기화)
            if (_bootstrapper == null) return;

            // 🔴 [싱글 맵 재로드 실패 깃발 — 비우는 자리 ①/②] 지난 회차의 결과가 이번 판정에
            //    섞이지 않게, 부르기 **직전에** 비운다. (②는 아래 「읽고 나서 비우는」 자리다.)
            _restartMapLoadFailed = false;

            // 🔴 이 구간이 「지금은 최초 경기가 아니라 다시하기다」를 뜻한다.
            //    Bootstrap 은 IsRestartMapLoadInProgress 로 이 값을 읽어 **최초 경기용 모달을
            //    띄우지 않는다**(같은 실패에 안내가 두 겹으로 뜨는 것을 막는다).
            //    ⚠️ try/finally 로 감싸는 이유: 재로드 도중 예외가 나도 이 구간 표시가 켜진 채로
            //       남으면, 그 뒤의 **최초 경기 실패에 안내가 영영 뜨지 않는다.**
            _restartMapLoadInProgress = true;
            try
            {
                _bootstrapper.LoadMap(HexOrientation.FlatTop);
            }
            finally
            {
                _restartMapLoadInProgress = false;
            }

            // 🔴 재로드가 실패했다면 지금 되살린다(위 문단의 「이 자리 하나」가 여기다).
            if (_restartMapLoadFailed)
            {
                // 🔴 [싱글 맵 재로드 실패 깃발 — 비우는 자리 ②/②] 읽는 즉시 비운다.
                _restartMapLoadFailed = false;
                RestoreResultScreenAfterMapLoadFailure();
            }
        }

        /// <summary>
        /// 🔴 <b>[싱글 전용 구독 핸들러]</b> 싱글플레이 맵 준비 실패 통보를 받았을 때
        /// <b>깃발만</b> 세운다 — 화면은 건드리지 않는다.
        ///
        /// <para>
        /// 🔴 <b>여기서 결과 화면을 띄우면 안 된다.</b> 이 통보는 맵 재로드의 <b>한가운데</b>에서
        /// 오고, 그 재로드는 실패한 뒤에도 끝까지 진행하면서 결과 화면을 <b>두 번 더 닫는다.</b>
        /// UniRx 발행이 동기(같은 호출 스택)라서 <b>바로 그 이유로</b> 이 자리에서 반응할 수 없다.
        /// 자세한 근거와 「그럼 어디서 띄우는가」는 <see cref="_restartMapLoadFailed"/> 주석 참조.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>최초 경기의 실패는 이 깃발로 처리하지 않는다.</b> 그때는 결과 화면이 아직 떠 있지도
        /// 않았고 되살릴 것이 없다 — 안내는 Bootstrap 이 띄우는 모달이 맡는다(규칙 M-4 첫 불릿).
        /// 그래서 <b>「다시하기」 구간이 아니면 깃발을 세우지 않는다.</b>
        /// </para>
        /// </summary>
        private void OnSingleMapPreparationFailed()
        {
            if (!_restartMapLoadInProgress) return;

            _restartMapLoadFailed = true;
        }

        /// <summary>
        /// 🔴 <b>맵 재로드가 실패했을 때 결과 화면을 되살린다</b>(공통 UI 규칙 M-4 둘째 불릿 —
        /// *"재경기 맵 준비 실패는 결과 화면의 기존 선택지를 복원한다"*).
        ///
        /// <para>
        /// 하는 일은 둘뿐이다 — ① 결과 패널을 다시 띄운다 ② 상태 줄에 실패를 한 줄로 알린다.
        /// 🔴 <b>카운트다운은 시작하지 않는다</b> — 싱글에는 그 타이머가 없다(규칙 D-4 의 싱글 적용 범위).
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>팝업(모달)을 띄우지 않는 이유</b>는 규칙 M-3 의 2026-09-22 개정 사유와 같다 —
        /// 모달이 결과 화면의 「로비로」 버튼을 덮어 <b>사용자가 스스로 나갈 길을 가린다</b>(규칙 D-3).
        /// 그래서 <b>이미 떠 있는 상태 줄</b>을 쓴다. <b>나중에 여기에 팝업을 넣지 말 것.</b>
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>결과 텍스트(승리/패배)와 버튼은 건드리지 않는다.</b> 이 화면은 조금 전까지 떠 있던
        /// 바로 그 결과 화면이고, 그 값들은 <see cref="OnGameEnd"/> 가 써 둔 그대로 남아 있다.
        /// </para>
        /// </summary>
        private void RestoreResultScreenAfterMapLoadFailure()
        {
            ShowResultWithInputBlock();

            SetStatusLineText(SingleMapPreparationFailedStatusText);
        }

        /// <summary>
        /// "로비로 돌아가기" 버튼 클릭 처리.
        /// 네트워크 활성 여부와 무관하게 로컬에서 독립 처리.
        /// </summary>
        private void OnBackToLobbyClicked()
        {
            ReturnToLobby();
        }

        // ====================================================================
        // 공개 메서드
        // ====================================================================

        /// <summary>
        /// 패널 숨김. 재시작 시 GameBootstrapper에서도 호출.
        /// </summary>
        public void Hide()
        {
            StopCountdown();
            _panel?.Hide();
            ReleaseResultOverlay();
            RefreshResultButtonInteraction();
            // 게임 입력은 이곳에서 열지 않는다. 새 경기 UI 정리 완료가 여는 경계다.
        }

        // ====================================================================
        // 로비 복귀 + 카운트다운
        // ====================================================================

        /// <summary>
        /// 로비로 즉시 복귀. 네트워크 활성 여부와 무관하게 로컬 독립 처리.
        ///
        /// 네트워크 활성 시:
        ///   NetworkGameManager.BackToLobby() 호출 — 내부에서 OnClientConnectedCallback 해제,
        ///   Heartbeat 정지, Lobby 퇴장, Shutdown, 씬 전환을 순서대로 안전하게 처리한다
        ///   (그 밖에 맵 전송 상태 정리와, 상대에게 정상 퇴장을 알리는 일도 그 안에서 한다).
        /// 싱글플레이 시:
        ///   SceneLoader.Load(SceneLoader.Lobby) 호출 (로딩 인디케이터 자동 표시).
        ///
        /// 이전에는 NetworkManager.Singleton.Shutdown()을 직접 호출했으나,
        /// Unity.Netcode 직접 의존을 제거하고자 Application 레이어 NetworkContext로 분기하고,
        /// 실제 Shutdown 책임은 Infrastructure 레이어 NetworkGameManager로 위임.
        /// </summary>
        private void ReturnToLobby()
        {
            UIManager.Instance?.BeginLobbyReturnPerformanceMeasurement();
            // [진단] 🔴 이 줄이 없으면 「카운트다운이 끝까지 돌았는데도 화면이 그대로다」와
            //   「복귀 처리 중간에서 막혔다」를 구분할 수 없다. 바로 위 CountdownCoroutine 의
            //   만료 줄이 찍혔는데 이 줄이 없으면 그 사이(코루틴 만료 → 이 메서드 진입)가 범인이고,
            //   이 줄이 찍혔는데 네트워크 종료 로그가 없으면 이 메서드 안쪽이 범인이다.
            LogRematchDiagInfo("로비 복귀 시작 — 카운트다운 정지 + timeScale 복원 + 씬 전환");

            StopCountdown();
            Time.timeScale = 1f;
            Hide();

            // 🔴 결과 화면 위에 떠 있었을지 모르는 공통 팝업(확인 팝업 · 알림 팝업)을 닫는다.
            //
            //   왜 필요한가:
            //     공통 팝업의 실체는 UIManager 가 들고 있는 ConfirmPopup 하나이고,
            //     UIManager 는 DontDestroyOnLoad 라 <b>씬이 바뀌어도 파괴되지 않는다.</b>
            //     그래서 닫지 않은 채 로비로 넘어가면 결과 화면에서 띄운 팝업이
            //     로비 화면 위에 그대로 남는다(반투명 배경까지 함께).
            //     버튼으로 닫는 경로는 ConfirmPopup.OnConfirmClicked() 가 Hide() 를 먼저 부르므로
            //     이미 닫히지만, <b>카운트다운 만료로 자동 복귀하는 경로에는 닫는 사람이 없었다.</b>
            //
            //   🔴 여기(ReturnToLobby) 한 곳에만 넣는 이유 — 이 메서드는
            //     자동 복귀(CountdownCoroutine 만료)와 버튼 클릭(OnBackToLobbyClicked)이
            //     <b>둘 다 반드시 지나가는 길목</b>이다. 그래서 여기 한 줄이면 두 경로가 모두 덮인다.
            //     CountdownCoroutine 쪽에 같은 호출을 또 넣지 말 것 —
            //     두 곳에 흩어지면 나중에 한쪽만 고쳐져 경로별로 동작이 갈린다.
            //
            //   🔴 아래 ShowLoading(true) 보다 <b>반드시 앞</b>이어야 한다 —
            //     ConfirmPopup.Hide() 안에서 UIManager.HideBlockingOverlay() 가 불리는데,
            //     이 프로젝트의 BlockingOverlay 는 <b>참조 카운터</b>로 중첩을 관리한다.
            //     화면 점유를 정리하는 일(팝업 닫기)은 새 점유를 만드는 일(로딩 표시)보다
            //     먼저 끝나 있어야 두 점유가 섞이지 않는다. 순서를 바꾸지 말 것.
            //
            //   조건 없이 무조건 호출한다. ReturnToLobby 는 「이 화면을 떠난다」는 뜻이고,
            //   떠 있지 않았다면 아무 일도 일어나지 않으므로 검사할 이유가 없다.
            UIManager.Instance?.HideConfirmOrAlert();

            // 로비 복귀는 씬 전환(멀티는 네트워크 종료 포함)이 일어나므로
            // 그 사이 사용자가 멈춘 화면을 보지 않도록 전역 로딩 인디케이터를 띄운다.
            // 로딩을 끄는 책임은 목적지 씬(Lobby)의 LobbyRootView 초기화 완료 시점이 담당한다(UI 규칙 L-3).
            UIManager.Instance?.ShowLoading(true, "로비로 이동 중...");

            // 멀티플레이 활성 + NGM 주입되어 있으면 NGM에 위임 (BackToLobby가 내부에서 씬 전환까지 처리)
            // ⚠️ [2026-11-26 인게임 이탈 판정 — Plan 3절 9단계] 「멀티 경기 씬」 판별을 OR 로 붙였다.
            //   연결이 끊겨 「네트워크 활성」이 꺼진 뒤에도 BackToLobby 의 정리(Lobby 퇴장 · 맵 인계 홀더(MapHandoff) 비우기 ·
            //   맵 전송 상태 비우기 · 끊김 처리기 해제)를 건너뛰지 않게 하기 위함이다(Research 2-5 「끊긴 뒤 로비 정리」).
            //   BackToLobby 는 연결이 이미 내려가 있어도 안전하다 — 퇴장 통보와 Shutdown 은 IsListening 을 보고 건너뛴다.
            if ((NetworkContext.IsNetworkActive || NetworkLinkState.IsMultiplayerMatch) && _networkGameManager != null)
            {
                _networkGameManager.BackToLobby("Lobby");
                return;
            }

            // 싱글플레이 또는 NGM 미연결: 씬 전환만 수행.
            // 위에서 이미 ShowLoading(true)를 호출했지만, SceneLoader.Load 가 다시 호출해도
            // 같은 메시지로 갱신될 뿐이므로 부작용은 없다.
            SceneLoader.Load(SceneLoader.Lobby, "로비로 이동 중...");
        }

        /// <summary>
        /// 진행 중인 카운트다운 코루틴 정지 및 텍스트 초기화.
        ///
        /// <para>
        /// [초급자용 설명] <paramref name="caller"/> 는 <b>진단 로그 전용</b>이며 동작에 쓰이지 않는다.
        /// <c>[CallerMemberName]</c> 이 붙은 선택적 인자는 <b>컴파일러가 호출한 메서드의 이름을
        /// 자동으로 채워 준다.</b> 그래서 이 메서드를 부르는 <b>일곱 자리를 한 곳도 고치지 않고</b>
        /// 「누가 카운트다운을 멈췄는가」를 알 수 있다
        /// (호출부를 손대면 그 자체가 동작 변경 위험이 되므로 이 방식을 골랐다).
        /// </para>
        /// </summary>
        /// <param name="caller">
        /// 부른 메서드의 이름. <b>직접 넘기지 말 것</b> — 비워 두면 컴파일러가 채운다.
        /// </param>
        private void StopCountdown([System.Runtime.CompilerServices.CallerMemberName] string caller = null)
        {
            // [진단] 🔴 이 줄이 없으면 「카운트다운이 멈춰 있다」를 관측했을 때
            //   **누가 멈췄는지**를 알 수 없다. 이 메서드를 부르는 자리가 일곱 곳이라,
            //   범인을 특정하지 못하면 진단이 그 자리에서 끝난다.
            //   🔴 **돌고 있던 코루틴을 실제로 끊었을 때만** 남긴다 — 이 메서드는 방어 목적으로도
            //   불리므로(핸들이 null 인 호출) 무조건 남기면 아무 일도 하지 않은 호출까지 찍혀
            //   로그가 잡음이 된다. 판별은 헬퍼 안에서 하므로 릴리스에는 조건식조차 남지 않는다.
            LogCountdownStopIfRunning(caller);

            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            // 🔴 [2026-09-29] 상태 줄을 비우는 일도 **공통 쓰기 통로**를 거친다.
            //    종전에는 이 자리에서 위젯에 직접 대입했다 — 그러면 널 검사가 두 벌이 되고,
            //    나중에 통로 쪽만 고쳐졌을 때 이 자리만 옛 동작으로 남는다.
            //
            //    ⚠️ **동작은 한 칸도 달라지지 않는다.** 통로 안에서 하는 일이
            //       「널이면 아무것도 안 함 + 받은 문장을 그대로 대입」 둘뿐이고,
            //       불리는 시점도 이 자리 그대로다(같은 호출 스택, 같은 순서).
            //    🔴 이 「비우기」에 기대는 자리가 셋 있다(이탈 30초 재시작 · 전체 길이 재시작 ·
            //       「재경기 준비 중」 진입 — 전부 멀티 전용). 셋 다 **비운 직후 곧바로 다시 채우는**
            //       것을 전제로 하는데, 위와 같이 시점·순서가 그대로이므로 그 전제가 유지된다.
            SetStatusLineText(string.Empty);
        }

        /// <summary>
        /// 🔴 <b>상태 줄(<see cref="_countdownText"/>)에 글씨를 쓰는 자리 — 여기 하나로 모았다.</b>
        ///
        /// <para>
        /// <b>[초급자용 설명] 왜 필드에 직접 대입하지 않고 메서드를 거치는가</b><br/>
        /// 이 자리에 글씨를 쓰는 주체가 <b>둘</b>이 됐다 — ① 멀티의 자동 복귀 카운트다운(매 초 갱신)과
        /// ② 싱글의 실패/평시 표시(한 번만 쓴다). 두 주체가 각자 필드에 직접 대입하면
        /// <b>null 검사 같은 공통 처리가 두 벌</b>이 되고, 나중에 한쪽만 고쳐져 동작이 갈린다.
        /// 그래서 <b>쓰는 통로를 하나로</b> 두고 둘이 그것을 함께 쓴다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>이 메서드는 「무엇을 쓸지」 정하지 않는다.</b> 문구를 고르는 일은 부르는 쪽의 몫이며
        /// (멀티는 <see cref="CountdownCoroutine"/> 안의 3분기, 싱글은 상수 하나),
        /// 여기에 분기를 넣으면 <b>문구 판정이 두 곳으로 흩어진다.</b>
        /// </para>
        ///
        /// <para>
        /// ⚠️ 씬 배선이 빠져 있을 수 있으므로 null 검사는 <b>이 안에서</b> 한다. 부르는 쪽은
        /// 그것을 신경 쓰지 않아도 된다.
        /// </para>
        ///
        /// <para>
        /// ✅ <b>[2026-09-29] 이제 상태 줄에 글씨를 쓰는 자리가 정말로 여기 하나다.</b> 위 설명이
        /// 「주체가 둘」이라고 적은 것은 이 통로를 처음 만든 시점의 이야기이고, 그때는 <b>멀티 경로 두
        /// 자리</b>(카운트다운을 멈출 때의 비우기 · 「재경기 준비 중」 쓰기)가 위젯에 직접 대입하고 있었다.
        /// 그 둘까지 이 통로로 들여왔다 — 지금 이 통로를 쓰는 자리는 <b>다섯</b>이고
        /// 위젯에 직접 쓰는 곳은 <b>이 메서드 본문 한 줄뿐</b>이다.
        /// ⚠️ <b>쓰는 값과 쓰는 시점은 어느 자리에서도 바뀌지 않았다</b>(문구를 고르는 일은 여전히
        /// 부르는 쪽의 몫이다).
        /// </para>
        /// </summary>
        /// <param name="text">상태 줄에 표시할 문장. 빈 문자열이면 상태 줄이 비워진다.</param>
        private void SetStatusLineText(string text)
        {
            if (_countdownText == null) return;

            _countdownText.text = text;
        }

        /// <summary>
        /// 자동 로비 복귀 카운트다운. WaitForSecondsRealtime 사용 (timeScale=0 대응).
        ///
        /// 문구는 <b>이 메서드 안의 한 자리</b>에서만 갈린다 — 지금은 <b>이탈 · 실패 · 평시의 3분기</b>이고
        /// 그중 실패 분기가 사유에 따라 다시 둘로 나뉜다(자세한 우선순위와 근거는 그 분기 위 주석).
        /// ⚠️ 종전 설명은 이것을 「상대 이탈 여부에 따른 분기 하나」로 적고 있었는데, 그것은
        /// 실패 문구가 들어오기 전의 모양이다 — <b>갈리는 자리가 한 곳</b>이라는 성질만 그대로다.
        /// 이탈 사실과 남은 시간은 사용자에게 한 덩어리의 정보라, 별도 팝업을 새로 띄우지 않고
        /// <b>이미 떠 있는 타이머 텍스트 자리</b>를 그대로 쓴다(공통 UI 규칙 D-1).
        /// </summary>
        /// <param name="totalSeconds">
        /// 카운트다운 전체 길이(초). 평시에는 <c>_autoReturnSeconds</c>(규칙 D-4 의 60초),
        /// 상대 이탈 판정 시에는 <c>OpponentLeftCountdownSeconds</c>(30초)가 들어온다.
        /// </param>
        private IEnumerator CountdownCoroutine(float totalSeconds)
        {
            // [진단] 🔴 이 줄이 없으면 「StartCoroutine 을 불렀다」와 「코루틴 본문이 실제로 돌기
            //   시작했다」를 구분할 수 없다. StartCoroutine 은 오브젝트가 비활성이면 코루틴을
            //   시작하지 않으므로, 부른 쪽의 로그만으로는 본문이 돌았는지 알 수 없다.
            //
            //   ⚠️ [초급자용 설명] 이 줄은 **부른 쪽의 로그보다 먼저** 찍힌다.
            //     StartCoroutine 은 코루틴 본문을 **첫 yield 까지 그 자리에서 실행한 뒤** 핸들을
            //     돌려주기 때문이다. 즉 「재시작」 로그 바로 **위**에 이 줄이 있는 것이 정상이다.
            //     (순서가 뒤바뀐 것처럼 보여도 어긋난 것이 아니다.)
            LogRematchDiagInfo("자동 복귀 카운트다운 코루틴 본문 시작",
                               $"TotalSeconds={Mathf.RoundToInt(totalSeconds)}");

            float remaining = totalSeconds;
            while (remaining > 0f)
            {
                if (_countdownText != null)
                {
                    int seconds = Mathf.CeilToInt(remaining);

                    // 🔴 문구는 여기 **한 자리의 3분기**로만 갈린다. 우선순위는 「이탈 > 실패 > 평시」다.
                    //
                    //   [초급자용 설명] 왜 이탈이 실패를 덮는가
                    //     두 사실은 동시에 성립할 수 있다. 재경기 맵 준비 한도가 먼저 지나
                    //     「재경기를 시작할 수 없습니다」가 떠 있는 동안, 상대 이탈 판정(30초)이
                    //     그 뒤에 내려오는 순서가 실제로 존재한다.
                    //     그때 화면에 남아야 하는 것은 **더 나중에 밝혀진, 더 근본적인 사실**이다 —
                    //     「재경기가 안 됐다」의 **이유가** 「상대가 떠났다」이기 때문이다.
                    //     결과보다 원인을 보여 주는 쪽이 사용자에게 쓸모 있으므로 이탈이 이긴다.
                    //     (반대로 두면 상대가 떠난 것을 알려 줄 기회가 영영 사라진다.)
                    //
                    //   🔴 문구 상수는 각각 코드에 한 곳에만 있다
                    //      (NormalCountdownFormat / OpponentLeftCountdownFormat /
                    //       RematchFailedCountdownFormat / RematchFailedByOpponentLeftCountdownFormat).
                    //      같은 문구를 두 곳에 적으면 한쪽만 고쳐졌을 때 화면에 두 표현이 섞여 나온다.
                    //      🔴 [2026-09-27] 종전에는 **평시 문구만 이 자리에 보간 문자열로 박혀
                    //         있었다.** 이번에 NormalCountdownFormat 으로 빼서 넷을 한자리에 모았다 —
                    //         이유는 그 상수의 주석과 그 절 머리말에 적어 두었다.
                    //         ⚠️ [2026-09-27] 개행 규약(사용자 확정)은 **평시 문구만 예외**다 —
                    //            사건을 함께 알리는 세 문구는 남은 초 앞에서 줄을 나누지만,
                    //            **평시 문구는 앞에 올 문장이 없어 한 줄**이다(근거는 그 절 머리말).
                    //
                    //   🔴 [2026-09-24] 「실패」 안에서 문구가 **둘로** 갈린다 — 규칙 18.
                    //      기준은 **실패 사유가 연결 끊김인가 아닌가 하나뿐**이다.
                    //      「맵 준비가 실패했다」와 「상대가 나갔다」는 사용자가 **할 수 있는 일이 다르다** —
                    //      앞쪽은 다시 시도할 여지가 있고 뒤쪽은 없다. 그래서 문구만 가른다.
                    //      ⚠️ 우선순위(이탈 > 실패 > 평시)는 **바뀌지 않았다.** 갈라진 것은
                    //         「실패」 분기 **안쪽**뿐이다.
                    //      ⚠️ 사유를 **모르면** 기본 문구를 쓴다 — _rematchFailureCause 주석 참조.
                    // 🔴 [2026-09-28] **바뀐 것은 이 대입이 setter 호출이 된 것 하나뿐이다.**
                    //    아래 세 분기의 조건식 · 우선순위 · 문구 상수는 한 글자도 바뀌지 않았다.
                    //    상태 줄에 글씨를 쓰는 자리를 하나로 모으는 변경이며(싱글도 같은 통로를
                    //    쓴다), 그 근거는 SetStatusLineText 의 주석에 있다.
                    // 🔴 [2026-11-26 인게임 이탈 판정] 맨 앞에 「끊긴 쪽」 분기를 더했다 — 우선순위 「끊김 > 이탈 > 실패 > 평시」.
                    //    끊긴 쪽 결과 화면에서는 재경기·상대 이탈이 애초에 일어날 수 없지만(연결이 이미 내려갔다),
                    //    사건의 원인이 「내 연결」이므로 가장 앞에 둔다. 나머지 세 분기는 한 글자도 바뀌지 않았다.
                    SetStatusLineText(
                          _invalidMatch ? string.Format(InvalidMatchCountdownFormat, seconds)
                        : _selfDisconnected ? string.Format(SelfDisconnectedCountdownFormat, seconds)
                        : _opponentLeft  ? string.Format(OpponentLeftCountdownFormat, seconds)
                        : _rematchFailed ? string.Format(SelectRematchFailedFormat(), seconds)
                        :                  string.Format(NormalCountdownFormat, seconds));
                }
                yield return new WaitForSecondsRealtime(1f);
                remaining -= 1f;
            }

            // [진단] 🔴 이 줄이 없으면 「코루틴이 중간에 끊겼다」와 「끝까지 돌고 만료됐다」를
            //   구분할 수 없다. 위 「본문 시작」 줄은 있는데 이 줄이 없다면 **기다리는 도중에
            //   누군가 코루틴을 끊은 것**이고, 그 범인은 StopCountdown 의 진단 줄이 말해 준다.
            //   TotalSeconds= 를 다시 싣는 이유: 카운트다운은 길이가 다르게 여러 번 다시 시작될 수
            //   있어(평시 60초 · 이탈 30초), 같은 값끼리 짝지어야 어느 회차가 만료된 것인지 가려진다.
            LogRematchDiagInfo("자동 복귀 카운트다운 만료 — 로비로 복귀한다",
                               $"TotalSeconds={Mathf.RoundToInt(totalSeconds)}");

            ReturnToLobby();
        }

        /// <summary>
        /// 실패 상태의 상태 줄 문구 <b>형식 문자열</b>을 고른다(규칙 18).
        ///
        /// <para>
        /// 🔴 <b>이 메서드는 「문구를 고르는」 일만 한다 — 화면에 쓰지 않는다.</b>
        /// 실제로 쓰는 자리는 <see cref="CountdownCoroutine"/> 안의 그 한 줄뿐이며,
        /// <b>문구 분기가 한 자리에 모여 있다는 성질을 깨지 않으려고</b> 형식 문자열만 돌려준다.
        /// (본문에 <c>if</c> 를 늘어놓는 대신 삼항 연산자 한 줄로 유지하기 위한 분리다.)
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>가르는 기준은 하나뿐</b> — 사유가 연결 끊김인가.
        /// 그 밖이면(사유를 <b>모르는 경우도 포함해</b>) 기존 실패 문구를 그대로 쓴다.
        /// </para>
        /// </summary>
        /// <returns>남은 초를 <c>{0}</c> 에 채워 쓸 형식 문자열</returns>
        private string SelectRematchFailedFormat()
        {
            // 🔴 [2026-09-27] 판별식을 여기서 직접 쓰지 않고
            //    IsRematchFailedByOpponentDisconnected 를 읽는다 — 같은 기준을 보는 자리가
            //    RestoreRematchButton() 까지 둘이 되었기 때문이다. 기준을 두 곳에 적으면
            //    한쪽만 고쳐졌을 때 문구와 버튼이 서로 다른 판단을 하게 된다.
            //    ⚠️ 이 메서드가 하는 일(형식 문자열 하나를 돌려준다)은 바뀌지 않았다.
            return IsRematchFailedByOpponentDisconnected
                ? RematchFailedByOpponentLeftCountdownFormat
                : RematchFailedCountdownFormat;
        }

        // ====================================================================
        // 상대 이탈 반영 (공통 UI 규칙 D-1 · D-2 · D-3 · D-4 · D-6)
        // ====================================================================

        /// <summary>
        /// 결과 화면이 떠 있는 동안 상대가 사라졌다는 통보를 받았을 때의 화면 처리.
        ///
        /// 하는 일은 아래와 같다(번호는 코드의 실행 순서가 아니다).
        ///   0. <b>맵 준비 한도 시계 정지</b> — 상대가 없는 것이 확정됐으니 「재경기 준비 중」을 지키던
        ///      시계를 끈다(본문의 해당 줄 주석 참조).
        ///   1. <b>재경기 버튼 비활성화</b>(규칙 D-2) — 상대가 없으니 요청해도 받을 사람이 없다.
        ///      누를 수 있게 두면 응답이 영영 오지 않는 요청으로 사용자를 또 기다리게 만든다.
        ///   2. <b>카운트다운을 30초로 다시 시작</b>(규칙 D-4).
        ///   3. <b>타이머 문구 교체</b>(규칙 D-1) — 문구 자체는 아래 플래그를 보고
        ///      <c>CountdownCoroutine</c> 이 매 초 갱신하므로 여기서 직접 쓰지 않는다.
        ///   4. <b>응답 전이던 재경기 요청 팝업 정리 + 알림 팝업</b>(규칙 D-6) —
        ///      <see cref="HandleUnansweredRematchRequestOnOpponentLeft"/> 가 담당한다.
        ///      🔴 <b>이 클래스가 그 이탈 채널에 두는 구독은 단계 7 에서 만든 한 건뿐</b>이며,
        ///      규칙 D-6 을 위해 구독을 새로 늘리지 않고 <b>이 핸들러에 이어 붙였다.</b>
        ///      화면 쪽에 구독이 둘이면 처리 순서를 아무도 보장할 수 없어, 팝업을 닫는 쪽과
        ///      알림을 띄우는 쪽이 뒤바뀔 수 있다.
        ///      ⚠️ <b>채널 전체로 보면 구독자가 하나는 아니다</b> — Infrastructure 의 이탈 통보
        ///      컨트롤러도 같은 채널을 들어 자기 감시 시계를 멈춘다. 그쪽은 화면을 건드리지 않아
        ///      위 순서 문제와 무관하다.
        ///
        /// 🔴 <b>로비 복귀 버튼은 여기서 끄지 않는다</b>(규칙 D-3). 이탈 판정 뒤에도 켜 둔다 —
        ///    두 버튼이 동시에 꺼지면 사용자가 스스로 화면을 빠져나갈 방법이 없어진다.
        ///    이탈로 꺼지는 것은 재경기 버튼뿐이다.
        /// </summary>
        private void OnOpponentLeft()
        {
            // 같은 사건이 두 번 도달하는 것을 막는 방어선이다. 상대의 정상 퇴장 통보가 먼저 오고
            // 그 직후 내 쪽 무반응 감시가 같은 침묵을 이탈로 한 번 더 판정하는 경우를 막으려고,
            // Infrastructure 컨트롤러는 이탈 알림을 받으면 자체 감시를 멈추게 해 두었다(그 감시와
            // 멈춤 구독은 같은 커밋 9c6e9884 에서 함께 생겼다 — 멈춤 없이 감시만 있던 시기는 이력에 없다).
            // 그래도 같은 신호가 또 오면 카운트다운이 30초부터 다시 시작되어 화면이 영영 안 닫힐 수
            // 있으니, 이 화면에서도 한 번 더 막는다.
            if (_opponentLeft)
            {
                // [진단] 중복 통보가 막혔다는 사실을 남긴다. 이 줄이 여러 번 찍히면
                //   이탈 통보가 몇 번 도착했는지(중복 발행 여부)를 로그만으로 셀 수 있다.
                LogRematchDiagWarn("상대 이탈 반영이 막혔다 — 이미 이탈로 판정된 상태다",
                                   "Guard=AlreadyLeft");
                return;
            }
            _opponentLeft = true;

            // [진단] 이탈 반영이 **실제로 시작된** 순간. 이 줄 뒤에 오는 줄들(한도 정지 ·
            //   버튼 복원 · 30초 재시작)이 모두 이 사건의 결과임을 시각으로 묶어 읽을 수 있다.
            LogRematchDiagInfo("상대 이탈 반영 시작 — 재경기 버튼 비활성 + 카운트다운 30초 재시작");

            // 🔴 [맵 준비 한도 정지 자리 — 상대 이탈 판정] 「재경기 준비 중」 시계를 멈춘다.
            //   상대가 없는 것이 확정됐으니 맵이 준비되기를 기다릴 이유가 사라졌다.
            //   멈추지 않으면 바로 아래에서 시작하는 30초 카운트다운과 나란히 돌다가,
            //   그 한도가 만료되면 그 시계가 카운트다운을 전체 길이로 갈아엎으려 든다
            //   (그쪽 RestartCountdownFromFullLength 에도 _opponentLeft 가드가 있지만,
            //    **켜 둔 시계는 반드시 끈다**는 원칙을 지키기 위해 여기서도 명시적으로 끊는다).
            StopRematchPreparingLimit();

            // 규칙 D-2 — 재경기 버튼 비활성화 + 버튼 문구를 「다시하기」로 되돌린다.
            //
            //   [초급자용 설명] 왜 문구를 되돌리는가
            //     재경기를 요청한 직후라면 버튼 문구가 「요청 중...」으로 바뀌어 있다.
            //     그대로 두면 상대가 이미 떠났는데도 화면에는 **아직 요청이 진행 중인 것처럼**
            //     보이는 문구가 굳어 버린다. 그래서 문구는 원래대로 돌리고,
            //     **버튼 자체는 끈 채로 둔다**(받을 사람이 없으므로 — 규칙 D-2).
            //
            //   🔴 RestoreRematchButton() 은 위에서 _opponentLeft 를 true 로 만든 뒤에 부른다.
            //      그 메서드가 그 깃발을 보고 interactable 을 false 로 두기 때문이다.
            //      순서를 바꾸면 버튼이 다시 켜져 규칙 D-2 를 어긴다.
            RestoreRematchButton();

            // 규칙 D-4 — 카운트다운 30초 재시작. 이때부터 문구가 이탈 문구로 바뀐다(규칙 D-1).
            RestartCountdownForOpponentLeft();

            // 규칙 D-6 — 재경기 요청에 응답하기 전에 요청자가 이탈한 경우의 추가 처리.
            //   🔴 여기서 별도의 타이머를 만들지 않는다. 규칙 D-6 3항은 이 시점의 카운트다운이
            //      「규칙 D-4 의 이탈 재시작과 같은 시점·같은 값(30초)」이라고 정하고 있으며,
            //      그 재시작은 바로 위 한 줄이 이미 끝냈다. 알림 팝업에 자기 전용 타이머를 붙이면
            //      같은 30초를 세는 시계가 두 개가 되어 한쪽을 고칠 때 다른 쪽이 조용히 어긋난다.
            HandleUnansweredRematchRequestOnOpponentLeft();
        }

        /// <summary>
        /// 상대 이탈 판정 시 자동 로비 복귀 카운트다운을 <b>30초로</b> 다시 시작한다(규칙 D-4).
        ///
        /// ⚠️ <b>이탈 전용 진입점이다.</b> 규칙 M-3(재경기 맵 준비 실패)의 카운트다운 재시작은
        ///    <b>전체 길이</b>로 다시 시작하는 별개의 규정이므로 이 메서드를 쓰지 않는다
        ///    (🔴 [2026-10-05 정정] 종전 주석은 *「그쪽은 아직 미구현」* 이라고 적었으나
        ///     <b>구현돼 있다</b> — <see cref="RestartCountdownFromFullLength"/> 가 그 진입점이다.
        ///     ⚠️ 그래도 <b>이 메서드를 재사용하지 말 것</b> — 길이가 달라
        ///     한쪽을 고치면 다른 쪽이 조용히 망가진다. 진입점을 둘로 나눠 둔 이유가 그것이다.)
        /// </summary>
        private void RestartCountdownForOpponentLeft()
        {
            // 돌고 있던 카운트다운(평시 60초)을 멈추고 30초로 새로 시작한다.
            // StopCountdown() 이 텍스트를 비우지만, 아래 코루틴이 첫 yield 전에 다시 채우므로
            // 사용자에게는 빈 텍스트가 보이지 않는다.
            StopCountdown();
            _countdownCoroutine = StartCoroutine(CountdownCoroutine(OpponentLeftCountdownSeconds));
        }

        // ====================================================================
        // 「재경기 준비 중」 상태 (2026-09-22)
        // 배경·판단 기준은 이 파일 위쪽 RematchPreparingStatusText 절의 주석 참조.
        // ====================================================================

        /// <summary>
        /// 「재경기 수락 접수」를 알리는 <b>두 신호 중 어느 것으로 들어왔는가.</b>
        /// 🔴 <b>진단 로그에만 쓴다</b> — 동작을 가르는 데 쓰지 않는다(가르면 역할에 따라
        /// 화면이 달라진다. 이 파일 위쪽 「재경기 준비 중」 절의 두 경로 설명 참조).
        /// </summary>
        private enum RematchAcceptSignal
        {
            /// <summary>내가 요청 팝업의 「수락」을 누른 로컬 입력(<c>OnLocalRematchAccepted</c>).</summary>
            LocalAccept,

            /// <summary>서버의 수락 접수 통보(<c>OnNetworkRematchAccepted</c>).</summary>
            ServerNotice
        }

        /// <summary>
        /// 🔴 <b>「재경기 수락 접수」 두 신호의 공통 입구.</b> 한 회차에 <b>딱 한 번만</b>
        /// <see cref="EnterRematchPreparingState"/> 로 넘기고, 뒤따라온 신호는 <b>삼킨다.</b>
        ///
        /// <para>
        /// [초급자용 설명] 왜 「먼저 온 것 하나」인가 — <b>어느 쪽이 먼저 오는지는 역할에 따라
        /// 다르다.</b> 그래서 「로컬이 먼저 온다」를 전제한 처리를 하면 한쪽 역할에서만 맞는
        /// 코드가 된다(플레이어는 자기가 Host 인지 Client 인지 알 수 없다는 최상위 원칙 위반).
        /// <list type="bullet">
        ///   <item><b>수락자가 Host</b> — 수락 <c>ServerRpc</c> 가 자기 자신에게 곧바로 실행되고
        ///         그 안의 접수 통보 <c>ClientRpc</c> 도 같은 호출 흐름에서 로컬 실행되므로,
        ///         <b>통보가 자기 버튼 입력보다 먼저</b> 이 메서드에 도달한다.</item>
        ///   <item><b>수락자가 Client</b> — <c>ServerRpc</c> 가 네트워크로 나가므로
        ///         <b>자기 버튼 입력이 먼저</b>고 통보는 한참 뒤다.</item>
        /// </list>
        /// 🔴 그러므로 이 메서드는 <b>순서를 보지 않는다.</b> 먼저 온 것이 무엇이든 그것 하나로
        /// 상태에 들어가고, 나머지 하나는 삼킨다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>요청한 쪽과 상호 동의는 통보 하나만 받으므로 절대 삼켜져서는 안 된다.</b>
        /// 그 두 경우에는 <b>내가 「다시하기」를 누른 그 순간 표시가 내려가 있으므로</b>
        /// (<see cref="SetupRematchButton"/> 의 onClick) 이 회차의 첫 신호인 통보가 그대로 통과한다.
        /// </para>
        ///
        /// ⚠️ <b>기존 가드 두 개는 그대로다</b> — <see cref="EnterRematchPreparingState"/> 안의
        ///    <see cref="_rematchPreparing"/> · <see cref="_opponentLeft"/> 가드는 하나도 건드리지
        ///    않았다. 이 메서드는 <b>그 앞에 판별 하나를 더한 것</b>이다.
        /// </summary>
        /// <param name="signal">어느 신호로 들어왔는가. 🔴 <b>진단 로그에만</b> 쓴다.</param>
        private void HandleRematchAcceptSignal(RematchAcceptSignal signal)
        {
            if (_rematchAcceptSignalHandled)
            {
                // [진단] 🔴 **삼켰다는 사실이 로그에 남아야** 다음에 또 이 자리를 의심할 수 있다.
                //   Signal= 이 「삼켜진 쪽이 로컬 입력인지 서버 통보인지」를 말해 주므로,
                //   두 신호의 도착 순서(= 이 화면이 Host 쪽인지 Client 쪽인지)까지 함께 읽힌다.
                LogRematchDiagWarn("재경기 수락 접수 신호를 삼켰다 — 이 회차의 수락은 이미 처리됐다",
                                   $"Guard=AcceptAlreadyHandled, Signal={signal}");
                return;
            }

            _rematchAcceptSignalHandled = true;

            // [진단] 이 회차를 대표하는 신호가 무엇이었는지 남긴다(위 삼킨 줄과 짝을 이룬다).
            LogRematchDiagInfo("재경기 수락 접수 신호를 처리한다 — 이 회차의 첫 신호다",
                               $"Signal={signal}");

            EnterRematchPreparingState();
        }

        /// <summary>
        /// 상대가 <b>새 재경기 요청</b>을 보내 왔다 — 이 화면에서는 <b>회차 경계</b>로만 쓴다.
        ///
        /// <para>
        /// 🔴 <b>하는 일은 「지난 회차의 표시를 내리는 것」뿐이다</b> — 표시 셋을 내린다
        /// (<see cref="_rematchAcceptSignalHandled"/> · <see cref="_rematchFailed"/> ·
        /// <see cref="_rematchFailureCause"/>). <b>버튼도 타이머도 팝업도 건드리지 않는다.</b>
        /// 요청 팝업을 띄우는 것은 <c>RematchRequestPopup</c> 의 몫이며 여기서 손대지 않는다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>[2026-09-28] 다만 화면이 「아무것도」 안 바뀌는 것은 아니다 — 상태 줄이 바뀐다.</b>
        /// 실패 깃발을 내리면 자동 복귀 카운트다운이 다음 초부터
        /// <see cref="NormalCountdownFormat"/> 을 쓰므로, 실패 문구
        /// (<see cref="RematchFailedCountdownFormat"/> 또는
        /// <see cref="RematchFailedByOpponentLeftCountdownFormat"/>)가 떠 있던 화면이 평시로 돌아간다.
        /// 🔴 <b>그것이 의도다</b> — 상대가 재경기 요청을 보내 왔다는 것은
        /// <b>상대가 살아 있다는 뜻</b>이므로, 그 두 문구는 그 순간부터 <b>거짓</b>이다.
        /// 거짓이 된 문구를 화면에 남겨 두지 않는다.
        /// ⚠️ 문구 자체를 여기 베껴 적지 않는다 — 사본이 생기면 「문구가 상수에만 있는가」를
        ///    확인하는 grep 이 무용해진다. 가리킬 때는 <b>상수 이름</b>을 쓴다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>「다시하기」 버튼은 여기서 되살리지 않는다.</b> 버튼 상태를 바꾸는 것은
        /// <see cref="RestoreRematchButton"/> 뿐이고 이 메서드는 그것을 부르지 않는다 —
        /// 상대의 요청을 받은 쪽에게 필요한 것은 <b>요청 팝업의 「수락」</b>이며,
        /// 같은 화면에서 자기 「다시하기」를 다시 켜 줄 이유가 없다(공통 UI 규칙 D-2 무변경).
        /// </para>
        ///
        /// <para>
        /// [초급자용 설명] 이 자리가 왜 필요한가 — 재경기가 한 번 실패하면 결과 화면은 그대로 남고
        /// <b>상대가 다시 요청할 수 있다.</b> 그때 이쪽은 요청 버튼을 누르지 않고 <b>수락</b>만
        /// 하므로, 요청 버튼에서 표시를 내리는 자리를 지나지 않는다. 이 자리가 없으면 지난 회차의
        /// 표시가 남아 <b>새 회차의 수락이 삼켜지고</b> 상태 줄이 영영 바뀌지 않는다.
        /// </para>
        ///
        /// ⚠️ 이 채널의 구독자는 둘이다(이 화면 + <c>RematchRequestPopup</c>). UniRx 는 앞 구독자가
        ///    예외를 던지면 뒤 구독자를 부르지 않지만, <b>앞 구독자가 죽어 요청 팝업이 뜨지 못한
        ///    경우에는 수락 자체가 불가능</b>하므로 표시가 남아도 삼킬 신호가 생기지 않는다.
        /// </summary>
        private void OnOpponentRematchRequested()
        {
            // 🔴 [수락 접수 표시 내리는 자리 ③/③] **상대가 요청했다 = 새 회차가 시작된다.**
            _rematchAcceptSignalHandled = false;

            // 🔴 [실패 깃발 내리는 자리 — 2026-09-28 신설] **같은 근거, 같은 회차 경계다.**
            //
            //   [초급자용 설명] 왜 여기서도 내려야 하는가 (두 가지 이유가 겹친다)
            //
            //   (1) **화면이 거짓말을 하지 않게 하려고.** 상대가 재경기 요청을 보냈다는 것은
            //       상대가 살아 있다는 뜻이다. 그러면 상태 줄의 실패 문구
            //       (RematchFailedCountdownFormat)는 그 순간부터 거짓이고, 사유가 연결 끊김이어서
            //       RematchFailedByOpponentLeftCountdownFormat 이 떠 있었다면 더욱 거짓이다.
            //       깃발을 내리면 다음 초에 카운트다운 코루틴이 NormalCountdownFormat 을 다시 쓴다.
            //       ⚠️ 문구를 베껴 적지 않고 **상수 이름**으로 가리킨다(grep 오염 방지).
            //
            //   (2) 🔴 **이 깃발의 뜻을 「이번 회차는 이미 실패로 끝났다」로 지키려고.**
            //       깃발을 내리는 자리가 여태 둘(새 판 · **내가** 요청)뿐이라
            //       **상대가 요청한 회차**에서는 지난 회차의 깃발이 그대로 남았다.
            //       수락하는 쪽은 자기 요청 버튼을 누르지 않으므로 그 자리를 지나지 않기 때문이다.
            //       🔴 EnterRematchPreparingState() 의 실패 가드가 그 뜻에 의존하므로,
            //       이 자리가 비어 있으면 **「실패 → 상대가 재요청 → 내가 수락」이라는 정상
            //       경로가 그 가드에 막힌다.** 회차 경계 셋을 대칭으로 맞추는 것이 이 줄의 일이다.
            _rematchFailed = false;
            // 깃발과 **같은 자리에서** 사유도 되돌린다(다른 두 자리와 같은 모양이다).
            _rematchFailureCause = RematchMapFailureCause.Unknown;

            // [진단] 회차 경계를 로그에 남긴다 — 이 줄 뒤의 「수락 접수 신호 처리」가
            //   **새 회차의 것**임을 이 줄로 확인할 수 있다. 한 회차에 한 줄이다.
            LogRematchDiagInfo("상대의 재경기 요청 도착 — 새 회차이므로 수락 접수 처리 표시를 내린다");
        }

        /// <summary>
        /// 「재경기 준비 중」 상태로 들어간다 — <b>자동 로비 복귀 타이머를 멈추고</b>
        /// 상태 줄을 <see cref="RematchPreparingStatusText"/> 로 바꾼 뒤 맵 준비 한도를 건다.
        ///
        /// <para>
        /// <b>부르는 곳은 공통 입구 <see cref="HandleRematchAcceptSignal"/> 하나뿐이고</b>, 그 입구로
        /// <b>두 쪽이 서로 다른 신호를 들고 들어온다</b>(이것이 이번 수정의 핵심이다).
        /// <list type="bullet">
        ///   <item><b>수락한 쪽</b> — <c>OnLocalRematchAccepted</c>(자기 버튼 입력). 서버 응답을 기다리지 않는다.</item>
        ///   <item><b>요청한 쪽</b> — <c>OnNetworkRematchAccepted</c>(서버의 수락 접수 통보).</item>
        /// </list>
        /// ⚠️ 종전 설명은 <b>이 메서드를</b> 부르는 곳이 둘이라고 적고 있었는데, 두 구독을 공통 입구로
        /// 모은 뒤에는 사실이 아니다 — 둘인 것은 <b>신호</b>이고 <b>호출 자리는 하나</b>다.
        /// 자세한 이유는 <c>Initialize()</c> 의 두 구독 위 주석에 적어 두었다.
        /// </para>
        ///
        /// 🔴 <b>「로비로」 버튼은 여기서 끄지 않는다</b>(규칙 D-3). 맵이 만들어지기를 기다리는 동안에도
        ///    사용자는 언제든 스스로 나갈 수 있어야 한다. 같은 이유로 입력을 막는
        ///    로딩 화면도 띄우지 않는다.
        /// </summary>
        private void EnterRematchPreparingState()
        {
            // 멱등 — 같은 상태에 두 번 들어가지 않는다.
            //   막지 않으면 맵 준비 한도가 두 번째 신호에서 처음부터 다시 시작된다.
            //
            //   ✅ **[2026-09-27 갱신]** 종전 주석은 *「수락한 쪽은 버튼 입력으로 한 번, 서버
            //      통보로 또 한 번 이 메서드에 도달한다」* 였다. **이제는 도달하지 않는다** —
            //      두 신호는 공통 입구 HandleRematchAcceptSignal 이 받아 **먼저 온 하나만**
            //      여기로 넘긴다. 🔴 **그래도 이 가드를 지운 것이 아니다.** 이 가드는
            //      「같은 상태에 두 번 들어가지 않는다」는 **이 메서드 자신의 불변식**이고,
            //      앞의 판별은 「한 회차의 수락 접수를 한 번만 처리한다」는 **다른 불변식**이다.
            //      둘을 하나로 합치면 앞의 판별이 하는 일(실패 처리가 내리지 못하는 값으로
            //      경쟁을 이기는 것)을 이 가드가 대신할 수 없다.
            if (_rematchPreparing)
            {
                // [진단] 🔴 종전에는 **조용히** 반환해서 「막혔다」는 사실 자체가 보이지 않았다.
                //   그래서 통보가 도착했는데도 화면이 안 바뀌면 ① 핸들러가 불렸는지
                //   ② 가드에 막혔는지 ③ 어느 가드인지를 아무것도 확인할 수 없었다.
                //   이 줄이 그 셋을 한 번에 답한다.
                LogRematchDiagWarn("재경기 준비 상태 진입이 막혔다 — 이미 준비 중이다",
                                   "Guard=AlreadyPreparing");
                return;
            }

            // 상대가 이미 떠난 것으로 판정된 뒤라면 이 상태로 들어가지 않는다.
            //   그 화면은 이미 이탈 문구 + 30초 카운트다운(규칙 D-1 · D-4)을 보여 주고 있고,
            //   여기서 덮으면 사용자가 방금 읽은 「상대방이 떠났습니다」가 사라져 버린다.
            if (_opponentLeft)
            {
                // [진단] 위와 같은 이유. 🔴 두 가드는 결과(화면이 안 바뀐다)가 똑같으므로
                //   Guard= 값으로 **어느 쪽에 막혔는지**를 반드시 가를 수 있어야 한다.
                LogRematchDiagWarn("재경기 준비 상태 진입이 막혔다 — 상대 이탈이 이미 판정됐다",
                                   "Guard=OpponentLeft");
                return;
            }

            // 🔴 [2026-09-28 신설] **이번 회차가 이미 실패로 끝났다면 준비 상태로 들어가지 않는다.**
            //
            //   [초급자용 설명] 무슨 버그를 막는가 (실기에서 확인된 순서 뒤집힘)
            //     수락을 서버로 보내는 그 자리에서 예외가 나면, 컨트롤러의 catch 가 **실패를
            //     로컬에서 먼저 발행**한다. 그 발행은 동기 실행이라 이 화면의 실패 처리가 **먼저**
            //     끝나고, **그 다음에** 같은 채널의 다음 구독자(이 화면의 수락 신호 구독)가 불린다.
            //     즉 도착 순서가 「실패 → 수락」으로 뒤집힌다.
            //     그 수락 신호는 **이 회차의 첫 신호**라 앞의 _rematchAcceptSignalHandled 판별을
            //     그냥 통과하고, _rematchPreparing 은 실패 처리가 내려 둔 상태라 위 가드도 통과한다.
            //     그러면 방금 실패 문구(RematchFailedCountdownFormat)를 띄운 화면이 곧바로
            //     RematchPreparingStatusText 로 되돌아가고 타이머까지 멈춘다 — 사용자가 본 그 증상이다.
            //     (⚠️ 문구는 베껴 적지 않고 상수 이름으로 가리킨다 — grep 오염 방지.)
            //
            //   🔴 **왜 이 판별이 정상 경로를 막지 않는가** — 이 깃발을 내리는 자리가 전부
            //     **회차 경계**(새 판 · 내가 요청 · 상대가 요청)이므로
            //     「깃발이 켜져 있다 = 이번 회차는 이미 실패로 끝났다」가 항상 참이다.
            //     ⚠️ 그 세 번째 자리(상대가 요청)는 이 가드와 **같은 날 함께** 채워졌다.
            //     그것이 없으면 「실패 → 상대가 재요청 → 내가 수락」 경로에서 깃발이 남아
            //     **정상 재시도가 이 가드에 막힌다**(그 근거는 _rematchFailed 주석 참조).
            //
            //   🔴 **가드 순서를 _opponentLeft 뒤에 둔 이유** — 상태 줄 문구의 우선순위가
            //     공통 UI 규칙 D-7 의 「이탈 > 실패 > 평시」이고, 세 가드가 **그 순서대로** 놓여 있으면
            //     로그의 Guard= 분포를 문구 우선순위와 같은 순서로 읽을 수 있다.
            //     (앞뒤를 바꿔도 화면 결과는 같다 — 둘 다 조기 반환이다. 갈리는 것은
            //      **두 조건이 동시에 참일 때 어느 Guard= 가 남는가** 하나이며,
            //      그때 더 근본적인 사실은 「상대가 떠났다」이므로 그쪽이 먼저 남아야 한다.)
            if (_rematchFailed)
            {
                // [진단] 🔴 앞의 두 가드와 **같은 모양으로** 남긴다 — 조용히 반환하면
                //   「통보는 왔는데 화면이 안 바뀐다」의 원인을 또 코드만 보고 추측해야 한다.
                //   Guard= 값이 셋으로 갈리므로 어느 가드에 막혔는지 로그만으로 확정된다.
                LogRematchDiagWarn("재경기 준비 상태 진입이 막혔다 — 이번 회차는 이미 실패로 끝났다",
                                   "Guard=RematchFailed");
                return;
            }

            _rematchPreparing = true;

            // 🔴 [2026-09-28 최종 삭제 — 위 실패 가드가 생겨 **도달 불가**가 됐던 두 줄의 자리다]
            //
            //    [초급자용 설명] 여기에 무엇이 있었나
            //      실패 깃발 _rematchFailed 를 false 로, 실패 사유 _rematchFailureCause 를
            //      Unknown 으로 되돌리는 **대입 두 줄**이 있었다. 즉 이 자리는 종전에
            //      「실패 깃발을 내리는 자리」 중 하나였다.
            //
            //    원래 주석(근거 보존): 「[실패 깃발 내리는 자리] 지난 시도가 실패했더라도 이제 다시
            //    준비에 들어갔다. 내리지 않으면 아래에서 세울 「재경기 준비 중...」 뒤에도 실패 문구가
            //    되살아난다.」
            //
            //    🔴 **그 걱정은 없어진 것이 아니라 다른 방법으로 해소됐다.** 실패로 끝난 회차에는
            //    애초에 여기까지 오지 않고(위 _rematchFailed 가드가 조기 반환한다), 다음 회차가
            //    시작될 때(새 판 · 내가 요청 · 상대가 요청) 회차 경계 세 자리가 깃발을 내린다.
            //    즉 **그 가드가 생긴 뒤로는** 이 자리에 도달할 때 _rematchFailed 가 **항상 false** 였고
            //    (사유도 그 깃발과 늘 같은 자리에서 함께 내려가므로 항상 Unknown 이었다)
            //    두 줄은 아무 일도 하지 않는 **영구 no-op** 이었다(가드가 생기기 전에는 이 줄이
            //    실제로 실행될 수 있었다 — 가드를 넣은 바로 그 수정이 이 줄을 도달 불가로 만들었다).
            //
            //    🔴 **되살려야 하는 조건 — 위 _rematchFailed 가드를 없애거나 그 조건을 좁히면
            //    두 줄을 함께 복원할 것.** 그 가드가 사라지는 순간 위 「원래 주석」이 말한 걱정이
            //    그대로 되돌아온다(실패 상태에서 준비 상태로 들어와도 실패 문구가 되살아난다).
            //    복원할 때는 **두 줄을 함께** 되살린다 — 깃발과 사유는 늘 같은 자리에서 함께 움직인다.
            //
            //    ⚠️ 삭제 시점과 근거: **2026-09-28.** WORKFLOW.md [4] 「기존 로직 제거 규칙」이 정한
            //    「비활성화(주석 처리) → 사용자 테스트 통과 → 최종 삭제 → 문서 업데이트」 순서의
            //    **세 번째 단계**로 지웠다(그래서 삭제가 절차 위반이 아니다). 통과 근거는 같은 날
            //    에디터 실기 로그 Docs/_Logs/_editor/2026-09-28/RuntimeLog.txt 의 두 구간이다 —
            //      ① 실패 통보가 먼저 온 구간: 위 실패 가드의 진단 줄만 남고 진입 성공 진단 줄은
            //         0건이었다 → 두 줄에 **도달하지 않는다**는 증거.
            //      ② 실패 뒤 상대가 재요청한 구간: 실패 가드의 진단 줄이 0건이고 진입 성공에서
            //         재경기 시작까지 이어졌다 → 새 가드가 **정상 경로를 막지 않는다**는 증거.
            //      (⚠️ 로그 키·필드 값을 주석에 베껴 적지 않는다 — 검증 grep 이 오염된다.)

            // 🔴 자동 로비 복귀 카운트다운을 멈춘다 — 「시스템을 기다리는」 구간이기 때문이다.
            //    StopCountdown() 이 상태 줄을 빈 문자열로 만들므로, 곧바로 아래에서 다시 채운다.
            StopCountdown();

            // 🔴 [2026-09-29] 여기도 위젯에 직접 대입하지 않고 **공통 쓰기 통로**를 쓴다.
            //    널 검사는 통로 안에 있으므로 이 자리에서 또 검사하지 않는다.
            //    ⚠️ 쓰는 값과 쓰는 시점(바로 위에서 카운트다운을 멈춘 직후)은 그대로다.
            SetStatusLineText(RematchPreparingStatusText);

            // [진단] 「준비 상태에 실제로 들어왔다」를 남긴다 — 위 가드를 **전부** 통과했다는 증거다.
            //   🔴 [2026-10-05 정정] 종전에는 「두 가드」로 적혀 있었다. 2026-09-28 에 실패 가드가
            //      하나 늘어 지금은 셋이며(준비 중 · 이탈 · 실패), 그 셋은 각자 Guard= 값을 남긴다.
            //      개수를 다시 적지 않는다 — 가드가 늘면 가장 먼저 낡는 숫자다.
            //   한도 초를 함께 싣는 이유: 이 뒤에 화면이 평시/실패 문구로 돌아갔을 때
            //   그것이 「한도 만료」인지 다른 경로인지 **시각 차이로 가릴 수 있어야** 한다.
            //   🔴 아래 곱셈은 RematchPreparingLimitCoroutine 이 쓰는 식과 **같은 두 상수**를 본다.
            //      숫자를 베껴 쓰지 않는다는 그 규약은 지켜지지만 **식이 두 자리에 생겼으므로**,
            //      식을 고칠 때는 두 자리를 함께 고친다(실제로 기다린 초는 한도 만료 줄이 따로 남긴다).
            LogRematchDiagInfo(
                "재경기 준비 상태 진입 — 자동 복귀 타이머 정지 + 상태 줄 교체",
                $"LimitSeconds={NetworkMapTransfer.TransferTimeoutSeconds * (NetworkMapTransfer.MaxResendCount + 1)}");

            _rematchPreparingCoroutine = StartCoroutine(RematchPreparingLimitCoroutine());
        }

        /// <summary>
        /// 「재경기 준비 중」 상태의 맵 준비 한도를 멈춘다. 돌고 있지 않으면 아무 일도 하지 않는다(멱등).
        ///
        /// <para>
        /// 🔴 <b>부르는 자리</b> — 하나라도 빠지면 <b>아무것도 지키지 않는 죽은 시계</b>가 남는다.
        /// ⚠️ <b>자리 수를 숫자로 외우지 말 것</b> — 아래 목록 말고도 바로 뒤 한 줄에 적은
        /// 재초기화 자리가 있어서, 숫자를 적어 두면 자리가 늘 때마다 그 숫자가 조용히 낡는다.
        /// 아래 목록과 그 뒤 한 줄을 <b>함께</b> 읽는다.
        /// <list type="number">
        ///   <item>재경기 실패 상태 공통 진입점 — <see cref="EnterRematchFailedState"/>.
        ///         🔴 <b>실패 통보 수신과 준비 한도 만료가 둘 다 이리로 모이므로 자리는 하나다.</b>
        ///         (종전에는 이 항을 <see cref="OnRematchMapFailed"/> 로 적어 두었으나 그 메서드는
        ///          이 시계를 직접 멈추지 않고 이 공통 진입점에 넘긴다.)</item>
        ///   <item>재경기 시작 통보 수신 — <c>Initialize()</c> 의 <c>OnNetworkRematchStarting</c> 구독</item>
        ///   <item>상대 이탈 판정 — <see cref="OnOpponentLeft"/></item>
        ///   <item>오브젝트 파괴 — <c>OnDestroy()</c></item>
        /// </list>
        /// (여기에 더해 <c>Initialize()</c> 의 재초기화 자리에서도 한 번 정리한다.)
        /// </para>
        /// </summary>
        private void StopRematchPreparingLimit()
        {
            // [진단] 🔴 **시계가 실제로 돌고 있었을 때만** 남긴다.
            //   이 메서드는 방어 목적으로 여러 자리에서(초기화 · 파괴 · 실패 전이 · 재경기 시작 통보 ·
            //   이탈 판정) 불리므로,
            //   무조건 남기면 아무 일도 하지 않은 호출까지 찍혀 로그가 잡음이 된다.
            //   판별은 헬퍼 안에서 하므로 릴리스 빌드에는 조건식조차 남지 않는다.
            LogRematchLimitStopIfRunning();

            _rematchPreparing = false;

            if (_rematchPreparingCoroutine != null)
            {
                StopCoroutine(_rematchPreparingCoroutine);
                _rematchPreparingCoroutine = null;
            }
        }

        /// <summary>
        /// 「재경기 준비 중」 상태의 <b>맵 준비 한도</b>.
        ///
        /// <para>
        /// 🔴 <b>이 시계는 아무것도 판정하지 않는다</b> — 승패도, 상대 이탈도, 연결 종료도 하지 않는다.
        /// <b>하는 일은 상태 줄 문구를 평시로 되돌리는 것 하나뿐</b>이다.
        /// 🔴 <b>나중에 여기에 판정을 얹지 말 것.</b> 판정은 서버(맵 전송 계층)와
        /// 결과 화면 이탈 감시가 각각 이미 하고 있으며, 세 번째 시계가 같은 사건에
        /// 다른 결론을 내리기 시작하면 원인을 추적할 수 없게 된다.
        /// </para>
        ///
        /// <para>
        /// [초급자용 설명] 한도를 왜 <b>곱셈</b>으로 구하는가 —
        /// 서버가 재경기용 새 맵을 보내고 <b>응답을 기다리는 창 하나</b>의 길이가
        /// <see cref="NetworkMapTransfer.TransferTimeoutSeconds"/> 이고,
        /// 그 창이 <b>몇 개</b>인지는 <b>최초 전송 1회 + 재전송
        /// <see cref="NetworkMapTransfer.MaxResendCount"/> 회</b>로 정해진다.
        /// 그래서 <c>창의 길이 × 창의 개수</c> 가 「실패가 확정될 때까지 걸릴 수 있는 최대 시간」이다.
        /// (식의 <c>+ 1</c> 이 바로 그 <b>최초 전송분</b>이다 — 재전송 횟수에는 최초 전송이 포함되지 않는다.)
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>한 창만 재면 정상 경로에서 거짓 신호가 난다.</b> 상대가 멀쩡히 있어도 패킷이 한 번
        /// 유실되면 재전송이 일어나 맵 준비가 한 창을 넘긴다. 그때 한도를 한 창으로 잡아 두면
        /// 「재경기 준비 중...」이 먼저 사라져 평시 카운트다운으로 돌아갔다가, 잠시 뒤 갑자기
        /// 씬이 재로드된다 — <b>화면이 튀고 사용자에게 거짓말을 한 셈</b>이 된다.
        /// </para>
        ///
        /// <para>
        /// ✅ <b>덤으로 두 역할의 시간이 정확히 맞는다</b> — 수락자가 <b>Host</b> 면 맵 준비가 실제로
        /// 시작돼 timeout + 재전송을 다 쓰고 실패 통보가 오고, 수락자가 <b>Client</b>(Host 가 이미 떠남)면
        /// 수락 ServerRpc 가 증발해 맵 준비가 시작조차 못 한 채 이 한도가 만료된다.
        /// <b>두 경우의 대기 시간이 같아진다</b> — 그것이 이번 수정의 목적이다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>숫자를 여기에 베껴 쓰지 않고 두 상수를 직접 참조한다.</b> 규칙 16 이 나중에
        /// 재전송 횟수를 바꾸면 이 한도가 <b>저절로</b> 따라가야 한다. 계산 결과를 숫자로 박아 두면
        /// 그때 아무도 모르게 어긋난다.
        /// </para>
        /// </summary>
        private IEnumerator RematchPreparingLimitCoroutine()
        {
            // 한 창의 길이 × 창의 개수(최초 전송 1회 + 재전송 MaxResendCount 회).
            // 🔴 계산 결과를 숫자로 쓰지 않는다 — 위 XML 주석의 마지막 문단 참조.
            float limitSeconds = NetworkMapTransfer.TransferTimeoutSeconds
                                 * (NetworkMapTransfer.MaxResendCount + 1);

            // timeScale = 0 인 결과 화면이므로 Realtime 을 쓴다(이 파일 CountdownCoroutine 과 같은 이유).
            yield return new WaitForSecondsRealtime(limitSeconds);

            // 🔴 자기 핸들을 먼저 비운다. 아래 EnterRematchFailedState 가 부르는
            //    StopRematchPreparingLimit() 이 StopCoroutine(자기 자신)을 실행하면
            //    이 코루틴이 그 자리에서 끊겨 뒤 코드가 실행되지 않는다.
            _rematchPreparingCoroutine = null;

            // [진단] 한도가 만료돼 실패로 넘어간다. **실제로 기다린 초**를 함께 남긴다 —
            //   위 진입 줄의 LimitSeconds 와 이 값을 맞춰 보면 두 자리의 식이 어긋났는지,
            //   그리고 기다린 시간이 규칙 16 의 「창 길이 × 창 개수」와 맞는지 검산할 수 있다.
            //   Origin= 은 바로 뒤에 찍히는 「실패 상태 진입」 줄이 **어느 길로 들어왔는지**를 말해 준다.
            LogRematchDiagWarn("맵 준비 한도 만료 — 재경기 실패 상태로 전이한다",
                               $"WaitSeconds={limitSeconds:F0}, Origin=PreparingLimitExpired");

            // [실패 3경로 중 ③] 한도가 지났는데 아무 통보도 오지 않았다.
            //   🔴 사유는 Unknown 이다 — **무엇이 실패했는지 통보가 오지 않았다는 뜻** 그대로다.
            //      상대가 나갔을 수도 있지만 내 회선 문제일 수도 있어 구분할 근거가 없으므로,
            //      「상대가 나갔다」로 단정하지 않고 중립적인 기본 문구를 쓴다
            //      (CLAUDE.md 규칙 10 — 추정 금지).
            EnterRematchFailedState(RematchMapFailureCause.Unknown);
        }

        /// <summary>
        /// 자동 로비 복귀 카운트다운을 <b>전체 길이</b>(<c>_autoReturnSeconds</c>)로 다시 시작한다 —
        /// 공통 UI 규칙 M-3 「자동 로비 복귀 countdown 을 전체 길이로 다시 시작한다」.
        ///
        /// ⚠️ <b>규칙 D-4 의 이탈 재시작(30초)과 섞지 않는다.</b> 재시작 시점도 길이도 다르므로
        ///    진입점을 공유하지 않는다(이탈 전용 진입점은 <see cref="RestartCountdownForOpponentLeft"/>).
        /// </summary>
        private void RestartCountdownFromFullLength()
        {
            // 🔴 상대 이탈이 이미 판정된 뒤라면 손대지 않는다.
            //    그 화면은 규칙 D-4 에 따라 이미 30초로 다시 시작해 이탈 문구를 보여 주고 있다.
            //    여기서 전체 길이로 덮으면 사용자가 읽을 시간을 보장하려던 그 규정이 조용히 뒤집힌다.
            if (_opponentLeft)
            {
                // [진단] 🔴 이 자리도 조용히 반환하던 가드다. 실패 통보나 한도 만료가 왔는데도
                //   카운트다운이 전체 길이로 돌아가지 않았다면 그 이유가 이 줄에 남는다.
                LogRematchDiagWarn("카운트다운 전체 길이 재시작이 막혔다 — 상대 이탈이 이미 판정됐다",
                                   "Guard=OpponentLeft");
                return;
            }

            StopCountdown();
            _countdownCoroutine = StartCoroutine(CountdownCoroutine(_autoReturnSeconds));

            // [진단] 화면의 타이머가 **다시 도는 순간**이 이 줄이다.
            //   멈춰 있던 타이머가 다시 움직였다는 관측을 이 줄과 대조해 확인할 수 있어야 한다.
            LogRematchDiagInfo("자동 복귀 카운트다운을 전체 길이로 재시작",
                               $"TotalSeconds={Mathf.RoundToInt(_autoReturnSeconds)}");
        }

        /// <summary>
        /// 재경기용 새 맵 준비·전송·검증이 실패했다는 통보를 받았을 때의 화면 처리.
        ///
        /// <para>
        /// 하는 일은 <b>넷</b>이다(공통 UI 규칙 M-3). 🔴 실제 실행은 아래 실패 상태 공통 진입점이
        /// 맡고, 이 메서드는 사유를 실어 넘긴다.
        /// </para>
        /// <list type="number">
        ///   <item>🔴 <b>[맵 준비 한도 정지 자리 — 실패 상태 공통 진입점이 멈춘다]</b> 「재경기 준비 중」 시계를 멈춘다.</item>
        ///   <item>🔴 <b>실패 깃발을 세운다</b> → 상태 줄이 실패 문구로 바뀐다.
        ///         <b>[2026-10-05 추가]</b> 종전에는 이 항이 빠져 「하는 일은 셋」으로 적혀 있었다 —
        ///         실패를 화면에 알리는 일이 범위 밖이라고 보던 시절의 셈이다.</item>
        ///   <item><b>결과 화면의 기존 선택지를 복원</b>한다 — <see cref="RestoreRematchButton"/>.</item>
        ///   <item><b>자동 로비 복귀 카운트다운을 전체 길이로 다시 시작</b>한다.</item>
        /// </list>
        ///
        /// 🔴 <b>[2026-10-05 정정] 실패를 알리는 팝업은 띄우지 않는다 — 「범위가 아니다」가 아니라
        ///    「쓰지 않기로 확정됐다」다.</b> 규칙 M-3 은 2026-09-22 (2차) 개정으로 알리는 자리를
        ///    팝업에서 <b>상태 줄</b>로 바꾸고 <b>표시 문구까지 확정</b>했으며, 버튼 라벨은
        ///    <b>가리킬 버튼이 없어져 무효</b>가 됐다. 종전 주석의 *「표시 문구와 버튼 라벨이 아직
        ///    미정」* 은 그 개정 전의 기록이다. 문구는 이 파일의 상태 줄 실패 문구 상수가 들고 있다.
        /// </summary>
        /// <param name="cause">
        /// 서버(또는 로컬 발행 경로)가 실어 보낸 실패 사유. 🔴 <b>화면 문구를 고르는 데만</b> 쓴다.
        /// ⚠️ 경로 ① 은 사유를 모르므로 <see cref="RematchMapFailureCause.Unknown"/> 이 들어온다.
        /// </param>
        private void OnRematchMapFailed(RematchMapFailureCause cause)
        {
            // [실패 3경로 중 ① · ②] 이 한 채널이 두 경로를 나른다.
            //   ② 서버가 맵 준비 실패를 ClientRpc 로 통보한 경우(원래 용도)
            //   ① 수락을 서버로 아예 못 보내 컨트롤러가 **로컬에서** 같은 채널을 발행한 경우
            //      (RPC 를 보낼 수 없어서 생긴 실패라 RPC 로 알릴 수 없다 —
            //       NetworkGameEndController.SendAcceptRematchSafely 의 catch 주석 참조)
            //   🔴 두 경로의 **처리**를 가르지 않는다. 되돌리는 절차는 완전히 같다(규칙 18).
            //      갈리는 것은 상태 줄 문구 하나뿐이고, 그 판정 재료가 이 cause 다.

            // [진단] 실패 통보(또는 수락 전송 실패의 로컬 발행)를 **받은 순간**을 남긴다.
            //   🔴 Origin= 이 바로 뒤 「실패 상태 진입」 줄이 어느 길로 들어왔는지를 말해 준다
            //      (다른 길은 한도 만료뿐이고 그쪽도 자기 Origin= 을 먼저 남긴다).
            LogRematchDiagWarn("재경기 맵 준비 실패 통보 수신 — 실패 상태로 전이한다",
                               $"Cause={cause}, Origin=MapFailedNotice");

            EnterRematchFailedState(cause);
        }

        /// <summary>
        /// 🔴 <b>재경기 실패 3경로의 공통 진입점.</b> 실패를 화면에 드러내고 결과 화면을 되살린다.
        ///
        /// <para>들어오는 길 셋 — <b>세 곳에 같은 코드를 쓰지 않고 전부 이리로 모은다.</b></para>
        /// <list type="number">
        ///   <item>수락을 서버로 <b>못 보냈다</b> → 컨트롤러가 로컬 발행 → <see cref="OnRematchMapFailed"/></item>
        ///   <item>서버의 <b>맵 준비 실패 통보</b> → <see cref="OnRematchMapFailed"/></item>
        ///   <item><b>준비 한도 만료</b> → <see cref="RematchPreparingLimitCoroutine"/></item>
        /// </list>
        ///
        /// <para>하는 일은 넷이다.</para>
        /// <list type="number">
        ///   <item><b>준비 한도 시계를 멈춘다</b> — 이미 결론이 났으므로 지킬 것이 없다.</item>
        ///   <item><b>실패 깃발을 세운다</b> → 상태 줄이 <see cref="RematchFailedCountdownFormat"/> 로 바뀐다.</item>
        ///   <item><b>재경기 버튼을 복원한다</b> — 상대가 살아 있으면 다시 시도할 수 있어야 한다.
        ///         상대가 이탈한 뒤라면 <see cref="RestoreRematchButton"/> 이 문구만 되돌리고 비활성으로 남긴다(규칙 D-2).</item>
        ///   <item><b>카운트다운을 전체 길이로 다시 시작한다</b>(규칙 M-3).</item>
        /// </list>
        ///
        /// 🔴 <b>순서가 중요하다</b> — 깃발을 세우는 것이 카운트다운 재시작보다 <b>앞</b>이어야 한다.
        ///    카운트다운 코루틴은 매 초 이 깃발을 읽어 문구를 고르므로, 뒤에 세우면 첫 1초 동안
        ///    평시 문구가 보였다가 바뀌어 화면이 깜빡인다.
        ///
        /// 🔴 <b>팝업을 띄우지 않는다</b> — 이유는 <see cref="RematchFailedCountdownFormat"/> 주석 참조.
        /// </summary>
        /// <param name="cause">
        /// 왜 실패했는가. 🔴 <b>하는 일은 상태 줄 문구를 고르는 것 하나뿐</b>이다(규칙 18) —
        /// 되돌리는 절차(버튼 복원 · 카운트다운 재시작 · 한도 정지)는 사유와 무관하게 완전히 같다.
        /// ⚠️ 실패 3경로 중 <b>둘은 사유를 모르므로</b>
        /// <see cref="RematchMapFailureCause.Unknown"/> 을 넘긴다 — 그때는 중립적인 기본 문구가 뜬다.
        /// </param>
        private void EnterRematchFailedState(RematchMapFailureCause cause)
        {
            // [진단] 실패 상태에 들어왔다는 것과 그 사유를 남긴다.
            //   🔴 「어디서 불렸는가」는 **바로 앞 줄**이 답한다 — 이 메서드를 **호출하는 자리**가
            //      둘뿐이고(실패 3경로 중 ①②가 한 메서드로 합쳐지므로 자리는 둘이다),
            //      둘 다 자기 이름을 Origin= 으로 먼저 남기기 때문이다
            //      (맵 준비 실패 통보 → Origin=MapFailedNotice /
            //       준비 한도 만료 → Origin=PreparingLimitExpired).
            //   🔴 그래서 이 메서드의 **시그니처에 진단용 인자를 더하지 않았다** — 이번 작업은
            //      관측 수단만 더하고 기존 코드의 모양·동작은 한 줄도 바꾸지 않는다.
            LogRematchDiagWarn("재경기 실패 상태 진입", $"Cause={cause}");

            StopRematchPreparingLimit();

            // 🔴 사유를 깃발보다 **먼저** 보관한다. 아래 카운트다운 코루틴이 매 초 이 값을 읽어
            //    문구를 고르므로, 깃발이 먼저 서면 첫 1초 동안 잘못된 문구가 보일 수 있다.
            //    (깃발이 카운트다운 재시작보다 앞이어야 하는 것과 같은 이유의 순서다.)
            _rematchFailureCause = cause;

            _rematchFailed = true;

            RestoreRematchButton();
            RestartCountdownFromFullLength();
        }

        /// <summary>
        /// 공통 UI 규칙 D-6 — <b>재경기 요청에 응답하기 전에 요청자가 이탈한 경우</b>의 처리.
        ///
        /// <para>
        /// 규칙이 정한 순서 그대로 두 가지를 한다.
        ///   1. 떠 있던 <b>재경기 요청 팝업을 닫는다.</b>
        ///   2. <b>알림 팝업</b>(규칙 D-5)을 띄운다 — 타이틀 · 본문 · 버튼 1개.
        /// </para>
        ///
        /// <para>
        /// [초급자용 설명] 왜 팝업을 닫는 것이 먼저인가
        ///   요청을 보낸 상대가 이미 떠났으니 수락을 눌러도 그 응답이 닿을 곳이 없다.
        ///   팝업을 그대로 두면 사용자는 아직 고를 수 있다고 믿고 수락을 누르고,
        ///   아무 반응도 없는 화면 앞에서 또 기다린다. 그래서 <b>닿을 곳이 없어진 선택지를
        ///   먼저 치우고</b>, 그 다음에 무슨 일이 있었는지 알린다.
        /// </para>
        ///
        /// <para>
        /// [초급자용 설명] 왜 별도의 타이머를 만들지 않는가
        ///   규칙 D-6 3항이 「이 시점의 자동 로비 복귀 카운트다운은 30초이며 여기에 별도의
        ///   타이머를 두지 않는다」고 못 박고 있다. 그 30초는 호출부(<see cref="OnOpponentLeft"/>)의
        ///   <see cref="RestartCountdownForOpponentLeft"/> 가 이미 다시 시작했다.
        ///   그러므로 이 알림 팝업은 <b>스스로 닫히지 않는다</b> — 사용자가 버튼을 누르면 로비로 가고,
        ///   누르지 않아도 그 카운트다운이 만료되면 로비로 간다(규칙 D-4). 어느 쪽이든 갇히지 않는다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>요청 팝업이 떠 있지 않았다면 알림 팝업도 띄우지 않는다.</b> 규칙 D-6 은 본문 그대로
        ///    「요청 팝업이 떠 있는 상태에서 응답하기 전에」로 적용 범위가 한정돼 있고, 그 밖의
        ///    이탈은 규칙 D-1 의 타이머 텍스트가 알리기로 정해져 있다(규칙 D-1 은 「별도 팝업을 새로
        ///    띄우지 않고 이미 떠 있는 결과 화면의 타이머 텍스트 자리를 쓴다」고 명시한다). 요청이 없던 이탈에도
        ///    팝업을 띄우면 그 규정과 어긋난다.
        /// </para>
        /// </summary>
        private void HandleUnansweredRematchRequestOnOpponentLeft()
        {
            // 씬에 놓인 팝업을 필요한 순간에 1회만 찾아 캐시한다(Inspector 배선 불필요).
            if (_rematchRequestPopup == null)
                _rematchRequestPopup = FindFirstObjectByType<RematchRequestPopup>();

            if (_rematchRequestPopup == null)
            {
                // [개발] Warn + 개발 — 씬에서 팝업을 찾지 못한 것은 배치 누락이라는 설정 오류다
                //   (위 NetworkGameManager 탐색 실패와 같은 사건·같은 판정).
                //   이 로그는 이탈 통보를 받은 순간에만 찍히고, 중복 통보는 호출부의
                //   _opponentLeft 가드가 막으므로 한 경기에 최대 1줄이다.
                GameLog.Dev.Warn("UI", nameof(GameEndUI),
                                 "RematchRequestPopup 을 찾을 수 없다 — 규칙 D-6 의 요청 팝업 닫기와 알림 팝업을 건너뛴다");
                return;
            }

            // 1항 — 응답 대기 중이던 요청 팝업을 닫는다.
            //   떠 있지 않았다면 이번 이탈은 규칙 D-6 의 상황이 아니므로 여기서 끝낸다
            //   (이탈 사실은 규칙 D-1 의 타이머 텍스트가 이미 알리고 있다).
            if (!_rematchRequestPopup.TryCloseUnansweredRequest())
                return;

            // 2항 — 알림 팝업(규칙 D-5). 타이틀 + 본문 + 버튼 1개, 배경 탭으로 닫히지 않는 모달이다.
            //   🔴 호출은 규칙 D-5 가 정한 null-safe 패턴을 쓴다 — Game 씬에 직접 진입하면
            //      Login 씬에서 만들어지는 UIManager 가 없어 Instance 가 null 일 수 있다.
            //   🔴 버튼 콜백은 <b>로비 복귀 버튼과 똑같은 핸들러</b>(OnBackToLobbyClicked)를 그대로 넘긴다.
            //      새 이동 경로를 만들면 카운트다운 정지 · timeScale 복원 · 로딩 인디케이터 ·
            //      멀티에서의 NGO 종료 위임 중 하나라도 빠질 수 있고, 두 경로가 갈리면
            //      한쪽만 고쳐졌을 때 버튼에 따라 동작이 달라진다.
            UIManager.Instance?.ShowAlert(OpponentLeftAlertTitle,
                                          OpponentLeftAlertMessage,
                                          OnBackToLobbyClicked,
                                          OpponentLeftAlertButtonLabel);
        }

        /// <summary>
        /// 멀티플레이 재경기 버튼 설정. 게임 모드에 따라 버튼 동작 분기.
        /// 랜덤매칭: 다시하기 버튼 숨김 (로비 복귀만 가능) — 현재는 동일 동작으로 유지.
        /// 커스텀게임: 재경기 요청 발행 + 요청 중 상태 표시.
        ///
        /// GameEvents.OnNetworkRematchAvailable 구독 시 자동 호출되며, 재경기 요청은
        /// OnLocalRematchRequested 이벤트로 발행해 컨트롤러가 ServerRpc로 변환한다.
        /// </summary>
        /// <param name="isRandomMatch">랜덤 매칭 여부. 현재 미사용 — 랜덤/커스텀 모두 동일 동작.</param>
        public void SetupRematchButton(bool isRandomMatch)
        {
            if (_restartButton == null) return;

            // 멀티플레이: 재경기 요청 이벤트 발행 (랜덤/커스텀 동일)
            _restartButton.onClick.RemoveAllListeners();
            _restartButton.onClick.AddListener(() =>
            {
                // 버튼 텍스트 → "요청 중..." + 비활성화
                if (_restartButtonText != null)
                    _restartButtonText.text = "요청 중...";
                _restartButton.interactable = false;

                // 🔴 [실패 깃발 내리는 자리] 지난 시도가 실패해 상태 줄에 「재경기를 시작할 수
                //    없습니다」가 떠 있을 수 있다. 다시 누른 이 순간부터는 그 말이 거짓이 되므로
                //    깃발을 내려 상태 줄을 평시 문구로 돌려놓는다.
                //    (다음 초에 카운트다운 코루틴이 새 문구를 쓴다 — 이 깃발이 그 분기를 가른다.)
                _rematchFailed = false;
                _rematchFailureCause = RematchMapFailureCause.Unknown;

                // 🔴 [수락 접수 표시 내리는 자리 ②/③] **내가 요청했다 = 새 회차가 시작된다.**
                //    이 순간부터 올 수락 접수 통보는 **이번 회차의 것**이므로, 지난 회차에
                //    처리해 둔 표시가 남아 있으면 그 통보가 삼켜져 상태 줄이 바뀌지 않는다.
                //    (지난 회차의 통보가 아직 오는 중일 수는 없다 — 그 회차는 이미 결말이 났다.)
                _rematchAcceptSignalHandled = false;

                // 🔴 로비 복귀 버튼은 여기서 끄지 않는다 (공통 UI 규칙 D-3 「로비 복귀 버튼은 항상 활성」).
                //    종전에는 "재경기 응답 대기 중"이라는 이유로 이 버튼도 함께 껐는데,
                //    그러면 다시하기 버튼(바로 위에서 꺼진다)과 로비 버튼이 동시에 잠겨
                //    사용자가 스스로 결과 화면을 빠져나갈 방법이 사라진다.
                //    상대가 응답하지 않으면 자동 복귀 카운트다운이 끝날 때까지 갇히게 되고,
                //    상대가 이미 나가 버린 경우에는 응답 자체가 영영 오지 않는다.
                //    기다리는 것은 사용자의 선택이어야 하므로 나가는 길은 항상 열어 둔다.

                // 컨트롤러 직접 호출 대신 이벤트 발행 → NetworkGameEndController가 구독 후 ServerRpc 전송
                GameEvents.OnLocalRematchRequested.OnNext(Unit.Default);
            });
        }

        /// <summary>
        /// 재경기 버튼 상태 복원 — <b>문구는 언제나 되돌리고, 다시 누를 수 있는지는 상황에 따라 가른다.</b>
        ///
        /// <para>부르는 곳은 셋이다.</para>
        /// <list type="bullet">
        ///   <item>재경기 <b>거절</b> 통보 — 다시 요청할 수 있어야 한다.</item>
        ///   <item>재경기 <b>맵 준비 실패</b> 통보 — 규칙 M-3 「기존 선택지를 모두 복원한다」.</item>
        ///   <item><b>상대 이탈</b> 판정 — 문구만 되돌리고 버튼은 꺼 둔다(규칙 D-2).</item>
        /// </list>
        ///
        /// <para>
        /// 🔴 <b>[2026-09-22 수정] 문구 복원을 <c>_opponentLeft</c> 가드 밖으로 꺼냈다.</b>
        /// 종전에는 문구와 <c>interactable</c> 이 같은 <c>if</c> 안에 묶여 있어서,
        /// 상대 이탈이 판정되면 <b>문구까지 함께 묶여 되돌아오지 않았다</b> —
        /// 「요청 중...」이 화면에 굳은 채 남았다.
        /// 🔴 <b>가드 자체는 없애지 않았다.</b> 버튼을 다시 누를 수 있게 만들면 받을 사람이 없는
        /// 요청을 또 보내게 되어 규칙 D-2 위반이다. <b>문구만 되돌리고 버튼은 끈 채로 둔다.</b>
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>[2026-09-27 수정] 버튼 활성 조건에 두 번째 항을 AND 로 더했다.</b>
        /// 위 목록의 <b>「맵 준비 실패 통보」 항은 이제 사유에 따라 갈린다</b> —
        /// 사유가 <b>연결 끊김</b>이면 문구만 되돌리고 버튼은 켜지 않는다(이탈 판정과 같은 결과).
        /// 그 밖의 실패 사유면 종전대로 복원한다(규칙 M-3). 근거는 아래 ② 항 주석에 있다.
        /// </para>
        /// </summary>
        public void RestoreRematchButton()
        {
            // ① 문구는 상황과 무관하게 언제나 「다시하기」로 되돌린다.
            //    화면에 남은 「요청 중...」은 이미 끝난 요청을 가리키는 거짓 정보이기 때문이다.
            if (_restartButtonText != null)
                _restartButtonText.text = RestartButtonLabel;

            // ② 다시 누를 수 있는지는 조건 **둘**로 가른다 —
            //    「상대가 아직 있는가」 AND 「실패 사유가 연결 끊김이 아닌가」.
            //
            //    [초급자용 설명] 왜 「상대가 아직 있는가」 하나로는 부족한가
            //      _opponentLeft 는 상대가 로비 복귀 버튼으로 정상 퇴장했다는 통보가 오면 곧바로 켜지지만,
            //      통보 없이 사라진 경우(진짜 연결 끊김)에는 **이탈 감시 시계가 침묵을 30초 동안
            //      확인한 뒤에야** 켜진다(NetworkGameEndController 의 ResultScreenSilenceTimeoutSeconds = 30f,
            //       로그에서는 TimeoutSeconds=30 으로 찍힌다).
            //      그런데 재경기 맵 준비는 그보다 **훨씬 먼저** 「상대가
            //      연결이 끊겼다」는 사유로 실패를 통보해 온다. 그 사이에는 _opponentLeft 가
            //      아직 false 라서, 종전 조건(!_opponentLeft 하나)은 버튼을 **켜 버렸다.**
            //      그러면 상태 줄은 RematchFailedByOpponentLeftCountdownFormat 으로 「상대가 없다」고
            //      말하는데 버튼은 「다시 해 보라」고 권하는 **모순된 화면**이 된다.
            //      (⚠️ 그 문구 자체를 여기에 베껴 적지 않는다 — 문구가 코드에 한 곳만 있는지
            //       확인하는 grep 이 무용해진다. 그 상수의 주석에 적힌 금지 그대로다.)
            //      🔴 실측(2026-09-27 기기 로그, **한 기기 안의 두 시각**): 실패 상태 진입 20:57:20.819 →
            //         이탈 반영 20:57:51.053, **그 사이 30.23초** 동안 그 모순된 화면이 떠 있었다.
            //         (같은 날 다른 회차는 상대의 정상 퇴장 통보로 이탈이 반영돼 60.27초였다 — 30초는 하한이다.)
            //         ⚠️ 정정: 종전에는 편집기(Host) 로그의 실패 시각과 기기 로그의 이탈 시각을 빼서
            //            두 기기에 걸친 값을 적었다. 모순 화면을 본 쪽은 기기이므로 기기 안의 값이 맞다.
            //         ⚠️ 이 사유(연결 끊김)로 실패한 관측은 전부 개발용 강제 실패 플래그가 만든 것이다.
            //            그래서 「진짜 연결 끊김에서도 같은 화면이 나온다」는 **관측이 아니라 구조에서 나온
            //            추론**이다 — 진짜 끊김은 정상 퇴장 통보를 보내지 않으므로 이탈을 닫는 것은
            //            침묵 감시뿐이라는 점이 그 근거다.
            //
            //    🔴 한번 끈 버튼을 나중에 되살리지 않는다(사용자 확정 A안). 순단이었다 해도
            //       다음 재경기 맵 전송이 또 실패할 뿐이고, 되살리는 장치를 만들면 **이 화면에
            //       시계가 하나 더 늘어난다.** 그래서 사유가 남아 있는 동안은 계속 꺼 둔다.
            //       (사유를 내리는 자리는 _rematchFailed 와 완전히 같은 3곳뿐이다.)
            //
            //    🔴 이것은 상태 줄 문구 ③④ 분기와 **같은 판단**이다 — 규칙 18 의
            //       *「앞쪽(맵 준비 실패)은 다시 시도할 여지가 있고 뒤쪽(상대가 나갔다)은 없다」*.
            //       문구는 이미 그 판단대로 갈려 있었는데 **버튼만 그 판단을 따르지 않고 있었다.**
            //       새 규칙이 아니라 **문구와 버튼을 같은 판단 위에 올려놓는 수정**이다.
            //       그래서 기준식도 문구 쪽과 같은 자리를 읽는다
            //       (IsRematchFailedByOpponentDisconnected — 그 프로퍼티 주석 참조).
            //
            //    ⚠️ !_opponentLeft 는 **제거하지 않고 AND 로 좁혔을 뿐**이다(규칙 D-2 유지) —
            //       거절·맵 실패 통보가 이탈 통보보다 늦게 도착하는 경우가 실제로 있다.
            // ⚠️ [2026-11-26 인게임 이탈 판정] 「끊긴 쪽」(_selfDisconnected)을 AND 로 하나 더 좁혔다 — 연결이 없으니
            //    재경기를 요청할 상대도 통로도 없다(개정안 D-2 「내가 끊김」 추가). 기존 두 항은 그대로다.
            if (_restartButton != null)
                _restartButton.interactable = !_opponentLeft && !_selfDisconnected && !IsRematchFailedByOpponentDisconnected;

            // ③ 로비 복귀 버튼은 언제나 켠다(규칙 D-3 「어떤 상태에서도 비활성화하지 않는다」).
            if (_backToLobbyButton != null)
                _backToLobbyButton.interactable = true;
        }

        // ====================================================================
        // 재경기 상태 진단 로그 (2026-09-27 추가)
        //
        // [초급자용 설명] 이 절은 무엇이고 왜 생겼는가
        //   재경기 수락이 접수되면 **양쪽 모두** 상태 줄이 「재경기 준비 중...」으로 바뀌고
        //   자동 복귀 타이머가 멈춰야 한다(공통 UI 규칙 D-7). 그런데 실기 테스트에서
        //   **수락 접수 통보는 양쪽에 도착했는데 한쪽 화면만 반응하는** 현상이 관측됐다.
        //   그때 로그로 확인할 수 있던 것은 「컨트롤러가 이벤트를 발행했다」까지였고,
        //   그 이벤트를 받은 **이 화면이 무엇을 했는지는 한 줄도 남지 않아** 진단이 막혔다.
        //   특히 EnterRematchPreparingState() 의 조기 반환들이 당시에는 **조용히** 반환했기 때문에
        //   「막혔다」는 사실 자체가 보이지 않았다. 이 절은 그 침묵을 없애기 위한 관측 수단이다.
        //
        // 🔴 남기는 자리는 **상태가 전이되는 순간과 조기 반환뿐**이다.
        //    매 초·매 틱 찍는 로그는 만들지 않는다(LogRules.md 1.14 금지 8).
        //
        // ⚠️ 이 프로젝트에는 「가드 자체에는 로그를 넣지 않는다」는 관례가 있는데, 그것은
        //    **매 틱 도달하는 가드**(서버 전투 틱 · RPC 발신 가드)를 두고 한 말이다.
        //    여기 가드들은 한 경기에 많아도 두세 번 도달하고, **바로 그 침묵이 진단을 막았으므로**
        //    아래 종류의 가드만 예외로 남긴다 — 준비 상태 진입 가드 · 카운트다운 전체 길이 재시작
        //    가드 · 이탈 중복 가드 · 수락 접수 중복 가드.
        //    🔴 [2026-10-05 정정] 종전에는 여기에 **개수**가 적혀 있었는데(「세 자리」로 적고
        //       괄호 안에는 넷을 세어 두어 그 자체로 어긋나 있었다), 그 뒤 준비 상태 가드가 하나
        //       늘고 수락 접수 가드가 생기면서 더 낡았다. 🔴 **개수를 다시 적지 않는다** —
        //       가드가 늘면 가장 먼저 낡는 숫자이고, 종류만 적어도 찾는 데 지장이 없다.
        //
        // 🔴 모든 줄에 **역할(IsServer)과 깃발 4개**를 싣는다. 이번 버그가 역할에 따라 갈리는
        //    문제라, 그 값이 없으면 로그를 봐도 어느 쪽 이야기인지 알 수 없다.
        //    ✅ **[2026-09-27 갱신]** 종전에는 깃발이 3개(RematchPreparing · OpponentLeft ·
        //       RematchFailed)였다. **AcceptHandled 를 더했다** — 「수락 접수 신호를 삼켰다/처리했다」
        //       판별이 이 값 하나에 달려 있어, 이 값이 없으면 삼킨 이유를 로그로 확인할 수 없다.
        //
        // ⚠️ 축 B 는 **개발**이다(LogRules.md 1.2). 에디터·개발 빌드에서만 의미가 있는 화면 상태
        //    기록이라 운영 축의 이벤트 키(LogEvent)를 **새로 만들지 않았다.** 아래 두 [Conditional]
        //    덕분에 릴리스 빌드에서는 호출도 **문자열 조립도** 통째로 사라진다(LogRules.md 1.7).
        // ====================================================================

        /// <summary>
        /// 진단 로그 한 줄에 공통으로 싣는 상태 필드를 만든다 — <b>역할 + 깃발 4개</b>.
        /// (🔴 [2026-10-05 정정] 종전에는 「깃발 3개」로 적혀 있었다 — 수락 접수 처리 여부 깃발을
        ///  더한 2026-09-27 변경이 이 한 줄에 반영되지 않아 낡은 숫자로 남아 있었다.
        ///  실제로 무엇이 실리는지의 단일 소스는 아래 본문의 조립식이다.)
        ///
        /// <para>
        /// 🔴 <b>역할 표시는 <see cref="NetworkContext"/>(Application 레이어 정적 홀더)에서 읽는다.</b>
        /// 이 클래스는 Presentation 이라 <c>NetworkManager</c> 를 직접 봐선 안 되고, 마침
        /// 그 홀더가 <c>IsNetworkServer</c> 를 들고 있어 새로 만들 필요가 없었다
        /// (이 파일은 이미 같은 홀더의 <c>IsNetworkActive</c> 를 다른 자리에서 읽고 있다).
        /// </para>
        ///
        /// <para>
        /// ⚠️ <c>NetworkActive=</c> 를 함께 싣는 이유 — 그 홀더는 디스폰 시점에
        /// <c>Reset()</c> 으로 기본값(둘 다 <c>False</c>)으로 돌아간다. 그래서
        /// <c>IsServer=False</c> 한 값만으로는 「Client 였다」와 「이미 네트워크가 내려갔다」를
        /// 구분할 수 없다. 두 값을 함께 봐야 <b>그 줄이 어느 쪽 이야기인지</b> 확정된다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ 이 메서드는 문자열을 <b>돌려주므로</b> <c>[Conditional]</c> 을 붙일 수 없다
        /// (그 속성은 반환형이 <c>void</c> 여야 한다). 대신 <b>부르는 곳이 아래
        /// <c>[Conditional]</c> 메서드들뿐</b>이라, 릴리스에서는 이 조립이 실행되는 경로가 없다.
        /// </para>
        /// </summary>
        /// <param name="extraFields">그 줄에만 붙는 추가 <c>key=value</c>. 없으면 null.</param>
        private string BuildRematchDiagFields(string extraFields)
        {
            bool isServer = NetworkContext.IsNetworkServer;
            bool networkActive = NetworkContext.IsNetworkActive;
            bool preparing = _rematchPreparing;
            bool acceptHandled = _rematchAcceptSignalHandled;
            bool opponentLeft = _opponentLeft;
            bool failed = _rematchFailed;
            return string.IsNullOrEmpty(extraFields)
                ? $"IsServer={isServer}, NetworkActive={networkActive}, RematchPreparing={preparing}, AcceptHandled={acceptHandled}, OpponentLeft={opponentLeft}, RematchFailed={failed}"
                : $"IsServer={isServer}, NetworkActive={networkActive}, RematchPreparing={preparing}, AcceptHandled={acceptHandled}, OpponentLeft={opponentLeft}, RematchFailed={failed}, {extraFields}";
        }
        /// <summary>
        /// 재경기 상태 <b>정상 전이</b>를 남긴다(축 A <c>Info</c>).
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogRematchDiagInfo(string message, string extraFields = null)
        {
            GameLog.Dev.Info("UI", nameof(GameEndUI), message, BuildRematchDiagFields(extraFields));
        }

        /// <summary>
        /// <b>조기 반환(가드에 막힘)·실패 전이</b>를 남긴다(축 A <c>Warn</c>).
        ///
        /// 🔴 <b>정상 전이와 레벨을 가르는 이유</b> — 로그를 읽을 때 「왜 화면이 안 바뀌었는가」를
        /// 찾는 사람은 <c>[WARN]</c> 만 훑는다. 막힌 자리가 <c>Info</c> 로 섞여 있으면
        /// 이번 버그처럼 **정상 줄 사이에 묻혀** 그대로 지나치게 된다.
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogRematchDiagWarn(string message, string extraFields = null)
        {
            GameLog.Dev.Warn("UI", nameof(GameEndUI), message, BuildRematchDiagFields(extraFields));
        }

        /// <summary>
        /// 맵 준비 한도 시계가 <b>실제로 돌고 있었을 때만</b> 정지 사실을 남긴다.
        ///
        /// <para>
        /// ⚠️ <see cref="StopRematchPreparingLimit"/> 는 방어 목적으로 여러 자리에서 불린다
        /// (초기화 · 파괴 · 실패 전이 · 재경기 시작 통보 · 이탈 판정). 무조건 남기면
        /// <b>아무 일도 하지 않은 호출까지 찍혀</b> 로그가 잡음이 된다.
        /// </para>
        ///
        /// <para>
        /// 🔴 판별을 <b>호출부가 아니라 이 메서드 안에서</b> 하는 이유 — <c>[Conditional]</c> 은
        /// <b>호출문 전체(인자 계산 포함)</b>를 지운다. 그래서 판별을 안으로 넣으면 릴리스
        /// 빌드에는 <b>조건식조차 남지 않는다.</b> 호출부에 <c>if</c> 를 쓰면 그 조건식은 남는다.
        /// </para>
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogRematchLimitStopIfRunning()
        {
            if (_rematchPreparingCoroutine == null) return;

            LogRematchDiagInfo("재경기 준비 한도 시계 정지 — 돌고 있던 시계를 끊었다");
        }

        /// <summary>
        /// 자동 복귀 카운트다운 코루틴이 <b>실제로 돌고 있었을 때만</b> 정지 사실과
        /// <b>멈춘 사람의 이름</b>을 남긴다.
        ///
        /// <para>
        /// 🔴 <b>「누가 멈췄는가」가 이번 진단의 핵심이다.</b> <see cref="StopCountdown"/> 는
        /// 일곱 자리에서 불리는데(파괴 · 재시작 버튼 · 패널 숨김 · 로비 복귀 · 이탈 재시작 ·
        /// 재경기 준비 진입 · 전체 길이 재시작), 어디서 불렸는지를 모르면
        /// 「타이머가 멈춰 있다」는 관측에서 더 나아갈 수 없다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ 위 <see cref="LogRematchLimitStopIfRunning"/> 와 <b>똑같은 이유로</b> 판별을
        /// 호출부가 아니라 이 메서드 <b>안</b>에서 한다 — <c>[Conditional]</c> 은 호출문 전체
        /// (인자 계산 포함)를 지우므로, 판별을 안에 두면 릴리스 빌드에는 <b>조건식조차 남지 않는다.</b>
        /// </para>
        /// </summary>
        /// <param name="caller">
        /// <see cref="StopCountdown"/> 를 부른 메서드의 이름. 그쪽 선택적 인자를 그대로 넘겨받는다.
        /// </param>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogCountdownStopIfRunning(string caller)
        {
            if (_countdownCoroutine == null) return;

            LogRematchDiagInfo("자동 복귀 카운트다운 정지 — 돌고 있던 코루틴을 끊었다",
                               $"StoppedBy={caller}");
        }
    }
}
