// ============================================================================
// RunUnitActionSelfValidation.StatusEffects.cs
// [2026-12-28 상태 이펙트 다듬기] 독 · 힐 · 화상의 새 모습에 필요한 연결을 확인한다.
//   ST-1 프리셋: 몸 재질 2장 · 셰이더 이름 · 그리는 순서 · 둘레 맞춤 켜짐
//   ST-2 둘레 맞춤 공식과 잘못된 입력
//   ST-3 덧그리기 붙이고 떼기: 원래 재질이 끝까지 그대로인지, 두 이펙트가 겹쳐도 덧그리는 횟수가 늘지 않는지
//   ST-4 실제 EffectManager 재생: 시작하면 붙고, 테두리 스위치를 끄면 선만 빠지고, 종료 · 거부 · 강제 정리 · 재시작 정리에서 떨어지는지
//   ST-5 유닛 모델: 같은 자리의 점들이 한 방향으로 부풀도록 준비됐는지(UnitOutlineNormalImporter). 준비되지 않았으면 테두리가 끊긴다
// 화면에 실제로 어떻게 보이는지는 여기서 알 수 없다 — 사용자 확인이 필요하다.
// ============================================================================

using System.Collections.Generic;
using Hexiege.Application;
using Hexiege.Domain;
using Hexiege.Presentation;
using UnityEditor;
using UnityEngine;

namespace Hexiege.Editor.Combat
{
    public static partial class RunUnitActionSelfValidation
    {
        /// <summary>
        /// 둘레 맞춤이 켜진 프리셋의 재생 뒤 모듈 값 비교: Shape 반지름만 공식대로 바뀌고 나머지는 프리팹 그대로여야 한다.
        /// </summary>
        /// <param name="played">재생 뒤 값.</param>
        /// <param name="authored">프리팹 그대로의 값.</param>
        /// <param name="preset">재생한 프리셋.</param>
        /// <param name="bodyRadius">대상 몸통 반경(월드 미터).</param>
        /// <param name="effect">재생한 이펙트의 Transform(걸린 배율을 읽는다).</param>
        /// <param name="label">실패 메시지에 붙일 이름.</param>
        private static void RequireRingFitOnly(WidthFitModules[] played, WidthFitModules[] authored, EffectPreset preset, float bodyRadius,
            Transform effect, string label)
        {
            bool computable = VfxPoolItem.TryComputeRingFit(bodyRadius, Mathf.Abs(effect.lossyScale.x), out float factor);
            Require(preset.RingFitEnabled && computable, "[STATUS ST-2] Ring fit is enabled and computable: " + label);
            Require(played.Length == authored.Length, "[STATUS ST-2] Same particle systems: " + label);
            var expected = (WidthFitModules[])authored.Clone();
            for (int i = 0; i < expected.Length; i++)
                if (expected[i].EmissionEnabled && expected[i].ShapeEnabled)
                {
                    Require(Mathf.Abs(played[i].ShapeRadius - authored[i].ShapeRadius * factor) < 1e-4f,
                        "[STATUS ST-2] Emission radius follows the body radius: " + label);
                    expected[i].ShapeRadius = played[i].ShapeRadius; // 반지름은 바로 위에서 따로 봤으니 나머지 값만 비교한다
                }
            Require(SameWidthFitModules(played, expected), "[STATUS ST-2] Only the emission radius changes: " + label);
        }

