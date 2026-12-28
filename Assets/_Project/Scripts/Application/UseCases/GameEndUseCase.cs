// ============================================================================
// GameEndUseCase.cs
// Castle 파괴를 감지하여 게임 승패를 판정하는 UseCase.
//
// 역할:
//   1. OnBuildingDied 이벤트 구독 (Castle만 관심 대상이므로 건물 전용 이벤트만 구독)
//   2. 사망한 건물이 Castle인지 확인
//   3. Castle 팀의 상대 팀을 승리자로 OnGameEnd 이벤트 발행
//
// 흐름:
//   UnitCombatUseCase → OnBuildingDied → GameEndUseCase → OnGameEnd → GameEndUI
//
// 멀티플레이 동작:
//   - 서버: OnBuildingDied 수신 → IsGameOver 체크 → OnGameEnd 발행
//          → NetworkGameEndController가 OnGameEnd를 구독하여 ClientRpc로 전파
//   - 클라이언트: NetworkContext.IsNetworkActive가 true이면 OnGameEnd 발행을 생략.
//               GameEndUI는 AnnounceWinnerClientRpc를 통해서만 표시됨.
//               (클라이언트 GameEndUseCase는 IsGameOver 상태 추적만 담당)
//
// 싱글플레이:
//   NetworkContext.IsNetworkActive = false → 기존 로직 그대로 실행.
//
// 사망 이벤트 채널:
//   유닛 전용 OnUnitDied / 건물 전용 OnBuildingDied 두 채널이 존재한다.
//   GameEndUseCase는 Castle(건물)만 관심 대상이므로 OnBuildingDied만 구독한다.
//
// Application 레이어 — 순수 C# + UniRx.
// ============================================================================

using System;
using UniRx;
using Hexiege.Domain;

namespace Hexiege.Application
{
    public class GameEndUseCase : IDisposable, IForfeitService
    {
        /// <summary> 게임이 이미 종료되었는지 여부. 중복 발행 방지. </summary>
        public bool IsGameOver { get; private set; }

        private readonly IDisposable _subscription;

        /// <summary>
        /// [2026-11-26 인게임 이탈 판정 — Plan X-3] 「결과가 이미 정해졌다」를 듣는 구독 해제용.
        /// </summary>
        private readonly IDisposable _gameEndLockSubscription;

        public GameEndUseCase()
        {
            // 건물 전용 사망 이벤트만 구독 — Castle 파괴 외엔 게임 종료와 무관하므로
            // 유닛 사망(OnUnitDied)은 구독하지 않는다.
            _subscription = GameEvents.OnBuildingDied
                .Subscribe(OnBuildingDied);

            // ----------------------------------------------------------------
            // [2026-11-26 인게임 이탈 판정 — Plan X-3] 경기 결과가 **어떤 경로로든** 정해지면 IsGameOver 를 잠근다.
            //
            // [초급자용 설명] 왜 필요한가
            //   지금까지 IsGameOver 는 이 클래스가 성 파괴를 직접 봤을 때만 켜졌다. 그래서 결과가
            //   네트워크로 전달된 경우(Client 가 받은 승패 발표)나 연결 판정·포기로 정해진 경우에는
            //   꺼진 채로 남아, 그 뒤에 내 화면에서 성이 무너지면 **결과를 한 번 더 낼 여지**가 있었다
            //   (Research 2-1 — game-programmer 조사). 이번 작업은 연결 판정으로 결과를 낸 뒤에도
            //   씬이 잠시 남으므로 그 여지를 막아야 한다.
            //
            // 🔴 이 구독은 **잠그기만** 한다 — 이벤트를 발행하지 않고 다른 값도 바꾸지 않는다.
            //    이 클래스 스스로 발행한 OnGameEnd 도 여기로 돌아오지만, 이미 true 인 값을 true 로
            //    한 번 더 넣을 뿐이라 부작용이 없다. 싱글플레이 동작(성 파괴·포기)도 그대로다 —
            //    거기서도 IsGameOver 는 OnGameEnd 발행 직전에 이미 true 가 된다.
            // ----------------------------------------------------------------
            _gameEndLockSubscription = GameEvents.OnGameEnd
                .Subscribe(_ => { IsGameOver = true; });
        }

