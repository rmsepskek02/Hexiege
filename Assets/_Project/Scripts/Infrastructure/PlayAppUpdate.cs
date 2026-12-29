// ============================================================================
// PlayAppUpdate.cs
// Google Play 인앱 업데이트 — 「Play 스토어에 새 버전이 있나」 확인과 업데이트 화면 열기 (2026-12-20 신설).
//
// [이 파일이 왜 있나 — 초급 개발자용 설명]
//   게임을 켤 때 Play 스토어에 더 새 버전이 올라가 있으면 안내 팝업을 띄운다(LoginBootstrapper).
//   「새 버전이 있나」는 Google 이 주는 라이브러리(Play In-App Updates, com.google.android.play:app-update)가
//   알려 준다. 그 라이브러리는 Java(Android) 코드라서, C# 에서는 AndroidJavaObject 로 Java 함수를 직접 부른다.
//   라이브러리는 Assets/Editor/AppUpdateDependencies.xml 에 적혀 있고 External Dependency Manager 가 빌드에 넣는다.
//
// [권장 업데이트와 필수 업데이트를 어떻게 가르나 — 🔴 출시 규칙]
//   Play 는 「이 업데이트가 필수인가」를 알려 주지 않는다. 그래서 Android 빌드 번호(Bundle Version Code)에
//   경기 프로토콜 버전(LobbyManager.cs 의 GameProtocolVersion.Current — 2026-12-20 기준 2)을 넣는 규칙을 쓴다.
//
//       Bundle Version Code = 통신 규약 번호 × 1000 + 출시 순번(1~999)
//       예) 프로토콜 2 의 첫 출시 = 2001, 두 번째 = 2002 … 프로토콜을 3 으로 올린 첫 출시 = 3001
//
//   게임은 Play 가 알려 준 「스토어의 최신 빌드 번호」를 1000 으로 나눈 몫(= 그 빌드의 통신 번호)을
//   내 통신 번호와 비교한다.
//     · 몫이 내 번호보다 크다 → 통신 내용이 바뀐 업데이트 = 필수(업데이트하지 않으면 멀티플레이 상대와 못 만난다)
//     · 그 밖(같은 통신 번호의 새 빌드) → 권장(「나중에」 가능)
//   이 규칙을 지키지 않고 번호를 붙이면(예: 1, 2, 3 …) 몫이 0 이라 모든 업데이트가 「권장」으로만 나온다.
//
// [어디서 동작하나]
//   Play 스토어에서 설치한 Android 앱에서만 실제 결과가 나온다. 에디터 · 직접 설치(apk)한 빌드는
//   Play 가 「업데이트 없음」 또는 오류를 돌려주므로 팝업이 뜨지 않는다(Reason 으로 로그에 남긴다).
//
// Infrastructure 레이어 — 엔진 · Android 기능을 다룬다.
// Task: Assets/_Project/Docs/_Tasks/2026-12-20/02_23_login-cleanup-version-compat/Plan.md
// ============================================================================

using System;
using System.Threading.Tasks;
using Hexiege.Application;
using UnityEngine;

namespace Hexiege.Infrastructure
{
    /// <summary>게임 시작 때 확인한 업데이트 종류.</summary>
    public enum AppUpdateKind
    {
        /// <summary>업데이트 없음(또는 확인할 수 없음 — Reason 참조).</summary>
        None,

        /// <summary>같은 통신 번호의 새 빌드 — 「나중에」로 미룰 수 있다.</summary>
        Recommended,

        /// <summary>통신 번호가 더 높은 새 빌드 — 업데이트해야 계속할 수 있다.</summary>
        Mandatory
    }

    /// <summary>업데이트 확인 결과.</summary>
    public readonly struct AppUpdateCheckResult
    {
        public readonly AppUpdateKind Kind;

        /// <summary>Play 가 알려 준 스토어 최신 빌드 번호(모르면 0).</summary>
        public readonly int AvailableVersionCode;

        /// <summary>왜 이 결과인지(로그용 — NotAndroid / NoUpdate / Available / Timeout / Error / InProgress).</summary>
        public readonly string Reason;

        public AppUpdateCheckResult(AppUpdateKind kind, int availableVersionCode, string reason)
        {
            Kind = kind;
            AvailableVersionCode = availableVersionCode;
            Reason = reason;
        }
    }

    /// <summary>
    /// Google Play 인앱 업데이트 래퍼. 메인 스레드에서 부른다.
    /// </summary>
    public static class PlayAppUpdate
    {
        /// <summary>진단 로그 메시지 머리(검색어). Plan 7절.</summary>
        public const string DiagTag = "[APP-UPDATE]";

        /// <summary>진단 로그 판(版) 번호.</summary>
        public const int DiagRev = 1;

        /// <summary>빌드 번호 규칙의 나눗수 — 「통신 번호 × 1000 + 출시 순번」.</summary>
        public const int VersionCodeProtocolDivisor = 1000;

