// ============================================================================
// MistShrineMistVfxPresenter.cs
// MistShrine 물안개 VFX 화면 구독자 — 시전 순간(cast 1회)과 지속 중(loop 반복)을 건물 중심에 띄운다.
// 2026-12-13 물안개 VFX 제작 (VFXSFXList 「건물 특수 효과 이펙트」 vfx_mistshrine_mist_cast / _loop).
//
// 무엇을 하나(초급자용 설명):
//   MistShrine이 물안개를 뿌리면 시전 연출이 한 번 퍼지고, 물안개가 남아 있는 동안
//   건물 주위 회복 범위(반경 3)에 옅은 안개가 계속 깔린다. 지속 시간이 끝나면 꼬리 정지
//   (새 입자만 멈추고 남은 안개는 사그라진다), 시전 건물이 파괴되면 즉시 정지한다.
//
// 어떤 알림을 받나(EMP · 구역 VFX와 같은 「확정 / 수신」 방식):
//   - 싱글 · Host 화면: 「확정」(GameEvents.OnMistActivatedConfirmed)만 들어온다.
//   - 멀티 순수 Client 화면: 「수신」(GameEvents.OnMistActivatedReceived)만 들어온다.
//   알림에는 시전 건물 Id만 있으므로, 위치 · 반경 · 지속 시간은 이 화면의 건물 데이터와
//   MistShrineUseCase(GetRadius · GetDuration — 판정과 같은 단일 출처)에서 다시 읽는다.
//   종료 알림은 없다 — 받은 순간 + 지속 시간이 되면 스스로 끈다.
//   알려진 한계(구역 VFX와 같음): 순수 Client는 전송 지연만큼 늦게 시작하고 늦게 끝난다(길이는 같다).
//
// 위치 · 크기:
//   위치 = 건물 GameObject 위치(이 화면 좌표 — 빨강 화면 변환 완료값). 없으면 타일 좌표 변환으로 대신한다.
//   루트 Y는 지면 높이(GameConfig.SkillVfxGroundYOffset 0.06)로 맞춘다(건물 높이 오프셋을 물려받지 않는다).
//   프리팹은 회복 반경 3 기준으로 제작했고, 크기 = 실제 반경 ÷ 3 배율이라 밸런싱으로 반경이 바뀌어도 경계가 따라간다.
//   범위 표시 원(MistShrineRangeIndicator)은 패널이 열릴 때만 보이는 별도 UI라, 지속 중 경계는 이 루프의 바닥 링이 맡는다.
//
// 예외 안전: 「확정」은 서버 시전 처리(MistShrineUseCase.Activate) 안에서 동기로 발행된다.
//   여기서 예외가 나도 시전이 깨지지 않도록 이벤트 처리 · 매 프레임 처리를 try/catch로 감싼다.
//
// 배치: 씬에 수동 배치하지 않는다. GameBootstrapper(LoadMap)가 자기 GameObject에 AddComponent하고 맵마다 Initialize를 부른다.
//
// Presentation 레이어 — Application(이벤트 · UseCase) + Core(ViewConverter · HexMetrics) + Domain 의존.
//   회복 판정에는 손대지 않는 "표현 전용" 컴포넌트다.
// ============================================================================

using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using Hexiege.Application;
using Hexiege.Core;
using Hexiege.Domain;

namespace Hexiege.Presentation
{
    /// <summary>
    /// MistShrine 물안개 시전 표현(확정 · 수신)을 받아 cast(1회) · loop(지속) VFX를 건물 중심에 띄우는 화면 구독자.
    /// </summary>
    public sealed class MistShrineMistVfxPresenter : MonoBehaviour
    {
        // 프리팹이 제작된 기준 반경(월드 단위). 실제 반경이 바뀌면 루트 배율로 따라간다.
        private const float ReferenceRadius = 3f;

        /// <summary> 지면 높이 기본값(GameConfig.SkillVfxGroundYOffset 초기값과 같은 0.06). </summary>
        public const float DefaultGroundYOffset = 0.06f;

        // 건물 하나의 루프 재생 기록.
        private sealed class ActiveMistVfx
        {
            public VfxPoolItem Item;   // 재생 중인 풀 항목
            public ulong Lease;        // 시작할 때 받은 확인 번호
            public float EndTime;      // 꼬리 정지할 게임 시간(Time.time 기준)
        }

