// ============================================================================
// AudioBatchSetup.cs  (Assets/Editor/Tools/)
//
// 인게임/서든데스 BGM·전장 환경음·UI 사운드 배치 도구 (2026-12-14, 사용자 결정).
//   - 전투 BGM 2곡 교대: bgm_battle_1.ogg(촘촘한 타악 v9) / bgm_battle_2.ogg(북+신스 v10)
//   - 서든데스 BGM 2곡 교대: bgm_suddendeath_1.ogg(풍부한 버전 v3b) / bgm_suddendeath_2.ogg(전투 고조형 v3d)
//     서든데스 진입 이벤트(OnSuddenDeathStarted) 구독으로 AudioManager.PlaySuddenDeathBgm() 전환 (2026-12-17 판정 2단계).
//   - 전장 환경음: amb_battlefield.ogg(전장 먼 소리 amb-v2) — 전투/서든데스 중 낮은 볼륨 루프
//   - UI 세트4(돌/금속 중세풍): 클릭/확인/취소만 연결. 골드·타이머는 연결하지 않음(사용자 결정).
// 타이틀(bgm_login)·로비(bgm_lobby) 연결은 건드리지 않는다. 재실행해도 결과가 같다(멱등).
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hexiege.Presentation;

namespace Hexiege.EditorTools
{
    public static class AudioBatchSetup
    {
        private const string SoundConfigPath = "Assets/_Project/Resources/Config/SoundConfig.asset";
        private const string LoginScenePath = "Assets/_Project/Scenes/Login.unity";

        private static readonly (string Field, string Path)[] ConfigClips =
        {
            ("_battleBgm", "Assets/_Project/Audio/BGM/bgm_battle_1.ogg"),
            ("_battleBgmAlt", "Assets/_Project/Audio/BGM/bgm_battle_2.ogg"),
            ("_suddenDeathBgm", "Assets/_Project/Audio/BGM/bgm_suddendeath_1.ogg"),
            ("_suddenDeathBgmAlt", "Assets/_Project/Audio/BGM/bgm_suddendeath_2.ogg"),
            ("_battleAmbient", "Assets/_Project/Audio/Ambient/amb_battlefield.ogg"),
        };

        private static readonly (UiEffectKey Key, string Path, float Volume)[] UiClips =
        {
            (UiEffectKey.ButtonClick, "Assets/_Project/Audio/SFX/UI/sfx_ui_button_click.ogg", 0.8f),
            (UiEffectKey.ButtonConfirm, "Assets/_Project/Audio/SFX/UI/sfx_ui_button_confirm.ogg", 0.9f),
            (UiEffectKey.ButtonCancel, "Assets/_Project/Audio/SFX/UI/sfx_ui_button_cancel.ogg", 0.8f),
        };

        [MenuItem("Hexiege/Audio/인게임·서든데스 BGM·환경음·UI 연결")]
        public static void Run()
        {
            Setup();
        }

        public static void RunBatch()
        {
            try
            {
                Setup();
                Debug.Log("[AUDIO-SETUP] 완료");
            }
            catch (Exception e)
            {
                Debug.LogError("[AUDIO-SETUP] 실패: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void Setup()
        {
            // 1) 클립 임포트 설정 (BGM/환경음 스트리밍, UI 짧은 소리는 메모리 해제형)
            var configClipMap = new Dictionary<string, AudioClip>();
            foreach (var (field, path) in ConfigClips)
                configClipMap[field] = ImportClip(path, streaming: true);

            var uiClipMap = new Dictionary<UiEffectKey, (AudioClip Clip, float Volume)>();
            foreach (var (key, path, volume) in UiClips)
                uiClipMap[key] = (ImportClip(path, streaming: false), volume);

            // 2) SoundConfig 연결 (타이틀/로비 칸은 건드리지 않음)
            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath);
            if (config == null)
                throw new InvalidOperationException("SoundConfig 를 찾을 수 없음: " + SoundConfigPath);

            var so = new SerializedObject(config);
            foreach (var (field, _) in ConfigClips)
                SetClip(so, field, configClipMap[field]);
            var ambientVolume = so.FindProperty("_battleAmbientVolume");
            if (ambientVolume != null)
                ambientVolume.floatValue = 0.25f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            // 3) Login 씬 AudioManager UI 사운드 항목 연결 (클릭/확인/취소만, 기존 다른 항목 유지)
            Scene scene = EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Single);
            AudioManager audioManager = UnityEngine.Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
            if (audioManager == null)
                throw new InvalidOperationException("Login 씬에서 AudioManager 를 찾을 수 없음");

            var audioSo = new SerializedObject(audioManager);
            SerializedProperty entries = audioSo.FindProperty("_uiSoundEntries");
            if (entries == null)
                throw new InvalidOperationException("AudioManager._uiSoundEntries 필드 없음");

            // 기존 항목 중 이번에 연결하는 키가 아닌 것은 유지
            var kept = new List<(int Key, UnityEngine.Object Clip, float Volume)>();
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                int key = entry.FindPropertyRelative("key").enumValueIndex;
                if (uiClipMap.ContainsKey((UiEffectKey)key))
                    continue;
                kept.Add((key,
                    entry.FindPropertyRelative("clip").objectReferenceValue,
                    entry.FindPropertyRelative("volume").floatValue));
            }

            entries.arraySize = kept.Count + uiClipMap.Count;
            int index = 0;
            foreach (var (key, clip, volume) in kept)
                WriteEntry(entries, index++, key, clip, volume);
            foreach (var (key, path, volume) in UiClips)
                WriteEntry(entries, index++, (int)key, uiClipMap[key].Clip, volume);

            audioSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(audioManager);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4) 검증: SoundConfig 다시 읽어 연결 확인
            var check = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath));
            foreach (var (field, path) in ConfigClips)
                Verify(check, field, path);
            Verify(check, "_loginBgm", "Assets/_Project/Audio/BGM/bgm_login.ogg");
            Verify(check, "_lobbyBgm", "Assets/_Project/Audio/BGM/bgm_lobby.ogg");

            foreach (var (field, path) in ConfigClips)
                Debug.Log($"[AUDIO-SETUP] {field}={path} {configClipMap[field].length:F1}s");
            foreach (var (key, path, _) in UiClips)
                Debug.Log($"[AUDIO-SETUP] UI {key}={path} {uiClipMap[key].Clip.length:F2}s");
            Debug.Log("[AUDIO-SETUP] 연결 완료");
        }

        private static void WriteEntry(SerializedProperty entries, int index, int key, UnityEngine.Object clip, float volume)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("key").enumValueIndex = key;
            entry.FindPropertyRelative("clip").objectReferenceValue = clip;
            entry.FindPropertyRelative("volume").floatValue = volume;
        }

        private static AudioClip ImportClip(string path, bool streaming)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                var settings = importer.defaultSampleSettings;
                settings.loadType = streaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                settings.preloadAudioData = !streaming;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = streaming;
                importer.forceToMono = false;
                importer.SaveAndReimport();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new InvalidOperationException("오디오 클립을 불러올 수 없음: " + path);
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