        // Play 라이브러리 상수(Java 쪽 값을 그대로 옮김).
        //   UpdateAvailability.UPDATE_AVAILABLE = 2, DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS = 3
        //   AppUpdateType.IMMEDIATE = 1 (업데이트가 끝날 때까지 Play 전체 화면이 앱을 덮는 방식)
        private const int UpdateAvailable = 2;
        private const int UpdateInProgress = 3;
        private const int AppUpdateTypeImmediate = 1;
        private const int UpdateRequestCode = 7301;

        /// <summary>
        /// 빌드 번호에서 통신 번호를 읽는다(빌드 번호 ÷ 1000 의 몫).
        /// </summary>
        public static int ProtocolOfVersionCode(int versionCode) =>
            versionCode <= 0 ? 0 : versionCode / VersionCodeProtocolDivisor;

        /// <summary>
        /// 스토어 최신 빌드 번호로 업데이트 종류를 정한다(순수 계산 — 위 「출시 규칙」).
        /// </summary>
        public static AppUpdateKind Classify(int availableVersionCode) =>
            ProtocolOfVersionCode(availableVersionCode) > GameProtocolVersion.Current
                ? AppUpdateKind.Mandatory
                : AppUpdateKind.Recommended;

        /// <summary>
        /// Play 스토어에 새 버전이 있는지 확인한다. 시간 안에 답이 없으면 「없음(Timeout)」으로 끝낸다 —
        /// 게임 시작을 오래 막지 않기 위해서다.
        /// </summary>
        /// <param name="timeoutMs">기다릴 최대 시간(밀리초).</param>
        public static async Task<AppUpdateCheckResult> CheckAsync(int timeoutMs)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AppUpdateCheckResult result;
            try
            {
                Task<AppUpdateCheckResult> query = QueryAsync();
                Task finished = await Task.WhenAny(query, Task.Delay(timeoutMs));
                result = finished == query
                    ? query.Result
                    : new AppUpdateCheckResult(AppUpdateKind.None, 0, "Timeout");
            }
            catch (Exception e)
            {
                result = new AppUpdateCheckResult(AppUpdateKind.None, 0, "Error:" + e.GetType().Name);
            }
            LogResult(result);
            return result;
#else
            await Task.CompletedTask;
            var result = new AppUpdateCheckResult(AppUpdateKind.None, 0, "NotAndroid");
            LogResult(result);
            return result;
#endif
        }

        /// <summary>
        /// Play 의 업데이트 화면(전체 화면 방식)을 연다. 매번 최신 정보를 다시 받아서 연다 —
        /// Play 는 한 번 쓴 정보로 화면을 다시 열 수 없게 되어 있다.
        /// 열지 못하면(Play 에서 받은 앱이 아님 · 허용 안 됨 · 오류) 스토어 페이지를 대신 연다.
        /// </summary>
        public static async Task StartUpdateAsync()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool started = false;
            try
            {
                var info = await FetchInfoAsync();
                bool hasUpdate = info.Availability == UpdateAvailable || info.Availability == UpdateInProgress;
                if (info.Info != null && hasUpdate && info.ImmediateAllowed)
                {
                    AndroidJavaObject activity = GetActivity();
                    AndroidJavaObject manager = GetManager(activity);
                    AndroidJavaObject updateInfo = info.Info;
                    // 다른 화면(Activity)을 띄우는 일이라 Android 화면 스레드에서 부른다.
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        manager.Call<bool>("startUpdateFlowForResult", updateInfo, AppUpdateTypeImmediate,
                                           activity, UpdateRequestCode);
                    }));
                    started = true;
                }
            }
            catch (Exception e)
            {
                GameLog.Dev.Warn("AppUpdate", nameof(PlayAppUpdate), $"{DiagTag} FlowStartFailed",
                                 $"DiagRev={DiagRev}, Event=FlowStartFailed, Error={e.GetType().Name}");
            }
            GameLog.Dev.Info("AppUpdate", nameof(PlayAppUpdate), $"{DiagTag} FlowRequested",
                             $"DiagRev={DiagRev}, Event=FlowRequested, PlayFlow={started}");
            if (!started) AppStoreLink.OpenStorePage();
#else
            await Task.CompletedTask;
            GameLog.Dev.Info("AppUpdate", nameof(PlayAppUpdate), $"{DiagTag} FlowRequested",
                             $"DiagRev={DiagRev}, Event=FlowRequested, PlayFlow=False");
            AppStoreLink.OpenStorePage();
