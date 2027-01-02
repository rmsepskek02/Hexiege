// ============================================================================
// FloatingHpText.cs
// 피격 시 오브젝트 머리 위에 표시되는 부유 텍스트 오브젝트.
//
// 역할:
//   - 단일 부유 텍스트 인스턴스를 관리.
//   - Play() 호출 시 지정된 월드 좌표에서 위로 이동하면서 페이드아웃.
//   - 애니메이션 완료 후 오브젝트 풀에 반환(콜백 호출).
//
// 사용 흐름:
//   1. FloatingHpTextSpawner가 오브젝트 풀에서 꺼냄.
//   2. Play("150", worldPosition) 호출 → 텍스트 설정 + 애니메이션 시작.
//   3. 「애니메이션 설정」의 총 시간이 지나 애니메이션이 완료되면
//      → SetActive(false) + 풀 반환 콜백.
//      ⚠️ 실제 시간은 프리팹에 저장된 값이 결정한다 — 유니티는 Inspector 에 저장된 값을
//         코드의 기본값보다 우선하므로, 아래 필드 선언의 숫자를 그대로 믿지 말고
//         프리팹을 열어 확인한다(이동 거리도 같다).
//
// 필수 컴포넌트:
//   - TextMeshPro (3D World Space): 텍스트 표시용 (Inspector에서 연결).
//
// Presentation 레이어 — DOTween, TMPro 의존.
// ============================================================================

