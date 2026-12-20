// ============================================================================
// NetworkUpgradeController.cs
// 네트워크 모드에서 연구소 유닛 강화(연구) 요청을 서버로 중계하고,
// 완료된 강화 레벨을 양 클라이언트에 동기화한다.
//
// 흐름(GameSystemRules_Upgrade.md 규칙 8·9):
//   1. 클라이언트 UI → RequestResearch(group, stat, buildingId, team)
//        → RequestResearchServerRpc(...)
//   2. 서버: 팀 소유권·최대레벨·진행중·골드 검증 → UnitUpgradeUseCase.TryStartResearch()
//        - 실패: 요청 클라에게만 ResearchFailedClientRpc(토스트).
//        - 성공: 요청 클라에게만 ResearchStartedClientRpc(진행 UI 표시 — 진행 상태는 소유 클라만).
//   3. 서버: 매 서버 틱 UnitUpgradeUseCase.TickResearch() (NetworkCombatController가 구동)
//        → 완료 시 OnResearchCompleted 훅 발화 →
//   4. 서버: ResearchLevelClientRpc(team, group, stat, level)를 **양 클라 브로드캐스트**
//        (완료 효과는 양쪽에 적용되어야 한다 — 상대 강화 유닛이 내 화면에서도 올바른 데미지를 내야 하므로).
//      클라이언트는 UnitUpgradeUseCase.SetLevel로 레벨을 반영.
//
//   ※ 3번의 OnResearchCompleted 구독은 스폰 시 1차로 시도하되, 스폰 레이스(서비스 미등록)로
//     놓쳤을 경우 첫 연구 착수 요청(RequestResearchServerRpc) 시점에 EnsureUpgradeSubscription()이
//     복구한다. 구독이 끊기면 완료 브로드캐스트만 통째로 죽는 비대칭 손상이 나기 때문이다.
//
// 배치(사용자 Unity 작업):
//   씬에 빈 GameObject "NetworkUpgradeController" 생성 → NetworkObject + 이 스크립트 부착.
//   NetworkManager의 씬 오브젝트(자동 스폰)로 설정. GameBootstrapper._networkUpgradeController에 연결.
//
// 아키텍처: Infrastructure 레이어 — NetworkBehaviour 허용. RPC 접미사 ServerRpc/ClientRpc 준수.
//   Application(UnitUpgradeUseCase)은 Netcode를 모르며, 이 컨트롤러가 구동/브로드캐스트한다(의존성 역전).
// ============================================================================

