// ============================================================================
// LastSessionEndRecorder.cs
// 앱이 화면에서 내려가거나 꺼지는 순간을 받아 LastSessionEndService 에 알리는 컴포넌트.
// (2026-12-23 신설 — 프로필 「마지막 접속」)
//
// [초급자용 설명]
//   Unity 는 앱이 내려가고(OnApplicationPause) 꺼지는(OnApplicationQuit) 순간을 MonoBehaviour 에만 알려 준다.
//   그래서 씬이 바뀌어도 사라지지 않는 작은 오브젝트를 실행 중에 하나 만들어 그 신호를 받는다.
//   로그인에 처음 성공했을 때 LastSessionEndService 가 만든다. 씬에 미리 배치하지 않는다.
//
// Infrastructure 레이어.
// ============================================================================

using UnityEngine;

namespace Hexiege.Infrastructure
{
    /// <summary>앱 내려감 · 종료 신호를 받는 상주 컴포넌트.</summary>
    public sealed class LastSessionEndRecorder : MonoBehaviour
    {
        private static LastSessionEndRecorder s_instance;

        // 지금 화면에서 내려가 있는가.
        private bool _paused;

        /// <summary>아직 없으면 하나 만든다. 여러 번 불러도 하나만 있다.</summary>
        public static void EnsureCreated()
        {
            if (s_instance != null) return;
            var go = new GameObject(nameof(LastSessionEndRecorder));
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<LastSessionEndRecorder>();
        }

        /// <summary>앱이 내려갔다(true) · 돌아왔다(false). 강제 종료는 신호가 오지 않으므로 내려갈 때마다 적어 둔다.</summary>
        private void OnApplicationPause(bool paused)
        {
            _paused = paused;
            if (paused) LastSessionEndService.RecordEnd("Pause");
        }

        /// <summary>
        /// 앱이 꺼진다. 이미 내려가 있던 중이면 적지 않는다 —
        /// 몇 시간 전에 내려 둔 앱이 지금 정리되는 것일 수 있고, 그때의 끝은 화면에서 내린 때다.
        /// </summary>
        private void OnApplicationQuit()
        {
            if (!_paused) LastSessionEndService.RecordEnd("Quit");
        }
    }
}