        // 의존성(Initialize로 주입).
        private MistShrineUseCase _mist;                 // 반경 · 지속 시간(판정과 같은 값)
        private EffectManager _effects;                  // VFX 시작 · 정지(풀 관리 포함)
        private BuildingEffectConfig _config;            // cast · loop 프리셋 칸
        private Func<int, BuildingData> _getBuilding;    // 건물 Id → 건물 데이터(위치 폴백용)
        private IBuildingObjectProvider _buildingObjects; // 건물 Id → 건물 GameObject(이 화면 좌표)
        private float _groundYOffset = DefaultGroundYOffset;

        // 지금 떠 있는 루프 VFX(시전 건물 Id → 기록).
        private readonly Dictionary<int, ActiveMistVfx> _active = new Dictionary<int, ActiveMistVfx>();
        private readonly List<int> _keyBuffer = new List<int>(4);

        // 경기가 끝났는가(끝난 뒤에는 이번 경기에서 새로 띄우지 않는다 — 다음 Initialize에서 풀린다).
        private bool _gameEnded;

        private IDisposable _confirmedSubscription;
        private IDisposable _receivedSubscription;
        private IDisposable _buildingDiedSubscription;
        private IDisposable _gameEndSubscription;

        /// <summary>
        /// 의존성을 주입하고 이벤트 4개(확정 · 수신 · 건물 사망 · 경기 종료)를 구독한다.
        /// 맵을 불러올 때마다 GameBootstrapper가 호출한다(재호출 안전 — 이전 경기의 루프는 즉시 지운다).
        /// </summary>
        public void Initialize(
            MistShrineUseCase mist,
            EffectManager effects,
            BuildingEffectConfig config,
            Func<int, BuildingData> getBuilding,
            IBuildingObjectProvider buildingObjects,
            float groundYOffset)
        {
            DisposeSubscriptions();
            StopAll(immediate: true);

            _mist = mist;
            _effects = effects;
            _config = config;
            _getBuilding = getBuilding;
            _buildingObjects = buildingObjects;
            _groundYOffset = float.IsNaN(groundYOffset) || float.IsInfinity(groundYOffset) ? DefaultGroundYOffset : groundYOffset;
            _gameEnded = false;

            _confirmedSubscription = GameEvents.OnMistActivatedConfirmed.Subscribe(OnMistActivated);
            _receivedSubscription = GameEvents.OnMistActivatedReceived.Subscribe(OnMistActivated);
            _buildingDiedSubscription = GameEvents.OnBuildingDied.Subscribe(OnBuildingDied);
            _gameEndSubscription = GameEvents.OnGameEnd.Subscribe(OnGameEnd);
        }

        /// <summary> 파괴(씬 언로드) 시 정적 이벤트 구독을 해제하고 남은 이펙트를 지운다. </summary>
        private void OnDestroy()
        {
            DisposeSubscriptions();
            StopAll(immediate: true);
        }

        private void DisposeSubscriptions()
        {
            _confirmedSubscription?.Dispose();
            _confirmedSubscription = null;
            _receivedSubscription?.Dispose();
            _receivedSubscription = null;
            _buildingDiedSubscription?.Dispose();
            _buildingDiedSubscription = null;
            _gameEndSubscription?.Dispose();
            _gameEndSubscription = null;
        }

        // ====================================================================
        // 시전 알림 처리
        // ====================================================================

        private void OnMistActivated(int buildingId)
        {
            try
            {
                HandleActivation(buildingId);
            }
            catch (Exception ex)
            {
                // 표현 전용 실패 — 시전 · 회복 판정에는 영향이 없다.
                LogFault("Activation", buildingId, ex);
            }
        }

