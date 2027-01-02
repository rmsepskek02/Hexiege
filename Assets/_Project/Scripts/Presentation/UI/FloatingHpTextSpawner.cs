// ============================================================================
// FloatingHpTextSpawner.cs
// 피격·회복 시 부유 HP 텍스트를 생성하고 관리하는 컴포넌트.
//
// 역할 — 이 컴포넌트가 그리는 텍스트는 두 종류다(2026-10-05 실측):
//   1. public ShowDamage(evt) 호출 시 피격 발생 처리 (피격 표시의 유일한 진입점).
//   2. 회복(힐) 텍스트 — 피격과 달리 호출받는 것이 아니라, 이 컴포넌트가 회복 이벤트를
//      직접 구독해 스스로 그린다(아래 「초기화」와 회복 표시 메서드 참조).
//      ⚠️ 그래서 "피격 전용 컴포넌트"로 읽으면 안 된다.
//   공통 처리 흐름 (피격·회복 두 종류 모두 같다):
//   ① 표시 대상 오브젝트의 월드 좌표를 IEntityPositionProvider로 조회.
//   ② 오브젝트 풀에서 FloatingHpText를 꺼내 월드 좌표에 배치 후 애니메이션 재생.
//   ③ 애니메이션 완료 후 풀에 반환하여 재사용.
//   한 대상에는 숫자가 하나만 뜬다(2027-01-03). 숫자가 사라지기 전에 또 맞거나 회복하면 새로 만들지 않고
//   떠 있던 숫자를 새 HP 로 바꾼다. 옆 대상의 숫자와 자리가 겹치면 새 숫자를 그 위로 한 줄 올린다.
//
// [Phase 2 변경] 예전에는 GameEvents.OnEntityDamaged를 직접 구독해 "데미지 도착 즉시" 표시했다.
//   지금은 HitPresentationQueue가 공격자의 로컬 타격 프레임(OnAttackHit)에 맞춰 방출 시점에
//   ShowDamage()를 호출한다. 직접 구독을 제거해 "즉시 표시"와 "방출 시점 표시"의 이중 표시를 없앴다.
//
// 오브젝트 풀링 설명:
//   매번 Instantiate/Destroy를 하면 GC(가비지 컬렉션) 부하가 발생.
//   미리 10개를 만들어 두고 재사용하면 런타임 할당이 최소화됨.
//   풀이 비면 새로 Instantiate하되, 사용 후 파괴하지 않고 풀에 반환.
//
// 부착 위치 (2026-10-05, 스크립트 guid 로 씬·프리팹 전수 검색해 확인한 실측):
//   전투 씬의 루트에 이 컴포넌트만 붙은 전용 GameObject 가 하나 있다. 부모는 없다.
//   의존성은 Inspector 가 아니라 조합 루트가 Initialize() 인자로 넘겨 준다.
//   ⚠️ 특정 부모 아래에 있어야 하는 제약은 없다 — 월드 좌표를 직접 계산해 쓰기 때문이다.
//
// Presentation 레이어 — Application 이벤트 데이터 의존(피격 이벤트와 회복 이벤트 둘 다).
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UniRx;
using Hexiege.Application;
using Hexiege.Application.Combat.Sequencing;
using Hexiege.Domain;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 부유 HP 텍스트를 생성하는 스포너.
    /// 피격 텍스트는 외부(피격 연출 큐)가 표시 메서드를 불러 줄 때 그리고,
    /// 회복 텍스트는 이 클래스가 회복 이벤트를 직접 구독해 스스로 그린다.
    /// GameBootstrapper에서 Initialize()를 호출하여 의존성 주입.
    /// </summary>
    public class FloatingHpTextSpawner : MonoBehaviour
    {
        // ====================================================================
        // 의존성 (Initialize()에서 주입)
        // ====================================================================

        /// <summary>
        /// 로컬 화면에 그려지는 유닛/건물 좌표를 반환하는 프로바이더.
        /// Simulation용 IEntityPositionProvider와 분리하여 전투 계산 좌표를 변경하지 않는다.
        /// </summary>
        private IPresentationPoseProvider _presentationPoseProvider;

        /// <summary>
        /// 부유 텍스트 오브젝트들의 부모 컨테이너(월드 공간의 빈 GameObject).
        /// World Space TextMeshPro이므로 월드 좌표 기준으로 배치됨.
        /// </summary>
        private Transform _container;

        /// <summary>
        /// FloatingHpText 프리팹. 풀 생성 및 부족 시 추가 Instantiate에 사용.
        /// </summary>
        private FloatingHpText _prefab;

        // ====================================================================
        // 오브젝트 풀
        // ====================================================================

        /// <summary>
        /// 비활성 상태의 FloatingHpText 오브젝트 큐.
        /// Dequeue로 꺼내 사용, Enqueue로 반환.
        /// </summary>
        private readonly Queue<FloatingHpText> _pool = new Queue<FloatingHpText>();

        /// <summary> 지금 화면에 떠 있는 숫자들. 수가 적어서(많아야 수십 개) 처음부터 끝까지 훑는다. </summary>
        private readonly List<FloatingHpText> _active = new List<FloatingHpText>();

        /// <summary> 겹침을 피하려고 숫자를 위로 올리는 횟수의 한도. 더 올리면 어느 대상의 숫자인지 알기 어렵다. </summary>
        private const int MaxLiftSteps = 2;

        /// <summary> 초기 풀 크기. 게임 시작 시 미리 생성할 텍스트 오브젝트 수. </summary>
        private const int InitialPoolSize = 10;

        /// <summary>
        /// 피격 오브젝트 위쪽으로의 월드 공간 Y 오프셋.
        /// World Space 기반이므로 월드 단위(유닛 높이) 기준.
        /// </summary>
        [Tooltip("피격 오브젝트 머리 위쪽 시작 오프셋 (월드 Y 단위). 클수록 텍스트가 더 높은 위치에서 시작됨.")]
        [SerializeField] private float _yOffset = 1.2f;

        // ====================================================================
        // 팀별 텍스트 색상 (Inspector에서 조정 가능)
        // ====================================================================

        [Header("팀별 텍스트 색상")]

        [Tooltip("Blue 팀 엔티티가 피격당할 때 표시되는 텍스트 색상.")]
        [SerializeField] private Color _blueTeamColor = new Color(120f / 255f, 230f / 255f, 80f / 255f);

        [Tooltip("Red 팀 엔티티가 피격당할 때 표시되는 텍스트 색상.")]
        [SerializeField] private Color _redTeamColor = new Color(255f / 255f, 220f / 255f, 30f / 255f);

        [Tooltip("회복(힐)될 때 표시되는 텍스트 색상. 피격과 구분되는 치유 색상(기본: 청록/시안).")]
        [SerializeField] private Color _healColor = new Color(60f / 255f, 220f / 255f, 220f / 255f);

        /// <summary>OnEntityHealed 구독 해제용 Disposable. 재초기화/파괴 시 정리.</summary>
        private System.IDisposable _healedSubscription;
        private System.Func<bool> _waveOwnerReady;
        /// <summary>조합 루트에서 로컬 wave 소비자 준비 조건을 전달한다.</summary>
        public void SetWaveOwnerReady(System.Func<bool> ready) => _waveOwnerReady = ready;

        /// <summary>
        /// 확정 결과 표현기가 실제 HP 텍스트를 만들 수 있는지 사전에 확인하는 읽기 전용 상태다.
        /// 초기화되지 않은 스포너를 호출하고도 "표시 성공"으로 집계하는 일을 막는다.
        /// </summary>
        public bool IsReadyForDamagePresentation => _container != null && _prefab != null;

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// 스포너 초기화. GameBootstrapper에서 호출.
        /// 의존성 저장, 풀 사전 생성, 이벤트 구독을 순서대로 수행.
        /// </summary>
        /// <param name="presentationPoseProvider">유닛/건물 표현 좌표 제공자.</param>
        /// <param name="container">부유 텍스트가 배치될 월드 공간 부모 Transform.</param>
        /// <param name="prefab">FloatingHpText 프리팹.</param>
        public void Initialize(
            IPresentationPoseProvider presentationPoseProvider,
            Transform container,
            FloatingHpText prefab)
        {
            // 필수 의존성 null 체크. 비어 있는 채로 진행하면 결과가 인자마다 다르다.
            //   · 프리팹이 비면 풀 생성(CreateInstance())의 Instantiate 에서 예외가 난다.
            //   · 컨테이너나 좌표 제공자가 비면 예외는 나지 않지만, 표시 메서드 맨 앞의
            //     null 가드(또는 IsReadyForDamagePresentation)에 걸려 텍스트가 한 번도 뜨지 않는다
            //     (조용한 실패라서 더 찾기 어렵다).
            //
            // 🔴 2026-10-05 실측 정정 — 세 인자의 null 원인이 같지 않다.
            //    · 컨테이너와 프리팹: 조합 루트의 Inspector 슬롯에서 온다 → 배선 누락이 원인이다.
            //    · 좌표 제공자: Inspector 슬롯이 아니라 조합 루트가 코드에서 직접 만들어 넘긴다.
            //      → 이쪽이 null 이면 배선 문제가 아니라 "만들기 전에 이 초기화가 먼저 불린"
            //         순서 문제다. 종전 주석은 세 경우를 묶어 "Inspector 슬롯 미연결에서만 나온다"고
            //         적었는데 그 "~에서만"이 좌표 제공자에는 성립하지 않는다.
            //    ⚠️ 아래 경고 문구 자체는 이번에 고치지 않았다(문자열 리터럴 변경은 별도 승인 대상).
            //       그래서 그 문구는 여전히 Inspector 만 가리킨다 — 읽을 때 이 주석을 함께 볼 것.
            //    ⚠️ 2026-10-13 병합 — 이 주석이 가리키는 "좌표 제공자"는 main 쪽 작업에서
            //       표현 전용 제공자(IPresentationPoseProvider)로 바뀌었다. 전달 경로(조합 루트가
            //       코드에서 직접 만들어 넘긴다)는 그대로이므로 위 설명은 그 이름에도 그대로 성립한다.
            if (presentationPoseProvider == null || container == null || prefab == null)
            {
                // [개발] Warn + 개발.
                //   종전에는 더 높은 심각도(오류 수준)로 찍었으나 Warn 으로 낮췄다.
                //   (변경 이력으로 확인했다: 2026-08-18 의 로그 체계 이관 때, 엔진 기본 오류 로그 호출이
                //    지금의 게임 로그 경고 호출로 바뀌었다.)
                //   이 자리는 설정·순서 오류이고, LogRules 1.3 원칙 3 단서가 Warn + 개발로 낮추라고 규정한다.
                //   축 B ①: 배선이 빠졌다면 모든 기기에서 빠진 것이라 "플레이어 기기에서만"이 아니다.
                GameLog.Dev.Warn("UI", nameof(FloatingHpTextSpawner),
                                 "Initialize() 실패 — 필수 의존성이 null 이다. " +
                                 "GameBootstrapper Inspector 에서 모든 슬롯이 연결됐는지 확인해야 한다",
                                 $"PresentationPoseProviderNull={presentationPoseProvider == null}, " +
                                 $"ContainerNull={container == null}, PrefabNull={prefab == null}");
                return;
            }

            _presentationPoseProvider = presentationPoseProvider;
            _container = container;
            _prefab = prefab;

            // 풀 사전 생성: InitialPoolSize개를 미리 만들어 비활성 상태로 대기
            for (int i = 0; i < InitialPoolSize; i++)
            {
                FloatingHpText instance = CreateInstance();
                instance.gameObject.SetActive(false);
                _pool.Enqueue(instance);
            }

            // NOTE(Phase 2 — 축 3): 과거에는 여기서 GameEvents.OnEntityDamaged를 직접 구독하여
            //   데미지가 도착한 "즉시" HP 텍스트를 띄웠다. 이제는 HitPresentationQueue가
            //   공격자의 로컬 타격 프레임(OnAttackHit)에 맞춰 방출 시점에 ShowDamage()를 호출한다.
            //   → 직접 구독을 제거하여 "즉시 표시"와 "방출 시점 표시"가 중복되지 않게 한다(이중 표시 방지).
            //   피격 HP 텍스트 표시의 유일한 진입점은 이제 public ShowDamage() 뿐이다.
            //   (회복 텍스트는 아래 힐 표시 메서드가 따로 그린다 — 진입점이 둘이라는 뜻이 아니고,
            //    「피격」과 「회복」이 서로 다른 경로로 들어온다는 뜻이다.)

            // 힐(회복)은 피격과 달리 공격자 타격 프레임에 맞출 필요가 없다(파도가 아군에 닿는 서버 시각에 즉시 표시).
            //   따라서 HitPresentationQueue를 거치지 않고 여기서 OnEntityHealed를 직접 구독해 치유 텍스트를 띄운다.
            //   각 머신에서 정확히 1회 표시된다: 싱글=UseCase 1회 / 호스트=UseCase 1회 / 클라=NetworkHealthSync 재발행 1회.
            //   재초기화(맵 재로드)로 Initialize가 다시 불릴 수 있으므로, 기존 구독을 먼저 해제하고 재구독한다(중복 방지).
            _healedSubscription?.Dispose();
            _healedSubscription = GameEvents.OnEntityHealed.Subscribe(ShowHeal);
        }

        // ====================================================================
        // 표시 API (피격은 HitPresentationQueue가 방출 시점에 호출 · 회복은 이 클래스의 구독이 호출)
        // ====================================================================

        /// <summary>
        /// 피격 HP 텍스트를 표시한다. HitPresentationQueue가 피격 연출을 방출하는 시점에 호출한다.
        /// 피격 오브젝트의 월드 좌표에 직접 World Space 텍스트를 배치한다.
        /// 텍스트는 다른 월드 오브젝트(유닛, 건물)와 동일하게 줌에 비례해 커지고 작아진다.
        /// </summary>
        /// <param name="evt">피격 이벤트 데이터. Entity(피격 대상), CurrentHp, IsUnit 포함.</param>
        public void ShowDamage(EntityDamagedEvent evt)
        {
            TryShowDamage(evt);
        }

        /// <summary>
        /// 기존 피해 텍스트 표시 경로를 실행하고 풀 오브젝트의 Play 호출 성공 여부를 반환한다.
        /// false는 의존성/대상 위치 부재 등의 기존 조기 종료이며 화면 픽셀 가시성은 측정하지 않는다.
        /// </summary>
        public bool TryShowDamage(EntityDamagedEvent evt)
        {
            if (evt.Entity == null || _presentationPoseProvider == null) return false;

            // 피격 엔티티의 월드 좌표 조회 — IsUnit이면 유닛, 아니면 건물
            Vector3 worldPos = evt.IsUnit
                ? _presentationPoseProvider.GetUnitPosition(evt.Entity.Id)
                : _presentationPoseProvider.GetBuildingPosition(evt.Entity.Id);

            // Vector3.zero = GameObject가 이미 파괴된 경우 (소멸 후 이벤트 도달)
            if (worldPos == Vector3.zero) return false;

            return TryShowDamageAt(evt, worldPos);
        }

        /// <summary>
        /// 서버가 확정한 Impact 위치에 HP 텍스트를 표시한다. 피격 View가 이미 Despawn된
        /// 경우에도 확정 결과의 위치 증거를 사용할 수 있으며, 실제 풀/프리팹이 준비되지
        /// 않았다면 false를 반환해 호출자가 key를 소비하지 않게 한다.
        /// </summary>
        public bool TryShowDamageAt(EntityDamagedEvent evt, Vector3 worldPos)
        {
            if (evt.Entity == null) return false;
            return TryShowDamageAt(evt.CurrentHp, evt.Entity.Team, worldPos, TargetKey(evt.Entity.Id, evt.IsUnit));
        }

        /// <summary>
        /// C3 확정 결과의 self-contained 스냅샷만으로 피해 HP를 표시한다.
        /// 피해자 Domain/View가 이미 제거된 뒤에도 서버가 확정한 팀·결과 HP·Impact 위치는
        /// 변하지 않으므로, 별도 OnEntityDamaged 이벤트를 기다리지 않는다.
        /// </summary>
        /// <param name="targetKey"> 맞은 대상(<see cref="TargetKey"/>). 같은 대상의 숫자가 떠 있으면 그 숫자를 바꾼다. 0 이면 늘 새로 띄운다. </param>
        public bool TryShowDamageAt(int resultingHp, TeamId team, Vector3 worldPos, long targetKey = 0L)
        {
            if (resultingHp < 0 || !IsReadyForDamagePresentation
                || float.IsNaN(worldPos.x) || float.IsNaN(worldPos.y) || float.IsNaN(worldPos.z)
                || float.IsInfinity(worldPos.x) || float.IsInfinity(worldPos.y) || float.IsInfinity(worldPos.z))
                return false;

            // 피격 대상 팀에 따라 텍스트 색상 결정 — Blue=연두, Red=노랑, 그 외=흰색.
            //   팀별 두 색은 Inspector 직렬화 값이 정한다 — 아래 필드의 코드 기본값은
            //   씬에 저장된 값에 덮이므로, 실제 화면 색은 Game 씬의 이 컴포넌트에서 확인해야 한다.
            //   팀이 Blue/Red 둘 다 아닌 경우만 코드가 흰색으로 고정한다.
            //   ⚠️ 2026-10-13 병합 — 팀 값을 여기서 피격 이벤트에서 꺼내던 줄은 main 쪽 작업에서
            //      사라졌다. 지금은 호출자가 team 인자로 넘겨 준다(피해자가 이미 Despawn 된 뒤에도
            //      서버가 확정한 팀 값을 쓸 수 있어야 하기 때문이다).
            Color textColor = team switch
            {
                TeamId.Blue => _blueTeamColor,
                TeamId.Red  => _redTeamColor,
                _           => Color.white
            };

            // 남은 HP를 대상 머리 위에 표시
            ShowNumber(resultingHp, worldPos, textColor, targetKey);
            return true;
        }

        /// <summary>
        /// 회복(힐) 텍스트를 표시한다. GameEvents.OnEntityHealed 구독으로 회복 시점에 호출된다.
        /// 피격 텍스트와 오브젝트 풀·배치 로직을 그대로 재사용하되, 치유 색상(_healColor)으로 피격과 구분한다.
        /// 표시 문자열은 즉발/파도/HoT 완료 모두 "회복 후 현재 HP"로 통일한다
        /// (유닛 규칙 문서 「특수 공격 시스템 규칙」 절의 규칙 37 이 HoT 완료 텍스트의 값을 그렇게 정한다).
        ///
        /// 이 메서드는 회복 HP 텍스트만 표시한다. BloomFairy의 지속 힐 VFX는
        /// BloomHealEffectPresenter가 별도 채널 상태를 받아 EffectManager를 통해 재생한다.
        /// </summary>
        /// <param name="evt">회복 이벤트 데이터. Entity(회복 대상), CurrentHp 포함.</param>
        public void ShowHeal(EntityHealedEvent evt)
        {
            if (evt.WavePresentationKey.IsValid && UnitAttackDeliveryPolicy.OwnsNativePresentation(true,
                    _waveOwnerReady?.Invoke() == true, NetworkContext.ActiveCombatPipelineMode)) return;
            if (_presentationPoseProvider == null || _container == null) return;
            if (evt.Entity == null) return;

            // [힐 텍스트 정리 — 2026-07-19] 텍스트 억제 이벤트(HoT 틱 등)는 여기서 걸러 낸다.
            //   ShowText=false인 이벤트는 화면에 글자를 띄우려고 발행한 것이 아니라 HP 값을 올리고
            //   클라이언트에 동기화하기 위해 발행한 것이므로, 부유 텍스트는 그리지 않는다.
            //   HoT는 완료 시 ShowText=true 이벤트로 1회만 표시된다.
            //   ⚠️ 2026-10-05 실측 — 그런 이벤트를 내보내는 곳은 몇 군데로 닫혀 있지 않다.
            //      자연회복·HoT 틱 말고 물안개 힐의 "표시 주기가 아직 안 찬 틱"도
            //      같은 모양으로 내보낸다. 🔴 그래서 숫자나 이름 목록을 다시 적지 않는다 —
            //      발행처는 늘어날 수 있으므로 "표시를 원하지 않는 틱은 이 플래그를 끈다"는
            //      규칙만 기억하면 된다. 발행처를 알아야 할 때는 이 플래그를 끄고 발행하는
            //      자리를 그때그때 전수로 찾는다.
            if (!evt.ShowText) return;

            // 회복 엔티티의 월드 좌표 조회 — 유닛(파도 힐 · BloomFairy HoT 완료)과 건물(MistShrine 물안개 힐) 둘 다 대상이다.
            //   (자연회복은 텍스트 억제 이벤트라 위 ShowText 가드에서 이미 걸러져 이 줄에 오지 않는다.)
            //   IsUnit 분기 덕분에 건물 회복 텍스트도 신규 UI 없이 이 경로로 그대로 표시된다.
            //   근거 규칙 — 건물 규칙 문서의 「MistShrine 물안개 힐 시스템」 절에서 회복 텍스트 표시
            //   조건을 정한 조항이고, UI 쪽 단일 소스는 UI 규칙 문서의 「MistShrine 패널 UI」 절에서
            //   같은 내용을 정한 조항이다(두 문서가 같은 문장을 각각 들고 있다).
            //   ⚠️ 2026-10-05 — 종전에는 번호만 적어 두었는데, 두 문서의 절마다 규칙 번호가 1부터
            //      다시 시작해서 그 번호가 UI 문서에서는 전혀 다른 조항(아이콘 미제작)을 가리켰다.
            //      그래서 번호를 새 번호로 바꾸지 않고 문서명 + 절 이름으로 가리킨다.
            Vector3 worldPos = evt.IsUnit
                ? _presentationPoseProvider.GetUnitPosition(evt.Entity.Id)
                : _presentationPoseProvider.GetBuildingPosition(evt.Entity.Id);

            // Vector3.zero = GameObject가 이미 파괴된 경우
            if (worldPos == Vector3.zero) return;

            // 표시 문자열 결정:
            //   즉발/파도/HoT 완료 모두 동일하게 "회복 후 현재 HP"를 보여 준다(형식 통일 — 근거는 위 XML 요약의 유닛 규칙 37).
            //   HoT 완료도 여러 틱을 요약한 "+총량"이 아니라, 다른 힐과 같은 절대값(현재 HP)으로 표시한다.
            // 치유 색상으로 표시(피격과 구분).
            ShowNumber(evt.CurrentHp, worldPos, _healColor, TargetKey(evt.Entity.Id, evt.IsUnit));
        }

        /// <summary>사라진 피해자/공격자 조회 없이 확정 파도 스냅샷에서 치유 텍스트를 표시한다.</summary>
        public bool TryShowHealAt(int hp, Vector3 position, long targetKey = 0L)
        {
            if (hp < 0 || !IsReadyForDamagePresentation || !WavePresentationSpawn.Finite(position)) return false;
            ShowNumber(hp, position, _healColor, targetKey);
            return true;
        }

        // ====================================================================
        // 숫자 놓기 (피격 · 회복 공통)
        // ====================================================================

        /// <summary> 대상 하나를 가리키는 값. 유닛과 건물의 번호가 같을 수 있어 종류를 함께 넣는다. 0 은 「모름」이라 나오지 않는다. </summary>
        public static long TargetKey(int id, bool isUnit) => id < 0 ? 0L : id * 2L + (isUnit ? 2L : 1L);

        /// <summary>
        /// 숫자 하나를 대상 머리 위에 띄운다.
        /// 같은 대상의 숫자가 아직 떠 있으면 그 숫자를 새 HP 로 바꾼다 — 빠르게 맞아도 숫자가 겹쳐 쌓이지 않는다.
        /// </summary>
        private void ShowNumber(int hp, Vector3 worldPos, Color color, long targetKey)
        {
            Vector3 basePos = worldPos + Vector3.up * _yOffset;
            Camera cam = Camera.main;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;

            FloatingHpText text = FindActive(targetKey);
            if (text != null)
            {
                // 이미 정한 자리를 지킨다. 맞을 때마다 자리를 다시 고르면 두 숫자가 번갈아 뛴다.
                text.Play($"{hp}", basePos + up * text.Lift, color: color);
                return;
            }

            text = GetFromPool();
            text.transform.SetParent(_container, false);
            text.TargetKey = targetKey;
            text.Lift = 0f;
            text.Play($"{hp}", basePos, color: color);

            // 글자를 넣은 뒤라야 폭을 알 수 있다. 옆 대상의 숫자와 겹치면 위로 올려 다시 놓는다.
            text.Lift = cam != null ? LiftToClear(text, basePos, cam.transform.right, up) : 0f;
            if (text.Lift > 0f) text.Play($"{hp}", basePos + up * text.Lift, color: color);
            _active.Add(text);
        }

        private FloatingHpText FindActive(long targetKey)
        {
            if (targetKey == 0L) return null;
            foreach (FloatingHpText text in _active)
                if (text != null && text.TargetKey == targetKey) return text;
            return null;
        }

        /// <summary> 떠 있는 다른 숫자와 화면에서 겹치지 않으려면 얼마나 올려야 하는가(화면 위쪽 방향, 월드 단위). </summary>
        private float LiftToClear(FloatingHpText text, Vector3 basePos, Vector3 right, Vector3 up)
        {
            Vector2 size = text.Size;
            float lift = 0f;
            for (int step = 0; step < MaxLiftSteps; step++)
            {
                bool moved = false;
                foreach (FloatingHpText other in _active)
                {
                    if (other == null || other == text || !other.IsReadable) continue;
                    Vector2 otherSize = other.Size;
                    Vector3 gap = other.transform.position - basePos;
                    if (Mathf.Abs(Vector3.Dot(gap, right)) >= (size.x + otherSize.x) * 0.5f) continue;
                    float lineHeight = (size.y + otherSize.y) * 0.5f;
                    float otherY = Vector3.Dot(gap, up);
                    if (Mathf.Abs(otherY - lift) >= lineHeight) continue;
                    lift = otherY + lineHeight;
                    moved = true;
                }
                if (!moved) break;
            }
            return Mathf.Clamp(lift, 0f, size.y * MaxLiftSteps);
        }

        // ====================================================================
        // 오브젝트 풀 관리
        // ====================================================================

        /// <summary>
        /// 풀에서 FloatingHpText 하나를 꺼냄.
        /// 풀이 비어있으면 새로 Instantiate하여 반환.
        /// </summary>
        /// <returns>사용 가능한 FloatingHpText 인스턴스.</returns>
        private FloatingHpText GetFromPool()
        {
            if (_pool.Count > 0)
            {
                return _pool.Dequeue();
            }

            // 풀이 비었으면 새로 생성
            return CreateInstance();
        }

        /// <summary>
        /// 사용 완료된 FloatingHpText를 풀에 반환.
        /// FloatingHpText의 OnComplete에서 콜백으로 호출됨.
        /// </summary>
        /// <param name="text">반환할 FloatingHpText 인스턴스.</param>
        private void ReturnToPool(FloatingHpText text)
        {
            if (text == null) return;
            _active.Remove(text);
            text.TargetKey = 0L;
            text.gameObject.SetActive(false);
            _pool.Enqueue(text);
        }

        /// <summary>
        /// FloatingHpText 인스턴스를 프리팹에서 생성하고 풀 반환 콜백을 설정.
        /// </summary>
        /// <returns>생성된 FloatingHpText 인스턴스.</returns>
        private FloatingHpText CreateInstance()
        {
            FloatingHpText instance = Instantiate(_prefab, _container);
            instance.SetReturnCallback(ReturnToPool);
            return instance;
        }

        /// <summary>
        /// 파괴 시 OnEntityHealed 구독을 해제하여 누수를 방지한다.
        /// </summary>
        private void OnDestroy()
        {
            _healedSubscription?.Dispose();
            _healedSubscription = null;
        }
    }
}
