// ============================================================================
// BuffSymbolVfx.cs
// 강화 상태/발동 VFX의 3D 메시 문양(검·방패·십자 등)을 천천히 회전시키고
// 살짝 위아래로 흔든다. 2026-12-13 v9 (사용자 승인: 평면 문양 → 3D 문양).
//
// 쓰는 곳: BuffStatusVfxSetup / BuffCastVfxSetup이 만든 프리팹의 문양 그룹.
//   · 상태 표시(_lifeTime = 0): 계속 회전·흔들림만 한다. 정지는 풀 반환(비활성화)이 맡는다.
//   · 발동 연출(_lifeTime > 0): 수명 동안 떠오르며 커졌다 작아진다(파티클 수명과 맞춤).
// 풀 재사용: OnEnable에서 타이머와 기준 위치/크기를 다시 잡으므로 이전 재생 상태가 남지 않는다.
// 화면 표현 전용 — 판정·서버와 무관하다.
//
// [2026-12-13 v12] 문양 겹침 해결 — 같은 대상에 강화가 여러 개 붙으면
//   UnitBuffVfxPresenter / BuildingStatusVfxPresenter가 SetLayoutOffsetX로
//   머리 위 가로 자리를 정해 주고, 여기서는 그 자리까지 부드럽게 미끄러진다.
//   오프셋은 월드 X(화면 가로) 기준이라 유닛이 돌아서도 줄이 화면 가로를 유지한다.
// ============================================================================

using UnityEngine;

namespace Hexiege.Presentation
{
    public sealed class BuffSymbolVfx : MonoBehaviour
    {
        [SerializeField] private float _rotateSpeed = 70f;   // Y축 회전 속도(도/초)
        [SerializeField] private float _bobAmplitude = 0.05f; // 위아래 흔들림 폭(프리팹 로컬)
        [SerializeField] private float _bobSpeed = 2.2f;      // 흔들림 속도(rad/초)
        [SerializeField] private float _lifeTime;             // 0 = 계속(상태), 양수 = 발동 연출 길이(초)
        [SerializeField] private float _riseHeight;           // 발동 연출 때 떠오르는 높이(프리팹 로컬)

        private Vector3 _basePosition;
        private Vector3 _baseScale;
        private float _age;
        private float _phase;
        private bool _initialized;

        // [v12] 가로 배열 오프셋(월드 X). 목표값까지 SmoothDamp로 이동해 재배열이 튀지 않는다.
        private float _layoutOffsetX;
        private float _layoutTargetX;
        private float _layoutVelocity;

        private void OnEnable()
        {
            _basePosition = transform.localPosition;
            _baseScale = transform.localScale;
            _age = 0f;
            _phase = Random.value * Mathf.PI * 2f;
            _layoutOffsetX = 0f;
            _layoutTargetX = 0f;
            _layoutVelocity = 0f;
            _initialized = true;
            Apply();
        }

        /// <summary>
        /// 머리 위 가로 배열에서 이 문양의 자리(월드 X 오프셋, 중심 0 기준)를 정한다.
        /// 상태 문양만 쓴다(발동 문양은 부르지 않으므로 오프셋 0 그대로).
        /// </summary>
        /// <param name="targetX">목표 오프셋(월드 단위).</param>
        /// <param name="snap">true면 미끄러지지 않고 바로 그 자리에 놓는다(캡처·초기 배치용).</param>
        public void SetLayoutOffsetX(float targetX, bool snap = false)
        {
            _layoutTargetX = targetX;
            if (!snap) return;
            if (!_initialized)
            {
                // 에디터 캡처처럼 OnEnable이 아직 안 돈 경우 — 지금 자세를 기준으로 잡는다.
                _basePosition = transform.localPosition;
                _baseScale = transform.localScale;
                _initialized = true;
            }
            _layoutOffsetX = targetX;
            _layoutVelocity = 0f;
            Apply();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (!Mathf.Approximately(_layoutOffsetX, _layoutTargetX))
                _layoutOffsetX = Mathf.SmoothDamp(_layoutOffsetX, _layoutTargetX, ref _layoutVelocity, 0.18f);
            Apply();
        }

        private void Apply()
        {
            float envelope = 1f;
            float rise = 0f;
            if (_lifeTime > 0f)
            {
                float t = Mathf.Clamp01(_age / _lifeTime);
                // 처음 20% 커지고, 마지막 30% 작아진다.
                envelope = Mathf.Min(Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((1f - t) / 0.3f));
                envelope = envelope * envelope * (3f - 2f * envelope);
                rise = _riseHeight * t;
            }

            float bob = Mathf.Sin(_phase + _age * _bobSpeed) * _bobAmplitude;
            transform.localPosition = _basePosition + new Vector3(0f, bob + rise, 0f);
            transform.localScale = _baseScale * Mathf.Max(envelope, 0.0001f);
            transform.localRotation = Quaternion.Euler(0f, _age * _rotateSpeed, 0f);
            // [v12] 가로 자리는 월드 X로 더한다 — 루트(유닛 몸)가 돌아도 줄이 화면 가로를 유지한다.
            // Apply가 매번 localPosition을 기준값으로 되돌리므로 오프셋이 누적되지 않는다.
            if (_layoutOffsetX != 0f)
                transform.position += Vector3.right * _layoutOffsetX;
        }
    }
}