        private void HandleActivation(int buildingId)
        {
            if (this == null || _gameEnded) return;
            if (_mist == null || _effects == null || _config == null) return;

            BuildingData building = _getBuilding?.Invoke(buildingId);
            if (building == null || !building.IsAlive) return;

            // 위치 = 건물 GameObject(이 화면 좌표). 없으면 타일 좌표를 이 화면 좌표로 변환한다.
            GameObject buildingObject = _buildingObjects?.GetBuildingObject(buildingId);
            Vector3 viewPosition = buildingObject != null
                ? buildingObject.transform.position
                : ViewConverter.ToView(HexMetrics.HexToWorld(building.Position));
            // 루트는 지면에 둔다(건물 높이 오프셋을 물려받지 않는다 — 바닥 링이 타일 위에 얹혀야 한다).
            viewPosition.y = _groundYOffset;

            float scale = EffectManager.ComputeSkillVfxScale(_mist.GetRadius(), ReferenceRadius);

            // cast — 시전 순간 1회.
            EffectPreset castPreset = _config.GetMistShrineCast();
            if (castPreset?.VfxPrefab != null)
                _effects.PlaySkillActivationVfx(castPreset.VfxPrefab, viewPosition, scale);

            // loop — 지속 중 반복. 같은 건물의 이전 루프가 남아 있으면 즉시 교체한다(재시전 방어).
            if (_active.TryGetValue(buildingId, out ActiveMistVfx previous))
            {
                _active.Remove(buildingId);
                StopEntry(previous, immediate: true);
            }

            EffectPreset loopPreset = _config.GetMistShrineLoop();
            if (loopPreset?.VfxPrefab == null) return;
            if (!(_mist.GetDuration() > 0f)) return;

            VfxPoolItem item = _effects.StartSkillZoneVfx(
                loopPreset.VfxPrefab, viewPosition, scale, out ulong lease, out string failReason);
            if (item == null || lease == 0)
            {
                LogSkipped(buildingId, failReason ?? "NotStarted");
                return;
            }

            _active[buildingId] = new ActiveMistVfx
            {
                Item = item,
                Lease = lease,
                EndTime = Time.time + _mist.GetDuration()
            };
        }

        // ====================================================================
        // 매 프레임 — 만료
        // ====================================================================

        /// <summary> 지속 시간이 지난 루프를 꼬리 정지한다. 기록이 없으면 바로 돌아간다(비용 없음). </summary>
        private void LateUpdate()
        {
            if (_active.Count == 0) return;
            try
            {
                float now = Time.time;
                _keyBuffer.Clear();
                foreach (KeyValuePair<int, ActiveMistVfx> pair in _active)
                    if (now >= pair.Value.EndTime) _keyBuffer.Add(pair.Key);
                for (int i = 0; i < _keyBuffer.Count; i++)
                {
                    ActiveMistVfx entry = _active[_keyBuffer[i]];
                    _active.Remove(_keyBuffer[i]);
                    StopEntry(entry, immediate: false);
                }
                _keyBuffer.Clear();
            }
            catch (Exception ex)
            {
                LogFault("Expire", 0, ex);
                _keyBuffer.Clear();
            }
        }

        // ====================================================================
        // 정지 경로
        // ====================================================================

        private void OnBuildingDied(BuildingDiedEvent e)
        {
            if (this == null || e.Building == null) return;
            int id = e.Building.Id;
            if (!_active.TryGetValue(id, out ActiveMistVfx entry)) return;
            _active.Remove(id);
            // 시전 건물 파괴 시 즉시 정지(VFXSFXList loop 비고).
            StopEntry(entry, immediate: true);
        }

        private void OnGameEnd(GameEndEvent e)
        {
            try
            {
                if (this == null) return;
                _gameEnded = true;
                StopAll(immediate: false);
            }
            catch (Exception ex)
            {
                LogFault("GameEnd", 0, ex);
            }
        }

        private void StopAll(bool immediate)
        {
            if (_active.Count == 0) return;
            foreach (KeyValuePair<int, ActiveMistVfx> pair in _active) StopEntry(pair.Value, immediate);
            _active.Clear();
        }

        private void StopEntry(ActiveMistVfx entry, bool immediate)
        {
            if (entry == null) return;
            if (_effects != null)
                _effects.StopSkillZoneVfx(entry.Item, entry.Lease, immediate);
            else if (entry.Item != null)
                entry.Item.StopStatusLoop(entry.Lease, immediate);
            entry.Item = null; // 정지 뒤에는 그 항목을 다시 건드리지 않는다(풀로 돌아가 남의 재생이 될 수 있다).
        }

        // ====================================================================
        // 진단 로그(개발 축 — 릴리스 빌드에서는 호출 · 문자열 조립까지 통째로 사라진다, LogRules 1.7)
        // ====================================================================

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void LogSkipped(int buildingId, string reason)
        {
            GameLog.Dev.Warn("Skill", nameof(MistShrineMistVfxPresenter), "[MIST-VFX] MistVfxSkipped",
                FormattableString.Invariant(
                    $"Diag=MistVfx, DiagRev=1, Event=MistVfxSkipped, BuildingId={buildingId}, Reason={reason}"));
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void LogFault(string stage, int buildingId, Exception ex)
        {
            GameLog.Dev.Warn("Skill", nameof(MistShrineMistVfxPresenter), "[MIST-VFX] MistVfxFault",
                FormattableString.Invariant(
                    $"Diag=MistVfx, DiagRev=1, Event=MistVfxFault, Stage={stage}, BuildingId={buildingId}, Error={ex.GetType().Name}"));
        }
    }
}