using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 피격 시 남은 HP를 표시하는 단일 부유 텍스트 오브젝트.
    /// 오브젝트 풀에서 관리되며, Play() 호출로 애니메이션 재생 후 자동 반환.
    /// </summary>
    public class FloatingHpText : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Tooltip("HP 수치를 표시할 TextMeshPro(3D World Space) 컴포넌트")]
        [SerializeField] private TextMeshPro _text;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary>
        /// 애니메이션 완료 시 호출되는 풀 반환 콜백.
        /// FloatingHpTextSpawner가 SetReturnCallback()으로 주입.
        /// </summary>
        private Action<FloatingHpText> _onReturn;

        /// <summary> 이 숫자가 가리키는 대상. 0 이면 대상을 모르는 숫자. FloatingHpTextSpawner 가 정한다. </summary>
        public long TargetKey { get; set; }

        /// <summary> 옆 대상의 숫자와 겹치지 않으려고 화면 위쪽으로 더 올린 양(월드 단위). </summary>
        public float Lift { get; set; }

        /// <summary> 글자 한 줄이 차지하는 크기(월드 단위). 숫자끼리 겹치는지 볼 때 쓴다. </summary>
        public Vector2 Size => _text != null ? new Vector2(_text.preferredWidth, _text.preferredHeight) : Vector2.zero;

        /// <summary> 아직 읽을 수 있을 만큼 진한가. 거의 사라진 숫자는 자리를 비운 것으로 본다. </summary>
        public bool IsReadable => gameObject.activeSelf && _text != null && _text.alpha > 0.25f;

        /// <summary>
        /// 현재 실행 중인 DOTween 시퀀스 참조.
        /// Play() 재호출 시 이전 트윈을 정리하기 위해 캐싱.
        /// </summary>
        private Sequence _currentSequence;

        // ====================================================================
        // Inspector 설정값 (런타임에 자유롭게 조정 가능)
        // ====================================================================

        [Header("애니메이션 설정")]

        [Tooltip("텍스트가 위로 이동하는 거리 (월드 단위). 클수록 더 높이 올라감.")]
        [SerializeField] private float _riseDistance = 0.5f;

        [Tooltip("이동 + 페이드아웃 애니메이션 총 시간 (초). 클수록 오래 표시됨.")]
        [SerializeField] private float _duration = 1.2f;

        // ====================================================================
        // 공개 메서드
        // ====================================================================

        /// <summary>
        /// 풀 반환 콜백 설정. FloatingHpTextSpawner가 풀에서 생성 직후 호출.
        /// 이 콜백이 애니메이션 완료 시 호출되어 오브젝트가 풀로 돌아감.
        /// </summary>
        /// <param name="onReturn">풀 반환 처리 콜백. null이면 반환 동작 없음.</param>
        public void SetReturnCallback(Action<FloatingHpText> onReturn)
        {
            _onReturn = onReturn;
        }

        /// <summary>
        /// 부유 텍스트 애니메이션 재생.
        /// 월드 좌표 기준으로 텍스트를 배치하고, 위로 이동 + 페이드아웃 애니메이션 실행.
        ///
        /// 애니메이션 상세:
        ///   - 시작: worldPosition에 텍스트 배치, alpha = 1 (완전 불투명), rotation = 카메라 정렬.
        ///   - 진행: 로컬 Y축으로 riseDistance 위로 이동 (OutCubic: 처음에 빠르고 끝에서 감속).
        ///          동시에 TMP alpha가 0으로 페이드아웃.
        ///   - 완료: SetActive(false) 후 풀 반환 콜백 호출.
        /// </summary>
        /// <param name="text">표시할 텍스트 (예: 남은 HP 수치).</param>
        /// <param name="worldPosition">월드 공간 시작 위치 (피격 오브젝트 머리 위).</param>
        /// <param name="scale">
        ///   텍스트 스케일 비율. 기본값 1f.
        ///   transform.localScale과 이동 거리에 동시 적용됨.
        /// </param>
        /// <param name="color">
        ///   텍스트 색상. null이면 흰색(Color.white) 적용.
        ///   Spawner가 색을 지정해 넘긴다 — 2026-10-05 실측 기준으로 쓰임이 두 가지다.
        ///   피격 텍스트는 피격 대상의 팀에 따라 팀 색을, 회복 텍스트는 피격과 구분되는
        ///   치유 색을 넘긴다. 즉 "팀 색 전용 인자"가 아니다.
        /// </param>
        public void Play(string text, Vector3 worldPosition, float scale = 1f, Color? color = null)
        {
            // 같은 대상이 또 맞으면 떠 있던 이 오브젝트가 다시 불린다 — 새 숫자로 바꾸고 처음 자리에서 다시 시작한다.
            // 이전 애니메이션이 진행 중이면 즉시 정리하여 상태 충돌 방지
            if (_currentSequence != null && _currentSequence.IsActive())
            {
                _currentSequence.Kill();
                _currentSequence = null;
            }

            // 텍스트 내용 + 색상 설정
            if (_text != null)
            {
                _text.text = text;

                // null 병합 연산자(??): 좌측이 null이면 우측(Color.white) 사용
                _text.color = color ?? Color.white;

                // TMP 자체 알파를 1로 초기화 (이전 애니메이션으로 0이 되어 있을 수 있음)
                _text.alpha = 1f;
            }

            // 월드 위치로 직접 배치
            transform.position = worldPosition;

            // 카메라를 정면으로 바라보는 회전으로 정렬 (빌보드 효과).
            // LookRotation(-forward): 텍스트 오브젝트의 +Z 방향이 카메라를 향하도록(카메라가 바라보는
            // 방향의 반대로) 돌린다. 이 방향 때문에 텍스트가 좌우 반전되어 보이며, 그 반전은 아래
            // "스케일 적용"에서 X 스케일을 음수로 해 되돌린다.
            //
            // 🔴 글자의 어느 면이 카메라를 향하는지와 무관하게 양면이 그려진다 — 이 프리팹이 쓰는
            //    글꼴 머티리얼은 백페이스 컬링이 꺼져 있다(머티리얼 에셋의 컬링 모드 값이 Off).
            //    그래서 뒷면을 향해 있어서 렌더되지 않는다는 추정은 이 프리팹에서는 성립하지 않는다.
            if (Camera.main != null)
            {
                transform.rotation = Quaternion.LookRotation(
                    -Camera.main.transform.forward,
                    Camera.main.transform.up);
            }

            // 스케일 적용.
            // X축을 음수로 설정하는 이유:
            //   LookRotation(-forward, up)은 수학적으로 텍스트 로컬 X축을 -cameraRight 방향으로 만든다.
            //   이 때문에 텍스트가 좌우 반전되어 표시됨.
            //   X scale을 음수로 한 번 더 뒤집으면 원래 방향으로 복원됨.
            //   음수 스케일이어도 정상 표시되는 이유: 이 프리팹이 쓰는 글꼴 머티리얼의 컬링 모드가
            //   Off(양면 렌더링)로 저장돼 있다(2026-10-05, 머티리얼 에셋 값 직접 확인).
            //   ⚠️ 글꼴 머티리얼을 바꾸거나 컬링을 켜면 이 전제가 깨진다 — 그때는 좌우 반전과
            //      앞뒷면 문제를 다시 재야 한다.
            float s = Mathf.Max(scale, 0.1f);
            transform.localScale = new Vector3(-s, s, s);

            gameObject.SetActive(true);

            // DOTween 시퀀스 생성: 로컬 Y축 이동 + TMP 페이드아웃 동시 실행
            _currentSequence = DOTween.Sequence();

            // 로컬 Y축으로 riseDistance 만큼 위로 이동.
            // DOLocalMoveY를 쓰는 이유: 카메라 회전이 적용된 transform의 "위쪽"(로컬 Y)으로 올라가야 화면상 수직 상승처럼 보임.
            // OutCubic: 시작이 빠르고 끝이 느려져 자연스러운 감속 효과.
            float targetLocalY = transform.localPosition.y + _riseDistance * scale;
            _currentSequence.Join(
                transform.DOLocalMoveY(targetLocalY, _duration)
                         .SetEase(Ease.OutCubic));

            // TMP 알파를 0으로 페이드아웃 (이동과 동시 진행).
            // DOFade: DG.Tweening.TMPro 확장 메서드 — DG.Tweening using 필요.
            if (_text != null)
            {
                // [2027-01-01] 처음부터 고르게 흐려지면 뜨자마자 땅 색에 묻힌다. InCubic 은 앞쪽 절반 동안 거의 그대로 보이다가
                //   끝에서 빠르게 사라지므로, 전체 시간은 그대로 두고 읽을 수 있는 시간만 늘린다.
                _currentSequence.Join(
                    _text.DOFade(0f, _duration).SetEase(Ease.InCubic));
            }

            // 애니메이션 완료 시: 오브젝트 비활성화 + 풀 반환
            _currentSequence.OnComplete(() =>
            {
                gameObject.SetActive(false);
                _onReturn?.Invoke(this);
            });
        }

        // ====================================================================
        // 정리
        // ====================================================================

        /// <summary>
        /// 오브젝트 파괴 시 실행 중인 DOTween 시퀀스 정리.
        /// 정리하지 않으면 파괴된 오브젝트에 대한 트윈이 남아 에러 발생 가능.
        /// </summary>
        private void OnDestroy()
        {
            if (_currentSequence != null && _currentSequence.IsActive())
            {
                _currentSequence.Kill();
                _currentSequence = null;
            }
        }
    }
}
