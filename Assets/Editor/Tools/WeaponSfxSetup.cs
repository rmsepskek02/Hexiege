// ============================================================================
// WeaponSfxSetup.cs  (Assets/Editor/Tools/)
//
// 무기 묶음 공격 SFX 배치 도구 (2026-12-14, 사용자 청취 선택).
//   총기 약 gun-light-v1 / 총기 강 gun-heavy-v2 / 타격 약 hit-light-v1
//   타격 중 hit-medium-v7 / 타격 강 hit-heavy-v4
//   날붙이 약 blade-light-v4 / 날붙이 중 blade-medium-v6
//   BattleAxe 전용 axe-swing-v3
// 묶음 배정은 VFXSFXList.md 「유닛 공격 사운드」 표를 따른다. 재실행 멱등.
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Hexiege.Domain;

namespace Hexiege.EditorTools
{
    public static class WeaponSfxSetup
    {
        private const string SoundConfigPath = "Assets/_Project/Resources/Config/SoundConfig.asset";
        private const string UnitsDir = "Assets/_Project/Audio/SFX/Units/";

        private static readonly (UnitType Unit, string File, float Volume)[] Assignments =
        {
            (UnitType.Assault, "sfx_gun_light_attack.ogg", 0.8f),
            (UnitType.Sniper, "sfx_gun_heavy_attack.ogg", 0.9f),
            (UnitType.FlameSpirit, "sfx_strike_light_attack.ogg", 0.8f),
            (UnitType.EagleArcher, "sfx_strike_light_attack.ogg", 0.8f),
            (UnitType.EmberSpirit, "sfx_strike_medium_attack.ogg", 0.85f),
            (UnitType.DustSpirit, "sfx_strike_medium_attack.ogg", 0.85f),
            (UnitType.TideSpirit, "sfx_strike_medium_attack.ogg", 0.85f),
            (UnitType.BoulderSpirit, "sfx_strike_heavy_attack.ogg", 0.9f),
            (UnitType.BearGuard, "sfx_strike_heavy_attack.ogg", 0.9f),
            (UnitType.RhinoBreaker, "sfx_strike_heavy_attack.ogg", 0.9f),
            (UnitType.LittleKnight, "sfx_blade_light_attack.ogg", 0.85f),
            (UnitType.RabbitTrickster, "sfx_blade_light_attack.ogg", 0.85f),
            (UnitType.SpearMan, "sfx_blade_medium_attack.ogg", 0.85f),
            (UnitType.LionKnight, "sfx_blade_medium_attack.ogg", 0.85f),
            (UnitType.BattleAxe, "sfx_battleaxe_attack.ogg", 0.9f),
        };

        [MenuItem("Hexiege/Audio/무기 묶음 공격 SFX 연결")]
        public static void Run()
        {
            Setup();
        }

        public static void RunBatch()
        {
            try
            {
                Setup();
                Debug.Log("[WEAPON-SFX-SETUP] 완료");
            }
            catch (Exception e)
            {
                Debug.LogError("[WEAPON-SFX-SETUP] 실패: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void Setup()
        {
            var clipMap = new Dictionary<string, AudioClip>();
            foreach (var (_, file, _) in Assignments)
            {
                if (!clipMap.ContainsKey(file))
                    clipMap[file] = ImportClip(UnitsDir + file);
            }

            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoundConfigPath);
            if (config == null)
                throw new InvalidOperationException("SoundConfig 를 찾을 수 없음: " + SoundConfigPath);

            var so = new SerializedObject(config);
            SerializedProperty entries = so.FindProperty("_unitSoundEntries");
            if (entries == null)
                throw new InvalidOperationException("SoundConfig._unitSoundEntries 필드 없음");

            foreach (var (unit, file, volume) in Assignments)
            {
                SerializedProperty entry = FindOrAddEntry(entries, (int)unit);
                entry.FindPropertyRelative("attackClip").objectReferenceValue = clipMap[file];
                entry.FindPropertyRelative("attackVolume").floatValue = volume;
                Debug.Log($"[WEAPON-SFX-SETUP] {unit} <- {file} vol {volume}");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static SerializedProperty FindOrAddEntry(SerializedProperty entries, int unitTypeValue)
        {
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("unitType").intValue == unitTypeValue)
                    return entry;
            }

            int index = entries.arraySize;
            entries.arraySize = index + 1;
            SerializedProperty added = entries.GetArrayElementAtIndex(index);
            added.FindPropertyRelative("unitType").intValue = unitTypeValue;
            added.FindPropertyRelative("attackClip").objectReferenceValue = null;
            added.FindPropertyRelative("attackVolume").floatValue = 0.85f;
            added.FindPropertyRelative("attackIsPriority").boolValue = false;
            added.FindPropertyRelative("deathClip").objectReferenceValue = null;
            added.FindPropertyRelative("deathVolume").floatValue = 0f;
            return added;
        }

        private static AudioClip ImportClip(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new InvalidOperationException("클립을 찾을 수 없음: " + path);
            Debug.Log($"[WEAPON-SFX-SETUP] {path} length {clip.length:F2}s");
            return clip;
        }
    }
}