using System;
using Unity.Netcode;
using UnityEngine;
using Hexiege.Domain;
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 연구소 유닛 강화(연구) 네트워크 컨트롤러.
    /// 클라이언트 연구 요청을 서버에서 검증·착수하고, 완료 레벨을 양 클라이언트에 동기화한다.
    /// </summary>
    public class NetworkUpgradeController : NetworkBehaviour
    {
        /// <summary> 게임 서비스 참조. UseCase 접근용(IGameServices로 추상화). </summary>
        private IGameServices _services;

        // OnResearchCompleted 구독 핸들러 참조(해제용). 서버에서만 구독한다.
        private Action<TeamId, UpgradeGroup, UnitUpgradeStat, int> _completedHandler;

        // ====================================================================
        // 생명주기
        // ====================================================================

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // 스폰 시점에 1차 캐시. 아직 GameServicesLocator 등록 전이면 null 일 수 있는데,
            // 그 경우 이후 RPC 처리에서 ResolveServices()가 지연 재조회로 복구한다(스폰 레이스 방지).
            if (ResolveServices() == null)
            {
                // [운영] 축 A=Warn / 축 B=운영 — 배치 1-A 와 같은 사건이므로 같은 키를 쓴다.
                //   축 A: 여기서 return 하지 않고 EnsureUpgradeSubscription() 이 첫 착수 요청 시 구독을 복구하며,
                //         ServerRpc 처리 경로도 ResolveServices() 로 지연 재조회하여 요청 자체는 계속 처리된다 → Warn.
                //   축 B: NGO 스폰 타이밍은 회선 상태에 좌우돼 플레이어 기기에서만 어긋날 수 있고(①),
                //         플레이어에게 알리는 경로가 없다(②) → 운영.
                //   ※ 판정 확정(2026-08-18): 과거에는 이 자리 바로 아래에서 조기 종료해 완료 훅 구독이 통째로
                //     날아갔기 때문에 "축 A 를 Error 로 올릴 여지가 있다"는 잠정 판정이 붙어 있었다. 조기 종료를
                //     걷어내고 복구 경로(EnsureUpgradeSubscription)를 만들면서 그 전제가 사라졌으므로,
                //     NetworkSkillController 와 완전히 같은 상황이 되어 Warn + 운영 으로 확정한다.
                GameLog.Ops.Warn(LogEvent.NetworkControllerSpawnedWithoutGameServices,
                                 "Network", nameof(NetworkUpgradeController),
                                 "스폰 시점에 IGameServices 를 얻지 못했다 — 사용 시점 재조회로 복구를 시도한다",
                                 $"IsServer={IsServer}");
            }

            // 서버만 완료 훅을 구독하여 양 클라 브로드캐스트를 트리거한다.
            // (클라이언트는 브로드캐스트를 받는 쪽이므로 구독하지 않는다.)
            //   스폰 레이스로 services 가 아직 null 이면 여기선 건너뛰고,
            //   첫 착수 요청(RequestResearchServerRpc) 시 EnsureUpgradeSubscription 이 복구한다.
            EnsureUpgradeSubscription();

            // [개발] 스폰 진입 흔적 → Info / 개발.
            GameLog.Dev.Info("Network", nameof(NetworkUpgradeController), "네트워크 스폰", $"IsServer={IsServer}");
        }

        public override void OnNetworkDespawn()
        {
            // 구독 해제(재경기/씬 전환 시 중복 구독 방지).
            //   _completedHandler 가 null 이 아니라는 것은 EnsureUpgradeSubscription 이 서비스를 얻은 뒤에만
            //   대입했다는 뜻이므로, _services 는 이 시점에 항상 null 이 아니다. 그래도 방어적으로 ?. 를 쓴다.
            //   _completedHandler = null 은 분기 안에서 항상 수행되어, 다음 스폰 때 멱등 가드가 재구독을 허용한다.
            if (_completedHandler != null)
            {
                UnitUpgradeUseCase upgrade = _services?.GetUpgradeUseCase();
                if (upgrade != null) upgrade.OnResearchCompleted -= _completedHandler;
                _completedHandler = null;
            }
            base.OnNetworkDespawn();
        }

        /// <summary>
        /// IGameServices 를 지연 해석한다.
        ///
        /// 왜 필요한가(핵심):
        ///   _services 는 OnNetworkSpawn 에서 1회만 캐시된다. 그런데 이 컨트롤러가
        ///   GameServicesLocator.Register(GameBootstrapper) 보다 먼저 스폰되면(씬 오브젝트 스폰 레이스)
        ///   _services 가 null 로 굳어 버린다. 그러면 특히 클라이언트에서 완료 브로드캐스트
        ///   (ResearchLevelClientRpc)가 _services 의존 때문에 조기 반환되어, 레벨 반영과
        ///   OnUpgradeChanged 발행이 누락된다 → 소유 클라의 연구 패널이 진행 레이어에 갇힌다(버그 B / 멀티 자연회복).
        ///   착수 알림(ResearchStartedClientRpc)·취소 알림(ResearchCanceledClientRpc)은 GameEvents 를
        ///   직접 발행해 _services 의존이 없으므로 정상 동작하는데, 완료만 _services 를 타서 비대칭으로 깨졌던 것.
        ///
        /// 따라서 캐시가 null 이면 사용 시점(연구 완료는 게임 시작 후 최소 15초 뒤이므로 이미 등록됨)에
        /// GameServicesLocator.Current 로 재조회해 복구한다.
        /// </summary>
        private IGameServices ResolveServices()
        {
            if (_services == null) _services = GameServicesLocator.Current;
            return _services;
        }

        /// <summary>
        /// 서버에서 UnitUpgradeUseCase.OnResearchCompleted 구독을 보장한다(멱등 = 몇 번 불러도 구독은 1개).
        ///
        /// 왜 필요한가(초급자용 설명):
        ///   이 구독이 없으면 서버는 "연구가 끝났다"는 사실을 알고도 그것을 양 클라이언트에 알리는
        ///   ResearchLevelClientRpc 를 발신하지 못한다. 서버 쪽 레벨은 정상적으로 올라가므로 전투 판정은
        ///   멀쩡하지만, 순수 클라이언트 화면에서는 연구가 영원히 끝나지 않는 것처럼 보인다.
        ///   그런데 구독을 거는 자리는 OnNetworkSpawn 한 곳뿐이라, 스폰 레이스로 한 번 놓치면
        ///   그 판이 끝날 때까지 두 번 다시 시도되지 않았다(이번 수정 이전의 버그).
        ///   → 그래서 스폰 시 1차 시도 + 첫 착수 ServerRpc 에서 2차 복구, 두 번 시도한다.
        ///
        /// 가드 3겹:
        ///   1) !IsServer     — 구독은 서버만 한다(클라이언트는 브로드캐스트를 받는 쪽).
        ///   2) 핸들러 보유 여부 — 이미 구독했으면 즉시 빠져나가 중복 구독(= 완료 2회 브로드캐스트)을 막는다.
        ///   3) upgrade null  — 아직 서비스를 못 얻었으면 아무것도 하지 않고, 다음 호출 기회에 다시 시도한다.
        /// </summary>
        private void EnsureUpgradeSubscription()
        {
            if (!IsServer || _completedHandler != null) return;
            UnitUpgradeUseCase upgrade = ResolveServices()?.GetUpgradeUseCase();
            if (upgrade == null) return;
            _completedHandler = OnResearchCompletedOnServer;
            upgrade.OnResearchCompleted += _completedHandler;
        }

        // ====================================================================
        // 외부 호출용 래퍼 — Presentation(ResearchPanelUI)에서 사용
        // ====================================================================

        /// <summary>
        /// 연구 착수 요청 — UI 래퍼. 실제로는 RequestResearchServerRpc로 위임된다.
        /// </summary>
        /// <param name="group">강화 그룹(Regen은 그룹 무시).</param>
        /// <param name="stat">강화 스탯.</param>
        /// <param name="buildingId">착수한 연구소 건물 Id.</param>
        /// <param name="team">요청 팀.</param>
        public void RequestResearch(UpgradeGroup group, UnitUpgradeStat stat, int buildingId, TeamId team)
        {
            // [2026-11-26 인게임 이탈 판정 — U-5 · Plan 3절 7단계, 2차 방어] 연결 지연·판정 중이면 요청을 보내지 않는다.
            //   지연 덮개가 1차로 터치를 막지만, 덮개가 뜨기 직전에 열려 있던 경로 등으로 여기까지 오면 서버로 보내지 않고 끝낸다.
            //   🔴 「반영하지 않고 재전송하지 않는다」(U-5) — 나중에 다시 보내는 대기열을 두지 않는다. 막은 사실은 CommandBlocked 로그로 남는다.
            if (InGameLinkWatch.TryBlockPlayerCommand(nameof(RequestResearch))) return;
            // [2026-11-26 2차 — 사양 ④] 조작 처리 확인 진단 — 차단 검사를 통과해 「실제로 보내는」 조작만 기록한다(CommandSent).
            //   Client 면 이 안에서 「조작 도장」(번호 · 보낸 시각)을 Host 로 먼저 보낸다. 진단 전용 — 실패해도 아래 RPC 는 그대로 나간다.
            InGameLinkWatch.NoteCommandSent(nameof(NetworkUpgradeController), nameof(RequestResearch));

            RequestResearchServerRpc((int)group, (int)stat, buildingId, (int)team);
        }

        /// <summary>
        /// 연구 취소 요청 — UI 래퍼(진행 본문의 [취소] 버튼). 실제로는 RequestCancelResearchServerRpc로 위임된다.
        /// 건물은 유지하고, 해당 연구소가 진행 중인 연구만 중단·환불한다.
        /// </summary>
        /// <param name="buildingId">연구를 취소할 연구소 건물 Id.</param>
        /// <param name="team">요청 팀.</param>
        public void RequestCancelResearch(int buildingId, TeamId team)
        {
            // [2026-11-26 인게임 이탈 판정 — U-5 · Plan 3절 7단계, 2차 방어] 연결 지연·판정 중이면 요청을 보내지 않는다.
            //   지연 덮개가 1차로 터치를 막지만, 덮개가 뜨기 직전에 열려 있던 경로 등으로 여기까지 오면 서버로 보내지 않고 끝낸다.
            //   🔴 「반영하지 않고 재전송하지 않는다」(U-5) — 나중에 다시 보내는 대기열을 두지 않는다. 막은 사실은 CommandBlocked 로그로 남는다.
            if (InGameLinkWatch.TryBlockPlayerCommand(nameof(RequestCancelResearch))) return;
            // [2026-11-26 2차 — 사양 ④] 조작 처리 확인 진단 — 차단 검사를 통과해 「실제로 보내는」 조작만 기록한다(CommandSent).
            //   Client 면 이 안에서 「조작 도장」(번호 · 보낸 시각)을 Host 로 먼저 보낸다. 진단 전용 — 실패해도 아래 RPC 는 그대로 나간다.
            InGameLinkWatch.NoteCommandSent(nameof(NetworkUpgradeController), nameof(RequestCancelResearch));

            RequestCancelResearchServerRpc(buildingId, (int)team);
        }

        // ====================================================================
        // ServerRpc — 클라이언트 → 서버
        // ====================================================================

        /// <summary>
        /// 연구 착수 요청. 서버가 팀 소유권·골드·진행중·최대레벨을 검증하고 타이머를 시작한다.
        /// RequireOwnership=false: 어느 클라이언트든 호출 가능(팀 검증은 내부에서 수행).
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void RequestResearchServerRpc(int groupInt, int statInt, int buildingId, int teamIndex,
            ServerRpcParams rpcParams = default)
        {
            // [2026-11-26 2차 — 사양 ④] 조작 처리 확인 진단 — Host 가 이 요청을 처리하기 시작한 순간(CommandApplied).
            //   보낸 쪽 CommandSent 와 같은 번호(Seq)로 짝을 맞춰 「보낸 뒤 몇 ms 만에 처리됐나 · 처리 당시 연결 상태」를 남긴다.
            //   진단 전용 — 아래 검증 · 처리는 한 글자도 바뀌지 않는다. 감시기가 없으면(에디터 검증 도구 등) 아무것도 하지 않는다.
            InGameLinkWatch.NoteCommandApplied(nameof(NetworkUpgradeController), nameof(RequestResearch), rpcParams.Receive.SenderClientId);

            ulong senderClientId = rpcParams.Receive.SenderClientId;

            IGameServices services = ResolveServices();
            if (services == null)
            {
                SendResearchFailed(senderClientId, "서버 초기화 오류");
                return;
            }

            // 완료 훅 구독 보장(스폰 레이스로 OnNetworkSpawn 에서 놓쳤을 경우 여기서 복구).
            //   반드시 TryStartResearch(= 연구 착수 → 이후 완료 이벤트를 낳는 지점) 전에 구독돼 있어야
            //   완료 브로드캐스트가 유실되지 않는다. 두 번째 호출부터는 멱등 가드에서 즉시 빠져나온다.
            //   취소 ServerRpc 에는 넣지 않는다 — 취소가 도달했다는 것은 이미 이 착수 경로를 지났다는 뜻이라
            //   그 자리에서는 언제나 아무 일도 하지 않기 때문이다.
            EnsureUpgradeSubscription();

            UnitUpgradeUseCase upgrade = services.GetUpgradeUseCase();
            ResourceUseCase resource = services.GetResource();
            if (upgrade == null || resource == null)
            {
                SendResearchFailed(senderClientId, "맵 로드 중");
                return;
            }

            var group = (UpgradeGroup)groupInt;
            var stat = (UnitUpgradeStat)statInt;
            var team = (TeamId)teamIndex;

            // 팀 소유권 검증: 발신자 배정 팀과 일치해야 함.
            TeamId expectedTeam = LocalPlayerTeam.TeamOfClientOnHost(senderClientId, NetworkManager.LocalClientId); // [2026-12-17 1-2] 배정 팀 조회
            if (team != expectedTeam)
            {
                SendResearchFailed(senderClientId, "팀 불일치");
                return;
            }

            // 요청 인수만 믿지 않고 서버의 실제 연구소 생존·종류·소유 팀을 확인한다.
            if (!IsOwnedLiveResearchBuilding(services, buildingId, expectedTeam))
            {
                RefactoringResearchRejected("Start", services, buildingId, expectedTeam);
                SendResearchFailed(senderClientId, "연구 불가");
                return;
            }

            // 서버 권위: 검증 + 골드 차감 + 타이머 시작(내부에서 최대레벨/진행중/골드 검증).
            bool started = upgrade.TryStartResearch(team, group, stat, buildingId, resource);
            if (!started)
            {
                SendResearchFailed(senderClientId, "연구 불가");
                return;
            }

            // 성공: 요청 클라에게만 진행 상태(트랙·타이머) 전송(진행 UI는 소유 클라만 — 규칙 8).
            //   착수 직후 _active에 기록된 전체 시간을 읽어 보낸다. buildingId도 함께 보내
            //   클라가 "이 연구소가 연구 중"임을 알고 진행 레이어로 전환할 수 있게 한다.
            upgrade.TryGetProgress(team, group, stat, out _, out float total);

            // [개발] 축 A=Info / 축 B=개발 — 연구 흐름의 첫 지점(착수 성공)을 남긴다.
            //   축 A: 정상적으로 성공한 흐름이라 Info.
            //   축 B: 에디터 2인 구성(host + client)으로 그대로 재현되므로 ① "플레이어 기기에서만?" 이 아니오 → 개발.
            //   선례: 메모리 판정표의 "스폰/구독완료/성공 통보 → Info / 개발" 행과 같은 부류다.
            //
            //   ⚠️ TotalSeconds 를 float 그대로 넣지 않고 정수로 반올림하는 이유(LogRules 1.4):
            //      float 를 문자열로 만들면 실행 환경의 문화권(culture)에 따라 소수 구분자가 '.' 이 아니라
            //      ',' 가 될 수 있다. 그러면 같은 키의 값 표기가 기기마다 갈리고,
            //      로그 라인의 필드 구분자(", ")와도 헷갈릴 여지가 생긴다.
            //      연구 시간은 초 단위 정수면 충분하므로 애초에 그 위험이 없는 형태로 고정한다.
            GameLog.Dev.Info("Network", nameof(NetworkUpgradeController), "서버: 연구 착수 성공",
                             $"ClientId={senderClientId}, Team={team}, Group={group}, Stat={stat}, " +
                             $"BuildingId={buildingId}, TotalSeconds={Mathf.RoundToInt(total)}");

            SendResearchStarted(senderClientId, groupInt, statInt, buildingId, total);
        }

        // ====================================================================
        // ServerRpc — 연구 취소(건물 유지)
        // ====================================================================

        /// <summary>
        /// 연구 취소 요청. 서버가 팀 소유권을 검증하고, 해당 연구소가 진행 중인 연구를
        /// 중단·환불한다(건물은 유지). 성공 시 요청 클라에게 취소를 통지해 진행 표시를 정리한다.
        /// RequireOwnership=false: 어느 클라이언트든 호출 가능(팀 검증은 내부에서 수행).
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void RequestCancelResearchServerRpc(int buildingId, int teamIndex,
            ServerRpcParams rpcParams = default)
        {
            // [2026-11-26 2차 — 사양 ④] 조작 처리 확인 진단 — Host 가 이 요청을 처리하기 시작한 순간(CommandApplied).
            //   보낸 쪽 CommandSent 와 같은 번호(Seq)로 짝을 맞춰 「보낸 뒤 몇 ms 만에 처리됐나 · 처리 당시 연결 상태」를 남긴다.
            //   진단 전용 — 아래 검증 · 처리는 한 글자도 바뀌지 않는다. 감시기가 없으면(에디터 검증 도구 등) 아무것도 하지 않는다.
            InGameLinkWatch.NoteCommandApplied(nameof(NetworkUpgradeController), nameof(RequestCancelResearch), rpcParams.Receive.SenderClientId);

            ulong senderClientId = rpcParams.Receive.SenderClientId;

            IGameServices services = ResolveServices();
            if (services == null) return;

            UnitUpgradeUseCase upgrade = services.GetUpgradeUseCase();
            ResourceUseCase resource = services.GetResource();
            if (upgrade == null || resource == null) return;

            var team = (TeamId)teamIndex;

            // 팀 소유권 검증: 발신자 배정 팀과 일치해야 함.
            TeamId expectedTeam = LocalPlayerTeam.TeamOfClientOnHost(senderClientId, NetworkManager.LocalClientId); // [2026-12-17 1-2] 배정 팀 조회
            if (team != expectedTeam) return;

            // 다른 팀의 연구소나 파괴된 건물 ID로 연구를 취소할 수 없게 한다.
            if (!IsOwnedLiveResearchBuilding(services, buildingId, expectedTeam))
            {
                RefactoringResearchRejected("Cancel", services, buildingId, expectedTeam);
                return;
            }

            // 서버 권위: 취소 + 골드 100% 환불(NetworkResourceSync가 클라에 골드 반영).
            bool canceled = upgrade.CancelResearchByBuilding(buildingId, resource);
            if (!canceled) return;

            // 요청 클라의 로컬 진행 표시를 정리하도록 통지(소유 클라만 진행 표시를 갖는다).
            SendResearchCanceled(senderClientId, teamIndex);
        }

        /// <summary>
        /// 서버에 남아 있는 살아 있는 연구소가 요청자의 팀 소유인지 확인한다.
        /// 연구 착수와 수동 취소가 동일한 건물 권위 조건을 사용하도록 한곳에서 판정한다.
        /// </summary>
        private static bool IsOwnedLiveResearchBuilding(IGameServices services, int buildingId, TeamId expectedTeam)
        {
            BuildingData building = services.GetBuildingPlacement()?.GetBuilding(buildingId);
            return building != null && building.IsAlive
                && building.Type == BuildingType.Research && building.Team == expectedTeam;
        }

        // ====================================================================
        // ClientRpc — 서버 → 클라이언트
        // ====================================================================

        // 완료 레벨 — 양 클라 브로드캐스트(효과 양쪽 적용).
        private void OnResearchCompletedOnServer(TeamId team, UpgradeGroup group, UnitUpgradeStat stat, int level)
        {
            // [개발] 축 A=Info / 축 B=개발 — 연구 흐름에서 가장 중요한 지점이다.
            //   이 줄이 필요한 이유(초급 개발자용 설명):
            //     이 메서드는 "서버에서 연구가 끝났다" 는 사실을 양 클라이언트에 알리는 유일한 자리다.
            //     여기가 실행되지 않으면 서버 쪽 레벨만 올라가고, 순수 클라이언트 화면에서는
            //     연구가 영원히 끝나지 않는 것처럼 보인다(= 완료 브로드캐스트 유실 버그).
            //     직전 작업에서 그 버그를 고쳤는데, 이 자리에 로그가 한 줄도 없어
            //     "정말 발신되었는가" 를 로그로 확인할 방법이 없었다. 그래서 발신 직전에 남긴다.
            //   축 A: 정상 흐름의 성공 통보라 Info.
            //   축 B: 에디터 2인 구성으로 그대로 재현되므로 개발.
            GameLog.Dev.Info("Network", nameof(NetworkUpgradeController), "서버: 연구 완료 — 레벨 브로드캐스트",
                             $"Team={team}, Group={group}, Stat={stat}, Level={level}");

            ResearchLevelClientRpc((int)team, (int)group, (int)stat, level);
        }

        /// <summary>
        /// 완료된 강화 레벨을 모든 클라이언트에 반영(브로드캐스트). 서버는 이미 반영됨 → 스킵.
        ///
        /// 버그 수정(완료 후 진행 레이어→매트릭스 복귀 실패 / 멀티 자연회복 미완료·취소불가):
        ///   과거에는 _services 가 null(스폰 레이스)이면 여기서 조기 반환하여 SetLevel(→OnUpgradeChanged)이
        ///   누락되었고, 소유 클라의 연구 패널이 진행 레이어에 갇혔다(그 사이 서버는 이미 완료 → 이후 취소도 불가).
        ///   착수/취소 알림은 GameEvents 를 직접 발행해 정상 동작했으나 완료만 _services 를 타서 비대칭으로 깨졌다.
        ///   → (1) ResolveServices()로 서비스를 지연 재조회하여 레벨을 정상 반영하고,
        ///     (2) 서비스가 끝내 null 이어도 UI 가 갇히지 않도록 완료를 직접 통지(OnUpgradeChanged)한다.
        /// </summary>
        [ClientRpc]
        private void ResearchLevelClientRpc(int teamIndex, int groupInt, int statInt, int level)
        {
            // ⚠️ 아래 두 로그는 반드시 이 가드 **뒤**에 둔다(LogRules 1.14 금지 9 — 같은 사건 두 곳 로깅 금지).
            //   host 는 서버이자 클라이언트라 이 ClientRpc 도 자기 자신에게 도착한다.
            //   가드 앞에 로그를 두면 host 에서는 "서버: 연구 완료 — 레벨 브로드캐스트" 와
            //   여기의 클라이언트 로그가 **같은 사건인데 한 파일에 두 줄**로 남아 집계가 두 배가 된다.
            //   가드 뒤에 두면 순수 클라이언트에서만 찍히므로 중복이 원리적으로 생길 수 없다.
            if (IsServer) return; // 서버는 TickResearch에서 이미 레벨을 올렸다.

            var team = (TeamId)teamIndex;
            var group = (UpgradeGroup)groupInt;
            var stat = (UnitUpgradeStat)statInt;

            // 서비스 지연 해석(스폰 레이스로 _services가 null일 수 있음).
            UnitUpgradeUseCase upgrade = ResolveServices()?.GetUpgradeUseCase();
            if (upgrade != null)
            {
                // SetLevel 내부에서 진행 레코드 제거 + OnUpgradeChanged 발행
                //   → 소유 클라의 연구 패널이 진행 레이어를 비우고 매트릭스로 복귀한다.
                upgrade.SetLevel(team, group, stat, level);

                // [개발] 축 A=Info / 축 B=개발 — 클라이언트가 완료 레벨을 실제로 반영했다는 증거.
                //   서버의 "레벨 브로드캐스트" 줄과 짝을 이뤄, 완료 사실이 상대 화면까지 도달했는지 확인한다.
                //   축 B: 에디터가 client 인 회차에서 그대로 재현되므로 개발.
                GameLog.Dev.Info("Network", nameof(NetworkUpgradeController), "클라이언트: 강화 레벨 반영",
                                 $"Team={team}, Group={group}, Stat={stat}, Level={level}");
            }
            else
            {
                // 서비스 미해결 시에도 UI 가 진행 레이어에 갇히지 않도록 완료를 직접 통지한다
                //   (취소 통지 ResearchCanceledClientRpc 와 동일한 안전장치 — 서비스 의존 없음).
                GameEvents.OnUpgradeChanged.OnNext(team);

                // [운영] 축 A=Warn / 축 B=운영 — 기존 키 ClientRpcGameServicesMissing 을 **재사용**한다.
                //   축 A(복구되었나?): 바로 위에서 OnUpgradeChanged 를 직접 발행해 UI 가 진행 레이어에
                //     갇히지 않도록 복구했다. 다만 강화 레벨 자체는 이 클라이언트에 반영되지 않았다 → Warn.
                //   축 B①(플레이어 기기에서만?): 이 분기에 들어가는 조건은 NGO 스폰 레이스이고,
                //     그것은 회선 상태에 좌우돼 플레이어 기기에서만 어긋난다 → 예.
                //   축 B②(다른 기록으로 대체 불가?): 레벨이 반영되지 않았는데 UI 는 완료로 보이므로
                //     화면상 정상과 구분되지 않는다. 이 로그 말고는 흔적이 없다 → 예. 따라서 운영.
                //
                //   ⚠️ 새 키를 만들지 않는 이유(LogRules 1.5 신설 기준):
                //      "ClientRpc 안에서 서비스를 얻지 못해 서버 상태가 이 클라이언트에 반영되지 않았다" 는
                //      이미 ClientRpcGameServicesMissing 이 담고 있는 사건이고 조치도 같다
                //      (스폰 순서·조합 루트 등록 시점 점검). 신설 기준 두 가지를 모두 충족하지 못한다.
                GameLog.Ops.Warn(LogEvent.ClientRpcGameServicesMissing,
                                 "Network", nameof(NetworkUpgradeController),
                                 "클라이언트: 서비스를 얻지 못해 레벨 반영 없이 완료만 통지했다",
                                 $"Team={team}, Group={group}, Stat={stat}, Level={level}");
            }
        }

        // 진행 시작 알림 — 요청 클라에게만.
        private void SendResearchStarted(ulong targetClientId, int groupInt, int statInt, int buildingId, float total)
        {
            ClientRpcParams p = new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { targetClientId } }
            };
            ResearchStartedClientRpc(groupInt, statInt, buildingId, total, p);
        }

        /// <summary>
        /// 연구 착수 성공을 요청 클라에게만 알린다(진행 UI 표시용). 서버(호스트)는 로컬 상태로 이미 안다.
        /// UI는 이 값으로 진행 바/트랙 잠금을 표시하고, buildingId로 진행 레이어를 연구소에 귀속시킨다.
        /// 실제 완료는 ResearchLevelClientRpc가 확정한다.
        /// </summary>
        [ClientRpc]
        private void ResearchStartedClientRpc(int groupInt, int statInt, int buildingId, float total, ClientRpcParams p = default)
        {
            // UI가 로컬 진행 표시를 시작하도록 이벤트를 발행한다.
            GameEvents.OnResearchStartedLocal.OnNext(
                new ResearchStartedLocalEvent((UpgradeGroup)groupInt, (UnitUpgradeStat)statInt, total, buildingId));
        }

        // 취소 통지 — 요청 클라에게만.
        private void SendResearchCanceled(ulong targetClientId, int teamIndex)
        {
            ClientRpcParams p = new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { targetClientId } }
            };
            ResearchCanceledClientRpc(teamIndex, p);
        }

        /// <summary>
        /// 연구 취소를 요청 클라에게 통지한다. 클라는 OnUpgradeChanged를 로컬 발행해
        /// 로컬 진행 표시를 소거하고 매트릭스 레이어로 되돌린다(골드 환불은 NetworkResourceSync가 반영).
        /// 서버(호스트)는 CancelResearchByBuilding 내부에서 이미 OnUpgradeChanged를 발행했으므로 스킵한다.
        /// </summary>
        [ClientRpc]
        private void ResearchCanceledClientRpc(int teamIndex, ClientRpcParams p = default)
        {
            if (IsServer) return; // 호스트는 서버 측에서 이미 처리됨(이중 발행 방지).
            GameEvents.OnUpgradeChanged.OnNext((TeamId)teamIndex);
        }

        // 실패 알림 — 요청 클라에게만.
        private void SendResearchFailed(ulong targetClientId, string reason)
        {
            ClientRpcParams p = new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { targetClientId } }
            };
            ResearchFailedClientRpc(reason, p);
        }

        /// <summary>
        /// 연구 착수 실패 알림(요청 클라에게만). 골드 부족이면 토스트 표시.
        /// </summary>
        [ClientRpc]
        private void ResearchFailedClientRpc(string reason, ClientRpcParams p = default)
        {
            // [개발] 축 A=Warn / 축 B=개발.
            //   축 A: 요청 하나만 거부됐을 뿐 게임은 그대로 진행된다 → Warn.
            //   축 B: 팀 불일치·서버 초기화 오류·맵 로드 중 어느 사유든 에디터 2인 구성으로 재현된다(① 아니오).
            //   선례: NetworkProductionController.EnqueueFailedClientRpc(980행) 도 같은 구조로 Dev.Warn 이다.
            //   ⚠️ 다만 그 선례와 다른 점이 하나 있다 — NetworkProductionController 는 서버 쪽 거부 지점에도
            //      운영 로그가 있는데, 이 파일의 서버 쪽 거부 지점(192·207·219·227행 — SendResearchFailed
            //      호출 4곳)에는 로그가 한 줄도 없다.
            //      로그 신규 추가는 이번 배치(기존 로그 이관) 범위 밖이라 보고만 한다.
            GameLog.Dev.Warn("Network", nameof(NetworkUpgradeController), "클라이언트: 연구 착수 실패 알림 수신",
                             $"Reason={reason}");
            if (reason == "연구 불가")
                GameEvents.OnToastRequested.OnNext(ToastKey.GoldInsufficient);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int _refactoringResearchRejections;
#endif

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void RefactoringResearchRejected(string request, IGameServices services, int id, TeamId expected)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_refactoringResearchRejections < int.MaxValue) _refactoringResearchRejections++;
            if (_refactoringResearchRejections > 16) return;
            var building = services.GetBuildingPlacement()?.GetBuilding(id);
            GameLog.Dev.Info("Network", nameof(NetworkUpgradeController), "[REFACTOR-VERIFY]",
                $"Generation=refactor-verify-v1, Case=RPC, Status=EVIDENCE, Event=rejected, Request=Research{request}, Building={id}, Exists={building != null}, Alive={building?.IsAlive}, Type={building?.Type}, Actual={building?.Team}, Expected={expected}, Count={_refactoringResearchRejections}");
#endif
        }
    }
}