#endif
        }

        private static void LogResult(AppUpdateCheckResult result)
        {
            GameLog.Dev.Info("AppUpdate", nameof(PlayAppUpdate), $"{DiagTag} Checked",
                             $"DiagRev={DiagRev}, Event=Checked, Kind={result.Kind}, Reason={result.Reason}, " +
                             $"Available={result.AvailableVersionCode}, " +
                             $"AvailableProtocol={ProtocolOfVersionCode(result.AvailableVersionCode)}, " +
                             $"LocalProtocol={GameProtocolVersion.Current}");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // ====================================================================
        // Android(Java) 호출부
        // ====================================================================

        /// <summary>Play 가 돌려준 정보에서 필요한 값만 꺼낸 묶음.</summary>
        private readonly struct InfoSnapshot
        {
            public readonly AndroidJavaObject Info;
            public readonly int Availability;
            public readonly int AvailableVersionCode;
            public readonly bool ImmediateAllowed;

            public InfoSnapshot(AndroidJavaObject info, int availability, int availableVersionCode, bool immediateAllowed)
            {
                Info = info;
                Availability = availability;
                AvailableVersionCode = availableVersionCode;
                ImmediateAllowed = immediateAllowed;
            }
        }

        private static AndroidJavaObject _manager;

        private static AndroidJavaObject GetActivity()
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        }

        private static AndroidJavaObject GetManager(AndroidJavaObject activity)
        {
            if (_manager != null) return _manager;
            using var factory = new AndroidJavaClass("com.google.android.play.core.appupdate.AppUpdateManagerFactory");
            _manager = factory.CallStatic<AndroidJavaObject>("create", activity);
            return _manager;
        }

        private static async Task<AppUpdateCheckResult> QueryAsync()
        {
            InfoSnapshot snapshot = await FetchInfoAsync();
            if (snapshot.Info == null)
                return new AppUpdateCheckResult(AppUpdateKind.None, 0, "Error:NoInfo");

            if (snapshot.Availability == UpdateInProgress)
                return new AppUpdateCheckResult(Classify(snapshot.AvailableVersionCode), snapshot.AvailableVersionCode, "InProgress");
            if (snapshot.Availability != UpdateAvailable)
                return new AppUpdateCheckResult(AppUpdateKind.None, snapshot.AvailableVersionCode, "NoUpdate");
            return new AppUpdateCheckResult(Classify(snapshot.AvailableVersionCode), snapshot.AvailableVersionCode, "Available");
        }

        /// <summary>
        /// Play 에 업데이트 정보를 물어본다. Java 쪽 답은 콜백(성공/실패 리스너)으로 오므로 Task 로 바꿔 돌려준다.
        /// </summary>
        private static Task<InfoSnapshot> FetchInfoAsync()
        {
            // RunContinuationsAsynchronously — Java 콜백 스레드에서 이어지는 코드가 바로 돌지 않게 한다.
            //   await 한 쪽(메인 스레드)의 문맥으로 돌아가서 이어진다.
            var tcs = new TaskCompletionSource<InfoSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
            AndroidJavaObject activity = GetActivity();
            AndroidJavaObject manager = GetManager(activity);
            AndroidJavaObject task = manager.Call<AndroidJavaObject>("getAppUpdateInfo");
            task.Call<AndroidJavaObject>("addOnSuccessListener", new SuccessListener(tcs));
            task.Call<AndroidJavaObject>("addOnFailureListener", new FailureListener(tcs));
            return tcs.Task;
        }

        /// <summary>com.google.android.gms.tasks.OnSuccessListener 구현 — 정보에서 값을 꺼내 넘긴다.</summary>
        private sealed class SuccessListener : AndroidJavaProxy
        {
            private readonly TaskCompletionSource<InfoSnapshot> _tcs;

            public SuccessListener(TaskCompletionSource<InfoSnapshot> tcs)
                : base("com.google.android.gms.tasks.OnSuccessListener") => _tcs = tcs;

            // Java 쪽 메서드 이름 그대로(onSuccess) 써야 불린다.
            public void onSuccess(AndroidJavaObject info)
            {
                try
                {
                    int availability = info.Call<int>("updateAvailability");
                    int availableCode = info.Call<int>("availableVersionCode");
                    bool immediateAllowed = info.Call<bool>("isUpdateTypeAllowed", AppUpdateTypeImmediate);
                    _tcs.TrySetResult(new InfoSnapshot(info, availability, availableCode, immediateAllowed));
                }
                catch (Exception e)
                {
                    _tcs.TrySetException(e);
                }
            }
        }

        /// <summary>com.google.android.gms.tasks.OnFailureListener 구현.</summary>
        private sealed class FailureListener : AndroidJavaProxy
        {
            private readonly TaskCompletionSource<InfoSnapshot> _tcs;

            public FailureListener(TaskCompletionSource<InfoSnapshot> tcs)
                : base("com.google.android.gms.tasks.OnFailureListener") => _tcs = tcs;

            public void onFailure(AndroidJavaObject exception)
            {
                _tcs.TrySetException(new InvalidOperationException("PlayAppUpdateQueryFailed"));
            }
        }
#endif
    }
}
