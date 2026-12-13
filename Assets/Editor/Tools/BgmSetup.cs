// ============================================================================
// BgmSetup.cs  (Assets/Editor/Tools/)
//
// 타이틀(로그인)·로비 BGM 배치 도구 (2026-12-13, 사용자 결정).
//   - 타이틀(스크린/로그인) 화면: bgm_login.ogg (다크 신스 앰비언트 v6, 64초 루프)
//   - 로비 화면: bgm_lobby.ogg (밝은 행진풍 v5, 68.6초 루프)
// 두 클립을 SoundConfig 의 _loginBgm/_lobbyBgm 칸에 연결한다.
// 재생은 기존 AudioManager 가 씬 이름(Login/Lobby)으로 자동 전환·크로스페이드·루프한다.
// 재실행해도 결과가 같다(멱등).
// ============================================================================

using System;
using UnityEditor;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class BgmSetup
    {
        private const string LoginBgmPath = "Assets/_Project/Audio/BGM/bgm_login.ogg";
        private const string LobbyBgmPath = "Assets/_Project/Audio/BGM/bgm_lobby.ogg";
        private const string SoundConfigPath = "Assets/_Project/Resources/Config/SoundConfig.asset";

        [MenuItem("Hexiege/Audio/타이틀·로비 BGM 연결")]
        public static void Run()
        {
            Setup();
        }

        public static void RunBatch()
        {
            try
            {
                Setup();
                Debug.Log("[BGM-SETUP] 완료");
            }
            catch (Exception e)
            {
                Debug.LogError("[BGM-SETUP] 실패: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void Setup()
        {
            AudioClip login = ImportBgm(LoginBgmPath);
            AudioClip lobby = ImportBgm(LobbyBgmPath);

            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath);
            if (config == null)
                throw new InvalidOperationException("SoundConfig 를 찾을 수 없음: " + SoundConfigPath);

            var so = new SerializedObject(config);
            SetClip(so, "_loginBgm", login);
            SetClip(so, "_lobbyBgm", lobby);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 검증: 다시 읽어 연결·길이 확인
            var check = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath));
            Verify(check, "_loginBgm", LoginBgmPath);
            Verify(check, "_lobbyBgm", LobbyBgmPath);
            Debug.Log($"[BGM-SETUP] login={login.name} {login.length:F1}s, lobby={lobby.name} {lobby.length:F1}s 연결 완료");
        }

        private static AudioClip ImportBgm(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming; // 긴 BGM 은 스트리밍
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = true;
                importer.forceToMono = false;
                importer.SaveAndReimport();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new InvalidOperationException("BGM 클립을 불러올 수 없음: " + path);
            if (clip.length < 10f)
                throw new InvalidOperationException($"BGM 클립이 너무 짧음: {path} {clip.length:F1}s");
            return clip;
        }

        private static void SetClip(SerializedObject so, string field, AudioClip clip)
        {
            var prop = so.FindProperty(field);
            if (prop == null)
                throw new InvalidOperationException("SoundConfig 필드 없음: " + field);
            prop.objectReferenceValue = clip;
        }

        private static void Verify(SerializedObject so, string field, string expectedPath)
        {
            var prop = so.FindProperty(field);
            var clip = prop != null ? prop.objectReferenceValue as AudioClip : null;
            if (clip == null)
                throw new InvalidOperationException($"검증 실패: {field} 비어 있음");
            string actual = AssetDatabase.GetAssetPath(clip);
            if (actual != expectedPath)
                throw new InvalidOperationException($"검증 실패: {field}={actual}, 기대={expectedPath}");
        }
    }
}