        /// <summary>
        /// 건물이 사망(파괴/철거)했을 때 호출.
        /// Castle이 파괴된 경우에만 게임 종료를 판정하고 OnGameEnd 이벤트를 발행한다.
        ///
        /// 건물 전용 강타입 DTO(BuildingDiedEvent)를 사용하므로 별도의 is 캐스트 분기가 불필요.
        /// </summary>
        /// <param name="e">사망한 건물 정보가 담긴 이벤트.</param>
        private void OnBuildingDied(BuildingDiedEvent e)
        {
            // 이미 게임이 끝났다면 추가 처리 없음 (중복 발행 방지)
            if (IsGameOver) return;
            if (e.Building == null) return;

            // Castle이 아닌 건물 파괴는 게임 종료와 무관 → 무시
            if (e.Building.Type != BuildingType.Castle) return;

            IsGameOver = true;

            // 멀티플레이 클라이언트에서는 OnGameEnd를 직접 발행하지 않음.
            // 서버의 NetworkGameEndController → AnnounceWinnerClientRpc 경유로 표시됨.
            if (NetworkContext.IsNetworkActive && !NetworkContext.IsNetworkServer)
            {
                return;
            }

            // ----------------------------------------------------------------
            // [2026-12-07 인게임 이탈 판정 3차 추가분 — 사용자 결정 「② 규칙으로 대응」]
            //   Host 기기가 「자기 문제 구간」(내 인터넷 확인 실패 · 확인 시간 초과로 덮개가 뜬 끊김 구간)에 있는 동안
            //   성이 무너졌다면, 그 성 파괴는 승패로 인정하지 않고 Host 패배로 끝낸다.
            //
            // [초급자용 설명] 왜 필요한가
            //   게임을 돌리는 것은 Host 다. Host 가 일부러 자기 와이파이를 끄면 Client 는 아무것도 못 하지만
            //   Host 기기 안에서는 유닛이 계속 자동으로 싸운다. 그 사이 Client 성이 무너지면 Host 는 「승리!」,
            //   Client 는 15초 뒤 「상대 이탈 → 승리」가 되어 양쪽 모두 이기는 결과가 났다(악용 + 결과 불일치).
            //
            //   어느 쪽 성이든 같은 규칙이다(사양). 구간인지는 감시기(Infrastructure)가 알고, 여기서는
            //   NetworkLinkState 창구에 결과를 맡기기만 한다. 감시기가 맡으면 발표도 감시기가 한다.
            //   싱글플레이 · 감시기 없음이면 창구가 아래 발표를 그 자리에서 바로 실행한다(종전과 같다).
            //   🔴 위 IsGameOver = true 는 이미 켜져 있다 — 같은 프레임에 다른 성이 또 무너져도 두 번 처리되지 않는다.
            //   (Client 기기는 위 return 에서 이미 빠졌다 — Client 쪽 동작은 바꾸지 않는다.)
            //
            // [2026-12-07 3차 추가분 2 — 사용자 결정 「추천안대로」: 대칭 규칙]
            //   「끊긴 쪽이 끊겨 있는 동안 성이 무너지면 누구 성이든 끊긴 쪽 패배」. Host 인터넷 확인이 성공해 Client 쪽 문제로
            //   확인된 끊김 구간(PeerSide)에 성이 무너지면 감시기가 Client 패배 = Host 승리(PeerFaultCastle)로 결론을 낸다.
            //   어느 규칙인지는 감시기가 고른다.
            //
            // [2026-12-27 결과 확인 관문] 끊긴 지 3초가 안 된 때의 성 파괴도 두 폰의 승패가 엇갈릴 수 있어서,
            //   이제 감시기가 결과를 잠깐 붙잡고 상대의 새 신호를 확인한 뒤 발표한다. 시간 판정과 포기도 같은 관문을 지난다.
            // ----------------------------------------------------------------

            // 싱글플레이 또는 네트워크 서버: OnGameEnd 발행.
            // 파괴된 Castle의 팀과 반대 팀이 승자.
            TeamId winner = (e.Building.Team == TeamId.Blue) ? TeamId.Red : TeamId.Blue;
            NetworkLinkState.SubmitMatchResult(MatchResultSource.Castle, winner,
                () => { GameEvents.OnGameEnd.OnNext(new GameEndEvent(winner)); });
        }

        /// <summary>
        /// 싱글플레이 포기 처리.
        /// 로컬 플레이어(Blue 팀 고정)를 패배 처리하고 Red 팀 승리로 OnGameEnd 이벤트를 발행한다.
        ///
        /// 호출자:
        ///   InGameSettingsUI.OnForfeitConfirmed() — 사용자가 포기 확인 팝업에서 확정 클릭 시.
        ///
        /// 멀티플레이는 이 메서드를 사용하지 않는다.
        /// 멀티에서는 NetworkGameEndController.RequestForfeit() 경로로 서버가 처리.
        ///
        /// 이미 게임이 종료된 상태(IsGameOver==true)라면 중복 발행 방지를 위해 무시한다.
        /// </summary>
        public void Forfeit()
        {
            // 이미 끝났다면 무시 (예: Castle 파괴와 포기 클릭이 동시에 들어오는 케이스)
            if (IsGameOver) return;

            IsGameOver = true;

            // 싱글플레이에서는 로컬 플레이어 = 항상 Blue.
            // Blue가 포기했으므로 Red가 승리.
            GameEvents.OnGameEnd.OnNext(new GameEndEvent(TeamId.Red));
        }

        /// <summary>
        /// IForfeitService 구현 — 싱글플레이용 포기 어댑터.
        /// InGameSettingsUI는 싱글/멀티 모드 분기 없이 IForfeitService.RequestForfeit()만 호출하면 된다.
        /// 싱글플레이 모드에서는 본 메서드가 Forfeit()을 그대로 위임 호출한다.
        /// </summary>
        public void RequestForfeit()
        {
            Forfeit();
        }

        public void Dispose()
        {
            _subscription?.Dispose();
            _gameEndLockSubscription?.Dispose();
        }
    }
}