        private static void ValidateStatusBodyMaterials(UnitEffectConfig units)
        {
            var poison = units.GetTimedDamage(UnitType.MushroomBomber);
            var burn = units.GetTimedDamage(UnitType.InfernoSpirit);
            var heal = units.GetHeal(UnitType.BloomFairy);

            // ST-1
            foreach (var preset in new[] { poison, burn, heal })
            {
                Require(preset.RingFitEnabled, "[STATUS ST-1] Ring fit is on: " + preset.name);
                Require(preset.BodyOverlayMaterial != null && preset.BodyOverlayMaterial.shader != null
                        && preset.BodyOverlayMaterial.shader.name == "Hexiege/VFX/StatusBody" && preset.BodyOverlayMaterial.shader.isSupported,
                    "[STATUS ST-1] Body overlay material uses a compiled StatusBody shader: " + preset.name);
                Require(preset.BodyOutlineMaterial != null && preset.BodyOutlineMaterial.shader != null
                        && preset.BodyOutlineMaterial.shader.name == "Hexiege/VFX/StatusOutline" && preset.BodyOutlineMaterial.shader.isSupported,
                    "[STATUS ST-1] Outline material uses a compiled StatusOutline shader: " + preset.name);
                // 몸 표시(스텐실)를 남기는 재질이 먼저, 테두리가 다음, 파티클(3000)이 마지막이어야 한다
                Require(preset.BodyOverlayMaterial.renderQueue > 2500 && preset.BodyOverlayMaterial.renderQueue < preset.BodyOutlineMaterial.renderQueue
                        && preset.BodyOutlineMaterial.renderQueue < 3000,
                    "[STATUS ST-1] Draw order is body overlay, outline, particles: " + preset.name);
            }

            // ST-2 — 기준 반경 0.25m · 배율 1이면 1배, 키(배율)가 커진 만큼은 나눠서 두 번 커지지 않게 한다
            Require(VfxPoolItem.TryComputeRingFit(.25f, 1f, out float same) && Mathf.Approximately(same, 1f)
                    && VfxPoolItem.TryComputeRingFit(.4f, .5f, out float wide) && Mathf.Abs(wide - 3.2f) < 1e-4f
                    && !VfxPoolItem.TryComputeRingFit(0f, 1f, out float none) && none == 1f
                    && !VfxPoolItem.TryComputeRingFit(float.NaN, 1f, out _) && !VfxPoolItem.TryComputeRingFit(.3f, 0f, out _)
                    && !VfxPoolItem.TryComputeRingFit(float.PositiveInfinity, 1f, out _),
                "[STATUS ST-2] Ring fit = body radius ÷ (0.25 × world scale); unusable input changes nothing.");

            ValidateStatusBodyAttachRelease(units, poison, burn, heal);
            ValidateUnitOutlineDirections();
        }

