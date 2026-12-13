// ============================================================================
// ResultBgmSetup.cs  (Assets/Editor/Tools/)
//
// 승리/패배 BGM 배치 도구 (2026-12-14, 사용자 결정).
//   - 승리: bgm_victory.ogg (오케스트라 팡파레 v1, 34.3초 루프)
//   - 패배: bgm_defeat.ogg (피아노 단독 v3, 43.6초 루프)
// SoundConfig의 _victoryBgm/_defeatBgm 칸에 연결한다.
// 재생은 AudioManager가 OnGameEnd에서 로컬 승패를 판정해 전환한다.
// 재실행해도 결과가 같다(멱등).
// ============================================================================

using System;
using UnityEditor;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class ResultBgmSetup
    {
        private const string SoundConfigPath = "Assets/_Project/Resources/Config/SoundConfig.asset";

        private static readonly (string Field, string Path)[] ConfigClips =
        {
            ("_victoryBgm", "Assets/_Project/Audio/BGM/bgm_victory.ogg"),
            ("_defeatBgm", "Assets/_Project/Audio/BGM/bgm_defeat.ogg"),
        };

        [MenuItem("Hexiege/Audio/승리·패배 BGM 연결")]
        public static void Run()
        {
            Setup();
        }

        public static void RunBatch()
        {
            try
            {
                Setup();
                Debug.Log("[RESULT-BGM-SETUP] 완료");
            }
            catch (Exception e)
            {
                Debug.LogError("[RESULT-BGM-SETUP] 실패: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void Setup()
        {
            var clipMap = new System.Collections.Generic.Dictionary<string, AudioClip>();
            foreach (var (field, path) in ConfigClips)
                clipMap[field] = ImportClip(path);

            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath);
            if (config == null)
                throw new InvalidOperationException("SoundConfig 를 찾을 수 없음: " + SoundConfigPath);

            var so = new SerializedObject(config);
            foreach (var (field, _) in ConfigClips)
            {
                var prop = so.FindProperty(field);
                if (prop == null)
                    throw new InvalidOperationException("SoundConfig 필드 없음: " + field);
                prop.objectReferenceValue = clipMap[field];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var check = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath));
            foreach (var (field, path) in ConfigClips)
            {
                var prop = check.FindProperty(field);
                var clip = prop != null ? prop.objectReferenceValue as AudioClip : null;
                if (clip == null)
                    throw new InvalidOperationException($"검증 실패: {field} 비어 있음");
                string actual = AssetDatabase.GetAssetPath(clip);
                if (actual != path)
                    throw new InvalidOperationException($"검증 실패: {field}={actual}, 기대={path}");
                Debug.Log($"[RESULT-BGM-SETUP] {field}={path} {clip.length:F1}s");
            }
            Debug.Log("[RESULT-BGM-SETUP] 연결 완료");
        }

        private static AudioClip ImportClip(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming;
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
                throw new InvalidOperationException("오디오 클립을 불러올 수 없음: " + path);
            return clip;
        }
    }
}
