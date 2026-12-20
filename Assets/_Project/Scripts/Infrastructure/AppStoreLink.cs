// ============================================================================
// AppStoreLink.cs
// 「업데이트」 버튼이 누르면 스토어의 이 게임 페이지를 연다 (2026-12-20 신설 — 버전 호환 검사).
//
// [초급 개발자용 설명]
//   버전이 달라 경기를 못 할 때 내 게임이 옛 버전이면 「업데이트」 팝업이 뜬다(BattleViewModel).
//   그 화면 코드(ViewModel)는 엔진 기능을 직접 쓰지 않는 구조라, 「링크 열기」(UnityEngine.Application.OpenURL)는
//   엔진 기능을 다루는 Infrastructure 층의 이 파일이 맡는다.
//
//   · Android : market://details?id=<앱 식별자>  — Play 스토어 앱이 바로 열린다.
//   · 그 밖(에디터 등) : https://play.google.com/store/apps/details?id=<앱 식별자> — 브라우저로 연다.
//   앱 식별자는 Player Settings 의 Package Name(지금 Android = com.gorocompany.hexiege)을 실행 중에 읽는다.
//   ⚠️ 앱이 스토어에 올라가 있지 않으면 「찾을 수 없음」 페이지가 열린다(Plan 1절 D-6 — 확인 필요).
//
// Task: Assets/_Project/Docs/_Tasks/2026-12-20/02_23_login-cleanup-version-compat/Plan.md 4-5
// ============================================================================

using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 스토어의 이 게임 페이지를 여는 정적 도우미.
    /// </summary>
    public static class AppStoreLink
    {
        /// <summary>
        /// 스토어 페이지를 연다. 연 주소를 진단 로그로 남긴다(Plan 7절 T6).
        /// </summary>
        public static void OpenStorePage()
        {
            // 🔴 「Application」만 쓰면 이 프로젝트의 네임스페이스 Hexiege.Application 과 겹친다 — 엔진 쪽은 전체 이름으로 쓴다.
            string packageName = UnityEngine.Application.identifier;

#if UNITY_ANDROID && !UNITY_EDITOR
            string url = "market://details?id=" + packageName;
#else
            string url = "https://play.google.com/store/apps/details?id=" + packageName;
#endif

            GameLog.Dev.Info("UI", nameof(AppStoreLink), $"{VersionMismatchInfo.DiagTag} StoreOpened",
                             $"DiagRev={VersionMismatchInfo.DiagRev}, Event=StoreOpened, Url={url}");
            UnityEngine.Application.OpenURL(url);
        }
    }
}
