// ============================================================================
// LoginNetworkErrorPopupSetup.cs
// [1회성 에디터 스크립트] Login.unity 의 네트워크 오류 팝업(NetworkErrorPopup)을 아래 세 가지로 고친다.
//   1) 본문 연결: NetworkErrorPopup 의 _messageText 칸에 Panel/MessageText 를 연결한다.
//      (지금은 연결이 없어 본문이 「메시지」 자리 글자로 나온다 — 연결하면 코드가 안내 문구를 넣는다.)
//   2) 「취소」 버튼 숨김: Panel/ButtonContainer/CancelButton 을 끈다(비활성).
//      누를 때 연결된 동작이 없는 버튼이라, 남겨 두면 눌러도 아무 일도 없다.
//   3) 그리는 순서: 팝업 Canvas 의 SortingOrder 를 200 → 250(모달 대역)으로 올린다.
//      스플래시(200)와 같은 값이라, 앱 시작 직후 스플래시 위에 팝업을 띄울 때 가려질 수 있다.
//      250 은 GameSystemRules_CanvasSortingOrder 「모달 팝업」 대역이다.
//
// 실행 방법:
//   Unity 상단 메뉴 → Hexiege → Setup → Login → Wire Network Error Popup
//   Console 에 "[LoginNetworkErrorPopupSetup] 완료" 줄이 나오면 성공.
//   "[LoginNetworkErrorPopupSetup] 중단" 줄이 나오면 아무것도 바꾸지 않은 것이다(검사를 쓰기 전에 모두 끝낸다).
//   배치모드로도 실행할 수 있다: -batchmode -quit -projectPath <경로>
//     -executeMethod Hexiege.EditorTools.LoginNetworkErrorPopupSetup.Run
//
// 여러 번 실행해도 결과가 같다(멱등). 이미 고쳐진 항목은 「그대로」로 로그에 남는다.
//
// 저장 범위:
//   Login.unity 하나만 저장한다. 다른 씬이 열려 있고 바뀐 내용이 있으면 먼저 저장할지 Unity 가 묻는다.
//   (.claude/mistakes.md 2026-10-07 — 자동화 중 대상 외 씬이 저장된 사고 재발 방지)
//
// 사용 후 정리:
//   실행 · 확인이 끝나면 이 파일(과 .meta)을 지운다(WORKFLOW [5-2] · [4] 절차 — 삭제는 사용자 승인 후).
//   런타임 코드는 이 파일을 참조하지 않는다.
//
// 위치: Assets/Editor/Setup (Assembly-CSharp-Editor). 네임스페이스 Hexiege.EditorTools(셋업 스크립트 관례).
// Task: Assets/_Project/Docs/_Tasks/2026-12-17/11_17_login-offline-notice/Plan.md 3-5 · 4절.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hexiege.Presentation;

namespace Hexiege.EditorTools
{
    /// <summary>
    /// Login 씬 네트워크 오류 팝업의 본문 연결 · 취소 버튼 숨김 · 그리는 순서 조정을 수행하는 1회성 에디터 메뉴.
    /// </summary>
    public static class LoginNetworkErrorPopupSetup
    {
        private const string MenuPath = "Hexiege/Setup/Login/Wire Network Error Popup";
        private const string LogPrefix = "[LoginNetworkErrorPopupSetup]";
        private const string ScenePath = "Assets/_Project/Scenes/Login.unity";

        private const string MessageTextPath = "Panel/MessageText";
        private const string CancelButtonPath = "Panel/ButtonContainer/CancelButton";
        private const string MessageFieldName = "_messageText";
        private const int ModalSortingOrder = 250;