        private static void ValidateStatusBodyAttachRelease(UnitEffectConfig units, EffectPreset poison, EffectPreset burn, EffectPreset heal)
        {
            var root = new GameObject("StatusBodyFixture") { hideFlags = HideFlags.HideAndDontSave };
            Material original = null;
            var channel = new TimedDamageEffectChannel();
            try
            {
                // 유닛 흉내: 빈 pose 아래에 몸(상자)과 무기(공) 렌더러 2개
                original = new Material(poison.BodyOverlayMaterial.shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 2000 };
                var pose = new GameObject("StatusBodyPose");
                pose.transform.SetParent(root.transform, false);
                var renderers = new List<Renderer>();
                foreach (var shape in new[] { PrimitiveType.Cube, PrimitiveType.Sphere })
                {
                    var part = GameObject.CreatePrimitive(shape);
                    part.transform.SetParent(pose.transform, false);
                    renderers.Add(part.GetComponent<Renderer>());
                    renderers[renderers.Count - 1].sharedMaterial = original;
                }
                void RequireMaterials(string label, params Material[] expected)
                {
                    foreach (var renderer in renderers)
                    {
                        var actual = renderer.sharedMaterials;
                        bool match = actual.Length == expected.Length;
                        for (int i = 0; match && i < expected.Length; i++) match = actual[i] == expected[i];
                        Require(match, label + " — count=" + actual.Length);
                    }
                }

                // ST-3
                var overlay = StatusBodyOverlay.Attach(pose.transform, heal.BodyOverlayMaterial, heal.BodyOutlineMaterial, out int healToken);
                Require(overlay != null && overlay.TargetCount == 2, "[STATUS ST-3] Both model renderers are found.");
                RequireMaterials("[STATUS ST-3] One effect appends its two materials after the original", original, heal.BodyOverlayMaterial, heal.BodyOutlineMaterial);
                Require(!overlay.enabled, "[STATUS ST-3] A single effect needs no per-frame update.");
                StatusBodyOverlay.Attach(pose.transform, burn.BodyOverlayMaterial, burn.BodyOutlineMaterial, out int burnToken);
                Require(overlay.ActiveCount == 2 && overlay.enabled && renderers[0].sharedMaterials.Length == 3,
                    "[STATUS ST-3] Two effects alternate without extra draws.");
                overlay.Release(healToken);
                RequireMaterials("[STATUS ST-3] The remaining effect stays", original, burn.BodyOverlayMaterial, burn.BodyOutlineMaterial);
                overlay.Release(healToken); // 두 번 떼도 남은 이펙트에 영향이 없다
                Require(overlay.ActiveCount == 1, "[STATUS ST-3] Releasing twice is harmless.");
                overlay.Release(burnToken);
                RequireMaterials("[STATUS ST-3] The original material is untouched after release", original);
                Require(StatusBodyOverlay.Attach(pose.transform, null, null, out int emptyToken) == null && emptyToken == 0,
                    "[STATUS ST-3] Nothing to draw attaches nothing.");

                // ST-4
                var manager = root.AddComponent<EffectManager>();
                typeof(EffectManager).GetField("_vfxContainer", VfxFields).SetValue(manager, root.transform);
                manager.Initialize(units, null, null);
                int nextUnit = 98400;
                VfxPoolItem Start(TimedDamageVisual visual)
                {
                    var item = manager.StartTimedDamageEffect(channel.Upsert(VfxUnit(nextUnit++), 1, visual, 3f), pose.transform, channel, UnitType.BearGuard);
                    Require(item != null, "[STATUS ST-4] Timed damage starts: " + visual);
                    return item;
                }
                var expectedLine = units.StatusOutlineEnabled ? poison.BodyOutlineMaterial : null;
                var poisonItem = Start(TimedDamageVisual.Poison);
                if (expectedLine != null) RequireMaterials("[STATUS ST-4] Poison start draws body and outline", original, poison.BodyOverlayMaterial, expectedLine);
                else RequireMaterials("[STATUS ST-4] Poison start with the outline switch off draws the body only", original, poison.BodyOverlayMaterial);
                poisonItem.StopTimedDamage(poisonItem.DamageLease, "Expired");
                RequireMaterials("[STATUS ST-4] Poison stop releases the body at once", original);

                // 테두리 스위치 끔: 설정 에셋을 바꾸지 않고 AttachStatusBody에 직접 넣어 본다
                var burnItem = Start(TimedDamageVisual.Burn);
                burnItem.AttachStatusBody(pose.transform, burn, false);
                RequireMaterials("[STATUS ST-4] Outline off keeps the charred body only", original, burn.BodyOverlayMaterial);
                burnItem.RejectTimedDamageAcquire();
                RequireMaterials("[STATUS ST-4] Rejected start releases the body", original);
                burnItem = Start(TimedDamageVisual.Burn);
                typeof(VfxPoolItem).GetMethod("OnDisable", VfxFields).Invoke(burnItem, null);
                RequireMaterials("[STATUS ST-4] Forced teardown releases the body", original);
                poisonItem = Start(TimedDamageVisual.Poison);
                poisonItem.ForceReturnForRestart();
                RequireMaterials("[STATUS ST-4] Restart cleanup releases the body", original);

                var healItem = manager.StartBloomEffect(new BloomHealEffectChannel().Grant(VfxUnit(nextUnit++)), pose.transform, UnitType.BearGuard,
                    new BloomHealEffectDiagnostics());
                Require(healItem != null && renderers[0].sharedMaterials.Length > 1, "[STATUS ST-4] Heal start draws on the body.");
                healItem.StopBloom(healItem.BloomLease, "FixtureStop");
                RequireMaterials("[STATUS ST-4] Heal stop releases the body at once", original);
            }
            finally
            {
                channel.CloseVisuals("FixtureEnd");
                UnityEngine.Object.DestroyImmediate(root);
                if (original != null) UnityEngine.Object.DestroyImmediate(original);
            }
        }

        /// <summary>
        /// ST-5. 유닛 모델마다 "같은 자리에 있는 점들의 부풀릴 방향이 같은지" 본다. 다르면 그 유닛의 테두리가 면 사이에서 끊긴다.
        /// 여기서 실패하면 Models/Units 폴더를 다시 가져오기(Reimport)한 뒤 다시 돌린다.
        /// </summary>
        private static void ValidateUnitOutlineDirections()
        {
            int models = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { UnitOutlineNormalImporter.UnitModelFolder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(asset is Mesh mesh)) continue;
                    var vertices = mesh.vertices;
                    var directions = mesh.tangents;
                    Require(directions.Length == vertices.Length, "[STATUS ST-5] Outline directions exist: " + path);
                    var first = new Dictionary<Vector3, Vector3>(vertices.Length);
                    int split = 0;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Vector3 direction = directions[i];
                        if (!first.TryGetValue(vertices[i], out Vector3 other)) first.Add(vertices[i], direction);
                        else if (Vector3.Angle(direction, other) > 5f) split++;
                    }
                    // 모델 압축 때문에 아주 가까운 두 점이 한 자리로 합쳐지는 경우가 있어 1%까지는 통과시킨다
                    Require(split * 100 <= vertices.Length, "[STATUS ST-5] Points at the same place move together (reimport the unit models if this fails): "
                        + path + "/" + mesh.name + " split=" + split + "/" + vertices.Length);
                    models++;
                }
            }
            Require(models > 0, "[STATUS ST-5] Unit models are found.");
        }
    }
}