        [MenuItem(MenuPath)]
        public static void Run()
        {
            // 0) 다른 씬의 바뀐 내용은 사용자가 정하게 한다 — 이 도구가 대신 저장하지 않는다.
            if (!UnityEngine.Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning($"{LogPrefix} 중단 — 열린 씬 저장 여부 확인에서 취소했다. 아무것도 바꾸지 않았다.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"{LogPrefix} 중단 — 씬을 열지 못했다: {ScenePath}");
                return;
            }

            // 1) 검사 — 쓰기 전에 대상이 모두 있는지 확인한다.
            var popups = new List<NetworkErrorPopup>();
            foreach (GameObject root in scene.GetRootGameObjects())
                popups.AddRange(root.GetComponentsInChildren<NetworkErrorPopup>(true));
            if (popups.Count != 1)
            {
                Debug.LogError($"{LogPrefix} 중단 — Login 씬의 NetworkErrorPopup 이 1개가 아니다(찾은 개수 {popups.Count}).");
                return;
            }
            NetworkErrorPopup popup = popups[0];

            Transform messageTransform = popup.transform.Find(MessageTextPath);
            TextMeshProUGUI messageText = messageTransform != null ? messageTransform.GetComponent<TextMeshProUGUI>() : null;
            Transform cancelTransform = popup.transform.Find(CancelButtonPath);
            Canvas canvas = popup.GetComponent<Canvas>();
            var popupSo = new SerializedObject(popup);
            SerializedProperty messageField = popupSo.FindProperty(MessageFieldName);

            var missing = new List<string>();
            if (messageText == null) missing.Add($"{MessageTextPath}(TextMeshProUGUI)");
            if (cancelTransform == null) missing.Add(CancelButtonPath);
            if (canvas == null) missing.Add("NetworkErrorPopup 의 Canvas");
            if (messageField == null) missing.Add($"NetworkErrorPopup.{MessageFieldName} 칸(코드가 아직 컴파일되지 않았을 수 있다)");
            if (missing.Count > 0)
            {
                Debug.LogError($"{LogPrefix} 중단 — 찾지 못한 대상: {string.Join(", ", missing)}. 아무것도 바꾸지 않았다.");
                return;
            }

            // 2) 쓰기
            bool changed = false;

            if (messageField.objectReferenceValue != messageText)
            {
                messageField.objectReferenceValue = messageText;
                popupSo.ApplyModifiedProperties();
                Debug.Log($"{LogPrefix} 본문 연결: {MessageFieldName} ← {MessageTextPath}");
                changed = true;
            }
            else
            {
                Debug.Log($"{LogPrefix} 본문 연결: 그대로(이미 연결됨)");
            }

            if (cancelTransform.gameObject.activeSelf)
            {
                Undo.RecordObject(cancelTransform.gameObject, "Hide CancelButton");
                cancelTransform.gameObject.SetActive(false);
                Debug.Log($"{LogPrefix} 취소 버튼: 비활성으로 바꿈({CancelButtonPath})");
                changed = true;
            }
            else
            {
                Debug.Log($"{LogPrefix} 취소 버튼: 그대로(이미 비활성)");
            }

            if (canvas.sortingOrder != ModalSortingOrder || !canvas.overrideSorting)
            {
                Undo.RecordObject(canvas, "Raise NetworkErrorPopup SortingOrder");
                int before = canvas.sortingOrder;
                canvas.overrideSorting = true;
                canvas.sortingOrder = ModalSortingOrder;
                EditorUtility.SetDirty(canvas);
                Debug.Log($"{LogPrefix} 그리는 순서: {before} → {ModalSortingOrder}");
                changed = true;
            }
            else
            {
                Debug.Log($"{LogPrefix} 그리는 순서: 그대로({ModalSortingOrder})");
            }

            // 3) 저장 — Login.unity 하나만.
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"{LogPrefix} 중단 — Login.unity 저장에 실패했다. Unity 창에서 직접 저장(Ctrl+S)할 것.");
                    return;
                }
            }

            Debug.Log($"{LogPrefix} 완료 — {(changed ? "Login.unity 를 저장했다" : "바꿀 것이 없었다")}. " +
                      "Hierarchy 에서 Canvas/SafeAreaContainer/NetworkErrorPopup 을 선택해 Inspector 로 확인할 것.");
        }
    }
}
